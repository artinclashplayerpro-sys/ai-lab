using System;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

internal static class WarpTrace
{
	private const string Host = "www.cloudflare.com";

	internal static IPAddress[] PreTunnelAddresses(string host)
	{
		Task<IPAddress[]> hostAddressesAsync = Dns.GetHostAddressesAsync(host);
		try
		{
			if (hostAddressesAsync.Wait(4000))
			{
				return hostAddressesAsync.Result;
			}
		}
		catch (AggregateException)
		{
		}
		return Array.Empty<IPAddress>();
	}

	internal static bool PublicIp(IPAddress ip)
	{
		if (ip == null || IPAddress.IsLoopback(ip))
		{
			return false;
		}
		byte[] addressBytes = ip.GetAddressBytes();
		if (addressBytes.Length == 16)
		{
			return Nat64Gateway.GlobalV6(ip);
		}
		if (addressBytes[0] != 0 && addressBytes[0] != 10 && addressBytes[0] < 224 && (addressBytes[0] != 100 || addressBytes[1] < 64 || addressBytes[1] > 127) && (addressBytes[0] != 169 || addressBytes[1] != 254) && (addressBytes[0] != 172 || addressBytes[1] < 16 || addressBytes[1] > 31) && (addressBytes[0] != 192 || (addressBytes[1] != 168 && addressBytes[1] != 0)) && (addressBytes[0] != 198 || (addressBytes[1] != 18 && addressBytes[1] != 19 && (addressBytes[1] != 51 || addressBytes[2] != 100))))
		{
			if (addressBytes[0] == 203 && addressBytes[1] == 0)
			{
				return addressBytes[2] != 113;
			}
			return true;
		}
		return false;
	}

	private static WarpExit Check(IPAddress ip, IPAddress tunnelLocalIpv4)
	{
		try
		{
			using Socket socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
			if (ip.AddressFamily == AddressFamily.InterNetwork && tunnelLocalIpv4 != null)
			{
				socket.Bind(new IPEndPoint(tunnelLocalIpv4, 0));
			}
			using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource(6500);
			using (cancellationTokenSource.Token.Register(socket.Dispose))
			{
				socket.Connect(new IPEndPoint(ip, 443));
				using NetworkStream innerStream = new NetworkStream(socket, ownsSocket: false);
				using SslStream sslStream = new SslStream(innerStream, leaveInnerStreamOpen: false);
				TunnelDns.AuthenticateTlsWithFallback(sslStream, "www.cloudflare.com");
				byte[] bytes = Encoding.ASCII.GetBytes("GET /cdn-cgi/trace HTTP/1.0\r\nHost: www.cloudflare.com\r\nAccept-Encoding: identity\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n");
				sslStream.Write(bytes, 0, bytes.Length);
				byte[] array = new byte[16385];
				int i;
				int num;
				for (i = 0; i < array.Length; i += num)
				{
					num = sslStream.Read(array, i, array.Length - i);
					if (num == 0)
					{
						break;
					}
				}
				return (i < array.Length) ? Parse(Encoding.ASCII.GetString(array, 0, i), ip.AddressFamily) : null;
			}
		}
		catch
		{
			return null;
		}
	}

	internal static WarpExit Parse(string http, AddressFamily family)
	{
		if (http == null)
		{
			return null;
		}
		int num = http.IndexOf("\r\n\r\n", StringComparison.Ordinal);
		if (num < 0)
		{
			return null;
		}
		string[] array = http.Substring(0, num).Split(new string[1] { "\r\n" }, StringSplitOptions.None);
		string[] array2 = array[0].Split(new char[1] { ' ' });
		if (array2.Length < 2 || (array2[0] != "HTTP/1.0" && array2[0] != "HTTP/1.1") || array2[1] != "200")
		{
			return null;
		}
		string text = http.Substring(num + 4);
		foreach (string item in array.Skip(1))
		{
			int num2 = item.IndexOf(':');
			if (num2 < 1)
			{
				return null;
			}
			string text2 = item.Substring(0, num2);
			string s = item.Substring(num2 + 1).Trim();
			if (text2.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			if (text2.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) && (!int.TryParse(s, out var result) || result != text.Length))
			{
				return null;
			}
		}
		if (!WarpPolicy.Trace(text))
		{
			return null;
		}
		string[] source = (from x in text.Split(new char[1] { '\n' })
			select x.TrimEnd(new char[1] { '\r' })).ToArray();
		string[] array3 = (from x in source
			where x.StartsWith("ip=", StringComparison.Ordinal)
			select x.Substring(3)).ToArray();
		if (array3.Length != 1 || !IPAddress.TryParse(array3[0], out IPAddress address) || address.AddressFamily != family || array3[0].IndexOfAny(new char[3] { '%', '[', ']' }) >= 0 || !PublicIp(address) || (family == AddressFamily.InterNetwork && address.ToString() != array3[0]))
		{
			return null;
		}
		string[] array4 = (from x in source
			where x.StartsWith("loc=", StringComparison.Ordinal)
			select x.Substring(4)).ToArray();
		string country = ((array4.Length == 1 && array4[0].Length == 2 && array4[0].All((char c) => c >= 'A' && c <= 'Z') && array4[0] != "XX") ? array4[0] : null);
		return new WarpExit(address, country);
	}

	internal static WarpSample Run(Func<int> generation, Action guard)
	{
		IPAddress tunnelLocalIp = TunnelDns.FindActiveTunnelIpv4();
		return Measure(generation, guard, () => TunnelDns.ResolveInTunnel("www.cloudflare.com", tunnelLocalIp, guard), (IPAddress ip) => Check(ip, tunnelLocalIp));
	}

	internal static WarpSample Measure(Func<int> generation, Action guard, Func<TunnelDnsResult> resolveInTunnel, Func<IPAddress, WarpExit> probe)
	{
		int num = generation();
		guard();
		TunnelDnsResult tunnelDnsResult = resolveInTunnel();
		IPAddress[] source = tunnelDnsResult.Addresses.Distinct().ToArray();
		WarpSample warpSample = new WarpSample
		{
			Generation = num,
			ActiveDns = tunnelDnsResult.Resolver,
			A = source.Any((IPAddress x) => x.AddressFamily == AddressFamily.InterNetwork),
			AAAA = source.Any((IPAddress x) => x.AddressFamily == AddressFamily.InterNetworkV6)
		};
		AddressFamily[] array = new AddressFamily[2]
		{
			AddressFamily.InterNetwork,
			AddressFamily.InterNetworkV6
		};
		foreach (AddressFamily family in array)
		{
			foreach (IPAddress item in source.Where((IPAddress x) => x.AddressFamily == family && PublicIp(x)).Take(2))
			{
				guard();
				WarpExit warpExit = probe(item);
				if (warpExit != null)
				{
					if (family == AddressFamily.InterNetwork)
					{
						warpSample.Exit4 = warpExit;
					}
					else
					{
						warpSample.Exit6 = warpExit;
					}
					break;
				}
			}
		}
		guard();
		if (num != generation())
		{
			throw new Notice("RAH-E3005", "شبکه حین آزمون تغییر کرد؛ نتیجه برای شبکه\u0654 فعلی معتبر نیست.");
		}
		return warpSample;
	}
}
