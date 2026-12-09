using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Rah;

internal sealed class WindowsWarp : IWarpIO
{
	private static readonly string Vendor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Cloudflare");

	private static readonly string Dir = Path.Combine(Vendor, "Cloudflare WARP");

	private static readonly string Exe = Path.Combine(Dir, "warp-cli.exe");

	private static readonly string Mdm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Cloudflare", "mdm.xml");

	private readonly NetworkEpoch network;

	private readonly bool consent;

	private readonly CancellationToken token;

	private readonly int start;

	private readonly Stopwatch elapsed = Stopwatch.StartNew();

	internal static bool Installed => File.Exists(Exe);

	public long ElapsedMs => elapsed.ElapsedMilliseconds;

	internal WindowsWarp(NetworkEpoch network, bool consent, CancellationToken token)
	{
		this.network = network;
		this.consent = consent;
		this.token = token;
		start = network.Read();
	}

	private static NetworkInterface[] BaseInterfaces()
	{
		try
		{
			return (from n in NetworkInterface.GetAllNetworkInterfaces()
				where NetworkEpoch.BaseAdapter(n.OperationalStatus, n.NetworkInterfaceType, n.Name, n.Description)
				select n).ToArray();
		}
		catch
		{
			return Array.Empty<NetworkInterface>();
		}
	}

	public bool HasBaseV6()
	{
		return BaseInterfaces().Any((NetworkInterface n) => n.Supports(NetworkInterfaceComponent.IPv6) && n.GetIPProperties().UnicastAddresses.Any((UnicastIPAddressInformation a) => Nat64Gateway.GlobalV6(a.Address) && a.DuplicateAddressDetectionState == DuplicateAddressDetectionState.Preferred));
	}

	internal static bool IsNetworkOnline()
	{
		return BaseInterfaces().Length != 0;
	}

	internal static bool QuickIsWarpConnected()
	{
		return TunnelDns.FindActiveTunnelIpv4() != null;
	}

	internal static string Underlay()
	{
		try
		{
			return string.Join(";", (from n in BaseInterfaces()
				orderby n.Id
				select n).Select(delegate(NetworkInterface n)
			{
				IPInterfaceProperties iPProperties = n.GetIPProperties();
				string text = string.Join(",", from a in iPProperties.UnicastAddresses
					select a.Address.ToString() into s
					orderby s
					select s);
				string text2 = string.Join(",", from a in iPProperties.GatewayAddresses
					select a.Address.ToString() into s
					orderby s
					select s);
				return n.Id + ":" + text + ":" + text2;
			}));
		}
		catch (NetworkInformationException)
		{
			return "";
		}
	}

	public void Guard()
	{
		CancellationToken cancellationToken = token;
		cancellationToken.ThrowIfCancellationRequested();
		if (Environment.OSVersion.Platform == PlatformID.Win32NT)
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\WireGuardTunnel$RahVpnBeta");
			if (registryKey != null)
			{
				throw new Notice("RAH-E1004", "تونل نسخه\u0654 قبلی راه هنوز نصب است؛ ابتدا با همان نسخه آن را قطع کنید.");
			}
		}
		if (!network.IsCurrent(start))
		{
			throw new Notice("RAH-E3005", "شبکه\u0654 پایه در دسترس نیست یا تغییر کرد؛ نتیجه برای این شبکه معتبر نیست.");
		}
	}

	public void DelayPoll(int milliseconds)
	{
		StatusPoll.Delay(milliseconds, token);
	}

	public void Pause()
	{
		Thread.Sleep(750);
	}

	public IPAddress[] Discover()
	{
		return WarpPolicy.EnsureDiscoveryOrFallback(WarpTrace.PreTunnelAddresses("engage.cloudflareclient.com"));
	}

	public WarpSample Sample()
	{
		return WarpTrace.Run(network.Read, Guard);
	}

	public Reply Call(string args)
	{
		return Cli(args, null);
	}

	public Reply PollStatus(int remainingMs)
	{
		return Cli("status", Math.Min(remainingMs, 6000));
	}

	private Reply Cli(string args, int? pollMs = null)
	{
		long deadline = ElapsedMs + pollMs.GetValueOrDefault();
		if (File.Exists(Mdm))
		{
			throw new Notice("RAH-E1002", "این نصب دارای تنظیمات مدیریتی است؛ راه آن را تغییر نمی\u200cدهد.");
		}
		if (!Installed)
		{
			throw new Notice("RAH-E1001", "کلاینت رسمی Cloudflare WARP را در مسیر پیش\u200cفرض نصب کنید؛ راهنمای داخل ZIP را ببینید.");
		}
		string[] array = new string[3] { Vendor, Dir, Exe };
		for (int i = 0; i < array.Length; i++)
		{
			if ((File.GetAttributes(array[i]) & FileAttributes.ReparsePoint) != 0)
			{
				throw new Notice("RAH-E1003", "فایل یا پوشه\u0654 پیوندی برای کلاینت WARP مجاز نیست.");
			}
		}
		using Process process = new Process();
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Exe, (consent ? "--accept-tos " : "") + args)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = Dir,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		processStartInfo.EnvironmentVariables["NO_COLOR"] = "1";
		process.StartInfo = processStartInfo;
		process.Start();
		process.StandardInput.Close();
		Task<string> task = process.StandardOutput.ReadToEndAsync();
		Task<string> task2 = process.StandardError.ReadToEndAsync();
		Task[] array2 = new Task[2] { task, task2 };
		if (pollMs.HasValue)
		{
			if (!StatusPoll.Wait(process, array2, () => deadline - ElapsedMs, token))
			{
				return new Reply(ok: false, "");
			}
		}
		else
		{
			if (!process.WaitForExit((args == "registration new") ? 30000 : 6000))
			{
				try
				{
					process.Kill();
				}
				catch (InvalidOperationException)
				{
				}
				throw new Notice("RAH-E2014", "مهلت پاسخ کلاینت WARP تمام شد. وضعیت سرویس را در کلاینت رسمی بررسی کنید.");
			}
			if (!Task.WaitAll(array2, 1500))
			{
				throw new Notice("RAH-E2015", "پاسخ WARP کامل دریافت نشد.");
			}
		}
		bool num = process.ExitCode == 0;
		return new Reply(num, num ? task.Result : (task.Result + "\n" + task2.Result).Trim());
	}
}
