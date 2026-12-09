package com.rahvpn.app

import android.content.Context
import android.util.Log
import java.io.ByteArrayOutputStream
import java.io.DataInputStream
import java.io.File
import java.net.InetSocketAddress
import java.net.Socket
import java.util.concurrent.LinkedBlockingQueue
import java.util.concurrent.TimeUnit
import kotlin.concurrent.thread

/** نتیجهٔ تست واقعی اینترنت (cdn-cgi/trace کلادفلر) — هم‌منطق با Engines.cs */
class Trace(val ip: String, val loc: String, val colo: String, val warp: String) {
    val isWarp get() = warp == "on" || warp == "plus"

    companion object {
        fun parse(body: String?): Trace? {
            if (body == null || !body.contains("ip=")) return null
            val d = HashMap<String, String>()
            for (raw in body.split('\n')) {
                val l = raw.trim(); val k = l.indexOf('=')
                if (k > 0 && !d.containsKey(l.substring(0, k))) d[l.substring(0, k)] = l.substring(k + 1)
            }
            return Trace(d["ip"] ?: "", d["loc"] ?: "", d["colo"] ?: "", d["warp"] ?: "")
        }

        /** درخواست HTTP واقعی از داخل SOCKS5 (همان مسیری که hev-socks5-tunnel استفاده می‌کند). */
        fun viaSocks(port: Int, timeoutMs: Int): Trace? { try {
            return Socket().use { s ->
                s.soTimeout = timeoutMs
                s.connect(InetSocketAddress("127.0.0.1", port), timeoutMs)
                val o = s.getOutputStream(); val i = DataInputStream(s.getInputStream()); val b = ByteArray(512)
                o.write(byteArrayOf(5, 1, 0)); i.readFully(b, 0, 2)
                if (b[1].toInt() != 0) return null
                val host = "www.cloudflare.com".toByteArray()
                o.write(byteArrayOf(5, 1, 0, 3, host.size.toByte()) + host + byteArrayOf(0, 80))
                i.readFully(b, 0, 4)
                if (b[1].toInt() != 0) return null
                val rest = when (b[3].toInt()) {
                    1 -> 6; 4 -> 18
                    3 -> { i.readFully(b, 0, 1); (b[0].toInt() and 0xff) + 2 }
                    else -> return null
                }
                i.readFully(b, 0, rest)
                o.write("GET /cdn-cgi/trace HTTP/1.1\r\nHost: www.cloudflare.com\r\nConnection: close\r\n\r\n".toByteArray())
                val out = ByteArrayOutputStream()
                while (out.size() < 8192) { val n = i.read(b); if (n <= 0) break; out.write(b, 0, n) }
                parse(out.toString("US-ASCII"))
            }
        } catch (e: Exception) { return null } }
    }
}

enum class Mode { Auto, Foreign, WireGuard, Masque, Psiphon }

/** یک روش اتصال Aether روی پورت مخصوص خودش (پروسهٔ libaether.so). */
class Candidate(ctx: Context, val name: String, args: String, val port: Int, private val delay: Int) {
    val psiphon = name.contains("psiphon")
    val foreign = psiphon || name == "gool" || name == "mim" || name == "gool-classic"
    val title get() = if (foreign) "رفع فیلتر و تحریم کامل" else if (name == "wg") "WireGuard" else "MASQUE"
    private val exe = File(ctx.applicationInfo.nativeLibraryDir, "libaether.so").path
    private val workDir = ctx.filesDir
    private val logFile = File(File(ctx.filesDir, "logs").apply { mkdirs() }, "aether-$name.log")
    private val argv: List<String>
    @Volatile private var proc: Process? = null
    @Volatile private var cancelled = false
    var trace: Trace? = null; var tookMs = 0L

    init {
        val id = File(ctx.filesDir, "id/$name").apply { mkdirs() }.path
        // با --psiphon پروکسی خروجی خارجی روی --psiphon-bind است (= port)؛ تونل خود aether روی port+10
        val chained = "--psiphon" in args.split(" ")
        val ps = if (!psiphon) emptyList() else listOf("--psiphon-bin", File(ctx.applicationInfo.nativeLibraryDir, "libpsiphon.so").path,
            "--psiphon-dir", "$id/psiphon") + (if (chained) listOf("--psiphon-bind", "127.0.0.1:$port") else listOf("--psiphon-config", dnsConfig(ctx, id)))
        argv = listOf(exe) + args.split(" ") + ps + listOf("--bind", "127.0.0.1:${if (chained) port + 10 else port}", "--scan", "turbo", "-4", "--quick-reconnect", "--fragment",
            "--config", "$id/aether.toml", "--masque-config", "$id/aether-masque.toml")
    }

