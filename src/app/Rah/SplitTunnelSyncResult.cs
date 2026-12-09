namespace Rah;

internal sealed class SplitTunnelSyncResult
{
	internal bool Attempted { get; set; }

	internal int ActiveExcludeHosts { get; set; }

	internal int ActiveExcludeIps { get; set; }

	internal int AddedRules { get; set; }

	internal int RemovedRules { get; set; }

	internal int FailedCommands { get; set; }

	internal int LiveProcessEndpoints { get; set; }

	internal bool BlanketIranTldActive { get; set; }

	internal string WarningMessage { get; set; }

	internal string DescribeShort()
	{
		string text = (BlanketIranTldActive ? "دامنه\u0654 .ir مستقیم" : "مسیریابی سفارشی");
		return text + " (" + ActiveExcludeHosts + " دامنه، " + ActiveExcludeIps + " آی\u200cپی/بازه خارج از تونل)";
	}
}
