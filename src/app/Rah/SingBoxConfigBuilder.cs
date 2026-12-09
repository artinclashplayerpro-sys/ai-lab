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
		File.WriteAllText(outputPath, json, Encoding.UTF8);
	}

	/// <summary>
	/// ساخت JSON config به صورت string
	/// </summary>
	internal string BuildJson()
	{
		StringBuilder sb = new StringBuilder();
		sb.AppendLine("{");

		// Log section
		sb.AppendLine("  \"log\": {");
		sb.AppendLine($"    \"level\": \"{logLevel}\",");
		sb.AppendLine("    \"timestamp\": true");
		sb.AppendLine("  },");

		// DNS section
		BuildDnsSection(sb);
		sb.AppendLine(",");

		// Inbounds section
		BuildInboundsSection(sb);
		sb.AppendLine(",");

		// Outbounds section
		BuildOutboundsSection(sb);
		sb.AppendLine(",");

		// Route section
		BuildRouteSection(sb);

		sb.AppendLine("}");
		return sb.ToString();
	}

	private void BuildDnsSection(StringBuilder sb)
	{
		sb.AppendLine("  \"dns\": {");
		sb.AppendLine("    \"servers\": [");
		
		// DNS سرور خارجی (از طریق proxy)
		sb.AppendLine("      {");
		sb.AppendLine("        \"tag\": \"dns-remote\",");
		sb.AppendLine("        \"address\": \"https://1.1.1.1/dns-query\",");
		sb.AppendLine("        \"address_resolver\": \"dns-direct\",");
		sb.AppendLine("        \"detour\": \"proxy\"");
		sb.AppendLine("      },");
		
		// DNS سرور داخلی (مستقیم)
		sb.AppendLine("      {");
		sb.AppendLine("        \"tag\": \"dns-direct\",");
		sb.AppendLine("        \"address\": \"178.22.122.100\",");
		sb.AppendLine("        \"detour\": \"direct\"");
		sb.AppendLine("      },");
		
		// DNS محلی برای bootstrap
		sb.AppendLine("      {");
		sb.AppendLine("        \"tag\": \"dns-local\",");
		sb.AppendLine("        \"address\": \"local\",");
		sb.AppendLine("        \"detour\": \"direct\"");
		sb.AppendLine("      }");
		
		sb.AppendLine("    ],");
		sb.AppendLine("    \"rules\": [");
		
		// قوانین DNS برای دامنه‌های ایرانی
		if (iranianDomains.Count > 0)
		{
			sb.AppendLine("      {");
			sb.Append("        \"domain_suffix\": [");
			sb.Append(string.Join(", ", iranianDomains.Select(d => $"\"{d}\"")));
			sb.AppendLine("],");
			sb.AppendLine("        \"server\": \"dns-direct\"");
			sb.AppendLine("      },");
		}
		
		// GeoIP ایران
		sb.AppendLine("      {");
		sb.AppendLine("        \"outbound\": \"direct\",");
		sb.AppendLine("        \"server\": \"dns-direct\"");
		sb.AppendLine("      }");
		
		sb.AppendLine("    ],");
		sb.AppendLine("    \"final\": \"dns-remote\",");
		sb.AppendLine("    \"strategy\": \"ipv4_only\",");
		sb.AppendLine("    \"disable_cache\": false,");
		sb.AppendLine("    \"disable_expire\": false");
		sb.AppendLine("  }");
	}

	private void BuildInboundsSection(StringBuilder sb)
	{
		sb.AppendLine("  \"inbounds\": [");
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"tun\",");
		sb.AppendLine("      \"tag\": \"tun-in\",");
		sb.AppendLine($"      \"interface_name\": \"{tunInterfaceName}\",");
		sb.AppendLine($"      \"inet4_address\": \"{tunIPv4}\",");
		sb.AppendLine($"      \"mtu\": {mtu},");
		sb.AppendLine("      \"auto_route\": true,");
		sb.AppendLine("      \"strict_route\": true,");
		sb.AppendLine("      \"stack\": \"system\",");
		sb.AppendLine($"      \"sniff\": {(enableSniff ? "true" : "false")},");
		sb.AppendLine("      \"sniff_override_destination\": false");
		sb.AppendLine("    }");
		sb.AppendLine("  ]");
	}

	private void BuildOutboundsSection(StringBuilder sb)
	{
		sb.AppendLine("  \"outbounds\": [");
		
		// SOCKS5 Proxy (Aether)
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"socks\",");
		sb.AppendLine("      \"tag\": \"proxy\",");
		sb.AppendLine($"      \"server\": \"{socksProxyAddress}\",");
		sb.AppendLine($"      \"server_port\": {socksProxyPort}");
		sb.AppendLine("    },");
		
		// Direct
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"direct\",");
		sb.AppendLine("      \"tag\": \"direct\"");
		sb.AppendLine("    },");
		
		// Block
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"block\",");
		sb.AppendLine("      \"tag\": \"block\"");
		sb.AppendLine("    },");
		
		// DNS outbound
		sb.AppendLine("    {");
		sb.AppendLine("      \"type\": \"dns\",");
		sb.AppendLine("      \"tag\": \"dns-out\"");
		sb.AppendLine("    }");
		
		sb.AppendLine("  ]");
	}

	private void BuildRouteSection(StringBuilder sb)
	{
		sb.AppendLine("  \"route\": {");
		sb.AppendLine("    \"rules\": [");
		
		List<string> rules = new List<string>();
		
		// DNS protocol rule
		rules.Add(@"      {
        ""protocol"": ""dns"",
        ""outbound"": ""dns-out""
      }");
		
		// Block multicast/broadcast
		rules.Add(@"      {
        ""ip_cidr"": [""224.0.0.0/3"", ""255.255.255.255/32""],
        ""outbound"": ""block""
      }");
		
		// Domain-based routing: direct domains
		if (directDomains.Count > 0)
		{
			string domains = string.Join(", ", directDomains.Select(d => $"\"{d}\""));
			rules.Add($@"      {{
        ""domain_suffix"": [{domains}],
        ""outbound"": ""direct""
      }}");
		}
		
		// Domain-based routing: proxy domains
		if (proxyDomains.Count > 0)
		{
			string domains = string.Join(", ", proxyDomains.Select(d => $"\"{d}\""));
			rules.Add($@"      {{
        ""domain_suffix"": [{domains}],
        ""outbound"": ""proxy""
      }}");
		}
		
		// Process-based routing: direct apps
		if (directProcessNames.Count > 0)
		{
			string processes = string.Join(", ", directProcessNames.Select(p => $"\"{p}\""));
			rules.Add($@"      {{
        ""process_name"": [{processes}],
        ""outbound"": ""direct""
      }}");
		}
		
		// Process-based routing: proxy apps
		if (proxyProcessNames.Count > 0)
		{
			string processes = string.Join(", ", proxyProcessNames.Select(p => $"\"{p}\""));
			rules.Add($@"      {{
        ""process_name"": [{processes}],
        ""outbound"": ""proxy""
      }}");
		}
		
		// GeoIP Iran → direct
		rules.Add(@"      {
        ""geoip"": ""ir"",
        ""outbound"": ""direct""
      }");
		
		sb.AppendLine(string.Join(",\n", rules));
		
		sb.AppendLine("    ],");
		sb.AppendLine("    \"final\": \"proxy\",");
		sb.AppendLine("    \"auto_detect_interface\": true");
		sb.AppendLine("  }");
	}
}