    val exited: Boolean get() = proc?.let { try { it.exitValue(); true } catch (e: IllegalThreadStateException) { false } } ?: true

    /** اجرا و صبر تا وقتی اینترنت واقعاً از داخل این روش کار کند. */
    fun run(): Boolean {
        val t0 = System.currentTimeMillis(); var irHits = 0
        try {
            if (delay > 0) sleepUnlessCancelled(delay * 1000L)
            if (cancelled) return false
            val p = ProcessBuilder(argv).directory(workDir).redirectErrorStream(true).start()
            proc = p
            p.outputStream.close()
            thread(isDaemon = true, name = "log-$name") {
                logFile.printWriter().use { w ->
                    w.println(argv.joinToString(" ")); w.println("----")
                    try { p.inputStream.bufferedReader().forEachLine { w.println(it); w.flush(); Log.d("aether-$name", it) } } catch (_: Exception) { }
                }
            }
            while (!cancelled && System.currentTimeMillis() - t0 < 180_000) {
                sleepUnlessCancelled(1500)
                if (cancelled || exited) return false
                val t = Trace.viaSocks(port, 7000)
                if (t == null || !(t.isWarp || psiphon)) continue   // Psiphon با warp=off هم قبول است
                // نشتی: خروجی‌ای که هنوز کشور ایران نشان بدهد برای «تحریم کامل» قبول نیست
                if (foreign && t.loc.equals("IR", ignoreCase = true)) {
                    if (++irHits >= 3) return false
                    continue
                }
                trace = t; tookMs = System.currentTimeMillis() - t0
                return true
            }
        } catch (e: Exception) { Log.w("RahVPN", "$name: $e") }
        return false
    }

    private fun sleepUnlessCancelled(ms: Long) {
        val end = System.currentTimeMillis() + ms
        while (!cancelled && System.currentTimeMillis() < end) Thread.sleep(100)
    }

    /**
     * psiphon-tunnel-core یک باینری Go استاتیک لینوکسی است و در اندروید /etc/resolv.conf ندارد؛ بدون این،
     * psiphon-only (بدون تونل WARP) هیچ نامی را resolve نمی‌کند. DNSهای شبکهٔ فعلی گوشی + چند DNS عمومی را به آن می‌دهیم.
     */
    private fun dnsConfig(ctx: Context, id: String): String {
        val dns = ArrayList<String>()
        try {
            val cm = ctx.getSystemService(android.net.ConnectivityManager::class.java)
            cm.activeNetwork?.let { n -> cm.getLinkProperties(n)?.dnsServers?.forEach { a -> a.hostAddress?.let { h -> if (!h.contains(':')) dns.add(h) } } }
        } catch (_: Exception) { }
        dns.addAll(listOf("1.1.1.1", "8.8.8.8", "9.9.9.9"))
        val f = File(id, "psiphon-dns.json")
        f.writeText("{\"DNSResolverAlternateServers\": [" + dns.distinct().joinToString(",") { "\"$it\"" } + "]}")
        return f.path
    }

    /** موتور و زیرپروسه‌هایش (psiphon-tunnel-core) را می‌بندد. */
    fun dispose() {
        cancelled = true
        val p = proc ?: return
        val pid = try { p.javaClass.getDeclaredField("pid").apply { isAccessible = true }.getInt(p) } catch (_: Throwable) { -1 }
        if (pid > 0) childrenOf(pid).forEach { try { android.os.Process.killProcess(it) } catch (_: Exception) { } }
        try { p.destroy() } catch (_: Exception) { }
    }

    private fun childrenOf(ppid: Int): List<Int> = File("/proc").listFiles()?.mapNotNull { f ->
        val pid = f.name.toIntOrNull() ?: return@mapNotNull null
        try { val st = File(f, "stat").readText(); if (st.substring(st.lastIndexOf(')') + 2).split(" ")[1].toInt() == ppid) pid else null } catch (_: Exception) { null }
    } ?: emptyList()

