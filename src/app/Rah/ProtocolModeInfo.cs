namespace Rah;

internal static class ProtocolModeInfo
{
	internal static readonly ProtocolMode[] OrderedModes = new ProtocolMode[4]
	{
		ProtocolMode.AutoSmart,
		ProtocolMode.WireGuard,
		ProtocolMode.Masque,
		ProtocolMode.ForeignNat64
	};

	internal static string ToConfigKey(this ProtocolMode mode)
	{
		return mode switch
		{
			ProtocolMode.WireGuard => "wireguard", 
			ProtocolMode.Masque => "masque", 
			ProtocolMode.ForeignNat64 => "foreign", 
			_ => "auto", 
		};
	}

	internal static ProtocolMode ParseConfigKey(string raw)
	{
		switch ((raw ?? "").Trim().ToLowerInvariant())
		{
		case "fast":
		case "سریع":
		case "wireguard":
		case "wg":
			return ProtocolMode.WireGuard;
		case "masque":
		case "stable":
		case "پایدار":
			return ProtocolMode.Masque;
		case "full":
		case "foreign":
		case "unblock":
		case "foreignnat64":
		case "nat64":
		case "رفع فیلتر و تحریم کامل":
			return ProtocolMode.ForeignNat64;
		default:
			return ProtocolMode.AutoSmart;
		}
	}

	internal static string ShortTitle(this ProtocolMode mode)
	{
		return mode switch
		{
			ProtocolMode.AutoSmart => "خودکار هوشمند", 
			ProtocolMode.WireGuard => "سریع", 
			ProtocolMode.Masque => "پایدار", 
			ProtocolMode.ForeignNat64 => "رفع فیلتر و تحریم کامل", 
			_ => mode.ToString(), 
		};
	}

	internal static string DisplayTitle(this ProtocolMode mode)
	{
		return mode switch
		{
			ProtocolMode.AutoSmart => "خودکار هوشمند (پیش\u200cفرض)", 
			ProtocolMode.WireGuard => "سریع (WireGuard)", 
			ProtocolMode.Masque => "پایدار (MASQUE)", 
			ProtocolMode.ForeignNat64 => "رفع فیلتر و تحریم کامل (وارپ به خارج)", 
			_ => mode.ToString(), 
		};
	}
}
