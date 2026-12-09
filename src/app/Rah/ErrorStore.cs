using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Rah;

internal sealed class ErrorStore
{
	private const int MaxPendingEntries = 256;

	private const long MaxHistoryBytes = 1048576L;

	private readonly object sync = new object();

	private readonly string errorsDir;

	private readonly string pendingPath;

	private readonly string historyPath;

	internal string DirectoryPath => errorsDir;

	internal int PendingDistinctCount
	{
		get
		{
			lock (sync)
			{
				return LoadPendingLocked().Count;
			}
		}
	}

	internal long PendingTotalOccurrences
	{
		get
		{
			lock (sync)
			{
				return LoadPendingLocked().Sum((PendingErrorEntry x) => x.Count);
			}
		}
	}

	internal ErrorStore(string errorsDir)
	{
		this.errorsDir = errorsDir;
		pendingPath = Path.Combine(errorsDir, "pending-errors.json");
		historyPath = Path.Combine(errorsDir, "errors-history.jsonl");
	}

	internal static string NormalizeMessage(string message)
	{
		string input = (message ?? "").Trim();
		input = Regex.Replace(input, "^\\[RAH-E[0-9]{4}\\]\\s*", "");
		input = Regex.Replace(input, "[\\r\\n\\t ]+", " ").Trim();
		if (input.Length > 320)
		{
			input = input.Substring(0, 320);
		}
		return input;
	}

