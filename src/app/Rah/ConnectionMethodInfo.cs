namespace Rah;

internal static class ConnectionMethodInfo
{
	internal static string ShortName(this ConnectionMethod method)
	{
		return method switch
		{
			ConnectionMethod.WireGuard => "سریع", 
			ConnectionMethod.Masque => "پایدار", 
			ConnectionMethod.ForeignNat64 => "رفع فیلتر و تحریم کامل", 
			_ => method.ToString(), 
		};
	}

	internal static string DisplayName(this ConnectionMethod method)
	{
		return method switch
		{
			ConnectionMethod.WireGuard => "سریع (WireGuard)", 
			ConnectionMethod.Masque => "پایدار (MASQUE)", 
			ConnectionMethod.ForeignNat64 => "رفع فیلتر و تحریم کامل (وارپ به خارج)", 
			_ => method.ToString(), 
		};
	}

	internal static string TelemetryName(this ConnectionMethod method)
	{
		return method switch
		{
			ConnectionMethod.WireGuard => "WireGuard", 
			ConnectionMethod.Masque => "MASQUE", 
			ConnectionMethod.ForeignNat64 => "ForeignNat64", 
			_ => "Unknown", 
		};
	}

	internal static WarpProtocol ToWarpProtocol(this ConnectionMethod method)
	{
		if (method != ConnectionMethod.Masque)
		{
			return WarpProtocol.WireGuard;
		}
		return WarpProtocol.MASQUE;
	}
}
