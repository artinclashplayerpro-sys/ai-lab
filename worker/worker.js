// RahVPN stats worker
// POST /api/v1/heartbeat  {clientId,state:"online"|"connected",protocol,version}
// GET  /api/v1/stats      -> {online, connected, total, protocols, versions}
// GET  /                  -> صفحهٔ آمار
const TTL = 900; // ۱۵ دقیقه؛ heartbeat هر ۱۰ دقیقه می‌آید
const J = (o, s = 200) => new Response(JSON.stringify(o), { status: s, headers: { "content-type": "application/json; charset=utf-8", "access-control-allow-origin": "*" } });

async function stats(env) {
  let online = 0, connected = 0, protocols = {}, versions = {}, cursor;
  do {
    const r = await env.HB.list({ prefix: "hb:", cursor });
    for (const k of r.keys) {
      const m = k.metadata || {};
      if (m.s === "connected") { connected++; if (m.p) protocols[m.p] = (protocols[m.p] || 0) + 1; } else online++;
      if (m.v) versions[m.v] = (versions[m.v] || 0) + 1;
    }
    cursor = r.list_complete ? null : r.cursor;
  } while (cursor);
  return { online, connected, total: online + connected, protocols, versions, at: new Date().toISOString() };
}

export default {
  async fetch(req, env) {
    const u = new URL(req.url);
    if (req.method === "POST" && u.pathname === "/api/v1/heartbeat") {
      let b; try { b = await req.json(); } catch { return J({ ok: false }, 400); }
      const id = String(b.clientId || "").replace(/[^a-zA-Z0-9-]/g, "").slice(0, 40);
      if (id.length < 8) return J({ ok: false }, 400);
      const s = b.state === "connected" ? "connected" : "online";
      await env.HB.put("hb:" + id, "1", { expirationTtl: TTL, metadata: { s, p: String(b.protocol || "").slice(0, 24), v: String(b.version || "").slice(0, 16) } });
      return J({ ok: true });
    }
    if (req.method === "POST" && u.pathname === "/api/v1/errors") return J({ ok: true });
    if (u.pathname === "/api/v1/stats") return J(await stats(env));
    if (u.pathname === "/") {
      const s = await stats(env);
      const rows = o => Object.entries(o).sort((a, b) => b[1] - a[1]).map(([k, v]) => `<tr><td>${k || "—"}</td><td>${v}</td></tr>`).join("");
      return new Response(`<!doctype html><html dir="rtl" lang="fa"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><meta http-equiv="refresh" content="60"><title>آمار راه</title>
<style>body{font-family:Tahoma,sans-serif;background:#10141c;color:#e8ecf3;max-width:560px;margin:40px auto;padding:0 16px}.c{display:flex;gap:12px}.b{flex:1;background:#1a2130;border-radius:14px;padding:18px;text-align:center}.n{font-size:38px;font-weight:bold}.g{color:#3ddc97}.y{color:#f5b942}table{width:100%;margin-top:18px;border-collapse:collapse}td{padding:6px;border-bottom:1px solid #232c3d}</style>
<h2>آمار لحظه‌ای راه</h2><div class="c"><div class="b"><div class="n g">${s.connected}</div>متصل</div><div class="b"><div class="n y">${s.online}</div>فقط آنلاین</div><div class="b"><div class="n">${s.total}</div>کل</div></div>
<table><tr><th>روش اتصال</th><th>تعداد</th></tr>${rows(s.protocols)}</table><table><tr><th>نسخه</th><th>تعداد</th></tr>${rows(s.versions)}</table><p style="color:#7a869a;font-size:12px">کاربرانی که در ۱۵ دقیقهٔ اخیر پیام داده‌اند • ${s.at}</p></html>`, { headers: { "content-type": "text/html; charset=utf-8" } });
    }
    return J({ error: "not found" }, 404);
  },
};
