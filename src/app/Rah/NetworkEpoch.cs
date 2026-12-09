using System;
using System.Net.NetworkInformation;

namespace Rah;

internal sealed class NetworkEpoch
{
	private readonly Func<string> snapshot;

	private readonly object sync = new object();

	private string previous;

	private int version;

	private static bool Has(string value, string token)
	{
		return value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	internal static bool BaseAdapter(OperationalStatus status, NetworkInterfaceType type, string name, string description)
	{
		if (status == OperationalStatus.Up && type != NetworkInterfaceType.Tunnel && type != NetworkInterfaceType.Loopback && !string.Equals(name, "RahVpnBeta", StringComparison.OrdinalIgnoreCase) && !Has(name, "WARP") && !Has(description, "WARP") && !Has(description, "Cloudflare") && !Has(description, "Wintun"))
		{
			return !Has(description, "WireGuard Tunnel");
		}
		return false;
	}

	internal NetworkEpoch(Func<string> snapshot)
	{
		this.snapshot = snapshot;
	}

	internal int Read(out bool available)
	{
		lock (sync)
		{
			string text = snapshot() ?? "";
			
			if (text != previous)
			{
				System.Diagnostics.Debug.WriteLine($"[NetworkEpoch] Network signature changed:");
				System.Diagnostics.Debug.WriteLine($"  Previous (v{version}): {(string.IsNullOrEmpty(previous) ? "(empty)" : previous)}");
				System.Diagnostics.Debug.WriteLine($"  Current (v{version + 1}): {(string.IsNullOrEmpty(text) ? "(empty)" : text)}");
				
				previous = text;
				version++;
			}
			
			available = text.Length != 0;
			return version;
		}
	}

	internal int Read()
	{
		bool available;
		return Read(out available);
	}

	internal bool IsCurrent(int start)
	{
		bool available;
		int num = Read(out available);
		
		System.Diagnostics.Debug.WriteLine($"[NetworkEpoch] IsCurrent check:");
		System.Diagnostics.Debug.WriteLine($"  Start version: {start}");
		System.Diagnostics.Debug.WriteLine($"  Current version: {num}");
		System.Diagnostics.Debug.WriteLine($"  Available: {available}");
		
		if (available)
		{
			bool result = num == start;
			System.Diagnostics.Debug.WriteLine($"  Result: {result}");
			return result;
		}
		
		System.Diagnostics.Debug.WriteLine($"  Result: false (network not available)");
		return false;
	}
}
