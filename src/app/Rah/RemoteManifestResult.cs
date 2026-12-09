using System;

namespace Rah;

internal sealed class RemoteManifestResult
{
	internal bool FetchedOk;

	internal bool ConfigsFetchedOk;

	internal bool ReleasesCheckedOk;

	internal string LatestVersion;

	internal string MinSupportedVersion;

	internal bool UpdateAvailable;

	internal string DownloadUrl;

	internal string Changelog;

	internal bool IsDeprecated;

	internal bool DisconnectOnDeprecate;

	internal string DeprecatedMessage;

	internal string WorkerUrl;

	internal RemoteAnnouncement Announcement;

	internal RemoteCommandDirective Command;

	internal Nat64Gateway[] ExtraNat64Gateways = Array.Empty<Nat64Gateway>();

	internal string[] ExtraIranDirectHosts = Array.Empty<string>();

	internal string[] ExtraIranDirectCidrs = Array.Empty<string>();
}
