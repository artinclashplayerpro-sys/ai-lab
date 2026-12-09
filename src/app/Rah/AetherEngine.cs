using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

/// <summary>
/// مدیریت Aether SOCKS5 proxy engine
/// </summary>
internal class AetherEngine : EngineBase
{
	private readonly string warpEndpoint;
	private readonly string mode;
	private readonly string bindAddress;
	private readonly int bindPort;
	private readonly string extraArgs;
	private readonly string idDir;

	/// <summary>
	/// ایجاد Aether engine با پیکربندی مشخص
	/// </summary>
	/// <param name="aetherExePath">مسیر aether.exe</param>
	/// <param name="warpEndpoint">آدرس WARP endpoint (مثلاً 162.159.192.1:2408)</param>
	/// <param name="mode">حالت اتصال: gool, mim, gool-classic</param>
	/// <param name="bindHost">آدرس bind برای SOCKS5 proxy</param>
	/// <param name="bindPort">پورت bind برای SOCKS5 proxy</param>
	/// <param name="cancellationToken">توکن لغو</param>
	internal AetherEngine(
		string aetherExePath,
		string warpEndpoint,
		string mode,
		string bindHost = "127.0.0.1",
		int bindPort = 10801,
		CancellationToken cancellationToken = default,
		string extraArgs = null,
		string idDir = null)
		: base(aetherExePath, cancellationToken)
	{
		this.extraArgs = extraArgs ?? "";
		this.idDir = idDir;
		if (string.IsNullOrEmpty(mode))
		{
			throw new ArgumentException("Mode نمی‌تواند خالی باشد.", nameof(mode));
		}

		// warpEndpoint اختیاری است - اگر خالی باشد، Aether خودش scan می‌کند
		this.warpEndpoint = warpEndpoint;
		this.mode = mode;
		bindAddress = bindHost;
		this.bindPort = bindPort;
	}

	protected override string EngineName => "Aether";

	// همه سؤال‌های تعاملی Aether را با flag جواب می‌دهیم تا روی stdin منتظر نماند یا با EOF بسته نشود
	private const string CommonArgs = "--scan turbo -4 --quick-reconnect --fragment";

	// اسکن + تونل دو لایه در شبکه سخت ممکن است چند دقیقه طول بکشد (در تست CI تا ~۳ دقیقه)
	protected override string LogTag => $"aether-{(string.IsNullOrEmpty(RaceName) ? mode : RaceName)}";

	/// <summary>نام نمایشی در مسابقه موازی (مثلاً psiphon-reverse)</summary>
	internal string RaceName { get; set; }

	internal int BindPort => bindPort;
	internal string Mode => mode;

	protected override int StartupTimeoutMs => 120_000;

	protected override bool IsReadyFromLogs()
	{
		string logs = GetCombinedLogs();
		if (logs.Contains($"socks5 server listening on {bindAddress}:{bindPort}")) return true;
		// psiphon-only و نسخه‌های دیگر ممکن است متن متفاوتی بنویسند
		return logs.IndexOf("listening", StringComparison.OrdinalIgnoreCase) >= 0 && logs.Contains($"{bindAddress}:{bindPort}");
	}

	protected override string GetArguments()
	{
		// Syntax صحیح Aether v2.4.0
		string args;
		
		System.Diagnostics.Debug.WriteLine($"[AetherEngine] GetArguments called");
		System.Diagnostics.Debug.WriteLine($"  mode: {mode}");
		System.Diagnostics.Debug.WriteLine($"  warpEndpoint: {warpEndpoint}");
		System.Diagnostics.Debug.WriteLine($"  bindAddress: {bindAddress}:{bindPort}");
		
		// برای mode های fallback chain (gool/mim/gool-classic)، بگذاریم Aether خودش scan کند
		// برای mode های ساده (wg/masque)، اگر endpoint داریم استفاده کنیم
		switch (mode)
		{
			case "gool":
			case "mim":
			case "gool-classic":
				// Mode های two-hop - Aether خودش endpoint detection می‌کند
				// هیچ parameter اضافی برای endpoint نمی‌دهیم
				// mim روی HTTP/3 لبه داخلی را با 0x102 می‌بندد؛ HTTP/2-in-HTTP/2 پایدار و ~۳ ثانیه است
				args = $"--{mode} --bind {bindAddress}:{bindPort} {CommonArgs}" + (mode == "mim" ? " --h2" : "");
				System.Diagnostics.Debug.WriteLine($"[AetherEngine] Using auto-scan for mode: {mode}");
				break;
			
			case "masque":
			case "wg":
				// Mode های ساده - اگر endpoint داریم، با --endpoint اضافه می‌کنیم
				if (false && !string.IsNullOrEmpty(warpEndpoint))
				{
					args = $"--{mode} --peer {warpEndpoint} --bind {bindAddress}:{bindPort} {CommonArgs}";
					System.Diagnostics.Debug.WriteLine($"[AetherEngine] Using explicit endpoint: {warpEndpoint}");
				}
				else
				{
					args = $"--{mode} --bind {bindAddress}:{bindPort} {CommonArgs}";
					System.Diagnostics.Debug.WriteLine($"[AetherEngine] Using auto-scan for mode: {mode}");
				}
				break;
			
			default:
				// mode نامعتبر - فقط flag و bind
				args = $"--{mode} --bind {bindAddress}:{bindPort} {CommonArgs}";
				System.Diagnostics.Debug.WriteLine($"[AetherEngine] WARNING: Unknown mode, using basic syntax");
				break;
		}
		
		if (!string.IsNullOrEmpty(idDir))
		{
			Directory.CreateDirectory(idDir);
			args += $" --config \"{Path.Combine(idDir, "aether.toml")}\" --masque-config \"{Path.Combine(idDir, "aether-masque.toml")}\"";
		}
		if (!string.IsNullOrEmpty(extraArgs)) args += " " + extraArgs;
		System.Diagnostics.Debug.WriteLine($"[AetherEngine] Generated arguments: {args}");
		return args;
	}

