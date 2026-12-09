using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Rah;

internal sealed class RemoteControlService
{
	private readonly AppConfig config;

	private readonly TunnelHttpClient http;

	internal RemoteControlService(AppConfig config, TunnelHttpClient http)
	{
		this.config = config;
		this.http = http;
	}

	internal async Task<RemoteManifestResult> CheckAsync(string currentVersion = "0.8.0-beta", bool includeReleases = true)
	{
		Task<RemoteManifestResult> configsTask = FetchConfigsManifestAsync(currentVersion);
		Task<ReleaseCheckInfo> releasesTask = (includeReleases ? CheckGitHubReleasesAsync() : Task.FromResult(new ReleaseCheckInfo
		{
			CheckedOk = false
		}));
		await Task.WhenAll(configsTask, releasesTask).ConfigureAwait(continueOnCapturedContext: false);
		RemoteManifestResult result = configsTask.Result;
		ReleaseCheckInfo result2 = releasesTask.Result;
		result.ReleasesCheckedOk = result2.CheckedOk;
		if (result2.CheckedOk && !string.IsNullOrWhiteSpace(result2.LatestVersion))
		{
			if (string.IsNullOrWhiteSpace(result.LatestVersion) || CompareVersions(result2.LatestVersion, result.LatestVersion) > 0)
			{
				result.LatestVersion = result2.LatestVersion;
				if (!string.IsNullOrWhiteSpace(result2.DownloadUrl))
				{
					result.DownloadUrl = result2.DownloadUrl;
				}
				if (!string.IsNullOrWhiteSpace(result2.ReleaseNotes) && string.IsNullOrWhiteSpace(result.Changelog))
				{
					result.Changelog = result2.ReleaseNotes;
				}
			}
			else if (string.IsNullOrWhiteSpace(result.DownloadUrl) && !string.IsNullOrWhiteSpace(result2.DownloadUrl))
			{
				result.DownloadUrl = result2.DownloadUrl;
			}
		}
		if (string.IsNullOrWhiteSpace(result.LatestVersion))
		{
			result.LatestVersion = currentVersion;
		}
		if (string.IsNullOrWhiteSpace(result.DownloadUrl))
		{
			result.DownloadUrl = config.GitHubReleasesUrl;
		}
		result.UpdateAvailable = CompareVersions(result.LatestVersion, currentVersion) > 0;
		if (result.UpdateAvailable && AppConfig.ValidHttpsUrl(result.DownloadUrl))
		{
			config.SetUpdateDownloadUrl(result.DownloadUrl);
		}
		result.FetchedOk = result.ConfigsFetchedOk || result.ReleasesCheckedOk;
		return result;
	}

