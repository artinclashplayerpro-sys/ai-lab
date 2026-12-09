using System.Net;

namespace Rah;

internal interface IWarpIO
{
	long ElapsedMs { get; }

	Reply Call(string args);

	void Guard();

	void Pause();

	bool HasBaseV6();

	IPAddress[] Discover();

	WarpSample Sample();

	Reply PollStatus(int remainingMs);

	void DelayPoll(int milliseconds);
}