	protected override async Task<bool> VerifyHealthAsync()
	{
		// تست اتصال SOCKS5
		System.Diagnostics.Debug.WriteLine($"[AetherEngine] VerifyHealthAsync: Testing SOCKS5 on {bindAddress}:{bindPort}");
		bool result = await TestSocks5ConnectionAsync(bindAddress, bindPort);
		System.Diagnostics.Debug.WriteLine($"[AetherEngine] VerifyHealthAsync result: {result}");
		return result;
	}

	/// <summary>
	/// تست اتصال به SOCKS5 proxy
	/// </summary>
	private async Task<bool> TestSocks5ConnectionAsync(string host, int port)
	{
		try
		{
			System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Connecting to {host}:{port}");
			
			using (TcpClient client = new TcpClient())
			{
				// تلاش برای اتصال به SOCKS5 proxy
				await client.ConnectAsync(host, port);
				
				if (!client.Connected)
				{
					System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Connection failed");
					return false;
				}

				System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Connected, sending SOCKS5 greeting");

				// ارسال SOCKS5 handshake
				NetworkStream stream = client.GetStream();
				
				// SOCKS5 greeting: VER=5, NMETHODS=1, METHOD=0 (no auth)
				byte[] greeting = new byte[] { 0x05, 0x01, 0x00 };
				await stream.WriteAsync(greeting, 0, greeting.Length);
				
				// خواندن پاسخ
				byte[] response = new byte[2];
				int bytesRead = await stream.ReadAsync(response, 0, response.Length);
				
				System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Received {bytesRead} bytes: [{response[0]:X2}, {response[1]:X2}]");
				
				// بررسی پاسخ: VER=5, METHOD=0
				if (bytesRead == 2 && response[0] == 0x05 && response[1] == 0x00)
				{
					System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: SOCKS5 handshake successful");
					return true;
				}
				
				System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Invalid SOCKS5 response");
				return false;
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[AetherEngine] TestSocks5: Exception: {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	/// <summary>
	/// ساخت Aether engine برای ProtocolMode مشخص
	/// </summary>
	internal static AetherEngine Create(
		ProtocolMode protocolMode,
		string aetherPath,
		string warpEndpoint,
		CancellationToken token)
	{
		// Mapping صحیح ProtocolMode به Aether transport modes
		string mode = protocolMode switch
		{
			ProtocolMode.WireGuard => "wg",      // سریع - WireGuard خالص
			ProtocolMode.Masque => "masque",     // پایدار - MASQUE خالص (HTTPS-like)
			ProtocolMode.ForeignNat64 => "gool", // دو لایه - WireGuard over MASQUE + fallback chain
			_ => "masque"                        // AutoSmart پیش‌فرض - MASQUE برای سازگاری بهتر
		};

		return new AetherEngine(aetherPath, warpEndpoint, mode, cancellationToken: token);
	}

	/// <summary>
	/// تغییر mode (برای fallback در ForeignNat64)
	/// </summary>
	internal async Task SwitchModeAsync(string newMode)
	{
		Stop();
		
		// به‌روزرسانی mode
		var oldMode = mode;
		typeof(AetherEngine)
			.GetField("mode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
			?.SetValue(this, newMode);
		
		try
		{
			await StartAsync();
		}
		catch
		{
			// بازگشت به mode قبلی در صورت خطا
			typeof(AetherEngine)
				.GetField("mode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
				?.SetValue(this, oldMode);
			throw;
		}
	}
}
