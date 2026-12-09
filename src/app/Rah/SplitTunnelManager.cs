using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Rah;

internal static class SplitTunnelManager
{
	private static readonly string[] DefaultIranDirectHosts = new string[30]
	{
		"shaparak.ir", "bmi.ir", "mellatbank.ir", "sb24.ir", "bsi.ir", "tejaratbank.ir", "parsian-bank.ir", "pasargadbank.ir", "enbank.ir", "bki.ir",
		"banksepah.ir", "maskan-bank.ir", "refah-bank.ir", "keshavarzi.ir", "my.gov.ir", "adliran.ir", "post.ir", "sanjesh.org", "medu.ir", "shad.ir",
		"rubika.ir", "divar.ir", "snapp.ir", "tapsi.ir", "digikala.com", "aparat.com", "torob.com", "bale.ai", "eitaa.com", "zarinpal.com"
	};

	private static readonly string[] DefaultIranDirectCidrs = new string[2] { "185.88.152.0/22", "185.143.232.0/22" };

	private static readonly HashSet<string> ProtectedTunnelHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cloudflare-dns.com", "one.one.one.one", "dns.google", "www.cloudflare.com", "engage.cloudflareclient.com", "api.cloudflareclient.com" };

	private static readonly HashSet<string> ProtectedTunnelIps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "1.1.1.1", "1.1.1.1/32", "1.0.0.1", "1.0.0.1/32", "8.8.8.8", "8.8.8.8/32", "8.8.4.4", "8.8.4.4/32" };

	private static readonly Dictionary<string, (string[] Hosts, string[] Cidrs)> KnownAppProfiles = new Dictionary<string, (string[], string[])>(StringComparer.OrdinalIgnoreCase)
	{
		["telegram"] = (new string[5] { "telegram.org", "t.me", "telegra.ph", "telesco.pe", "tdesktop.com" }, new string[6] { "91.108.4.0/22", "91.108.8.0/22", "91.108.12.0/22", "91.108.16.0/22", "91.108.56.0/22", "149.154.160.0/20" }),
		["discord"] = (new string[5] { "discord.com", "discord.gg", "discordapp.com", "discordapp.net", "discord.media" }, Array.Empty<string>()),
		["spotify"] = (new string[3] { "spotify.com", "scdn.co", "spotifycdn.com" }, Array.Empty<string>()),
		["steam"] = (new string[5] { "steampowered.com", "steamcommunity.com", "steamstatic.com", "steamcontent.com", "steamgames.com" }, Array.Empty<string>()),
		["anydesk"] = (new string[2] { "anydesk.com", "net.anydesk.com" }, Array.Empty<string>()),
		["rustdesk"] = (new string[1] { "rustdesk.com" }, Array.Empty<string>()),
		["rubika"] = (new string[2] { "rubika.ir", "iranlms.ir" }, Array.Empty<string>()),
		["bale"] = (new string[2] { "bale.ai", "bale.ir" }, Array.Empty<string>()),
		["eitaa"] = (new string[2] { "eitaa.com", "eitaa.ir" }, Array.Empty<string>()),
		["shad"] = (new string[2] { "shad.ir", "iranlms.ir" }, Array.Empty<string>())
	};

	internal static (bool IsIpOrCidr, string Normalized) ParseAndValidateTargetRule(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			throw new Notice("RAH-E6001", "مقدار قانون مسیریابی خالی است.");
		}
		if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			if (!Uri.TryCreate(text, UriKind.Absolute, out Uri result) || string.IsNullOrWhiteSpace(result.Host))
			{
				throw new Notice("RAH-E6001", "نشانی واردشده معتبر نیست: " + raw);
			}
			text = result.Host;
		}
		else
		{
			int num = text.IndexOf('/');
			if (num > 0 && !int.TryParse(text.Substring(num + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var _))
			{
				text = text.Substring(0, num);
			}
		}
		text = text.Trim().TrimEnd(new char[1] { '/' });
		if (text.Length == 0 || text.Length > 253 || text.Any((char c) => char.IsWhiteSpace(c) || char.IsControl(c)))
		{
			throw new Notice("RAH-E6001", "قالب دامنه یا IP معتبر نیست: " + raw);
		}
		if (text.IndexOf('/') >= 0)
		{
			string[] array = text.Split(new char[1] { '/' });
			if (array.Length != 2 || !IPAddress.TryParse(array[0], out IPAddress address) || !int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3))
			{
				throw new Notice("RAH-E6001", "بازه\u0654 CIDR معتبر نیست (نمونه\u0654 صحیح: 185.88.152.0/22): " + raw);
			}
			int num2 = ((address.AddressFamily == AddressFamily.InterNetwork) ? 32 : 128);
			if (result3 < 1 || result3 > num2)
			{
				throw new Notice("RAH-E6001", "طول پیشوند CIDR خارج از محدوده\u0654 مجاز است: " + raw);
			}
			string item = address?.ToString() + "/" + result3.ToString(CultureInfo.InvariantCulture);
			return (IsIpOrCidr: true, Normalized: item);
		}
		if (IPAddress.TryParse(text, out IPAddress address2))
		{
			return (IsIpOrCidr: true, Normalized: address2.ToString());
		}
		string text2 = text.ToLowerInvariant();
		bool flag = false;
		if (text2.StartsWith("*.", StringComparison.Ordinal))
		{
			flag = true;
			text2 = text2.Substring(2);
		}
		else if (text2.StartsWith(".", StringComparison.Ordinal))
		{
			text2 = text2.Substring(1);
		}
		text2 = text2.TrimEnd(new char[1] { '.' });
		if (text2 == "ir")
		{
			return (IsIpOrCidr: false, Normalized: flag ? "*.ir" : "ir");
		}
		string text3;
		try
		{
			text3 = new IdnMapping().GetAscii(text2).ToLowerInvariant();
		}
		catch
		{
			throw new Notice("RAH-E6001", "نام دامنه معتبر نیست: " + raw);
		}
		string[] array2 = text3.Split(new char[1] { '.' });
		if (array2.Length < 2 || array2.Any((string l) => l.Length == 0 || l.Length > 63 || l.StartsWith("-", StringComparison.Ordinal) || l.EndsWith("-", StringComparison.Ordinal) || l.Any((char ch) => (ch < 'a' || ch > 'z') && (ch < '0' || ch > '9') && ch != '-')))
		{
			throw new Notice("RAH-E6001", "نام دامنه معتبر نیست (نمونه\u0654 صحیح: example.ir): " + raw);
		}
		return (IsIpOrCidr: false, Normalized: flag ? ("*." + text3) : text3);
	}

	internal static string NormalizeAndValidateAppRule(string raw)
	{
		string text = (raw ?? "").Trim().Trim(new char[1] { '"' });
		if (text.Length == 0 || text.Length > 260 || text.Any((char c) => char.IsControl(c)))
		{
			throw new Notice("RAH-E6001", "نام یا مسیر برنامه معتبر نیست: " + raw);
		}
		string fileName = Path.GetFileName(text);
		if (string.IsNullOrWhiteSpace(fileName))
		{
			throw new Notice("RAH-E6001", "نام فایل اجرایی برنامه مشخص نیست: " + raw);
		}
		if (fileName.Equals("warp-svc.exe", StringComparison.OrdinalIgnoreCase) || fileName.Equals("warp-cli.exe", StringComparison.OrdinalIgnoreCase) || fileName.Equals("Cloudflare WARP.exe", StringComparison.OrdinalIgnoreCase) || fileName.Equals("RahVPN.exe", StringComparison.OrdinalIgnoreCase))
		{
			throw new Notice("RAH-E6001", "افزودن خود کلاینت WARP یا برنامه\u0654 راه به قوانین برنامه مجاز نیست.");
		}
		return text;
	}

	internal static void ValidateDirectTargetNotProtected(bool isIpOrCidr, string normalized)
	{
		if (isIpOrCidr)
		{
			if (ProtectedTunnelIps.Contains(normalized))
			{
				throw new Notice("RAH-E6001", "نشانی DNS داخل تونل (" + normalized + ") برای جلوگیری از نشت DNS قابل خروج از تونل نیست.");
			}
			if (IPAddress.TryParse(normalized.Split(new char[1] { '/' })[0], out IPAddress address) && WarpPolicy.Ingress(address))
			{
				throw new Notice("RAH-E6001", "نشانی ورودی WARP قابل افزودن به استثناهای Split-Tunnel نیست: " + normalized);
			}
		}
		else
		{
			string text = (normalized.StartsWith("*.", StringComparison.Ordinal) ? normalized.Substring(2) : normalized);
			if (ProtectedTunnelHosts.Contains(text))
			{
				throw new Notice("RAH-E6001", "دامنه\u0654 زیرساخت تونل و DNS (" + text + ") برای جلوگیری از نشت قابل استثنا شدن نیست.");
			}
		}
	}

	internal static SplitTunnelPlan BuildPlan(RoutingProfileSnapshot profile, IEnumerable<string> remoteExtraIranHosts = null, IEnumerable<string> remoteExtraIranCidrs = null, Func<string[], string[]> liveProcessIpResolver = null)
	{
		if (profile == null)
		{
			profile = new RoutingProfileSnapshot();
		}
		HashSet<string> forceTunnelHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> forceTunnelIps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = profile.TunnelSites ?? Array.Empty<string>();
		foreach (string raw in array)
		{
			try
			{
				var (flag, text) = ParseAndValidateTargetRule(raw);
				if (flag)
				{
					forceTunnelIps.Add(text);
					continue;
				}
				forceTunnelHosts.Add(text);
				if (text.StartsWith("*.", StringComparison.Ordinal))
				{
					forceTunnelHosts.Add(text.Substring(2));
				}
			}
			catch
			{
			}
		}
		bool usedAppRules = false;
		array = profile.TunnelApps ?? Array.Empty<string>();
		foreach (string appInput in array)
		{
			usedAppRules = true;
			(string[] Hosts, string[] Cidrs) tuple2 = ResolveAppKnownTargets(appInput);
			string[] item = tuple2.Hosts;
			string[] item2 = tuple2.Cidrs;
			string[] array2 = item;
			foreach (string item3 in array2)
			{
				forceTunnelHosts.Add(item3);
			}
			array2 = item2;
			foreach (string item4 in array2)
			{
				forceTunnelIps.Add(item4);
			}
		}
		bool flag2 = forceTunnelHosts.Any((string h) => h.Equals("ir", StringComparison.OrdinalIgnoreCase) || h.Equals("*.ir", StringComparison.OrdinalIgnoreCase) || h.EndsWith(".ir", StringComparison.OrdinalIgnoreCase));
		bool blanketIranTldEnabled = false;
		if (profile.SmartIranDirect)
		{
			if (!flag2)
			{
				blanketIranTldEnabled = true;
				hashSet.Add("ir");
				hashSet.Add("*.ir");
			}
			array = DefaultIranDirectHosts;
			foreach (string item5 in array)
			{
				hashSet.Add(item5);
			}
			if (remoteExtraIranHosts != null)
			{
				foreach (string remoteExtraIranHost in remoteExtraIranHosts)
				{
					try
					{
						var (flag3, item6) = ParseAndValidateTargetRule(remoteExtraIranHost);
						if (!flag3)
						{
							hashSet.Add(item6);
						}
					}
					catch
					{
					}
				}
			}
			array = DefaultIranDirectCidrs;
			foreach (string item7 in array)
			{
				hashSet2.Add(item7);
			}
			if (remoteExtraIranCidrs != null)
			{
				foreach (string remoteExtraIranCidr in remoteExtraIranCidrs)
				{
					try
					{
						var (flag4, item8) = ParseAndValidateTargetRule(remoteExtraIranCidr);
						if (flag4)
						{
							hashSet2.Add(item8);
						}
					}
					catch
					{
					}
				}
			}
		}
		array = profile.DirectSites ?? Array.Empty<string>();
		foreach (string raw2 in array)
		{
			try
			{
				var (flag5, text2) = ParseAndValidateTargetRule(raw2);
				ValidateDirectTargetNotProtected(flag5, text2);
				if (flag5)
				{
					hashSet2.Add(text2);
				}
				else
				{
					hashSet.Add(text2);
				}
			}
			catch
			{
			}
		}
		int num = 0;
		string[] array3 = profile.DirectApps ?? Array.Empty<string>();
		if (array3.Length != 0)
		{
			usedAppRules = true;
			array = array3;
			for (int i = 0; i < array.Length; i++)
			{
				(string[] Hosts, string[] Cidrs) tuple6 = ResolveAppKnownTargets(array[i]);
				string[] item9 = tuple6.Hosts;
				string[] item10 = tuple6.Cidrs;
				string[] array2 = item9;
				foreach (string item11 in array2)
				{
					hashSet.Add(item11);
				}
				array2 = item10;
				foreach (string item12 in array2)
				{
					hashSet2.Add(item12);
				}
			}
			array = (liveProcessIpResolver ?? new Func<string[], string[]>(ProcessTcpEndpointInspector.DiscoverRemoteIpv4Endpoints))(array3) ?? Array.Empty<string>();
			foreach (string item13 in array)
			{
				if (!ProtectedTunnelIps.Contains(item13) && !forceTunnelIps.Contains(item13) && hashSet2.Add(item13))
				{
					num++;
				}
			}
		}
		hashSet.RemoveWhere(delegate(string h)
		{
			string text3 = (h.StartsWith("*.", StringComparison.Ordinal) ? h.Substring(2) : h);
			return ProtectedTunnelHosts.Contains(text3) || forceTunnelHosts.Contains(h) || forceTunnelHosts.Contains(text3) || forceTunnelHosts.Contains("*." + text3);
		});
		hashSet2.RemoveWhere((string ip) => ProtectedTunnelIps.Contains(ip) || forceTunnelIps.Contains(ip));
		return new SplitTunnelPlan
		{
			ExcludeHosts = hashSet.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToArray(),
			ExcludeIps = hashSet2.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToArray(),
			ForceTunnelHosts = forceTunnelHosts.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToArray(),
			ForceTunnelIps = forceTunnelIps.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToArray(),
			BlanketIranTldEnabled = blanketIranTldEnabled,
			LiveProcessEndpointsAdded = num,
			UsedAppRules = usedAppRules
		};
	}

	internal static SplitTunnelSyncResult SyncWithWarpCli(Func<string, Reply> callCli, string appliedStatePath, RoutingProfileSnapshot profile, IEnumerable<string> remoteExtraIranHosts = null, IEnumerable<string> remoteExtraIranCidrs = null, Func<string[], string[]> liveProcessIpResolver = null)
	{
		SplitTunnelPlan splitTunnelPlan = BuildPlan(profile, remoteExtraIranHosts, remoteExtraIranCidrs, liveProcessIpResolver);
		(HashSet<string> Hosts, HashSet<string> Ips) tuple = LoadAppliedState(appliedStatePath);
		HashSet<string> item = tuple.Hosts;
		HashSet<string> item2 = tuple.Ips;
		Reply reply = SafeCall(callCli, "tunnel host list");
		Reply reply2 = SafeCall(callCli, "tunnel ip list");
		HashSet<string> hashSet = ParseListedHosts(reply.OK ? reply.Text : "");
		HashSet<string> hashSet2 = ParseListedIps(reply2.OK ? reply2.Text : "");
		HashSet<string> hashSet3 = new HashSet<string>(splitTunnelPlan.ExcludeHosts, StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet4 = new HashSet<string>(splitTunnelPlan.ExcludeIps, StringComparer.OrdinalIgnoreCase);
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		string text = null;
		HashSet<string> hashSet5 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item5 in item)
		{
			if (!hashSet3.Contains(item5))
			{
				hashSet5.Add(item5);
			}
		}
		string[] forceTunnelHosts = splitTunnelPlan.ForceTunnelHosts;
		foreach (string item3 in forceTunnelHosts)
		{
			if (hashSet.Contains(item3) || item.Contains(item3))
			{
				hashSet5.Add(item3);
			}
		}
		foreach (string item6 in hashSet5)
		{
			if (SafeCall(callCli, "tunnel host remove " + item6).OK)
			{
				num2++;
				hashSet.Remove(item6);
				item.Remove(item6);
			}
			else if (!hashSet.Contains(item6))
			{
				item.Remove(item6);
			}
		}
		HashSet<string> hashSet6 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item7 in item2)
		{
			if (!hashSet4.Contains(item7))
			{
				hashSet6.Add(item7);
			}
		}
		forceTunnelHosts = splitTunnelPlan.ForceTunnelIps;
		foreach (string item4 in forceTunnelHosts)
		{
			if (hashSet2.Contains(item4) || item2.Contains(item4))
			{
				hashSet6.Add(item4);
			}
		}
		foreach (string item8 in hashSet6)
		{
			if (RemoveIpOrRange(callCli, item8))
			{
				num2++;
				hashSet2.Remove(item8);
				item2.Remove(item8);
			}
			else if (!hashSet2.Contains(item8))
			{
				item2.Remove(item8);
			}
		}
		HashSet<string> hashSet7 = new HashSet<string>(item.Where(hashSet3.Contains), StringComparer.OrdinalIgnoreCase);
		bool flag = false;
		bool flag2 = false;
		forceTunnelHosts = splitTunnelPlan.ExcludeHosts;
		foreach (string text2 in forceTunnelHosts)
		{
			bool flag3 = text2.Equals("ir", StringComparison.OrdinalIgnoreCase) || text2.Equals("*.ir", StringComparison.OrdinalIgnoreCase);
			if (flag3)
			{
				flag2 = true;
			}
			if (hashSet.Contains(text2))
			{
				hashSet7.Add(text2);
				if (flag3)
				{
					flag = true;
				}
			}
			else if (SafeCall(callCli, "tunnel host add " + text2).OK)
			{
				num++;
				hashSet7.Add(text2);
				hashSet.Add(text2);
				if (flag3)
				{
					flag = true;
				}
			}
			else if (!flag3)
			{
				num3++;
				if (text == null)
				{
					text = "اعمال دامنه\u0654 " + text2 + " در warp-cli پذیرفته نشد.";
				}
			}
		}
		if (flag2 && !flag && !hashSet3.Any((string x) => !x.Equals("ir", StringComparison.OrdinalIgnoreCase) && !x.Equals("*.ir", StringComparison.OrdinalIgnoreCase)))
		{
			num3++;
			if (text == null)
			{
				text = "پسوند کلی .ir توسط این نسخه\u0654 warp-cli پذیرفته نشد.";
			}
		}
		HashSet<string> hashSet8 = new HashSet<string>(item2.Where(hashSet4.Contains), StringComparer.OrdinalIgnoreCase);
		forceTunnelHosts = splitTunnelPlan.ExcludeIps;
		foreach (string text3 in forceTunnelHosts)
		{
			if (hashSet2.Contains(text3))
			{
				hashSet8.Add(text3);
				continue;
			}
			if (AddIpOrRange(callCli, text3))
			{
				num++;
				hashSet8.Add(text3);
				hashSet2.Add(text3);
				continue;
			}
			num3++;
			if (text == null)
			{
				text = "اعمال بازه/آی\u200cپی " + text3 + " در warp-cli پذیرفته نشد.";
			}
		}
		SaveAppliedState(appliedStatePath, hashSet7, hashSet8);
		return new SplitTunnelSyncResult
		{
			Attempted = true,
			ActiveExcludeHosts = hashSet7.Count,
			ActiveExcludeIps = hashSet8.Count,
			AddedRules = num,
			RemovedRules = num2,
			FailedCommands = num3,
			LiveProcessEndpoints = splitTunnelPlan.LiveProcessEndpointsAdded,
			BlanketIranTldActive = splitTunnelPlan.BlanketIranTldEnabled,
			WarningMessage = text
		};
	}

	internal static void ResetManagedRules(Func<string, Reply> callCli, string appliedStatePath)
	{
		var (hashSet, hashSet2) = LoadAppliedState(appliedStatePath);
		foreach (string item in hashSet)
		{
			SafeCall(callCli, "tunnel host remove " + item);
		}
		foreach (string item2 in hashSet2)
		{
			RemoveIpOrRange(callCli, item2);
		}
		SaveAppliedState(appliedStatePath, Array.Empty<string>(), Array.Empty<string>());
	}

	private static bool AddIpOrRange(Func<string, Reply> callCli, string ipOrCidr)
	{
		if (ipOrCidr.IndexOf('/') >= 0)
		{
			if (SafeCall(callCli, "tunnel ip add-range " + ipOrCidr).OK)
			{
				return true;
			}
			return SafeCall(callCli, "tunnel ip add " + ipOrCidr).OK;
		}
		return SafeCall(callCli, "tunnel ip add " + ipOrCidr).OK;
	}

	private static bool RemoveIpOrRange(Func<string, Reply> callCli, string ipOrCidr)
	{
		if (ipOrCidr.IndexOf('/') >= 0)
		{
			if (SafeCall(callCli, "tunnel ip remove-range " + ipOrCidr).OK)
			{
				return true;
			}
			return SafeCall(callCli, "tunnel ip remove " + ipOrCidr).OK;
		}
		return SafeCall(callCli, "tunnel ip remove " + ipOrCidr).OK;
	}

	private static Reply SafeCall(Func<string, Reply> callCli, string args)
	{
		try
		{
			return callCli(args) ?? new Reply(ok: false, "");
		}
		catch
		{
			return new Reply(ok: false, "");
		}
	}

	private static (string[] Hosts, string[] Cidrs) ResolveAppKnownTargets(string appInput)
	{
		string text = (Path.GetFileNameWithoutExtension((appInput ?? "").Trim().Trim(new char[1] { '"' })) ?? "").Trim().ToLowerInvariant();
		if (text.EndsWith("desktop", StringComparison.Ordinal) && text.StartsWith("telegram", StringComparison.Ordinal))
		{
			text = "telegram";
		}
		if (KnownAppProfiles.TryGetValue(text, out (string[], string[]) value))
		{
			return value;
		}
		foreach (KeyValuePair<string, (string[], string[])> knownAppProfile in KnownAppProfiles)
		{
			if (text.IndexOf(knownAppProfile.Key, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return knownAppProfile.Value;
			}
		}
		return (Hosts: Array.Empty<string>(), Cidrs: Array.Empty<string>());
	}

	private static HashSet<string> ParseListedHosts(string text)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Match item in Regex.Matches(text ?? "", "(?:\\*\\.)?[a-zA-Z0-9-]+(?:\\.[a-zA-Z0-9-]+)*"))
		{
			string text2 = item.Value.Trim();
			if (text2.IndexOf('.') >= 0 || text2.Equals("ir", StringComparison.OrdinalIgnoreCase))
			{
				hashSet.Add(text2.ToLowerInvariant());
			}
		}
		return hashSet;
	}

	private static HashSet<string> ParseListedIps(string text)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = Regex.Split(text ?? "", "[\\s,\\[\\]()]+");
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Length == 0)
			{
				continue;
			}
			int num = text2.IndexOf('/');
			IPAddress address2;
			if (num > 0)
			{
				string ipString = text2.Substring(0, num);
				string s = text2.Substring(num + 1);
				if (IPAddress.TryParse(ipString, out IPAddress address) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				{
					hashSet.Add(address?.ToString() + "/" + result.ToString(CultureInfo.InvariantCulture));
				}
			}
			else if (IPAddress.TryParse(text2, out address2))
			{
				hashSet.Add(address2.ToString());
			}
		}
		return hashSet;
	}

	private static (HashSet<string> Hosts, HashSet<string> Ips) LoadAppliedState(string path)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				Dictionary<string, object> obj = JsonLite.ParseObject(File.ReadAllText(path, AtomicFile.Utf8NoBom));
				foreach (string @string in JsonLite.GetStringList(obj, "hosts"))
				{
					hashSet.Add(@string);
				}
				foreach (string string2 in JsonLite.GetStringList(obj, "ips"))
				{
					hashSet2.Add(string2);
				}
			}
		}
		catch
		{
		}
		return (Hosts: hashSet, Ips: hashSet2);
	}

	private static void SaveAppliedState(string path, IEnumerable<string> hosts, IEnumerable<string> ips)
	{
		if (string.IsNullOrEmpty(path))
		{
			return;
		}
		try
		{
			Dictionary<string, object> value = new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["hosts"] = hosts.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).Cast<object>().ToList(),
				["ips"] = ips.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).Cast<object>().ToList(),
				["updatedAt"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
			};
			AtomicFile.WriteAllText(path, JsonLite.Stringify(value));
		}
		catch
		{
		}
	}
}