	private async Task<RemoteManifestResult> FetchConfigsManifestAsync(string currentVersion)
	{
		string primaryUrl = config.GitHubConfigsUrl;
		string text = ((primaryUrl.IndexOf('?') >= 0) ? "&" : "?");
		string cacheBust = "t=" + (DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60).ToString(CultureInfo.InvariantCulture);
		HttpReply httpReply = await http.GetAsync(primaryUrl + text + cacheBust, 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!httpReply.IsSuccess && string.Equals(primaryUrl, "https://raw.githubusercontent.com/godplayerat-debug/my-configs/refs/heads/main/configs.json", StringComparison.OrdinalIgnoreCase))
		{
			httpReply = await http.GetAsync("https://raw.githubusercontent.com/godplayerat-debug/my-configs/main/configs.json?" + cacheBust, 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!httpReply.IsSuccess || string.IsNullOrWhiteSpace(httpReply.Body))
		{
			return new RemoteManifestResult
			{
				FetchedOk = false,
				ConfigsFetchedOk = false,
				LatestVersion = currentVersion,
				DownloadUrl = config.GitHubReleasesUrl
			};
		}
		Dictionary<string, object> root;
		try
		{
			root = JsonLite.ParseObject(httpReply.Body);
		}
		catch
		{
			throw new Notice("RAH-E5002", "ساختار فایل configs.json در مخزن گیت\u200cهاب معتبر نیست.");
		}
		RemoteManifestResult remoteManifestResult = EvaluateManifest(root, currentVersion);
		remoteManifestResult.ConfigsFetchedOk = true;
		return remoteManifestResult;
	}

	internal async Task<ReleaseCheckInfo> CheckGitHubReleasesAsync()
	{
		string releasesUrl = config.GitHubReleasesUrl;
		if (!AppConfig.ValidHttpsUrl(releasesUrl))
		{
			return new ReleaseCheckInfo
			{
				CheckedOk = false
			};
		}
		if (TryExtractGitHubOwnerRepo(releasesUrl, out var owner, out var repo))
		{
			string url = "https://github.com/" + owner + "/" + repo + "/releases.atom";
			HttpReply httpReply = await http.GetAsync(url, 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
			if (httpReply.IsSuccess && !string.IsNullOrWhiteSpace(httpReply.Body))
			{
				ReleaseCheckInfo fromAtom = ParseReleasesAtom(httpReply.Body, releasesUrl);
				if (fromAtom.CheckedOk)
				{
					if (!string.IsNullOrWhiteSpace(fromAtom.LatestVersion) && CompareVersions(fromAtom.LatestVersion, "0.8.0-beta") > 0)
					{
						string url2 = "https://api.github.com/repos/" + owner + "/" + repo + "/releases?per_page=5";
						HttpReply httpReply2 = await http.GetAsync(url2, 6000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
						if (httpReply2.IsSuccess && !string.IsNullOrWhiteSpace(httpReply2.Body))
						{
							ReleaseCheckInfo releaseCheckInfo = ParseReleasesApiJson(httpReply2.Body, releasesUrl);
							if (releaseCheckInfo.CheckedOk && !string.IsNullOrWhiteSpace(releaseCheckInfo.DownloadUrl))
							{
								return releaseCheckInfo;
							}
						}
					}
					return fromAtom;
				}
			}
			string url3 = "https://api.github.com/repos/" + owner + "/" + repo + "/releases?per_page=5";
			HttpReply httpReply3 = await http.GetAsync(url3, 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
			if (httpReply3.IsSuccess && !string.IsNullOrWhiteSpace(httpReply3.Body))
			{
				ReleaseCheckInfo releaseCheckInfo2 = ParseReleasesApiJson(httpReply3.Body, releasesUrl);
				if (releaseCheckInfo2.CheckedOk)
				{
					return releaseCheckInfo2;
				}
			}
		}
		HttpReply httpReply4 = await http.GetAsync(releasesUrl, 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
		if (httpReply4.IsSuccess && !string.IsNullOrWhiteSpace(httpReply4.Body))
		{
			ReleaseCheckInfo releaseCheckInfo3 = ParseReleasesHtml(httpReply4.Body, httpReply4.FinalUrl, releasesUrl);
			if (releaseCheckInfo3.CheckedOk)
			{
				return releaseCheckInfo3;
			}
		}
		return new ReleaseCheckInfo
		{
			CheckedOk = false
		};
	}

	internal static bool TryExtractGitHubOwnerRepo(string url, out string owner, out string repo)
	{
		owner = null;
		repo = null;
		if (!Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out Uri result))
		{
			return false;
		}
		if (!string.Equals(result.Host, "github.com", StringComparison.OrdinalIgnoreCase) && !string.Equals(result.Host, "www.github.com", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string[] array = result.AbsolutePath.Split(new char[1] { '/' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length < 2)
		{
			return false;
		}
		owner = array[0];
		repo = (array[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? array[1].Substring(0, array[1].Length - 4) : array[1]);
		if (owner.Length > 0)
		{
			return repo.Length > 0;
		}
		return false;
	}

	internal static ReleaseCheckInfo ParseReleasesAtom(string xml, string fallbackUrl)
	{
		if (string.IsNullOrWhiteSpace(xml) || xml.IndexOf("<feed", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return new ReleaseCheckInfo
			{
				CheckedOk = false
			};
		}
		MatchCollection matchCollection = Regex.Matches(xml, "<entry\\b[^>]*>([\\s\\S]*?)</entry>", RegexOptions.IgnoreCase);
		if (matchCollection.Count == 0)
		{
			return new ReleaseCheckInfo
			{
				CheckedOk = true,
				LatestVersion = "",
				DownloadUrl = fallbackUrl
			};
		}
		string text = null;
		string downloadUrl = fallbackUrl;
		string releaseNotes = "";
		foreach (Match item in matchCollection)
		{
			string value = item.Groups[1].Value;
			string text2 = "";
			Match match = Regex.Match(value, "<link\\b[^>]*href\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
			if (match.Success)
			{
				text2 = WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
			}
			string text3 = ExtractTagFromUrl(text2);
			if (string.IsNullOrEmpty(text3))
			{
				Match match2 = Regex.Match(value, "<id>([^<]+)</id>", RegexOptions.IgnoreCase);
				if (match2.Success)
				{
					string text4 = WebUtility.HtmlDecode(match2.Groups[1].Value.Trim());
					int num = text4.LastIndexOf('/');
					if (num >= 0 && num + 1 < text4.Length)
					{
						text3 = text4.Substring(num + 1);
					}
				}
			}
			string text5 = CleanCandidateVersion(text3);
			if (string.IsNullOrEmpty(text5) || (text != null && CompareVersions(text5, text) <= 0))
			{
				continue;
			}
			text = text5;
			downloadUrl = (AppConfig.ValidHttpsUrl(text2) ? text2 : fallbackUrl);
			Match match3 = Regex.Match(value, "<title\\b[^>]*>([\\s\\S]*?)</title>", RegexOptions.IgnoreCase);
			if (match3.Success)
			{
				string text6 = WebUtility.HtmlDecode(Regex.Replace(match3.Groups[1].Value, "<[^>]+>", " ")).Trim();
				if (!string.Equals(text6, text3, StringComparison.OrdinalIgnoreCase) && !string.Equals(text6, text5, StringComparison.OrdinalIgnoreCase))
				{
					releaseNotes = TruncateNote(text6);
				}
			}
		}
		return new ReleaseCheckInfo
		{
			CheckedOk = true,
			LatestVersion = (text ?? ""),
			DownloadUrl = downloadUrl,
			ReleaseNotes = releaseNotes
		};
	}

	internal static ReleaseCheckInfo ParseReleasesApiJson(string json, string fallbackUrl)
	{
		try
		{
			object obj = JsonLite.Parse(json);
			List<object> list = obj as List<object>;
			if (list == null && obj is Dictionary<string, object> item)
			{
				list = new List<object> { item };
			}
			if (list == null)
			{
				return new ReleaseCheckInfo
				{
					CheckedOk = false
				};
			}
			string text = null;
			string downloadUrl = fallbackUrl;
			string releaseNotes = "";
			foreach (object item2 in list)
			{
				if (item2 is Dictionary<string, object> dictionary && !JsonLite.GetBool(dictionary, "draft"))
				{
					string text2 = CleanCandidateVersion(JsonLite.GetString(dictionary, "tag_name", ""));
					if (!string.IsNullOrEmpty(text2) && (text == null || CompareVersions(text2, text) > 0))
					{
						text = text2;
						string @string = JsonLite.GetString(dictionary, "html_url", fallbackUrl);
						string text3 = ExtractPreferredAssetUrl(dictionary);
						downloadUrl = (AppConfig.ValidHttpsUrl(text3) ? text3 : (AppConfig.ValidHttpsUrl(@string) ? @string : fallbackUrl));
						releaseNotes = TruncateNote(JsonLite.GetString(dictionary, "body", "") ?? JsonLite.GetString(dictionary, "name", ""));
					}
				}
			}
			return new ReleaseCheckInfo
			{
				CheckedOk = true,
				LatestVersion = (text ?? ""),
				DownloadUrl = downloadUrl,
				ReleaseNotes = releaseNotes
			};
		}
		catch
		{
			return new ReleaseCheckInfo
			{
				CheckedOk = false
			};
		}
	}

	private static string ExtractPreferredAssetUrl(Dictionary<string, object> rel)
	{
		if (!rel.TryGetValue("assets", out var value) || !(value is List<object> list))
		{
			return null;
		}
		string text = null;
		foreach (object item in list)
		{
			if (!(item is Dictionary<string, object> obj))
			{
				continue;
			}
			string text2 = JsonLite.GetString(obj, "name", "") ?? "";
			string text3 = JsonLite.GetString(obj, "browser_download_url", "") ?? "";
			if (AppConfig.ValidHttpsUrl(text3) && text2.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
			{
				if (text2.IndexOf("Windows", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("RahVPN", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return text3;
				}
				if (text == null)
				{
					text = text3;
				}
			}
		}
		return text;
	}

	internal static ReleaseCheckInfo ParseReleasesHtml(string html, string finalUrl, string fallbackUrl)
	{
		string text = CleanCandidateVersion(ExtractTagFromUrl(finalUrl));
		string downloadUrl = (AppConfig.ValidHttpsUrl(finalUrl) ? finalUrl : fallbackUrl);
		foreach (Match item in Regex.Matches(html ?? "", "/releases/tag/([^\"'<>?#\\s/]+)", RegexOptions.IgnoreCase))
		{
			string text2 = CleanCandidateVersion(Uri.UnescapeDataString(item.Groups[1].Value));
			if (!string.IsNullOrEmpty(text2) && (string.IsNullOrEmpty(text) || CompareVersions(text2, text) > 0))
			{
				text = text2;
				if (Uri.TryCreate(fallbackUrl, UriKind.Absolute, out Uri result) && Uri.TryCreate(result, "/releases/tag/" + item.Groups[1].Value, out Uri result2))
				{
					downloadUrl = result2.ToString();
				}
			}
		}
		bool flag = (html ?? "").IndexOf("releases", StringComparison.OrdinalIgnoreCase) >= 0;
		return new ReleaseCheckInfo
		{
			CheckedOk = (!string.IsNullOrEmpty(text) || flag),
			LatestVersion = (text ?? ""),
			DownloadUrl = downloadUrl
		};
	}

	private static string ExtractTagFromUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return "";
		}
		Match match = Regex.Match(url, "/releases/tag/([^\"'<>?#\\s/]+)", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return "";
		}
		return Uri.UnescapeDataString(match.Groups[1].Value);
	}

	private static string CleanCandidateVersion(string rawTag)
	{
		string text = (rawTag ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		Match match = Regex.Match(text, "v?(\\d+\\.\\d+(?:\\.\\d+)?(?:-[0-9A-Za-z.-]+)?)", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value;
	}

	private static string TruncateNote(string text)
	{
		string text2 = Regex.Replace(text ?? "", "[\\r\\n\\t ]+", " ").Trim();
		if (text2.Length > 140)
		{
			return text2.Substring(0, 139) + "…";
		}
		return text2;
	}

	internal RemoteManifestResult EvaluateManifest(Dictionary<string, object> root, string currentVersion = "0.8.0-beta")
	{
		RemoteManifestResult remoteManifestResult = new RemoteManifestResult
		{
			FetchedOk = true,
			ConfigsFetchedOk = true,
			LatestVersion = JsonLite.GetString(root, "latestVersion", currentVersion),
			MinSupportedVersion = JsonLite.GetString(root, "minSupportedVersion", ""),
			DownloadUrl = JsonLite.GetString(root, "downloadUrl", ""),
			Changelog = JsonLite.GetString(root, "changelog", ""),
			WorkerUrl = JsonLite.GetString(root, "workerUrl", "")
		};
		if (AppConfig.ValidHttpsUrl(remoteManifestResult.WorkerUrl))
		{
			config.UpdateWorkerUrlFromRemote(remoteManifestResult.WorkerUrl);
		}
		remoteManifestResult.UpdateAvailable = CompareVersions(remoteManifestResult.LatestVersion, currentVersion) > 0;
		bool @bool = JsonLite.GetBool(root, "deprecated");
		List<string> stringList = JsonLite.GetStringList(root, "deprecatedVersions");
		bool flag = !string.IsNullOrWhiteSpace(remoteManifestResult.MinSupportedVersion) && CompareVersions(currentVersion, remoteManifestResult.MinSupportedVersion) < 0;
		bool flag2 = stringList.Any((string v) => string.Equals(v.TrimStart('v', 'V'), currentVersion.TrimStart('v', 'V'), StringComparison.OrdinalIgnoreCase));
		remoteManifestResult.IsDeprecated = @bool || flag || flag2;
		remoteManifestResult.DisconnectOnDeprecate = JsonLite.GetBool(root, "disconnectOnDeprecate", fallback: true);
		remoteManifestResult.DeprecatedMessage = JsonLite.GetString(root, "deprecatedMessage", "این نسخه از «راه» منسوخ شده است؛ لطفا\u064b نسخه\u0654 جدید را از بخش ریلیس\u200cهای گیت\u200cهاب دریافت کنید.");
		string downloadUrl = (AppConfig.ValidHttpsUrl(remoteManifestResult.DownloadUrl) ? remoteManifestResult.DownloadUrl : config.GitHubReleasesUrl);
		config.SetDeprecationState(remoteManifestResult.IsDeprecated, remoteManifestResult.IsDeprecated ? remoteManifestResult.DeprecatedMessage : "", downloadUrl);
		if (root.TryGetValue("announcement", out var value) && value is Dictionary<string, object> obj)
		{
			string text = JsonLite.GetString(obj, "message", "")?.Trim() ?? "";
			if (text.Length > 0)
			{
				remoteManifestResult.Announcement = new RemoteAnnouncement
				{
					Id = JsonLite.GetString(obj, "id", text),
					Title = JsonLite.GetString(obj, "title", "اعلان راه"),
					Message = text,
					Level = JsonLite.GetString(obj, "level", "info"),
					ShowPopup = JsonLite.GetBool(obj, "showPopup"),
					Url = JsonLite.GetString(obj, "url", "")
				};
			}
		}
		if (root.TryGetValue("command", out var value2) && value2 is Dictionary<string, object> obj2)
		{
			string text2 = JsonLite.GetString(obj2, "id", "")?.Trim() ?? "";
			string text3 = JsonLite.GetString(obj2, "action", "")?.Trim().ToLowerInvariant() ?? "";
			if (text2.Length > 0 && text3.Length > 0)
			{
				remoteManifestResult.Command = new RemoteCommandDirective
				{
					Id = text2,
					Action = text3,
					Message = JsonLite.GetString(obj2, "message", ""),
					ProtocolMode = JsonLite.GetString(obj2, "protocolMode", "")
				};
			}
		}
		List<Nat64Gateway> list = new List<Nat64Gateway>();
		foreach (string @string in JsonLite.GetStringList(root, "extraNat64Gateways"))
		{
			try
			{
				Nat64Gateway nat64Gateway = Nat64Gateway.Parse(@string);
				if (!nat64Gateway.Regional)
				{
					list.Add(nat64Gateway);
				}
			}
			catch
			{
			}
		}
		remoteManifestResult.ExtraNat64Gateways = list.ToArray();
		remoteManifestResult.ExtraIranDirectHosts = JsonLite.GetStringList(root, "extraIranDirectHosts").ToArray();
		remoteManifestResult.ExtraIranDirectCidrs = JsonLite.GetStringList(root, "extraIranDirectCidrs").ToArray();
		return remoteManifestResult;
	}

	internal static int CompareVersions(string a, string b)
	{
		(int, int, int, bool, string) tuple = ParseSemVer(a);
		(int, int, int, bool, string) tuple2 = ParseSemVer(b);
		int num = tuple.Item1.CompareTo(tuple2.Item1);
		if (num != 0)
		{
			return num;
		}
		num = tuple.Item2.CompareTo(tuple2.Item2);
		if (num != 0)
		{
			return num;
		}
		num = tuple.Item3.CompareTo(tuple2.Item3);
		if (num != 0)
		{
			return num;
		}
		if (!tuple.Item4 && tuple2.Item4)
		{
			return 1;
		}
		if (tuple.Item4 && !tuple2.Item4)
		{
			return -1;
		}
		if (!tuple.Item4 && !tuple2.Item4)
		{
			return 0;
		}
		return ComparePreRelease(tuple.Item5, tuple2.Item5);
	}

	private static int ComparePreRelease(string preA, string preB)
	{
		string[] array = preA.Split(new char[1] { '.' });
		string[] array2 = preB.Split(new char[1] { '.' });
		int num = Math.Min(array.Length, array2.Length);
		for (int i = 0; i < num; i++)
		{
			int result;
			bool num2 = int.TryParse(array[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
			int result2;
			bool flag = int.TryParse(array2[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2);
			int num3 = ((!(num2 && flag)) ? string.Compare(array[i], array2[i], StringComparison.OrdinalIgnoreCase) : result.CompareTo(result2));
			if (num3 != 0)
			{
				return num3;
			}
		}
		return array.Length.CompareTo(array2.Length);
	}

	private static (int Major, int Minor, int Patch, bool IsPre, string Pre) ParseSemVer(string raw)
	{
		string text = (raw ?? "").Trim().TrimStart('v', 'V');
		string text2 = "";
		int num = text.IndexOf('+');
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		int num2 = text.IndexOf('-');
		if (num2 >= 0)
		{
			text2 = text.Substring(num2 + 1);
			text = text.Substring(0, num2);
		}
		string[] array = text.Split(new char[1] { '.' });
		int result;
		int item = ((array.Length != 0 && int.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0);
		int result2;
		int item2 = ((array.Length > 1 && int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2)) ? result2 : 0);
		int result3;
		int item3 = ((array.Length > 2 && int.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out result3)) ? result3 : 0);
		return (Major: item, Minor: item2, Patch: item3, IsPre: text2.Length > 0, Pre: text2);
	}
}
