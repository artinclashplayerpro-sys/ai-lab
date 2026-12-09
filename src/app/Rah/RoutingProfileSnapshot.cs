using System;

namespace Rah;

internal sealed class RoutingProfileSnapshot
{
	internal bool SmartIranDirect { get; set; } = true;

	internal string[] DirectSites { get; set; } = Array.Empty<string>();

	internal string[] TunnelSites { get; set; } = Array.Empty<string>();

	internal string[] DirectApps { get; set; } = Array.Empty<string>();

	internal string[] TunnelApps { get; set; } = Array.Empty<string>();
}
