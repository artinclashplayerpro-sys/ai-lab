using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

internal sealed class WorkerTelemetryClient
{
	private readonly AppConfig config;

	private readonly ErrorStore errorStore;

	private readonly TunnelHttpClient http;

	private int flushing;

	internal WorkerTelemetryClient(AppConfig config, ErrorStore errorStore, TunnelHttpClient http)
	{
		this.config = config;
		this.errorStore = errorStore;
		this.http = http;
	}

	internal void TriggerFlushErrorsBackground()
	{
		FlushErrorsAsync();
	}

	internal async Task<bool> FlushErrorsAsync()
	{
		string workerUrl = config.WorkerUrl;
		if (!AppConfig.ValidHttpsUrl(workerUrl))
		{
			return false;
		}
		if (Interlocked.CompareExchange(ref flushing, 1, 0) != 0)
		{
			return false;
		}
		try
		{
			PendingErrorEntry[] batch = errorStore.SnapshotPending();
			if (batch.Length == 0)
			{
				return true;
			}
			List<object> value = ((IEnumerable<PendingErrorEntry>)batch).Select((Func<PendingErrorEntry, object>)((PendingErrorEntry e) => new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["fingerprint"] = e.Fingerprint,
				["code"] = e.Code,
				["operation"] = e.Operation,
				["protocol"] = e.Protocol,
				["message"] = e.Message,
				["version"] = e.Version,
				["count"] = e.Count,
				["firstSeen"] = e.FirstSeenUnix,
				["lastSeen"] = e.LastSeenUnix
			})).ToList();
			Dictionary<string, object> value2 = new Dictionary<string, object>(StringComparer.Ordinal)
			{
				["clientId"] = config.GetOrCreateClientId(),
				["version"] = "0.7.2-beta",
				["sentAt"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
				["errors"] = value
			};
			HttpReply httpReply = await http.PostJsonAsync(workerUrl.TrimEnd(new char[1] { '/' }) + "/api/v1/errors", JsonLite.Stringify(value2), 8000, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false);
			if (!httpReply.IsSuccess)
			{
				return false;
			}
			try
			{
				if (!JsonLite.GetBool(JsonLite.ParseObject(httpReply.Body), "ok"))
				{
					return false;
				}
			}
			catch
			{
				return false;
			}
			errorStore.AcknowledgeSent(batch);
			return true;
		}
		catch
		{
			return false;
		}
		finally
		{
			Interlocked.Exchange(ref flushing, 0);
		}
	}

	internal async Task<bool> SendHeartbeatAsync(string state, string protocol = null, string activeDns = null, int timeoutMs = 7000)
	{
		string workerUrl = config.WorkerUrl;
		if (!AppConfig.ValidHttpsUrl(workerUrl))
		{
			return false;
		}
		string value = ((state == "connected" || state == "offline") ? state : "online");
		Dictionary<string, object> value2 = new Dictionary<string, object>(StringComparer.Ordinal)
		{
			["clientId"] = config.GetOrCreateClientId(),
			["state"] = value,
			["protocol"] = protocol ?? "",
			["dns"] = activeDns ?? "",
			["version"] = "0.7.2-beta",
			["sentAt"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
		};
		try
		{
			return (await http.PostJsonAsync(workerUrl.TrimEnd(new char[1] { '/' }) + "/api/v1/heartbeat", JsonLite.Stringify(value2), timeoutMs, allowDirectWhenTunnelUp: true).ConfigureAwait(continueOnCapturedContext: false)).IsSuccess;
		}
		catch
		{
			return false;
		}
	}
}
