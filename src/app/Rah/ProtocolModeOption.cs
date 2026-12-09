namespace Rah;

internal sealed class ProtocolModeOption
{
	internal ProtocolMode Mode { get; }

	internal ProtocolModeOption(ProtocolMode mode)
	{
		Mode = mode;
	}

	public override string ToString()
	{
		return Mode.DisplayTitle();
	}
}