    companion object {
        /** کاندیداهای یک حالت انتخابی (هم‌منطق با Engines.cs 0.9.3). */
        fun forMode(ctx: Context, m: Mode): List<Candidate> {
            val l = ArrayList<Candidate>()
            fun a(ms: Array<Mode>, n: String, args: String, port: Int, d: Int) { if (m in ms) l.add(Candidate(ctx, n, args, port, d)) }
            val auto = Mode.Auto; val fo = Mode.Foreign
            a(arrayOf(auto, fo), "gool", "--gool", 10811, 0)
            a(arrayOf(auto, fo), "mim", "--mim --h2", 10814, 0)
            a(arrayOf(auto, fo), "gool-classic", "--gool-classic", 10815, 0)
            a(arrayOf(auto, Mode.WireGuard), "wg", "--wg", 10813, 0)
            a(arrayOf(auto, Mode.Masque), "masque", "--masque --h2", 10812, 0) // HTTP/2 روی TCP؛ QUIC در ایران معمولاً بسته است
            a(arrayOf(auto, Mode.Masque), "masque-h3", "--masque", 10818, if (m == Mode.Auto) 5 else 0)
            // خروجی واقعاً خارجی (نه IP ایرانیِ WARP): aether → warp → psiphon → اینترنت
            a(arrayOf(auto, fo, Mode.Psiphon), "warp-psiphon", "--masque --h2 --psiphon", 10816, 0)
            a(arrayOf(auto, fo, Mode.Psiphon), "psiphon", "--psiphon-only", 10817, 0)
            return l
        }

        /** پروسه‌های aether جامانده از اجرای قبلی (مثلاً بعد از crash) را می‌کشد. */
        fun killStale(ctx: Context) {
            val dir = ctx.applicationInfo.nativeLibraryDir
            val me = android.os.Process.myPid()
            File("/proc").listFiles()?.forEach { f ->
                val pid = f.name.toIntOrNull() ?: return@forEach
                if (pid == me) return@forEach
                try { if (File(f, "cmdline").readText().startsWith(dir)) android.os.Process.killProcess(pid) } catch (_: Exception) { }
            }
        }

        /**
         * همهٔ روش‌ها هم‌زمان؛ «رفع فیلتر و تحریم کامل» برتری دارد: اگر روش دیگری زودتر وصل شد،
         * تا مدتی متناسب با زمان آن (۱۰ تا ۳۰ ثانیه) منتظر روش‌های رفع تحریم می‌مانیم.
         */
        fun race(ctx: Context, mode: Mode, log: (String) -> Unit, cancelled: () -> Boolean): Candidate? {
            val all = forMode(ctx, mode)
            log("اجرای هم‌زمان ${all.size} روش: ${all.joinToString("، ") { it.name }}")
            val q = LinkedBlockingQueue<Pair<Candidate, Boolean>>()
            all.forEach { c -> thread(isDaemon = true, name = "cand-${c.name}") { q.put(c to c.run()) } }
            val pending = all.toMutableSet()
            var winner: Candidate? = null; var fallback: Candidate? = null
            var graceEnd = Long.MAX_VALUE
            val deadline = System.currentTimeMillis() + 240_000
            while (pending.isNotEmpty() && winner == null && !cancelled()) {
                val left = minOf(graceEnd, deadline) - System.currentTimeMillis()
                if (left <= 0) break
                val (c, ok) = q.poll(minOf(left, 500), TimeUnit.MILLISECONDS) ?: continue
                pending.remove(c)
                if (!ok) { log("✗ ${c.name} وصل نشد"); continue }
                log("✓ ${c.name} در ${c.tookMs / 1000} ثانیه وصل شد (${c.trace?.loc}، ${c.trace?.colo})")
                val foreignLeft = pending.any { it.foreign }
                if (c.foreign || !foreignLeft || mode != Mode.Auto) winner = c
                else if (fallback == null) {
                    fallback = c
                    val grace = (c.tookMs / 1000.0 * 1.5).coerceIn(10.0, 30.0).toInt()
                    graceEnd = System.currentTimeMillis() + grace * 1000L
                    log("… $grace ثانیه فرصت به «رفع فیلتر و تحریم کامل» داده شد")
                }
            }
            if (winner == null) winner = fallback
            all.forEach { if (it !== winner) it.dispose() }
            if (cancelled()) { winner?.dispose(); return null }
            return winner
        }
    }
}
