using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Rah;

/// <summary>
/// ساخت فایل پیکربندی JSON برای sing-box v1.14.7
/// </summary>
internal class SingBoxConfigBuilder
{
	private readonly string socksProxyAddress;
	private readonly int socksProxyPort;
	private readonly List<string> directProcessNames = new List<string>();
	private readonly List<string> proxyProcessNames = new List<string>();
	private readonly List<string> iranianDomains = new List<string>();
	private readonly List<string> directDomains = new List<string>();
	private readonly List<string> proxyDomains = new List<string>();
	private bool enableSniff = true;
	private string tunInterfaceName = "RahVPN";
	private string tunIPv4 = "172.19.0.1/30";
	private int mtu = 1500;
	private string logLevel = "info";

	internal SingBoxConfigBuilder(string socksHost = "127.0.0.1", int socksPort = 10801)
	{
		socksProxyAddress = socksHost;
		socksProxyPort = socksPort;

		// دامنه‌های پیش‌فرض ایرانی
		iranianDomains.AddRange(new[]
		{
			".ir",
			".xn--mgba3a4f16a", // .ایران
			"ir.",
		});
	}

	/// <summary>
	/// افزودن برنامه‌های مستقیم (bypass VPN)
	/// </summary>
	internal SingBoxConfigBuilder AddDirectProcess(params string[] processNames)
	{
		directProcessNames.AddRange(processNames.Where(p => !string.IsNullOrEmpty(p)));
		return this;
	}

	/// <summary>
	/// افزودن برنامه‌های تونل شده (force through VPN)
	/// </summary>
	internal SingBoxConfigBuilder AddProxyProcess(params string[] processNames)
	{
		proxyProcessNames.AddRange(processNames.Where(p => !string.IsNullOrEmpty(p)));
		return this;
	}

	/// <summary>
	/// افزودن دامنه‌های ایرانی
	/// </summary>
	internal SingBoxConfigBuilder AddIranianDomain(params string[] domains)
	{
		iranianDomains.AddRange(domains.Where(d => !string.IsNullOrEmpty(d)));
		return this;
	}

	/// <summary>
	/// افزودن دامنه‌های مستقیم (bypass VPN)
	/// </summary>
	internal SingBoxConfigBuilder AddDirectDomain(params string[] domains)
	{
		directDomains.AddRange(domains.Where(d => !string.IsNullOrEmpty(d)));
		return this;
	}

	/// <summary>
	/// افزودن دامنه‌های تونل شده (force through VPN)
	/// </summary>
	internal SingBoxConfigBuilder AddProxyDomain(params string[] domains)
	{
		proxyDomains.AddRange(domains.Where(d => !string.IsNullOrEmpty(d)));
		return this;
	}

	/// <summary>
	/// تنظیم سطح لاگ
	/// </summary>
	internal SingBoxConfigBuilder SetLogLevel(string level)
	{
		logLevel = level;
		return this;
	}

	/// <summary>
	/// تنظیم نام interface و IP
	/// </summary>
	internal SingBoxConfigBuilder SetTunInterface(string name, string ipv4, int mtuValue = 1500)
	{
		tunInterfaceName = name;
		tunIPv4 = ipv4;
		mtu = mtuValue;
		return this;
	}

	/// <summary>
	/// فعال/غیرفعال کردن traffic sniffing
	/// </summary>
	internal SingBoxConfigBuilder EnableSniffing(bool enable)
	{
		enableSniff = enable;
		return this;
	}

	/// <summary>
	/// ساخت JSON config و ذخیره در فایل
	/// </summary>
	internal void Build(string outputPath)
	{
		string json = BuildJson();
		File.WriteAllText(outputPath, json, new UTF8Encoding(false)); // بدون BOM؛ sing-box با BOM خطا می‌دهد
	}

