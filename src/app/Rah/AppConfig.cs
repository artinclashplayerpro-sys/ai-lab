using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Rah;

internal sealed class AppConfig
{
	internal const string AppVersion = "0.8.0-beta";

	internal const string TelegramChannelUrl = "https://t.me/rahvpnconnect";

	internal const string DefaultGitHubConfigsUrl = "https://raw.githubusercontent.com/godplayerat-debug/my-configs/refs/heads/main/configs.json";

	internal const string FallbackGitHubConfigsUrl = "https://raw.githubusercontent.com/godplayerat-debug/my-configs/main/configs.json";

	internal const string DefaultGitHubReleasesUrl = "https://github.com/godplayerat-debug/my-configs/releases/";

	private const string LegacyRsvpnPagesUrl = "https://godplayerat-debug.github.io/rsvpn-update/status.json";

	private const string LegacyRsvpnRawUrl = "https://raw.githubusercontent.com/godplayerat-debug/rsvpn-update/main/status.json";

	private readonly object sync = new object();

	private readonly string baseDir;

	private readonly string settingsPath;

	private readonly string clientIdPath;

	private readonly string bundledSettingsPath;

	private string clientId;

	private string gitHubConfigsUrl = "https://raw.githubusercontent.com/godplayerat-debug/my-configs/refs/heads/main/configs.json";

	private string gitHubReleasesUrl = "https://github.com/godplayerat-debug/my-configs/releases/";

	private string workerUrl = "";

	private ProtocolMode selectedProtocolMode;

	private bool warpConsentAccepted;

	private bool smartIranDirect = true;

	private List<string> directSites = new List<string>();

	private List<string> tunnelSites = new List<string>();

	private List<string> directApps = new List<string>();

	private List<string> tunnelApps = new List<string>();

	private string lastSeenAnnouncementId = "";

	private string lastExecutedCommandId = "";

	private bool deprecatedLock;

	private string deprecatedReason = "";

	private string updateDownloadUrl = "";

	internal string BaseDirectory => baseDir;

	internal string ErrorsDirectory => Path.Combine(baseDir, "errors");

	internal string GatewayBookPath => Path.Combine(baseDir, "nat64-gateways.tsv");

	internal string AppliedRoutingStatePath => Path.Combine(baseDir, "applied-routing.json");

	/// <summary>
	/// مسیر باینری Aether (engines/aether.exe)
	/// </summary>
	internal string AetherEnginePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engines", "aether.exe");

	/// <summary>
	/// مسیر باینری sing-box (engines/sing-box.exe)
	/// </summary>
	internal string SingBoxEnginePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engines", "sing-box.exe");

	internal string GitHubConfigsUrl
	{
		get
		{
			lock (sync)
			{
				return gitHubConfigsUrl;
			}
		}
	}

	internal string GitHubReleasesUrl
	{
		get
		{
			lock (sync)
			{
				return gitHubReleasesUrl;
			}
		}
	}

	internal string WorkerUrl
	{
		get
		{
			lock (sync)
			{
				return workerUrl;
			}
		}
	}

	internal ProtocolMode SelectedProtocolMode
	{
		get
		{
			lock (sync)
			{
				return selectedProtocolMode;
			}
		}
	}

	internal bool WarpConsentAccepted
	{
		get
		{
			lock (sync)
			{
				return warpConsentAccepted;
			}
		}
	}

	internal bool SmartIranDirect
	{
		get
		{
			lock (sync)
			{
				return smartIranDirect;
			}
		}
	}

	internal string LastSeenAnnouncementId
	{
		get
		{
			lock (sync)
			{
				return lastSeenAnnouncementId;
			}
		}
	}

	internal string LastExecutedCommandId
	{
		get
		{
			lock (sync)
			{
				return lastExecutedCommandId;
			}
		}
	}

	internal bool IsDeprecated
	{
		get
		{
			lock (sync)
			{
				return deprecatedLock;
			}
		}
	}

	internal string DeprecatedReason
	{
		get
		{
			lock (sync)
			{
				return deprecatedReason;
			}
		}
	}

	internal string UpdateDownloadUrl
	{
		get
		{
			lock (sync)
			{
				return updateDownloadUrl;
			}
		}
	}

	internal AppConfig(string customBaseDir = null, string customBundledSettingsPath = null)
	{
		baseDir = customBaseDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RahVPN");
		settingsPath = Path.Combine(baseDir, "settings.json");
		clientIdPath = Path.Combine(baseDir, "client-id.txt");
		bundledSettingsPath = customBundledSettingsPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RahVPN.settings.json");
		Load();
	}

	internal string GetOrCreateClientId()
	{
		lock (sync)
		{
			if (!string.IsNullOrEmpty(clientId))
			{
				return clientId;
			}
			try
			{
				if (File.Exists(clientIdPath) && Guid.TryParse(File.ReadAllText(clientIdPath, AtomicFile.Utf8NoBom).Trim(), out var result))
				{
					clientId = result.ToString("D");
					return clientId;
				}
			}
			catch
			{
			}
			clientId = Guid.NewGuid().ToString("D");
			try
			{
				AtomicFile.WriteAllText(clientIdPath, clientId);
			}
			catch
			{
			}
			return clientId;
		}
	}

