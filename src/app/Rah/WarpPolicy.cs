using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Rah;

internal static class WarpPolicy
{
	internal const int IpCap = 30;

	internal const int RouteCap = 10;

	internal const int ScanIpCap = 6;

	internal static readonly IPAddress[] FallbackIngressIps = new IPAddress[6]
	{
		IPAddress.Parse("162.159.192.1"),
		IPAddress.Parse("162.159.193.1"),
		IPAddress.Parse("162.159.192.2"),
		IPAddress.Parse("162.159.193.2"),
		IPAddress.Parse("2606:4700:d0::a29f:c001"),
		IPAddress.Parse("2606:4700:d1::a29f:c101")
	};

	private static string[] Lines(string s)
	{
		return (from x in (s ?? "").Split(new char[1] { '\n' })
			select x.Trim() into x
			where x.Length != 0
			select x).ToArray();
	}

	private static string Field(string s, params string[] keys)
	{
		string[] array = (from x in Lines(s)
			select Regex.Replace(x, "^\\([^()\\r\\n]*\\)\\s*", "") into x
			where keys.Any((string k) => x.StartsWith(k + ":", StringComparison.OrdinalIgnoreCase))
			select x.Substring(x.IndexOf(':') + 1).Trim()).ToArray();
		if (array.Length != 1)
		{
			return "";
		}
		return array[0];
	}

	internal static string StatusValue(Reply r)
	{
		if (!r.OK)
		{
			return "";
		}
		return Field(r.Text, "Status update");
	}

	internal static string State(Reply r)
	{
		return StatusValue(r).ToLowerInvariant();
	}

	internal static bool Personal(Reply r)
	{
		if (!r.OK)
		{
			return false;
		}
		return new string[3] { "Free", "Limited", "Unlimited" }.Contains<string>(Field(r.Text, "Account type"), StringComparer.OrdinalIgnoreCase);
	}

	internal static bool Missing(Reply reg, Reply status)
	{
		if (reg.OK || !status.OK)
		{
			return false;
		}
		string text = Field(status.Text, "Reason");
		string text2 = State(status);
		if (text2 == "unable" || text2 == "disconnected")
		{
			if (Regex.IsMatch(text, "^Registration Missing(?: due to: (?:Missing registration|No registration|Not registered|Daemon Startup))?\\.?$", RegexOptions.IgnoreCase))
			{
				return true;
			}
			if (text == "" && text2 == "disconnected")
			{
				return Regex.IsMatch(reg.Text.Trim(), "^(Error:\\s*)?(?:Registration missing|Missing registration|No registration found|Not registered)\\.?$", RegexOptions.IgnoreCase);
			}
		}
		return false;
	}

	internal static WarpProtocol? EffectiveProtocol(Reply r)
	{
		if (!r.OK || !new string[4] { "Warp", "WarpWithDnsOverHttps", "WarpWithDnsOverTls", "TunnelOnly" }.Contains<string>(Field(r.Text, "Mode"), StringComparer.OrdinalIgnoreCase))
		{
			return null;
		}
		string text = Field(r.Text, "Tunnel Protocol", "WARP tunnel protocol");
		if (text.Equals("MASQUE", StringComparison.OrdinalIgnoreCase))
		{
			return WarpProtocol.MASQUE;
		}
		if (text.Equals("WireGuard", StringComparison.OrdinalIgnoreCase))
		{
			return WarpProtocol.WireGuard;
		}
		return null;
	}

	internal static bool WireGuard(Reply r)
	{
		return EffectiveProtocol(r) == WarpProtocol.WireGuard;
	}

	internal static bool Trace(string body)
	{
		string[] array = (from x in (body ?? "").Split(new char[1] { '\n' })
			select x.TrimEnd(new char[1] { '\r' }) into x
			where x.StartsWith("warp=", StringComparison.Ordinal)
			select x).ToArray();
		if (array.Length == 1)
		{
			if (!(array[0] == "warp=on"))
			{
				return array[0] == "warp=plus";
			}
			return true;
		}
		return false;
	}

	internal static bool Ingress(IPAddress ip)
	{
		if (ip == null)
		{
			return false;
		}
		byte[] addressBytes = ip.GetAddressBytes();
		if (addressBytes.Length == 4)
		{
			if (addressBytes[0] == 162 && addressBytes[1] == 159)
			{
				if (addressBytes[2] != 192)
				{
					return addressBytes[2] == 193;
				}
				return true;
			}
			return false;
		}
		if (ip.ScopeId == 0L && addressBytes[0] == 38 && addressBytes[1] == 6 && addressBytes[2] == 71 && addressBytes[3] == 0)
		{
			if (addressBytes[4] != 0 || addressBytes[5] != 208)
			{
				if (addressBytes[4] == 1)
				{
					return addressBytes[5] == 0;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static IPAddress[] EnsureDiscoveryOrFallback(IPAddress[] discovered)
	{
		IPAddress[] array = (discovered ?? Array.Empty<IPAddress>()).Where(Ingress).Distinct().ToArray();
		if (array.Length != 0)
		{
			return array;
		}
		return (IPAddress[])FallbackIngressIps.Clone();
	}

	internal static IPAddress[] ParseCandidates(string text)
	{
		string[] array = (text ?? "").Split(new char[7] { ',', '،', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length > 6)
		{
			throw new Notice("RAH-E4005", "حداکثر ۶ نشانی IPv4 ورودی WARP وارد کنید.");
		}
		return array.Select(delegate(string t)
		{
			if (!IPAddress.TryParse(t, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork || address.ToString() != t || !Ingress(address))
			{
				throw new Notice("RAH-E4006", "نشانی باید IPv4 عددی ورودی WARP در 162.159.192.0/24 یا 162.159.193.0/24 باشد؛ بدون پورت یا بازه.");
			}
			return address;
		}).Distinct().ToArray();
	}

	internal static string[] Routes(IEnumerable<IPAddress> answers, bool standalone = false)
	{
		IPAddress[] all = (answers ?? Array.Empty<IPAddress>()).Where(Ingress).Distinct().ToArray();
		if (all.Length == 0)
		{
			return Array.Empty<string>();
		}
		int num = (standalone ? 6 : 30);
		Queue<IPAddress> queue = new Queue<IPAddress>(all.Where((IPAddress a) => a.AddressFamily == all[0].AddressFamily));
		Queue<IPAddress> queue2 = new Queue<IPAddress>(all.Where((IPAddress a) => a.AddressFamily != all[0].AddressFamily));
		List<IPAddress> ips = new List<IPAddress>();
		while (ips.Count < num && queue.Count + queue2.Count > 0)
		{
			if (queue.Count > 0)
			{
				ips.Add(queue.Dequeue());
			}
			if (queue2.Count > 0 && ips.Count < num)
			{
				ips.Add(queue2.Dequeue());
			}
		}
		return (from port in new int[4] { 2408, 500, 1701, 4500 }
			from ip in ips
			select ((ip.AddressFamily == AddressFamily.InterNetworkV6) ? ("[" + ip?.ToString() + "]") : ip.ToString()) + ":" + port).Take(standalone ? 10 : 9).ToArray();
	}
}
