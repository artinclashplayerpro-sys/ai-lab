using System.Linq;

namespace Rah;

/// <summary>IPv6 هم وارد TUN می‌شود و رد می‌شود تا IP ایرانی نشت نکند.
/// پیکربندی sing-box 1.12+ : TUN سراسری → SOCKS موتور برنده؛ .ir و شبکهٔ محلی مستقیم.</summary>
internal static class SingBoxConfig
{
	internal static string Build(int socksPort, bool irDirect, string selfExe = "VPN-Engine-v8.exe", string[] apps = null, string[] doms = null, bool onlyMode = false)
	{
		string ir = "[\"ir\", \"xn--mgba3a4f16a\"]";
		string procs = "[\"aether.exe\", \"sing-box.exe\", \"psiphon-tunnel-core.exe\"]";
		string irDns = irDirect ? $"{{ \"domain_suffix\": {ir}, \"server\": \"dns-direct\" }}" : "";
		string irRoute = irDirect ? $",\n      {{ \"domain_suffix\": {ir}, \"outbound\": \"direct\" }}" : "";
		// جداسازی تونل: خود برنامه همیشه از تونل می‌رود تا بررسی خروجی درست بماند
		apps ??= new string[0]; doms ??= new string[0];
		string J(string[] l) => "[" + string.Join(", ", l.Select(x => "\"" + x.Replace("\\", "").Replace("\"", "") + "\"")) + "]";
		string self = "\"" + selfExe + "\"";
		bool only = onlyMode && (apps.Length > 0 || doms.Length > 0);
		string splitOut = only ? "proxy" : "direct", splitDns = only ? "dns-remote" : "dns-direct";
		string splitDnsRules = "", splitRoute = "";
		if (apps.Length > 0) { splitDnsRules += $", {{ \"process_name\": {J(apps)}, \"server\": \"{splitDns}\" }}"; splitRoute += $",\n      {{ \"process_name\": {J(apps)}, \"outbound\": \"{splitOut}\" }}"; }
		if (doms.Length > 0) { splitDnsRules += $", {{ \"domain_suffix\": {J(doms)}, \"server\": \"{splitDns}\" }}"; splitRoute += $",\n      {{ \"domain_suffix\": {J(doms)}, \"outbound\": \"{splitOut}\" }}"; }
		string selfDns = $", {{ \"process_name\": [{self}], \"server\": \"dns-remote\" }}";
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
    "rules": [{ "process_name": {{procs}}, "server": "dns-engine" }{{selfDns}}{{splitDnsRules}}{{(irDns.Length > 0 ? ", " + irDns : "")}}],
    "final": "{{(only ? "dns-direct" : "dns-remote")}}",
    "strategy": "ipv4_only"
  },
  "inbounds": [
    { "type": "tun", "tag": "tun-in", "interface_name": "RahVPN", "address": ["172.19.0.1/30", "fdfe:dcba:9876::1/126"], "mtu": 1400,
      "auto_route": true, "strict_route": true, "stack": "system" }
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
      { "process_name": [{{self}}], "outbound": "proxy" },
      { "ip_cidr": ["224.0.0.0/3", "255.255.255.255/32"], "action": "reject" },
      { "ip_version": 6, "action": "reject" },
      { "ip_is_private": true, "outbound": "direct" }{{splitRoute}}{{irRoute}}
    ],
    "final": "{{(only ? "direct" : "proxy")}}",
    "auto_detect_interface": true,
    "default_domain_resolver": "dns-local"
  }
}
""";
	}
}
