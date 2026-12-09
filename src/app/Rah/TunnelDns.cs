using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Rah;

internal static class TunnelDns
{
	internal static readonly IPAddress PrimaryServer = IPAddress.Parse("1.1.1.1");

	internal static readonly IPAddress FallbackServer = IPAddress.Parse("8.8.8.8");

	private const ushort QTypeA = 1;

	private const ushort QTypeAAAA = 28;

	private const SslProtocols ModernTls = SslProtocols.Tls12 | SslProtocols.Tls13;

	internal static IPAddress FindActiveTunnelIpv4()
	{
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus != OperationalStatus.Up || (networkInterface.Name.IndexOf("WARP", StringComparison.OrdinalIgnoreCase) < 0 && networkInterface.Description.IndexOf("WARP", StringComparison.OrdinalIgnoreCase) < 0 && networkInterface.Description.IndexOf("Cloudflare", StringComparison.OrdinalIgnoreCase) < 0 && (networkInterface.Description.IndexOf("Wintun", StringComparison.OrdinalIgnoreCase) < 0 || string.Equals(networkInterface.Name, "RahVpnBeta", StringComparison.OrdinalIgnoreCase))))
				{
					continue;
				}
				foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
				{
					if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(unicastAddress.Address))
					{
						return unicastAddress.Address;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	internal static TunnelDnsResult ResolveInTunnel(string host, IPAddress tunnelLocalIpv4, Action guard = null, Func<IPAddress, ushort, byte[], byte[]> customTransport = null)
	{
		if (string.IsNullOrWhiteSpace(host))
		{
			throw new Notice("RAH-E3002", "نام میزبان برای پرس\u200cوجوی DNS خالی است.");
		}
		if (IPAddress.TryParse(host.Trim(), out IPAddress address))
		{
			return new TunnelDnsResult(new IPAddress[1] { address }, "literal");
		}
		if (tunnelLocalIpv4 == null && customTransport == null)
		{
			throw new Notice("RAH-E3001", "رابط شبکه\u0654 تونل WARP فعال نیست؛ برای جلوگیری از نشت DNS پرس\u200cوجو خارج از تونل مسدود شد.");
		}
		(IPAddress, string, string)[] array = new(IPAddress, string, string)[2]
		{
			(PrimaryServer, "1.1.1.1", "cloudflare-dns.com"),
			(FallbackServer, "8.8.8.8", "dns.google")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(IPAddress, string, string) tuple = array[i];
			guard?.Invoke();
			List<IPAddress> list = new List<IPAddress>();
			ushort[] array2 = new ushort[2] { 1, 28 };
			foreach (ushort num in array2)
			{
				guard?.Invoke();
				ushort num2 = RandomTxId();
				byte[] array3 = BuildDnsQuery(host.Trim(), num, num2);
				byte[] array4 = null;
				array4 = ((customTransport == null) ? (QueryDoHBound(tunnelLocalIpv4, tuple.Item1, tuple.Item3, array3) ?? QueryTcp53Bound(tunnelLocalIpv4, tuple.Item1, array3)) : customTransport(tuple.Item1, num, array3));
				if (array4 != null)
				{
					IPAddress[] array5 = ParseDnsResponse(array4, num2, num);
					if (array5.Length != 0)
					{
						list.AddRange(array5);
					}
				}
			}
			IPAddress[] array6 = list.Distinct().ToArray();
			if (array6.Length != 0)
			{
				return new TunnelDnsResult(array6, tuple.Item2);
			}
		}
		throw new Notice("RAH-E3002", "پاسخ DNS از داخل تونل نه با ۱.۱.۱.۱ و نه با فالبک ۸.۸.۸.۸ دریافت نشد (بدون ارسال بیرون از تونل).");
	}

	internal static byte[] BuildDnsQuery(string domain, ushort qtype, ushort txId)
	{
		string unicode = domain.Trim().TrimEnd(new char[1] { '.' });
		string[] array = new IdnMapping().GetAscii(unicode).Split(new char[1] { '.' });
		if (array.Length == 0 || array.Any((string l) => l.Length == 0 || l.Length > 63))
		{
			throw new ArgumentException("Invalid domain name");
		}
		using MemoryStream memoryStream = new MemoryStream(64);
		WriteUInt16BE(memoryStream, txId);
		WriteUInt16BE(memoryStream, 256);
		WriteUInt16BE(memoryStream, 1);
		WriteUInt16BE(memoryStream, 0);
		WriteUInt16BE(memoryStream, 0);
		WriteUInt16BE(memoryStream, 0);
		string[] array2 = array;
		foreach (string s in array2)
		{
			byte[] bytes = Encoding.ASCII.GetBytes(s);
			memoryStream.WriteByte((byte)bytes.Length);
			memoryStream.Write(bytes, 0, bytes.Length);
		}
		memoryStream.WriteByte(0);
		WriteUInt16BE(memoryStream, qtype);
		WriteUInt16BE(memoryStream, 1);
		return memoryStream.ToArray();
	}

	internal static IPAddress[] ParseDnsResponse(byte[] packet, ushort expectedTxId, ushort expectedQType)
	{
		if (packet == null || packet.Length < 12)
		{
			return Array.Empty<IPAddress>();
		}
		if (ReadUInt16BE(packet, 0) != expectedTxId)
		{
			return Array.Empty<IPAddress>();
		}
		ushort num = ReadUInt16BE(packet, 2);
		bool flag = (num & 0x8000) != 0;
		int num2 = num & 0xF;
		if (!flag || num2 != 0)
		{
			return Array.Empty<IPAddress>();
		}
		ushort num3 = ReadUInt16BE(packet, 4);
		ushort num4 = ReadUInt16BE(packet, 6);
		int offset = 12;
		for (int i = 0; i < num3; i++)
		{
			if (!SkipDnsName(packet, ref offset) || offset + 4 > packet.Length)
			{
				return Array.Empty<IPAddress>();
			}
			offset += 4;
		}
		List<IPAddress> list = new List<IPAddress>();
		for (int j = 0; j < num4; j++)
		{
			if (!SkipDnsName(packet, ref offset))
			{
				break;
			}
			if (offset + 10 > packet.Length)
			{
				break;
			}
			ushort num5 = ReadUInt16BE(packet, offset);
			ushort num6 = ReadUInt16BE(packet, offset + 2);
			ushort num7 = ReadUInt16BE(packet, offset + 8);
			offset += 10;
			if (offset + num7 > packet.Length)
			{
				break;
			}
			if (num6 == 1 && num5 == expectedQType)
			{
				if (num5 == 1 && num7 == 4)
				{
					byte[] array = new byte[4];
					Buffer.BlockCopy(packet, offset, array, 0, 4);
					list.Add(new IPAddress(array));
				}
				else if (num5 == 28 && num7 == 16)
				{
					byte[] array2 = new byte[16];
					Buffer.BlockCopy(packet, offset, array2, 0, 16);
					list.Add(new IPAddress(array2));
				}
			}
			offset += num7;
		}
		return list.ToArray();
	}

	internal static SslStream OpenBoundTlsStream(Socket socket, string tlsHost)
	{
		SslStream sslStream = new SslStream(new NetworkStream(socket, ownsSocket: false), leaveInnerStreamOpen: false);
		try
		{
			try
			{
				sslStream.AuthenticateAsClient(tlsHost, null, SslProtocols.Tls12 | SslProtocols.Tls13, checkCertificateRevocation: false);
			}
			catch (Exception ex) when (ex is ArgumentException || ex is AuthenticationException || ex is NotSupportedException)
			{
				sslStream.Dispose();
				throw;
			}
			return sslStream;
		}
		catch
		{
			sslStream.Dispose();
			throw;
		}
	}

	private static byte[] QueryDoHBound(IPAddress localBindIp, IPAddress serverIp, string tlsHost, byte[] dnsQuery)
	{
		try
		{
			using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			socket.Bind(new IPEndPoint(localBindIp, 0));
			using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource(3800);
			using (cancellationTokenSource.Token.Register(socket.Dispose))
			{
				socket.Connect(new IPEndPoint(serverIp, 443));
				using NetworkStream innerStream = new NetworkStream(socket, ownsSocket: false);
				using SslStream sslStream = new SslStream(innerStream, leaveInnerStreamOpen: false);
				AuthenticateTlsWithFallback(sslStream, tlsHost);
				string s = "POST /dns-query HTTP/1.0\r\nHost: " + tlsHost + "\r\nContent-Type: application/dns-message\r\nAccept: application/dns-message\r\nContent-Length: " + dnsQuery.Length.ToString(CultureInfo.InvariantCulture) + "\r\nConnection: close\r\n\r\n";
				byte[] bytes = Encoding.ASCII.GetBytes(s);
				sslStream.Write(bytes, 0, bytes.Length);
				sslStream.Write(dnsQuery, 0, dnsQuery.Length);
				sslStream.Flush();
				using MemoryStream memoryStream = new MemoryStream(1024);
				byte[] array = new byte[2048];
				int count;
				while ((count = sslStream.Read(array, 0, array.Length)) > 0)
				{
					memoryStream.Write(array, 0, count);
					if (memoryStream.Length > 32768)
					{
						return null;
					}
				}
				return ExtractHttp200Body(memoryStream.ToArray());
			}
		}
		catch
		{
			return null;
		}
	}

	private static byte[] QueryTcp53Bound(IPAddress localBindIp, IPAddress serverIp, byte[] dnsQuery)
	{
		try
		{
			using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			socket.Bind(new IPEndPoint(localBindIp, 0));
			using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource(3200);
			using (cancellationTokenSource.Token.Register(socket.Dispose))
			{
				socket.Connect(new IPEndPoint(serverIp, 53));
				using NetworkStream networkStream = new NetworkStream(socket, ownsSocket: false);
				byte[] buffer = new byte[2]
				{
					(byte)(dnsQuery.Length >> 8),
					(byte)(dnsQuery.Length & 0xFF)
				};
				networkStream.Write(buffer, 0, 2);
				networkStream.Write(dnsQuery, 0, dnsQuery.Length);
				networkStream.Flush();
				byte[] array = ReadExact(networkStream, 2);
				if (array == null)
				{
					return null;
				}
				int num = (array[0] << 8) | array[1];
				if (num < 12 || num > 16384)
				{
					return null;
				}
				return ReadExact(networkStream, num);
			}
		}
		catch
		{
			return null;
		}
	}

	internal static void AuthenticateTlsWithFallback(SslStream ssl, string host)
	{
		try
		{
			ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12 | SslProtocols.Tls13, checkCertificateRevocation: false);
		}
		catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException)
		{
			ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, checkCertificateRevocation: false);
		}
	}

	internal static byte[] ExtractHttp200Body(byte[] rawHttp)
	{
		int num = FindHeaderEnd(rawHttp);
		if (num < 0)
		{
			return null;
		}
		string[] array = Encoding.ASCII.GetString(rawHttp, 0, num).Split(new string[1] { "\r\n" }, StringSplitOptions.None);
		if (array.Length == 0)
		{
			return null;
		}
		string[] array2 = array[0].Split(new char[1] { ' ' });
		if (array2.Length < 2 || array2[1] != "200")
		{
			return null;
		}
		int num2 = num + 4;
		int num3 = rawHttp.Length - num2;
		bool flag = false;
		int? num4 = null;
		foreach (string item in array.Skip(1))
		{
			int num5 = item.IndexOf(':');
			if (num5 > 0)
			{
				string text = item.Substring(0, num5).Trim();
				string text2 = item.Substring(num5 + 1).Trim();
				int result;
				if (text.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && text2.IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					flag = true;
				}
				else if (text.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) && int.TryParse(text2, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) && result >= 0)
				{
					num4 = result;
				}
			}
		}
		if (flag)
		{
			return DecodeChunkedBody(rawHttp, num2);
		}
		if (num4.HasValue)
		{
			if (num3 < num4.Value)
			{
				return null;
			}
			num3 = num4.Value;
		}
		byte[] array3 = new byte[num3];
		Buffer.BlockCopy(rawHttp, num2, array3, 0, num3);
		return array3;
	}

	private static byte[] DecodeChunkedBody(byte[] raw, int pos)
	{
		using MemoryStream memoryStream = new MemoryStream();
		while (pos < raw.Length)
		{
			int num = FindCrlf(raw, pos);
			if (num < 0)
			{
				return null;
			}
			string text = Encoding.ASCII.GetString(raw, pos, num - pos);
			int num2 = text.IndexOf(';');
			if (num2 >= 0)
			{
				text = text.Substring(0, num2);
			}
			if (!int.TryParse(text.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result) || result < 0)
			{
				return null;
			}
			pos = num + 2;
			if (result == 0)
			{
				return memoryStream.ToArray();
			}
			if (pos + result + 2 > raw.Length)
			{
				return null;
			}
			memoryStream.Write(raw, pos, result);
			pos += result + 2;
		}
		return null;
	}

	private static int FindHeaderEnd(byte[] buf)
	{
		for (int i = 0; i <= buf.Length - 4; i++)
		{
			if (buf[i] == 13 && buf[i + 1] == 10 && buf[i + 2] == 13 && buf[i + 3] == 10)
			{
				return i;
			}
		}
		return -1;
	}

	private static int FindCrlf(byte[] buf, int start)
	{
		for (int i = start; i <= buf.Length - 2; i++)
		{
			if (buf[i] == 13 && buf[i + 1] == 10)
			{
				return i;
			}
		}
		return -1;
	}

	private static byte[] ReadExact(Stream stream, int count)
	{
		byte[] array = new byte[count];
		int num;
		for (int i = 0; i < count; i += num)
		{
			num = stream.Read(array, i, count - i);
			if (num <= 0)
			{
				return null;
			}
		}
		return array;
	}

	private static bool SkipDnsName(byte[] packet, ref int offset)
	{
		int num = 0;
		int num2 = offset;
		bool flag = false;
		while (num2 < packet.Length)
		{
			byte b = packet[num2];
			if (b == 0)
			{
				if (!flag)
				{
					offset = num2 + 1;
				}
				return true;
			}
			if ((b & 0xC0) == 192)
			{
				if (num2 + 1 >= packet.Length || ++num > 16)
				{
					return false;
				}
				int num3 = ((b & 0x3F) << 8) | packet[num2 + 1];
				if (!flag)
				{
					offset = num2 + 2;
					flag = true;
				}
				num2 = num3;
			}
			else
			{
				if ((b & 0xC0) != 0)
				{
					return false;
				}
				num2 += 1 + b;
			}
		}
		return false;
	}

	private static ushort RandomTxId()
	{
		byte[] array = new byte[2];
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array);
		}
		return (ushort)((array[0] << 8) | array[1]);
	}

	private static void WriteUInt16BE(Stream s, ushort val)
	{
		s.WriteByte((byte)(val >> 8));
		s.WriteByte((byte)(val & 0xFF));
	}

	private static ushort ReadUInt16BE(byte[] b, int offset)
	{
		return (ushort)((b[offset] << 8) | b[offset + 1]);
	}
}