	internal static bool ValidHttpsUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return false;
		}
		if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri result))
		{
			return false;
		}
		if (result.Scheme == Uri.UriSchemeHttps)
		{
			return !string.IsNullOrEmpty(result.Host);
		}
		if (result.Scheme == Uri.UriSchemeHttp && (result.Host == "127.0.0.1" || result.Host == "localhost"))
		{
			return true;
		}
		return false;
	}

	internal void SetSelectedProtocolMode(ProtocolMode mode)
	{
		lock (sync)
		{
			if (selectedProtocolMode != mode)
			{
				selectedProtocolMode = mode;
				SaveLocked();
			}
		}
	}

	internal void SetWarpConsentAccepted(bool accepted)
	{
		lock (sync)
		{
			if (warpConsentAccepted != accepted)
			{
				warpConsentAccepted = accepted;
				SaveLocked();
			}
		}
	}

	internal RoutingProfileSnapshot GetRoutingSnapshot()
	{
		lock (sync)
		{
			return new RoutingProfileSnapshot
			{
				SmartIranDirect = smartIranDirect,
				DirectSites = directSites.ToArray(),
				TunnelSites = tunnelSites.ToArray(),
				DirectApps = directApps.ToArray(),
				TunnelApps = tunnelApps.ToArray()
			};
		}
	}

	internal void SetSmartIranDirect(bool enabled)
	{
		lock (sync)
		{
			if (smartIranDirect != enabled)
			{
				smartIranDirect = enabled;
				SaveLocked();
			}
		}
	}

	internal void UpdateRoutingProfile(bool iranDirect, IEnumerable<string> newDirectSites, IEnumerable<string> newTunnelSites, IEnumerable<string> newDirectApps, IEnumerable<string> newTunnelApps)
	{
		lock (sync)
		{
			smartIranDirect = iranDirect;
			directSites = CleanDistinctList(newDirectSites);
			tunnelSites = CleanDistinctList(newTunnelSites);
			directApps = CleanDistinctList(newDirectApps);
			tunnelApps = CleanDistinctList(newTunnelApps);
			SaveLocked();
		}
	}

	internal void UpdateEndpoints(string newConfigsUrl, string newReleasesUrl, string newWorkerUrl)
	{
		lock (sync)
		{
			if (!string.IsNullOrWhiteSpace(newConfigsUrl))
			{
				if (!ValidHttpsUrl(newConfigsUrl))
				{
					throw new Notice("RAH-E5004", "نشانی فایل دستورات گیت\u200cهاب (configs.json) باید یک آدرس معتبر HTTPS باشد.");
				}
				gitHubConfigsUrl = newConfigsUrl.Trim();
			}
			if (!string.IsNullOrWhiteSpace(newReleasesUrl))
			{
				if (!ValidHttpsUrl(newReleasesUrl))
				{
					throw new Notice("RAH-E5004", "نشانی ریلیس\u200cهای گیت\u200cهاب باید یک آدرس معتبر HTTPS باشد.");
				}
				gitHubReleasesUrl = newReleasesUrl.Trim();
			}
			if (newWorkerUrl != null)
			{
				string text = newWorkerUrl.Trim();
				if (text.Length > 0 && !ValidHttpsUrl(text))
				{
					throw new Notice("RAH-E5004", "نشانی ورکر کلادفلر باید یک آدرس معتبر HTTPS باشد.");
				}
				workerUrl = text.TrimEnd(new char[1] { '/' });
			}
			SaveLocked();
		}
	}

	internal void UpdateWorkerUrlFromRemote(string remoteWorkerUrl)
	{
		if (!ValidHttpsUrl(remoteWorkerUrl))
		{
			return;
		}
		lock (sync)
		{
			string text = remoteWorkerUrl.Trim().TrimEnd(new char[1] { '/' });
			if (workerUrl != text)
			{
				workerUrl = text;
				SaveLocked();
			}
		}
	}

	internal void MarkAnnouncementSeen(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return;
		}
		lock (sync)
		{
			if (lastSeenAnnouncementId != id)
			{
				lastSeenAnnouncementId = id;
				SaveLocked();
			}
		}
	}

	internal bool TryMarkCommandExecuted(string commandId)
	{
		if (string.IsNullOrWhiteSpace(commandId))
		{
			return false;
		}
		lock (sync)
		{
			if (lastExecutedCommandId == commandId)
			{
				return false;
			}
			lastExecutedCommandId = commandId;
			SaveLocked();
			return true;
		}
	}

	internal void SetDeprecationState(bool deprecated, string reason, string downloadUrl = null)
	{
		lock (sync)
		{
			deprecatedLock = deprecated;
			deprecatedReason = reason ?? "";
			if (!string.IsNullOrWhiteSpace(downloadUrl) && ValidHttpsUrl(downloadUrl))
			{
				updateDownloadUrl = downloadUrl.Trim();
			}
			SaveLocked();
		}
	}

	internal void SetUpdateDownloadUrl(string downloadUrl)
	{
		if (!ValidHttpsUrl(downloadUrl))
		{
			return;
		}
		lock (sync)
		{
			string text = downloadUrl.Trim();
			if (updateDownloadUrl != text)
			{
				updateDownloadUrl = text;
				SaveLocked();
			}
		}
	}

	private static List<string> CleanDistinctList(IEnumerable<string> items)
	{
		if (items == null)
		{
			return new List<string>();
		}
		return (from x in items
			where !string.IsNullOrWhiteSpace(x)
			select x.Trim()).Distinct<string>(StringComparer.OrdinalIgnoreCase).Take(256).ToList();
	}

	private static bool IsLegacyDefaultConfigsUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return false;
		}
		string a = url.Trim();
		if (!string.Equals(a, "https://godplayerat-debug.github.io/rsvpn-update/status.json", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(a, "https://raw.githubusercontent.com/godplayerat-debug/rsvpn-update/main/status.json", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private void Load()
	{
		lock (sync)
		{
			LoadFromFileLocked(bundledSettingsPath, allowStateFields: false);
			LoadFromFileLocked(settingsPath, allowStateFields: true);
		}
	}

	private void LoadFromFileLocked(string path, bool allowStateFields)
	{
		try
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path) || new FileInfo(path).Length > 131072)
			{
				return;
			}
			Dictionary<string, object> obj = JsonLite.ParseObject(File.ReadAllText(path, AtomicFile.Utf8NoBom));
			string text = JsonLite.GetString(obj, "gitHubConfigsUrl") ?? JsonLite.GetString(obj, "gitHubStatusUrl");
			if (ValidHttpsUrl(text) && !IsLegacyDefaultConfigsUrl(text))
			{
				gitHubConfigsUrl = text.Trim();
			}
			string @string = JsonLite.GetString(obj, "gitHubReleasesUrl");
			if (ValidHttpsUrl(@string))
			{
				gitHubReleasesUrl = @string.Trim();
			}
			string string2 = JsonLite.GetString(obj, "workerUrl");
			if (ValidHttpsUrl(string2))
			{
				workerUrl = string2.Trim().TrimEnd(new char[1] { '/' });
			}
			if (allowStateFields)
			{
				selectedProtocolMode = ProtocolModeInfo.ParseConfigKey(JsonLite.GetString(obj, "selectedProtocolMode", "auto"));
				warpConsentAccepted = JsonLite.GetBool(obj, "warpConsentAccepted");
				smartIranDirect = JsonLite.GetBool(obj, "smartIranDirect", fallback: true);
				directSites = CleanDistinctList(JsonLite.GetStringList(obj, "directSites"));
				tunnelSites = CleanDistinctList(JsonLite.GetStringList(obj, "tunnelSites"));
				directApps = CleanDistinctList(JsonLite.GetStringList(obj, "directApps"));
				tunnelApps = CleanDistinctList(JsonLite.GetStringList(obj, "tunnelApps"));
				lastSeenAnnouncementId = JsonLite.GetString(obj, "lastSeenAnnouncementId", "") ?? "";
				lastExecutedCommandId = JsonLite.GetString(obj, "lastExecutedCommandId", "") ?? "";
				deprecatedLock = JsonLite.GetBool(obj, "deprecatedLock");
				deprecatedReason = JsonLite.GetString(obj, "deprecatedReason", "") ?? "";
				string string3 = JsonLite.GetString(obj, "updateDownloadUrl", "");
				if (ValidHttpsUrl(string3))
				{
					updateDownloadUrl = string3.Trim();
				}
			}
		}
		catch
		{
		}
	}

	private void SaveLocked()
	{
		try
		{
			Dictionary<string, object> value = new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["gitHubConfigsUrl"] = gitHubConfigsUrl,
				["gitHubReleasesUrl"] = gitHubReleasesUrl,
				["workerUrl"] = workerUrl,
				["selectedProtocolMode"] = selectedProtocolMode.ToConfigKey(),
				["warpConsentAccepted"] = warpConsentAccepted,
				["smartIranDirect"] = smartIranDirect,
				["directSites"] = directSites.Cast<object>().ToList(),
				["tunnelSites"] = tunnelSites.Cast<object>().ToList(),
				["directApps"] = directApps.Cast<object>().ToList(),
				["tunnelApps"] = tunnelApps.Cast<object>().ToList(),
				["lastSeenAnnouncementId"] = lastSeenAnnouncementId,
				["lastExecutedCommandId"] = lastExecutedCommandId,
				["deprecatedLock"] = deprecatedLock,
				["deprecatedReason"] = deprecatedReason,
				["updateDownloadUrl"] = updateDownloadUrl
			};
			AtomicFile.WriteAllText(settingsPath, JsonLite.Stringify(value));
		}
		catch
		{
		}
	}
}
