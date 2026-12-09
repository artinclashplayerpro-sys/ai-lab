namespace Rah;

internal sealed class PendingErrorEntry
{
	internal string Fingerprint;

	internal string Code;

	internal string Operation;

	internal string Protocol;

	internal string Message;

	internal string Version;

	internal long Count;

	internal long FirstSeenUnix;

	internal long LastSeenUnix;
}
