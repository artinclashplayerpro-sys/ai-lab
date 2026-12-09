using System;
using System.Net;

namespace Rah;

internal sealed class TunnelDnsResult
{
	internal IPAddress[] Addresses { get; }

	internal string Resolver { get; }

	internal bool UsedFallback => Resolver == "8.8.8.8";

	internal TunnelDnsResult(IPAddress[] addresses, string resolver)
	{
		Addresses = addresses ?? Array.Empty<IPAddress>();
		Resolver = resolver ?? "1.1.1.1";
	}
}
