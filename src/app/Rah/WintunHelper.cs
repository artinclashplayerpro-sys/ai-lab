using System;
using System.IO;

namespace Rah;

/// <summary>
/// مدیریت Wintun driver برای sing-box TUN interface
/// </summary>
internal static class WintunHelper
{
	private static readonly string WintunSourceDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engines");
	private static readonly string WintunDllName = "wintun.dll";
	private static readonly string WintunDllPath = Path.Combine(WintunSourceDir, WintunDllName);

	/// <summary>
	/// بررسی وجود Wintun driver
	/// </summary>
	internal static bool IsAvailable()
	{
		bool exists = File.Exists(WintunDllPath);
		System.Diagnostics.Debug.WriteLine($"[WintunHelper] IsAvailable check:");
		System.Diagnostics.Debug.WriteLine($"  BaseDirectory: {AppDomain.CurrentDomain.BaseDirectory}");
		System.Diagnostics.Debug.WriteLine($"  EnginesDir: {WintunSourceDir}");
		System.Diagnostics.Debug.WriteLine($"  WintunDllPath: {WintunDllPath}");
		System.Diagnostics.Debug.WriteLine($"  Exists: {exists}");
		return exists;
	}

	/// <summary>
	/// بررسی نصب Wintun (alias برای IsAvailable)
	/// </summary>
	internal static bool IsWintunInstalled() => IsAvailable();

	/// <summary>
	/// مسیر Wintun DLL را برمی‌گرداند
	/// </summary>
	internal static string GetDriverPath()
	{
		if (!IsAvailable())
		{
			throw new Notice("RAH-E1007", "فایل درایور Wintun (wintun.dll) در مسیر مورد انتظار یافت نشد.");
		}
		return WintunDllPath;
	}

	/// <summary>
	/// تأیید صحت فایل Wintun DLL
	/// </summary>
	internal static void Verify()
	{
		System.Diagnostics.Debug.WriteLine($"[WintunHelper] Verify called");
		
		if (!IsAvailable())
		{
			string msg = $"درایور Wintun برای ایجاد رابط TUN یافت نشد. مسیر مورد انتظار: {WintunDllPath}";
			System.Diagnostics.Debug.WriteLine($"[WintunHelper] ERROR: {msg}");
			throw new Notice("RAH-E1007", msg);
		}

		FileInfo info = new FileInfo(WintunDllPath);
		System.Diagnostics.Debug.WriteLine($"[WintunHelper] wintun.dll size: {info.Length} bytes");
		
		if (info.Length < 10_000 || info.Length > 2_000_000)
		{
			string msg = $"فایل wintun.dll معتبر نیست (size: {info.Length} bytes). باید بین 10KB تا 2MB باشد.";
			System.Diagnostics.Debug.WriteLine($"[WintunHelper] ERROR: {msg}");
			throw new Notice("RAH-E1007", msg);
		}
		
		System.Diagnostics.Debug.WriteLine($"[WintunHelper] Verify passed");
	}
}
