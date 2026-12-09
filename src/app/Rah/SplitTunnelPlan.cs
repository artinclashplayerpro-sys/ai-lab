using System;

namespace Rah;

internal sealed class SplitTunnelPlan
{
	internal string[] ExcludeHosts { get; set; } = Array.Empty<string>();

	internal string[] ExcludeIps { get; set; } = Array.Empty<string>();

	internal string[] ForceTunnelHosts { get; set; } = Array.Empty<string>();

	internal string[] ForceTunnelIps { get; set; } = Array.Empty<string>();

	internal bool BlanketIranTldEnabled { get; set; }

	internal int LiveProcessEndpointsAdded { get; set; }

	internal bool UsedAppRules { get; set; }
}