	internal static string ComputeFingerprint(string code, string operation, string protocol, string normalizedMessage, string version)
	{
		string s = string.Join("|", (code ?? "RAH-E5099").Trim(), (operation ?? "General").Trim(), (protocol ?? "None").Trim(), NormalizeMessage(normalizedMessage), (version ?? "0.8.0-beta").Trim());
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append(array[i].ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	internal PendingErrorEntry Record(Notice notice, string operation, string protocol, string version = "0.8.0-beta")
	{
		if (notice == null)
		{
			return null;
		}
		return Record(notice.Code, notice.RawMessage, operation, protocol, version);
	}

	internal PendingErrorEntry Record(string code, string message, string operation, string protocol, string version = "0.8.0-beta")
	{
		string code2 = (ErrorCode.IsKnown(code) ? code : "RAH-E5099");
		string text = (string.IsNullOrWhiteSpace(operation) ? "General" : operation.Trim());
		string text2 = (string.IsNullOrWhiteSpace(protocol) ? "None" : protocol.Trim());
		string text3 = NormalizeMessage(message);
		string version2 = (string.IsNullOrWhiteSpace(version) ? "0.8.0-beta" : version.Trim());
		string fp = ComputeFingerprint(code2, text, text2, text3, version2);
		long num = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (sync)
		{
			Directory.CreateDirectory(errorsDir);
			AppendHistoryLocked(num, code2, text, text2, text3, version2, fp);
			List<PendingErrorEntry> list = LoadPendingLocked();
			PendingErrorEntry pendingErrorEntry = list.FirstOrDefault((PendingErrorEntry x) => x.Fingerprint == fp);
			if (pendingErrorEntry != null)
			{
				pendingErrorEntry.Count++;
				if (num > pendingErrorEntry.LastSeenUnix)
				{
					pendingErrorEntry.LastSeenUnix = num;
				}
			}
			else
			{
				if (list.Count >= 256)
				{
					PendingErrorEntry item = list.OrderBy((PendingErrorEntry x) => x.LastSeenUnix).First();
					list.Remove(item);
				}
				pendingErrorEntry = new PendingErrorEntry
				{
					Fingerprint = fp,
					Code = code2,
					Operation = text,
					Protocol = text2,
					Message = text3,
					Version = version2,
					Count = 1L,
					FirstSeenUnix = num,
					LastSeenUnix = num
				};
				list.Add(pendingErrorEntry);
			}
			SavePendingLocked(list);
			return new PendingErrorEntry
			{
				Fingerprint = pendingErrorEntry.Fingerprint,
				Code = pendingErrorEntry.Code,
				Operation = pendingErrorEntry.Operation,
				Protocol = pendingErrorEntry.Protocol,
				Message = pendingErrorEntry.Message,
				Version = pendingErrorEntry.Version,
				Count = pendingErrorEntry.Count,
				FirstSeenUnix = pendingErrorEntry.FirstSeenUnix,
				LastSeenUnix = pendingErrorEntry.LastSeenUnix
			};
		}
	}

	internal PendingErrorEntry[] SnapshotPending()
	{
		lock (sync)
		{
			return (from x in LoadPendingLocked()
				select new PendingErrorEntry
				{
					Fingerprint = x.Fingerprint,
					Code = x.Code,
					Operation = x.Operation,
					Protocol = x.Protocol,
					Message = x.Message,
					Version = x.Version,
					Count = x.Count,
					FirstSeenUnix = x.FirstSeenUnix,
					LastSeenUnix = x.LastSeenUnix
				}).ToArray();
		}
	}

	internal void AcknowledgeSent(IEnumerable<PendingErrorEntry> sentBatch)
	{
		if (sentBatch == null)
		{
			return;
		}
		lock (sync)
		{
			List<PendingErrorEntry> list = LoadPendingLocked();
			bool flag = false;
			foreach (PendingErrorEntry sent in sentBatch)
			{
				PendingErrorEntry pendingErrorEntry = list.FirstOrDefault((PendingErrorEntry x) => x.Fingerprint == sent.Fingerprint);
				if (pendingErrorEntry != null)
				{
					pendingErrorEntry.Count -= sent.Count;
					if (pendingErrorEntry.Count <= 0)
					{
						list.Remove(pendingErrorEntry);
					}
					flag = true;
				}
			}
			if (flag)
			{
				SavePendingLocked(list);
			}
		}
	}

	private void AppendHistoryLocked(long unixSeconds, string code, string op, string proto, string message, string version, string fp)
	{
		try
		{
			if (File.Exists(historyPath) && new FileInfo(historyPath).Length > 1048576)
			{
				string text = Path.Combine(errorsDir, "errors-history.prev.jsonl");
				if (File.Exists(text))
				{
					File.Delete(text);
				}
				File.Move(historyPath, text);
			}
			Dictionary<string, object> value = new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["ts"] = unixSeconds,
				["code"] = code,
				["operation"] = op,
				["protocol"] = proto,
				["message"] = message,
				["version"] = version,
				["fingerprint"] = fp
			};
			using FileStream stream = new FileStream(historyPath, FileMode.Append, FileAccess.Write, FileShare.Read);
			using StreamWriter streamWriter = new StreamWriter(stream, AtomicFile.Utf8NoBom);
			streamWriter.WriteLine(JsonLite.Stringify(value));
		}
		catch
		{
		}
	}

	private List<PendingErrorEntry> LoadPendingLocked()
	{
		List<PendingErrorEntry> list = new List<PendingErrorEntry>();
		try
		{
			if (!File.Exists(pendingPath))
			{
				return list;
			}
			if (new FileInfo(pendingPath).Length > 1048576)
			{
				return list;
			}
			if (JsonLite.ParseObject(File.ReadAllText(pendingPath, AtomicFile.Utf8NoBom)).TryGetValue("items", out var value) && value is List<object> list2)
			{
				foreach (object item in list2)
				{
					if (item is Dictionary<string, object> obj)
					{
						string @string = JsonLite.GetString(obj, "code", "RAH-E5099");
						string string2 = JsonLite.GetString(obj, "operation", "General");
						string string3 = JsonLite.GetString(obj, "protocol", "None");
						string text = NormalizeMessage(JsonLite.GetString(obj, "message", ""));
						string string4 = JsonLite.GetString(obj, "version", "0.8.0-beta");
						long count = Math.Max(1L, JsonLite.GetLong(obj, "count", 1L));
						long @long = JsonLite.GetLong(obj, "firstSeen", 0L);
						long long2 = JsonLite.GetLong(obj, "lastSeen", @long);
						string fingerprint = ComputeFingerprint(@string, string2, string3, text, string4);
						list.Add(new PendingErrorEntry
						{
							Fingerprint = fingerprint,
							Code = (ErrorCode.IsKnown(@string) ? @string : "RAH-E5099"),
							Operation = string2,
							Protocol = string3,
							Message = text,
							Version = string4,
							Count = count,
							FirstSeenUnix = @long,
							LastSeenUnix = long2
						});
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private void SavePendingLocked(List<PendingErrorEntry> list)
	{
		try
		{
			List<object> value = ((IEnumerable<PendingErrorEntry>)list).Select((Func<PendingErrorEntry, object>)((PendingErrorEntry x) => new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["fingerprint"] = x.Fingerprint,
				["code"] = x.Code,
				["operation"] = x.Operation,
				["protocol"] = x.Protocol,
				["message"] = x.Message,
				["version"] = x.Version,
				["count"] = x.Count,
				["firstSeen"] = x.FirstSeenUnix,
				["lastSeen"] = x.LastSeenUnix
			})).ToList();
			Dictionary<string, object> value2 = new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["schema"] = 1,
				["items"] = value
			};
			AtomicFile.WriteAllText(pendingPath, JsonLite.Stringify(value2));
		}
		catch
		{
		}
	}
}
