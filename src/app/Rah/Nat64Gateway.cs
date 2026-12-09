using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace Rah;

internal sealed class Nat64Gateway
{
	internal const string Level66 = "2001:67c:2960:6464::/96";

	internal const string Richter = "2a01:4f8:1c1b:757c:64::/96";

	internal const string Amutu = "2600:70ff:ac2c:64::/96";

	private readonly IPAddress prefix;

	internal bool Regional => Cidr == "2600:70ff:ac2c:64::/96";

	internal string Cidr => prefix?.ToString() + "/96";

	internal string Label
	{
		get
		{
			if (Cidr == "2001:67c:2960:6464::/96")
			{
				return "Level66";
			}
			if (Cidr == "2a01:4f8:1c1b:757c:64::/96")
			{
				return "Daniel Richter";
			}
			if (Regional)
			{
				return "amutu — فقط برای کاربران هنگ\u200cکنگ";
			}
			return Cidr;
		}
	}

	public override string ToString()
	{
		return Label;
	}

	internal static Nat64Gateway[] PublicGateways()
	{
		return new Nat64Gateway[3]
		{
			Parse("2001:67c:2960:6464::/96"),
			Parse("2a01:4f8:1c1b:757c:64::/96"),
			Parse("2600:70ff:ac2c:64::/96")
		};
	}

	internal static Nat64Gateway[] AutoGateways(Nat64Gateway[] remoteExtras = null)
	{
		Nat64Gateway[] array = (from g in PublicGateways()
			where !g.Regional
			select g).ToArray();
		if (remoteExtras == null || remoteExtras.Length == 0)
		{
			return array;
		}
		return (from g in array.Concat(remoteExtras.Where((Nat64Gateway g) => !g.Regional))
			group g by g.Cidr into grp
			select grp.First()).ToArray();
	}

	private Nat64Gateway(IPAddress prefix)
	{
		this.prefix = prefix;
	}

	internal static bool GlobalV6(IPAddress ip)
	{
		if (ip == null || ip.AddressFamily != AddressFamily.InterNetworkV6 || ip.ScopeId != 0L)
		{
			return false;
		}
		byte[] addressBytes = ip.GetAddressBytes();
		if ((addressBytes[0] & 0xE0) == 32 && (addressBytes[0] != 32 || addressBytes[1] != 1 || (addressBytes[2] >= 2 && (addressBytes[2] != 13 || addressBytes[3] != 184))) && (addressBytes[0] != 32 || addressBytes[1] != 2))
		{
			if (addressBytes[0] == 63 && addressBytes[1] == byte.MaxValue)
			{
				return (addressBytes[2] & 0xF0) != 0;
			}
			return true;
		}
		return false;
	}

	internal static Nat64Gateway Parse(string cidr)
	{
		string[] array = (cidr ?? "").Trim().Split(new char[1] { '/' });
		if (array.Length != 2 || array[1] != "96" || array[0].Any((char c) => !Uri.IsHexDigit(c) && c != ':') || !IPAddress.TryParse(array[0], out IPAddress address) || !GlobalV6(address) || address.GetAddressBytes().Skip(12).Any((byte x) => x != 0))
		{
			throw new Notice("RAH-E4007", "پیشوند دروازه باید یک شبکه\u0654 عمومی IPv6 با طول \u200e/96 و بیت\u200cهای میزبان صفر باشد.");
		}
		return new Nat64Gateway(address);
	}

	internal static (string Endpoint, string Gateway, string Ingress)[] Plan(Nat64Gateway[] gateways, IPAddress[] answers, bool expanded = false)
	{
		IPAddress[] ips = answers.Where((IPAddress ip) => ip.AddressFamily == AddressFamily.InterNetwork && WarpPolicy.Ingress(ip)).Distinct().Take(expanded ? 6 : 2)
			.ToArray();
		Nat64Gateway[] unique = (from g in gateways
			group g by g.Cidr into g
			select g.First()).ToArray();
		return (from port in new int[2] { 2408, 500 }
			from ip in ips
			from g in unique
			select (Endpoint: "[" + g.Embed(ip)?.ToString() + "]:" + port, Gateway: g.Label, Ingress: ip?.ToString() + ":" + port)).Take(10).ToArray();
	}

	private IPAddress Embed(IPAddress v4)
	{
		byte[] addressBytes = prefix.GetAddressBytes();
		Array.Copy(v4.GetAddressBytes(), 0, addressBytes, 12, 4);
		return new IPAddress(addressBytes);
	}
}
