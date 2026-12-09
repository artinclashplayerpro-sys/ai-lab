using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

/// <summary>
/// هماهنگ‌کننده دو لایه Aether + sing-box برای مدیریت lifecycle و fallback chain
/// </summary>
internal class EngineOrchestrator : IDisposable
{
	private readonly string aetherPath;
	private readonly string singBoxPath;
	
	private AetherEngine aether;
	private SingBoxEngine singBox;
	private bool disposed;
	private ProtocolMode currentMode;
	private string currentDns;
	private int socksPort = 10801;

	internal EngineOrchestrator(string aetherExePath, string singBoxExePath)
	{
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Constructor called");
		System.Diagnostics.Debug.WriteLine($"  BaseDirectory: {AppDomain.CurrentDomain.BaseDirectory}");
		System.Diagnostics.Debug.WriteLine($"  aetherExePath: {aetherExePath}");
		System.Diagnostics.Debug.WriteLine($"  singBoxExePath: {singBoxExePath}");
		
		if (string.IsNullOrEmpty(aetherExePath) || !File.Exists(aetherExePath))
		{
			string msg = $"فایل اجرایی Aether یافت نشد: {aetherExePath}";
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ERROR: {msg}");
			throw new Notice("RAH-E1009", msg);
		}

		if (string.IsNullOrEmpty(singBoxExePath) || !File.Exists(singBoxExePath))
		{
			string msg = $"فایل اجرایی sing-box یافت نشد: {singBoxExePath}";
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ERROR: {msg}");
			throw new Notice("RAH-E1008", msg);
		}

		this.aetherPath = aetherExePath;
		this.singBoxPath = singBoxExePath;
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Constructor successful");
	}