	/// <summary>
	/// ساخت JSON config به صورت string (قالب جدید sing-box 1.12+ / 1.14.7)
	/// قالب قدیمی (inet4_address، geoip، outbound های dns/block، DNS قدیمی) در 1.14 حذف شده و sing-box را از کار می‌انداخت.
	/// </summary>
	internal string BuildJson()
	{
		var iran = iranianDomains.Concat(directDomains)
			.Select(d => d.Trim().Trim('.'))
			.Where(d => d.Length > 0)
			.Distinct().ToList();
		var engineProcs = new List<string> { "aether.exe", "aether", "sing-box.exe", "sing-box" };
		var directProcs = engineProcs.Concat(directProcessNames).Distinct().ToList();

		StringBuilder sb = new StringBuilder();
		sb.AppendLine("{");
		sb.AppendLine($"  \"log\": {{ \"level\": {Q(logLevel)}, \"timestamp\": true }},");
		sb.AppendLine("  \"dns\": {");
		sb.AppendLine("    \"servers\": [");
		sb.AppendLine("      { \"type\": \"https\", \"tag\": \"dns-remote\", \"server\": \"1.1.1.1\", \"detour\": \"proxy\" },");
		sb.AppendLine("      { \"type\": \"udp\", \"tag\": \"dns-direct\", \"server\": \"178.22.122.100\" },");
		sb.AppendLine("      { \"type\": \"local\", \"tag\": \"dns-local\" }");
		sb.AppendLine("    ],");
		sb.AppendLine("    \"rules\": [");
		sb.AppendLine($"      {{ \"domain_suffix\": {Arr(iran)}, \"server\": \"dns-direct\" }}");
		sb.AppendLine("    ],");
		sb.AppendLine("    \"final\": \"dns-remote\",");
		sb.AppendLine("    \"strategy\": \"ipv4_only\"");
		sb.AppendLine("  },");
		sb.AppendLine("  \"inbounds\": [");
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"tun\", \"tag\": \"tun-in\",");
		sb.AppendLine($"      \"interface_name\": {Q(tunInterfaceName)},");
		sb.AppendLine($"      \"address\": [{Q(tunIPv4)}],");
		sb.AppendLine($"      \"mtu\": {mtu},");
		sb.AppendLine("      \"auto_route\": true, \"strict_route\": true, \"stack\": \"system\"");
		sb.AppendLine("    }");
		sb.AppendLine("  ],");
		sb.AppendLine("  \"outbounds\": [");
		sb.AppendLine($"    {{ \"type\": \"socks\", \"tag\": \"proxy\", \"server\": {Q(socksProxyAddress)}, \"server_port\": {socksProxyPort} }},");
		sb.AppendLine("    { \"type\": \"direct\", \"tag\": \"direct\" }");
		sb.AppendLine("  ],");
		sb.AppendLine("  \"route\": {");
		sb.AppendLine("    \"rules\": [");
		var rules = new List<string>();
		rules.Add($"      {{ \"process_name\": {Arr(directProcs)}, \"outbound\": \"direct\" }}");
		if (enableSniff) rules.Add("      { \"action\": \"sniff\" }");
		rules.Add("      { \"protocol\": \"dns\", \"action\": \"hijack-dns\" }");
		rules.Add("      { \"ip_cidr\": [\"224.0.0.0/3\", \"255.255.255.255/32\"], \"action\": \"reject\" }");
		rules.Add("      { \"ip_is_private\": true, \"outbound\": \"direct\" }");
		if (proxyProcessNames.Count > 0) rules.Add($"      {{ \"process_name\": {Arr(proxyProcessNames)}, \"outbound\": \"proxy\" }}");
		if (proxyDomains.Count > 0) rules.Add($"      {{ \"domain_suffix\": {Arr(proxyDomains.Select(d => d.Trim('.')))}, \"outbound\": \"proxy\" }}");
		if (iran.Count > 0) rules.Add($"      {{ \"domain_suffix\": {Arr(iran)}, \"outbound\": \"direct\" }}");
		sb.AppendLine(string.Join(",\n", rules));
		sb.AppendLine("    ],");
		sb.AppendLine("    \"final\": \"proxy\",");
		sb.AppendLine("    \"auto_detect_interface\": true,");
		sb.AppendLine("    \"default_domain_resolver\": \"dns-local\"");
		sb.AppendLine("  }");
		sb.AppendLine("}");
		return sb.ToString();
	}

	private static string Q(string v) => "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
	private static string Arr(IEnumerable<string> items) => "[" + string.Join(", ", items.Select(Q)) + "]";
}
