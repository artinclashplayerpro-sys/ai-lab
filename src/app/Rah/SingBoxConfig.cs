using System.Linq;

namespace Rah;

/// <summary>IPv6 هم وارد TUN می‌شود و رد می‌شود تا IP ایرانی نشت نکند.
/// پیکربندی sing-box 1.12+ : TUN سراسری → SOCKS موتور برنده؛ .ir و شبکهٔ محلی مستقیم.</summary>
internal static class SingBoxConfig
{
	/// <summary>سرورهایی که موتور الان به آن‌ها وصل است از TUN بیرون می‌مانند تا اتصالشان با بالا آمدن TUN قطع نشود.</summary>
	static string Excl(System.Collections.Generic.IEnumerable<string> ips)
	{
		var l = ips == null ? new System.Collections.Generic.List<string>() : System.Linq.Enumerable.ToList(System.Linq.Enumerable.Distinct(ips));
		return l.Count == 0 ? "" : ", \"route_exclude_address\": [" + string.Join(", ", System.Linq.Enumerable.Select(l, x => "\"" + x + (x.Contains(":") ? "/128" : "/32") + "\"")) + "]";
	}
	internal static string Build(int socksPort, bool irDirect, System.Collections.Generic.IEnumerable<string> bypass = null)
	{
		string ir = "[\"ir\", \"xn--mgba3a4f16a\"]";
		string procs = "[\"aether.exe\", \"sing-box.exe\", \"psiphon-tunnel-core.exe\"]";
		string irDns = irDirect ? $"{{ \"domain_suffix\": {ir}, \"server\": \"dns-direct\" }}" : "";
		string irRoute = irDirect ? $",\n      {{ \"domain_suffix\": {ir}, \"outbound\": \"direct\" }}" : "";
		return $$"""
{
  "log": { "level": "warn", "timestamp": true },
  "dns": {
    "servers": [
      { "type": "https", "tag": "dns-remote", "server": "1.1.1.1", "detour": "proxy" },
      { "type": "udp", "tag": "dns-direct", "server": "178.22.122.100", "detour": "direct-dns" },
      { "type": "udp", "tag": "dns-engine", "server": "1.1.1.1", "detour": "direct-dns" },
      { "type": "local", "tag": "dns-local" }
    ],
    "rules": [{ "process_name": {{procs}}, "server": "dns-engine" }{{(irDns.Length > 0 ? ", " + irDns : "")}}],
    "final": "dns-remote",
    "strategy": "ipv4_only"
  },
  "inbounds": [
    { "type": "tun", "tag": "tun-in", "interface_name": "RahVPN", "address": ["172.19.0.1/30", "fdfe:dcba:9876::1/126"], "mtu": 1400,
      "auto_route": true, "strict_route": true, "stack": "system"{{Excl(bypass)}} }
  ],
  "outbounds": [
    { "type": "socks", "tag": "proxy", "server": "127.0.0.1", "server_port": {{socksPort}} },
    { "type": "direct", "tag": "direct" },
    { "type": "direct", "tag": "direct-dns", "connect_timeout": "5s" }
  ],
  "route": {
    "rules": [
      { "action": "sniff" },
      { "protocol": "dns", "action": "hijack-dns" },
      { "process_name": {{procs}}, "outbound": "direct" },
      { "ip_cidr": ["224.0.0.0/3", "255.255.255.255/32"], "action": "reject" },
      { "ip_version": 6, "action": "reject" },
      { "ip_is_private": true, "outbound": "direct" }{{irRoute}}
    ],
    "final": "proxy",
    "auto_detect_interface": true,
    "default_domain_resolver": "dns-local"
  }
}
""";
	}
}