	/// <summary>
	/// راه‌اندازی کامل سیستم (Aether + sing-box) با پشتیبانی از fallback chain
	/// </summary>
	internal async Task<ConnectionResult> ConnectAsync(
		ProtocolMode mode,
		string warpEndpoint,
		RoutingProfileSnapshot routing,
		IProgress<string> progress,
		CancellationToken cancel)
	{
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ConnectAsync called");
		System.Diagnostics.Debug.WriteLine($"  Mode: {mode}");
		System.Diagnostics.Debug.WriteLine($"  Endpoint: {warpEndpoint}");
		
		if (disposed)
		{
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ERROR: Object disposed");
			throw new ObjectDisposedException(nameof(EngineOrchestrator));
		}

		if (IsConnected())
		{
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ERROR: Already connected");
			throw new InvalidOperationException("سیستم قبلاً متصل شده است.");
		}

		try
		{
			// Mode 4: Two-hop fallback chain برای اتصال خارجی
			if (mode == ProtocolMode.ForeignNat64 || mode == ProtocolMode.AutoSmart)
			{
				System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Using fallback chain for ForeignNat64");
				return await ConnectRaceAsync(routing, progress, cancel);
			}
			else
			{
				System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Using standard connection");
				return await ConnectStandardAsync(mode, warpEndpoint, routing, progress, cancel);
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ConnectAsync exception: {ex.GetType().Name}: {ex.Message}");
			// پاک‌سازی در صورت خطا
			await DisconnectAsync();

			return new ConnectionResult
			{
				Success = false,
				ErrorMessage = ex.Message,
				Generation = 0
			};
		}
	}

	/// <summary>
	/// اتصال استاندارد (بدون fallback) برای Mode 1-3
	/// </summary>
	private async Task<ConnectionResult> ConnectStandardAsync(
		ProtocolMode mode,
		string warpEndpoint,
		RoutingProfileSnapshot routing,
		IProgress<string> progress,
		CancellationToken cancel)
	{
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ConnectStandardAsync called for mode: {mode}");
		progress?.Report($"شروع اتصال با پروتکل {mode.DisplayTitle()}...");

		// Step 1: راه‌اندازی Aether SOCKS5 proxy
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Step 1: Creating Aether engine");
		aether = AetherEngine.Create(mode, aetherPath, warpEndpoint, cancel);
		await aether.StartAsync();
		progress?.Report("Aether SOCKS5 proxy راه‌اندازی شد.");

		// Step 2: تولید پیکربندی sing-box
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Step 2: Generating sing-box config");
		string configPath = Path.Combine(Path.GetTempPath(), $"rahvpn-singbox-{Guid.NewGuid():N}.json");
		System.Diagnostics.Debug.WriteLine($"  Config path: {configPath}");
		SingBoxConfigBuilder builder = CreateConfigBuilder(routing);

		singBox = new SingBoxEngine(singBoxPath, configPath, "RahVPN", cancel);
		singBox.GenerateConfig(builder);
		progress?.Report("پیکربندی sing-box تولید شد.");

		// Step 3: راه‌اندازی sing-box TUN (شامل تست سلامت)
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Step 3: Starting sing-box engine");
		await singBox.StartAsync();
		progress?.Report("رابط TUN راه‌اندازی و تأیید شد.");

		currentMode = mode;
		currentDns = "198.18.0.2"; // DNS پیش‌فرض sing-box
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ConnectStandardAsync successful");
		System.Diagnostics.Debug.WriteLine($"  Current DNS: {currentDns}");
		progress?.Report("اتصال با موفقیت برقرار و تأیید شد.");

		return new ConnectionResult
		{
			Success = true,
			Mode = mode,
			ActiveDns = currentDns,
			IsForeign = false,
			Generation = 0
		};
	}

	/// <summary>
	/// اتصال با fallback chain برای Mode 4 (ForeignNat64): gool → mim → gool-classic
	/// </summary>
	private async Task<ConnectionResult> ConnectWithFallbackAsync(
		string warpEndpoint,
		RoutingProfileSnapshot routing,
		IProgress<string> progress,
		CancellationToken cancel)
	{
		string[] fallbackModes = { "gool", "mim", "gool-classic" };
		Exception lastException = null;

		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] ConnectWithFallbackAsync called");
		System.Diagnostics.Debug.WriteLine($"  Fallback chain: {string.Join(" → ", fallbackModes)}");
		progress?.Report("شروع اتصال خارجی با زنجیره fallback...");

		foreach (string aetherMode in fallbackModes)
		{
			try
			{
				System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Trying fallback mode: {aetherMode}");
				progress?.Report($"تلاش اتصال با mode: {aetherMode}");

				// تلاش برای راه‌اندازی Aether
				aether = new AetherEngine(aetherPath, warpEndpoint, aetherMode, cancellationToken: cancel);
				await aether.StartAsync();
				progress?.Report($"Aether ({aetherMode}) راه‌اندازی شد.");

				// تنظیم sing-box
				string configPath = Path.Combine(Path.GetTempPath(), $"rahvpn-singbox-{Guid.NewGuid():N}.json");
				System.Diagnostics.Debug.WriteLine($"  Config path: {configPath}");
				SingBoxConfigBuilder builder = CreateConfigBuilder(routing);

				singBox = new SingBoxEngine(singBoxPath, configPath, "RahVPN", cancel);
				singBox.GenerateConfig(builder);
				await singBox.StartAsync(); // شامل تست سلامت
				progress?.Report($"sing-box با {aetherMode} راه‌اندازی شد.");

				// اگر به اینجا رسیدیم، اتصال موفق بوده
				currentMode = ProtocolMode.ForeignNat64;
				currentDns = "198.18.0.2";
				System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Fallback mode {aetherMode} succeeded");
				progress?.Report($"اتصال خارجی با {aetherMode} موفق بود.");

				return new ConnectionResult
				{
					Success = true,
					Mode = ProtocolMode.ForeignNat64,
					ActiveDns = currentDns,
					IsForeign = true,
					Generation = 0
				};
			}
			catch (Exception ex)
			{
				lastException = ex;
				System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Fallback mode {aetherMode} failed: {ex.GetType().Name}: {ex.Message}");
				progress?.Report($"خطا در {aetherMode}: {ex.Message}");

				// پاک‌سازی قبل از تلاش بعدی
				if (singBox != null)
				{
					singBox.Dispose();
					singBox = null;
				}

				if (aether != null)
				{
					aether.Dispose();
					aether = null;
				}

				// اگر آخرین mode نیست، انتظار کوتاه قبل از fallback
				if (aetherMode != fallbackModes[fallbackModes.Length - 1])
				{
					System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Waiting 2s before next fallback attempt");
					await Task.Delay(2000, cancel);
				}
			}
		}

		// همه fallback ها شکست خوردند
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] All fallback modes failed");
		throw new Notice("RAH-E2018", 
			$"اتصال در تمام حالت‌های fallback ({string.Join(", ", fallbackModes)}) ناموفق بود. آخرین خطا: {lastException?.Message}");
	}

	/// <summary>
	/// قطع اتصال و توقف engines به ترتیب معکوس
	/// </summary>
	internal async Task DisconnectAsync()
	{
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] DisconnectAsync called");
		
		// توقف به ترتیب معکوس: sing-box سپس Aether
		if (singBox != null)
		{
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Disposing sing-box engine");
			singBox.Dispose();
			singBox = null;
		}

		if (aether != null)
		{
			System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] Disposing Aether engine");
			aether.Dispose();
			aether = null;
		}

		currentMode = ProtocolMode.AutoSmart;
		currentDns = null;

		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] DisconnectAsync complete, waiting 500ms for cleanup");
		await Task.Delay(500); // انتظار برای پاک‌سازی کامل
	}

	/// <summary>
	/// بررسی وضعیت اتصال
	/// </summary>
	internal bool IsConnected()
	{
		bool aetherRunning = aether?.IsRunning() ?? false;
		bool singBoxRunning = singBox?.IsRunning() ?? false;
		bool connected = aetherRunning && singBoxRunning;
		
		System.Diagnostics.Debug.WriteLine($"[EngineOrchestrator] IsConnected check:");
		System.Diagnostics.Debug.WriteLine($"  Aether running: {aetherRunning}");
		System.Diagnostics.Debug.WriteLine($"  sing-box running: {singBoxRunning}");
		System.Diagnostics.Debug.WriteLine($"  Result: {connected}");
		
		return connected;
	}

	/// <summary>
	/// دریافت DNS فعلی
	/// </summary>
	internal string GetActiveDns()
	{
		return currentDns;
	}

	/// <summary>
	/// دریافت mode فعلی
	/// </summary>
	internal ProtocolMode GetCurrentMode()
	{
		return currentMode;
	}

	/// <summary>
	/// ساخت SingBoxConfigBuilder با تنظیمات routing
	/// </summary>
	private SingBoxConfigBuilder CreateConfigBuilder(RoutingProfileSnapshot routing)
	{
		SingBoxConfigBuilder builder = new SingBoxConfigBuilder("127.0.0.1", socksPort);

		// اگر routing تنظیم نشده، از حالت پیش‌فرض استفاده کن
		if (routing == null)
		{
			return builder;
		}

		// افزودن برنامه‌های مستقیم (bypass VPN)
		if (routing.DirectApps != null)
		{
			foreach (string app in routing.DirectApps)
			{
				if (!string.IsNullOrEmpty(app))
				{
					builder.AddDirectProcess(app);
				}
			}
		}

		// افزودن برنامه‌های تونل (force through VPN)
		if (routing.TunnelApps != null)
		{
			foreach (string app in routing.TunnelApps)
			{
				if (!string.IsNullOrEmpty(app))
				{
					builder.AddProxyProcess(app);
				}
			}
		}

		// افزودن سایت‌های مستقیم
		if (routing.DirectSites != null)
		{
			foreach (string site in routing.DirectSites)
			{
				if (!string.IsNullOrEmpty(site))
				{
					builder.AddDirectDomain(site);
				}
			}
		}

		// افزودن سایت‌های تونل
		if (routing.TunnelSites != null)
		{
			foreach (string site in routing.TunnelSites)
			{
				if (!string.IsNullOrEmpty(site))
				{
					builder.AddProxyDomain(site);
				}
			}
		}

		return builder;
	}

	/// <summary>
	/// اتصال هوشمند با fallback chain بر اساس ترتیب روش‌های اتصال
	/// </summary>
	internal async Task<ConnectionResult> ConnectSmartAsync(
		ConnectionMethod[] order,
		Nat64Gateway[] gateways,
		RoutingProfileSnapshot routing,
		IProgress<string> progress,
		Action<ConnectionMethod, Notice> onAttemptFailed,
		CancellationToken cancel)
	{
		if (disposed)
		{
			throw new ObjectDisposedException(nameof(EngineOrchestrator));
		}

		if (IsConnected())
		{
			throw new InvalidOperationException("سیستم قبلاً متصل شده است.");
		}

		// روش جدید (HOTFIX3): همه حالت‌ها هم‌زمان مسابقه می‌دهند؛ اولین تونل سالم برنده است
		try
		{
			return await ConnectRaceAsync(routing, progress, cancel);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			await DisconnectAsync();
			Notice n = (ex as Notice) ?? new Notice("RAH-E2018", ex.Message);
			onAttemptFailed?.Invoke(ConnectionMethod.ForeignNat64, n);
			throw n;
		}
#pragma warning disable CS0162
		// ترتیب پیش‌فرض اگر order ارائه نشده باشد
		ConnectionMethod[] attemptOrder = (order != null && order.Length > 0)
			? order
			: new[] { ConnectionMethod.ForeignNat64, ConnectionMethod.WireGuard, ConnectionMethod.Masque };

		// Discover WARP endpoints
		var endpoints = DiscoverWarpEndpoints();
		if (endpoints == null || endpoints.Length == 0)
		{
			throw new Notice("RAH-E2001", "هیچ WARP endpoint قابل دسترسی یافت نشد.");
		}

		System.Collections.Generic.List<string> failedMethods = new System.Collections.Generic.List<string>();

		for (int i = 0; i < attemptOrder.Length; i++)
		{
			cancel.ThrowIfCancellationRequested();

			ConnectionMethod method = attemptOrder[i];
			string methodName = method.DisplayName();
			progress?.Report($"اتصال هوشمند ({i + 1}/{attemptOrder.Length}): در حال امتحان {methodName}…");

			try
			{
				ProtocolMode mode = ConnectionMethodToProtocolMode(method);
				string warpEndpoint;

				// برای ForeignNat64، از gateway planning استفاده می‌کنیم
				if (method == ConnectionMethod.ForeignNat64)
				{
					Nat64Gateway[] selectedGateways = (gateways != null && gateways.Length > 0)
						? gateways
						: Nat64Gateway.AutoGateways();

					var plans = Nat64Gateway.Plan(selectedGateways, endpoints);
					if (plans == null || plans.Length == 0)
					{
						throw new Notice("RAH-E2002", "هیچ gateway NAT64 قابل استفاده یافت نشد.");
					}
					warpEndpoint = plans[0].Endpoint; // استفاده از اولین plan
				}
				else
				{
					// برای WireGuard و Masque، از اولین endpoint استفاده می‌کنیم
					warpEndpoint = $"{endpoints[0]}:2408";
				}

				// تلاش برای اتصال
				ConnectionResult result = await ConnectAsync(mode, warpEndpoint, routing, progress, cancel);

				if (result.Success)
				{
					result.Mode = mode;
					return result;
				}

				// اگر نتیجه Success نیست، به عنوان خطا در نظر می‌گیریم
				throw new Notice("RAH-E3010", result.ErrorMessage ?? "اتصال تأیید نشد.");
			}
			catch (Exception ex)
			{
				failedMethods.Add(methodName);

				// پاک‌سازی قبل از تلاش بعدی
				await DisconnectAsync();

				Notice notice = (ex as Notice) ?? new Notice("RAH-E2018", ex.Message);
				onAttemptFailed?.Invoke(method, notice);

				// اگر آخرین روش بود، خطا را پرتاب می‌کنیم
				if (i == attemptOrder.Length - 1)
				{
					string allFailed = string.Join(", ", failedMethods);
					throw new Notice("RAH-E2018",
						$"همه روش‌های اتصال هوشمند شکست خوردند ({allFailed}). آخرین خطا: {notice.Message}");
				}

				// تأخیر قبل از تلاش بعدی
				await Task.Delay(2000, cancel);
			}
		}

		// این خط نباید اجرا شود
		throw new Notice("RAH-E2018", "همه روش‌های اتصال هوشمند شکست خوردند.");
#pragma warning restore CS0162
	}

	/// <summary>
	/// روش جدید: همه حالت‌های Aether را هم‌زمان روی پورت‌ها و هویت‌های جدا اجرا می‌کند.
	/// اولین تونلی که SOCKS5 سالم بدهد برنده است، بقیه بسته می‌شوند، سپس sing-box روی همان پورت.
	/// اگر WARP مستقیم بسته باشد، Psiphon (reverse: تونل وارپ از داخل سایفون؛ only: خود سایفون) با تأخیر وارد می‌شوند.
	/// </summary>
	private async Task<ConnectionResult> ConnectRaceAsync(
		RoutingProfileSnapshot routing,
		IProgress<string> progress,
		CancellationToken cancel)
	{
		string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RahVPN", "id");
		string psiphon = Path.Combine(Path.GetDirectoryName(aetherPath), "psiphon-tunnel-core.exe");
		bool hasPsiphon = File.Exists(psiphon);

		// (نام، mode، آرگومان اضافه، پورت، تأخیر شروع به ثانیه)
		var plan = new System.Collections.Generic.List<Tuple<string, string, string, int, int>>
		{
			Tuple.Create("gool", "gool", "", 10811, 0),
			Tuple.Create("masque", "masque", "", 10812, 0),
			Tuple.Create("wg", "wg", "", 10813, 0),
			Tuple.Create("mim", "mim", "", 10814, 3),
			Tuple.Create("gool-classic", "gool-classic", "", 10815, 3),
		};
		if (hasPsiphon)
		{
			string pb = $"--psiphon-bin \"{psiphon}\"";
			plan.Add(Tuple.Create("psiphon-reverse", "masque", $"--psiphon-reverse --h2 {pb}", 10816, 8));
			plan.Add(Tuple.Create("psiphon", "masque", $"--psiphon-only {pb}", 10817, 25));
		}

		progress?.Report($"اتصال هم‌زمان با {plan.Count} روش: {string.Join("، ", plan.ConvertAll(p => p.Item1))}…");

		using (var raceCts = CancellationTokenSource.CreateLinkedTokenSource(cancel))
		{
			var engines = new System.Collections.Generic.Dictionary<Task, AetherEngine>();
			var errors = new System.Collections.Generic.List<string>();
			foreach (var p in plan)
			{
				var e = new AetherEngine(aetherPath, null, p.Item2, "127.0.0.1", p.Item4, raceCts.Token, p.Item3, Path.Combine(baseDir, p.Item1)) { RaceName = p.Item1 };
				int delay = p.Item5;
				Task t = Task.Run(async () => { if (delay > 0) await Task.Delay(delay * 1000, raceCts.Token); await e.StartAsync(); }, raceCts.Token);
				engines[t] = e;
			}

			AetherEngine winner = null;
			var pending = new System.Collections.Generic.List<Task>(engines.Keys);
			DateTime t0 = DateTime.UtcNow;
			while (pending.Count > 0 && winner == null)
			{
				Task done = await Task.WhenAny(pending);
				pending.Remove(done);
				AetherEngine e = engines[done];
				if (done.Status == TaskStatus.RanToCompletion)
				{
					winner = e;
					progress?.Report($"برنده: {e.RaceName} پس از {(int)(DateTime.UtcNow - t0).TotalSeconds} ثانیه.");
				}
				else
				{
					string msg = done.Exception?.GetBaseException().Message ?? "لغو شد";
					errors.Add($"{e.RaceName}: {msg}");
					progress?.Report($"{e.RaceName} ناموفق ({pending.Count} روش باقی) …");
				}
			}

			// بقیه را ببند
			raceCts.Cancel();
			foreach (var kv in engines)
			{
				if (kv.Value != winner) { try { kv.Value.Dispose(); } catch { } }
			}

			cancel.ThrowIfCancellationRequested();
			if (winner == null)
			{
				throw new Notice("RAH-E2018", "هیچ‌کدام از روش‌ها وصل نشد. لاگ هر روش در %LOCALAPPDATA%\\RahVPN\\logs است.\n" + string.Join("\n", errors));
			}

			aether = winner;
			socksPort = winner.BindPort;
		}

		string configPath = Path.Combine(Path.GetTempPath(), $"rahvpn-singbox-{Guid.NewGuid():N}.json");
		singBox = new SingBoxEngine(singBoxPath, configPath, "RahVPN", cancel);
		singBox.GenerateConfig(CreateConfigBuilder(routing));
		await singBox.StartAsync();
		progress?.Report($"اتصال برقرار شد ({aether.RaceName}).");

		currentMode = ProtocolMode.ForeignNat64;
		currentDns = "198.18.0.2";
		return new ConnectionResult { Success = true, Mode = ProtocolMode.ForeignNat64, ActiveDns = currentDns, IsForeign = true, Generation = 0 };
	}

	/// <summary>
	/// تبدیل ConnectionMethod به ProtocolMode
	/// </summary>
	private static ProtocolMode ConnectionMethodToProtocolMode(ConnectionMethod method)
	{
		return method switch
		{
			ConnectionMethod.WireGuard => ProtocolMode.WireGuard,
			ConnectionMethod.Masque => ProtocolMode.Masque,
			ConnectionMethod.ForeignNat64 => ProtocolMode.ForeignNat64,
			_ => throw new ArgumentException($"ConnectionMethod نامعتبر: {method}")
		};
	}

	/// <summary>
	/// کشف آدرس‌های WARP endpoint از طریق DNS lookup
	/// </summary>
	/// <returns>آرایه‌ای از IPAddress یا fallback در صورت شکست</returns>
	internal static System.Net.IPAddress[] DiscoverWarpEndpoints()
	{
		return WarpPolicy.EnsureDiscoveryOrFallback(
			WarpTrace.PreTunnelAddresses("engage.cloudflareclient.com")
		);
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		disposed = true;
		
		DisconnectAsync().Wait(TimeSpan.FromSeconds(10));
		
		GC.SuppressFinalize(this);
	}
}
