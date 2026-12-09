using System.Collections.Generic;
using System.Linq;

namespace Rah;

internal sealed class NetworkProtocolMemory
{
	private static readonly ConnectionMethod[] BaselineOrder = new ConnectionMethod[3]
	{
		ConnectionMethod.ForeignNat64,
		ConnectionMethod.WireGuard,
		ConnectionMethod.Masque
	};

	private readonly object sync = new object();

	private readonly Dictionary<ConnectionMethod, int> successes = new Dictionary<ConnectionMethod, int>();

	private int trackedEpoch = -1;

	private ConnectionMethod? preferred;

	internal NetworkProtocolMemory(int initialEpoch = 0)
	{
		ResetLocked(initialEpoch);
	}

	internal bool SyncEpoch(int epoch)
	{
		lock (sync)
		{
			if (trackedEpoch == epoch)
			{
				return false;
			}
			ResetLocked(epoch);
			return true;
		}
	}

	internal void Reset(int epoch)
	{
		lock (sync)
		{
			ResetLocked(epoch);
		}
	}

	internal ConnectionMethod? GetPreferred(int epoch)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			return preferred;
		}
	}

	internal int GetSuccessCount(int epoch, ConnectionMethod method)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			int value;
			return successes.TryGetValue(method, out value) ? value : 0;
		}
	}

	internal int GetTotalSuccesses(int epoch)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			return successes.Values.Sum();
		}
	}

	internal void RecordSuccess(int epoch, ConnectionMethod method)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			successes[method] = (successes.TryGetValue(method, out var value) ? value : 0) + 1;
			RecomputePreferredLocked();
		}
	}

	internal ConnectionMethod[] GetAttemptOrder(int epoch)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			if (!preferred.HasValue)
			{
				return (ConnectionMethod[])BaselineOrder.Clone();
			}
			List<ConnectionMethod> list = new List<ConnectionMethod>(3) { preferred.Value };
			ConnectionMethod[] baselineOrder = BaselineOrder;
			foreach (ConnectionMethod connectionMethod in baselineOrder)
			{
				if (connectionMethod != preferred.Value)
				{
					list.Add(connectionMethod);
				}
			}
			return list.ToArray();
		}
	}

	internal string DescribeOrder(int epoch)
	{
		lock (sync)
		{
			if (trackedEpoch != epoch)
			{
				ResetLocked(epoch);
			}
			ConnectionMethod[] attemptOrder = GetAttemptOrder(epoch);
			string text = string.Join(" ← ", attemptOrder.Select((ConnectionMethod m) => m.DisplayName()));
			if (preferred.HasValue)
			{
				int num = successes.Values.Sum();
				int num2 = successes[preferred.Value];
				return "پیش\u200cفرض یادگرفته\u200cشده در این شبکه (" + num2 + " از " + num + " اتصال موفق): " + text;
			}
			return "ترتیب پیش\u200cفرض این شبکه: " + text;
		}
	}

	private void ResetLocked(int epoch)
	{
		trackedEpoch = epoch;
		preferred = null;
		successes.Clear();
		ConnectionMethod[] baselineOrder = BaselineOrder;
		foreach (ConnectionMethod key in baselineOrder)
		{
			successes[key] = 0;
		}
	}

	private void RecomputePreferredLocked()
	{
		if (successes.Values.Sum() < 2)
		{
			preferred = null;
			return;
		}
		int num = -1;
		int num2 = -1;
		ConnectionMethod value = ConnectionMethod.ForeignNat64;
		ConnectionMethod[] baselineOrder = BaselineOrder;
		foreach (ConnectionMethod connectionMethod in baselineOrder)
		{
			int num3 = successes[connectionMethod];
			if (num3 > num)
			{
				num2 = num;
				num = num3;
				value = connectionMethod;
			}
			else if (num3 > num2)
			{
				num2 = num3;
			}
		}
		if (num > num2 && num >= 2)
		{
			preferred = value;
		}
	}
}
