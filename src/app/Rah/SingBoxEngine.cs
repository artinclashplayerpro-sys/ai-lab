using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

/// <summary>
/// مدیریت sing-box TUN engine
/// </summary>
internal class SingBoxEngine : EngineBase
{
	private readonly string configPath;
	private readonly string tunInterfaceName;
	private bool configGenerated;

	/// <summary>
	/// ایجاد sing-box engine
	/// </summary>
	/// <param name="singBoxExePath">مسیر sing-box.exe</param>
	/// <param name="configPath">مسیر فایل پیکربندی JSON</param>
	/// <param name="tunName">نام interface TUN</param>
	/// <param name="cancellationToken">توکن لغو</param>
	internal SingBoxEngine(
		string singBoxExePath,
		string configPath,
		string tunName = "RahVPN",
		CancellationToken cancellationToken = default)
		: base(singBoxExePath, cancellationToken)
	{
		if (string.IsNullOrEmpty(configPath))
		{
			throw new ArgumentException("مسیر فایل پیکربندی نمی‌تواند خالی باشد.", nameof(configPath));
		}

		this.configPath = configPath;
		tunInterfaceName = tunName;
	}

	protected override string EngineName => "sing-box";

	protected override string GetArguments()
	{
		// sing-box.exe run -c config.json
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] GetArguments called");
		System.Diagnostics.Debug.WriteLine($"  configPath: {configPath}");
		string args = $"run -c \"{configPath}\"";
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Generated arguments: {args}");
		return args;
	}

	protected override async Task<bool> VerifyHealthAsync()
	{
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] VerifyHealthAsync called");
		
		// بررسی وجود TUN interface
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Waiting 1 second for TUN interface creation...");
		await Task.Delay(1000); // کمی انتظار برای ایجاد interface
		
		if (!IsTunInterfacePresent())
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] TUN interface not found");
			return false;
		}

		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] TUN interface found, testing DNS resolution...");
		// تست DNS resolution
		bool dnsResult = await TestDnsResolutionAsync();
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] DNS resolution test: {dnsResult}");
		return dnsResult;
	}

	/// <summary>
	/// تولید فایل پیکربندی با استفاده از SingBoxConfigBuilder
	/// </summary>
	internal void GenerateConfig(SingBoxConfigBuilder builder)
	{
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] GenerateConfig called");
		System.Diagnostics.Debug.WriteLine($"  Target path: {configPath}");
		
		try
		{
			builder.Build(configPath);
			configGenerated = true;
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Config generated successfully");
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] GenerateConfig failed: {ex.GetType().Name}: {ex.Message}");
			throw new Notice("RAH-E2017", $"خطا در تولید فایل پیکربندی sing-box: {ex.Message}");
		}
	}

	/// <summary>
	/// راه‌اندازی engine با بررسی پیش‌نیازها
	/// </summary>
	internal new async Task StartAsync()
	{
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] StartAsync called (wrapper)");
		
		// بررسی Wintun driver
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Verifying Wintun driver...");
		WintunHelper.Verify();

		// بررسی وجود فایل پیکربندی
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Checking config file: {configPath}");
		System.Diagnostics.Debug.WriteLine($"  configGenerated: {configGenerated}");
		System.Diagnostics.Debug.WriteLine($"  File.Exists: {File.Exists(configPath)}");
		
		if (!configGenerated || !File.Exists(configPath))
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Config file not ready");
			throw new Notice("RAH-E2017", "فایل پیکربندی sing-box تولید نشده است.");
		}

		// راه‌اندازی پروسه
		System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Calling base.StartAsync()...");
		await base.StartAsync();
	}

	/// <summary>
	/// بررسی وجود TUN interface
	/// </summary>
	private bool IsTunInterfacePresent()
	{
		try
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] IsTunInterfacePresent: Looking for '{tunInterfaceName}'");
			NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] Found {interfaces.Length} network interfaces");
			
			foreach (var nic in interfaces)
			{
				System.Diagnostics.Debug.WriteLine($"  - {nic.Name} ({nic.NetworkInterfaceType}, {nic.OperationalStatus})");
			}
			
			bool found = interfaces.Any(nic => 
				nic.Name.IndexOf(tunInterfaceName, StringComparison.OrdinalIgnoreCase) >= 0 &&
				nic.OperationalStatus == OperationalStatus.Up);
				
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] TUN interface '{tunInterfaceName}' found: {found}");
			return found;
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] IsTunInterfacePresent exception: {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	/// <summary>
	/// تست DNS resolution از طریق TUN
	/// </summary>
	private async Task<bool> TestDnsResolutionAsync()
	{
		try
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] TestDnsResolutionAsync: Resolving cloudflare.com...");
			// تلاش برای resolve یک دامنه ساده
			var result = await System.Net.Dns.GetHostAddressesAsync("cloudflare.com");
			bool success = result != null && result.Length > 0;
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] DNS resolution: {success} ({result?.Length ?? 0} addresses)");
			return success;
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[SingBoxEngine] TestDnsResolutionAsync exception: {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	/// <summary>
	/// پاک‌سازی فایل پیکربندی موقت
	/// </summary>
	internal void CleanupConfig()
	{
		try
		{
			if (File.Exists(configPath))
			{
				File.Delete(configPath);
			}
		}
		catch
		{
			// Ignore cleanup errors
		}
	}

	public new void Dispose()
	{
		CleanupConfig();
		base.Dispose();
	}
}
