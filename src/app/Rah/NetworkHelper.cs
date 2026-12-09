using System;
using System.Linq;
using System.Net.NetworkInformation;

namespace Rah;

/// <summary>
/// Helper برای عملیات شبکه (جایگزین WindowsWarp static methods)
/// </summary>
internal static class NetworkHelper
{
	/// <summary>
	/// بررسی اینکه آیا شبکه آنلاین است
	/// </summary>
	internal static bool IsNetworkOnline()
	{
		try
		{
			return NetworkInterface.GetIsNetworkAvailable();
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// دریافت امضای شبکه‌های پایه (برای NetworkEpoch)
	/// جایگزین WindowsWarp.Underlay()
	/// </summary>
	internal static string GetUnderlaySignature()
	{
		try
		{
			System.Diagnostics.Debug.WriteLine($"[NetworkHelper] GetUnderlaySignature called");
			
			var allInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			System.Diagnostics.Debug.WriteLine($"[NetworkHelper] Total interfaces found: {allInterfaces.Length}");
			
			foreach (var nic in allInterfaces)
			{
				bool isBase = NetworkEpoch.BaseAdapter(
					nic.OperationalStatus, 
					nic.NetworkInterfaceType, 
					nic.Name, 
					nic.Description);
					
				System.Diagnostics.Debug.WriteLine($"  [{(isBase ? "BASE" : "SKIP")}] {nic.Name}");
				System.Diagnostics.Debug.WriteLine($"         Type: {nic.NetworkInterfaceType}, Status: {nic.OperationalStatus}");
				System.Diagnostics.Debug.WriteLine($"         Description: {nic.Description}");
			}
			
			var baseInterfaces = allInterfaces
				.Where(n => NetworkEpoch.BaseAdapter(
					n.OperationalStatus, 
					n.NetworkInterfaceType, 
					n.Name, 
					n.Description))
				.OrderBy(n => n.Id)
				.ToList();
				
			System.Diagnostics.Debug.WriteLine($"[NetworkHelper] Base interfaces selected: {baseInterfaces.Count}");

			string signature = string.Join(";", baseInterfaces.Select(n =>
			{
				var props = n.GetIPProperties();
				
				string addresses = string.Join(",",
					props.UnicastAddresses
						.Select(a => a.Address.ToString())
						.OrderBy(s => s));
				
				string gateways = string.Join(",",
					props.GatewayAddresses
						.Select(a => a.Address.ToString())
						.OrderBy(s => s));
				
				return $"{n.Id}:{addresses}:{gateways}";
			}));
			
			System.Diagnostics.Debug.WriteLine($"[NetworkHelper] Generated signature: {(string.IsNullOrEmpty(signature) ? "(empty)" : signature)}");
			return signature;
		}
		catch (NetworkInformationException ex)
		{
			System.Diagnostics.Debug.WriteLine($"[NetworkHelper] GetUnderlaySignature exception: {ex.Message}");
			return "";
		}
	}
}
