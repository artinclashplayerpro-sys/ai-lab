using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

internal static class StatusPoll
{
	internal static void Delay(int ms, CancellationToken token)
	{
		if (token.WaitHandle.WaitOne(ms))
		{
			token.ThrowIfCancellationRequested();
		}
	}

	internal static bool Wait(Process process, Task[] streams, Func<long> remaining, CancellationToken token)
	{
		try
		{
			long num;
			do
			{
				token.ThrowIfCancellationRequested();
				num = remaining();
				if (num <= 0)
				{
					return false;
				}
			}
			while (!process.WaitForExit((int)Math.Min(num, 100L)));
			token.ThrowIfCancellationRequested();
			return Task.WaitAll(streams, (int)Math.Max(0L, remaining()), token);
		}
		finally
		{
			if (!process.HasExited)
			{
				try
				{
					process.Kill();
				}
				catch (InvalidOperationException)
				{
				}
			}
		}
	}
}
