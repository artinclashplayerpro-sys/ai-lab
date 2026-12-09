using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

internal sealed class TunnelHttpClient
{
	private const int MaxResponseBytes = 2097152;

	private static readonly HttpClient DirectClient = CreateDirectClient();

	private readonly Func<string, string, string, int, Task<HttpReply>> customTransport;

	internal TunnelHttpClient(Func<string, string, string, int, Task<HttpReply>> customTransport = null)
	{
		this.customTransport = customTransport;
	}

	private static HttpClient CreateDirectClient()
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected O, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected O, but got Unknown
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
		}
		catch
		{
			try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			}
			catch
			{
			}
		}
		HttpClient val = new HttpClient((HttpMessageHandler)new HttpClientHandler
		{
			AllowAutoRedirect = true,
			MaxAutomaticRedirections = 5,
			AutomaticDecompression = (DecompressionMethods.GZip | DecompressionMethods.Deflate)
		})
		{
			Timeout = TimeSpan.FromSeconds(12.0)
		};
		val.DefaultRequestHeaders.UserAgent.ParseAdd("RahVPN/0.7.2-beta");
		return val;
	}

	internal Task<HttpReply> GetAsync(string url, int timeoutMs = 8000, bool allowDirectWhenTunnelUp = false)
	{
		return SendAsync("GET", url, null, timeoutMs, allowDirectWhenTunnelUp);
	}

	internal Task<HttpReply> PostJsonAsync(string url, string jsonBody, int timeoutMs = 8000, bool allowDirectWhenTunnelUp = false)
	{
		return SendAsync("POST", url, jsonBody ?? "{}", timeoutMs, allowDirectWhenTunnelUp);
	}

	private async Task<HttpReply> SendAsync(string method, string url, string jsonBody, int timeoutMs, bool allowDirectWhenTunnelUp)
	{
		if (customTransport != null)
		{
			return await customTransport(method, url, jsonBody, timeoutMs).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
		{
			return new HttpReply(0, "", url);
		}
		IPAddress tunnelLocalIp = TunnelDns.FindActiveTunnelIpv4();
		if (tunnelLocalIp != null)
		{
			if (uri.Scheme == Uri.UriSchemeHttps)
			{
				HttpReply httpReply = await Task.Run(() => SendBoundThroughTunnelWithRedirects(method, uri, jsonBody, tunnelLocalIp, timeoutMs)).ConfigureAwait(continueOnCapturedContext: false);
				if (httpReply.StatusCode != 0 || !allowDirectWhenTunnelUp)
				{
					return httpReply;
				}
			}
			else if (!allowDirectWhenTunnelUp && uri.Host != "127.0.0.1" && uri.Host != "localhost")
			{
				return new HttpReply(0, "", url);
			}
		}
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
			HttpRequestMessage req = new HttpRequestMessage(new HttpMethod(method), uri);
			try
			{
				req.Headers.CacheControl = new CacheControlHeaderValue
				{
					NoCache = true
				};
				req.Headers.Accept.ParseAdd("application/atom+xml, application/vnd.github+json, application/json, text/html, text/plain, */*");
				if (jsonBody != null)
				{
					req.Content = (HttpContent)new StringContent(jsonBody, Encoding.UTF8, "application/json");
				}
				HttpResponseMessage resp = await ((HttpMessageInvoker)DirectClient).SendAsync(req, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
					HttpRequestMessage requestMessage = resp.RequestMessage;
					string finalUrl = ((requestMessage == null) ? null : requestMessage.RequestUri?.ToString()) ?? url;
					return new HttpReply((int)resp.StatusCode, body, finalUrl);
				}
				finally
				{
					((IDisposable)resp)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)req)?.Dispose();
			}
		}
		catch
		{
			return new HttpReply(0, "", url);
		}
	}

	private static HttpReply SendBoundThroughTunnelWithRedirects(string method, Uri initialUri, string jsonBody, IPAddress tunnelLocalIp, int timeoutMs)
	{
		Uri uri = initialUri;
		string method2 = method;
		string jsonBody2 = jsonBody;
		for (int i = 0; i < 5; i++)
		{
			var (num, body, text) = SendBoundSingleHop(method2, uri, jsonBody2, tunnelLocalIp, timeoutMs);
			if (num == 301 || num == 302 || num == 303 || num == 307 || num == 308)
			{
				if (string.IsNullOrWhiteSpace(text))
				{
					return new HttpReply(num, body, uri.ToString());
				}
				if (!Uri.TryCreate(uri, text.Trim(), out Uri result) || result.Scheme != Uri.UriSchemeHttps)
				{
					return new HttpReply(num, body, uri.ToString());
				}
				if (num == 301 || num == 302 || num == 303)
				{
					method2 = "GET";
					jsonBody2 = null;
				}
				uri = result;
				continue;
			}
			return new HttpReply(num, body, uri.ToString());
		}
		return new HttpReply(0, "", uri.ToString());
	}

	private static (int StatusCode, string Body, string Location) SendBoundSingleHop(string method, Uri uri, string jsonBody, IPAddress tunnelLocalIp, int timeoutMs)
	{
		try
		{
			IPAddress[] array = TunnelDns.ResolveInTunnel(uri.Host, tunnelLocalIp).Addresses.Where((IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork).Take(2).ToArray();
			if (array.Length == 0)
			{
				return (StatusCode: 0, Body: "", Location: null);
			}
			byte[] array2 = ((jsonBody != null) ? Encoding.UTF8.GetBytes(jsonBody) : Array.Empty<byte>());
			string value = (string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery);
			int port = (uri.IsDefaultPort ? 443 : uri.Port);
			IPAddress[] array3 = array;
			foreach (IPAddress address in array3)
			{
				try
				{
					using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
					socket.Bind(new IPEndPoint(tunnelLocalIp, 0));
					using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource(timeoutMs);
					using (cancellationTokenSource.Token.Register(socket.Dispose))
					{
						socket.Connect(new IPEndPoint(address, port));
						using NetworkStream innerStream = new NetworkStream(socket, ownsSocket: false);
						using SslStream sslStream = new SslStream(innerStream, leaveInnerStreamOpen: false);
						TunnelDns.AuthenticateTlsWithFallback(sslStream, uri.Host);
						StringBuilder stringBuilder = new StringBuilder(320);
						stringBuilder.Append(method).Append(' ').Append(value)
							.Append(" HTTP/1.1\r\n");
						stringBuilder.Append("Host: ").Append(uri.Host).Append("\r\n");
						stringBuilder.Append("User-Agent: RahVPN/").Append("0.7.2-beta").Append("\r\n");
						stringBuilder.Append("Accept: application/atom+xml, application/vnd.github+json, application/json, text/html, text/plain, */*\r\n");
						stringBuilder.Append("Accept-Encoding: identity\r\n");
						stringBuilder.Append("Cache-Control: no-cache\r\n");
						if (jsonBody != null)
						{
							stringBuilder.Append("Content-Type: application/json; charset=utf-8\r\n");
							stringBuilder.Append("Content-Length: ").Append(array2.Length.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
						}
						stringBuilder.Append("Connection: close\r\n\r\n");
						byte[] bytes = Encoding.ASCII.GetBytes(stringBuilder.ToString());
						sslStream.Write(bytes, 0, bytes.Length);
						if (array2.Length != 0)
						{
							sslStream.Write(array2, 0, array2.Length);
						}
						sslStream.Flush();
						using MemoryStream memoryStream = new MemoryStream(4096);
						byte[] array4 = new byte[4096];
						int count;
						while ((count = sslStream.Read(array4, 0, array4.Length)) > 0)
						{
							memoryStream.Write(array4, 0, count);
							if (memoryStream.Length > 2097152)
							{
								return (StatusCode: 0, Body: "", Location: null);
							}
						}
						return ParseRawHttpReply(memoryStream.ToArray());
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return (StatusCode: 0, Body: "", Location: null);
	}

	private static (int StatusCode, string Body, string Location) ParseRawHttpReply(byte[] raw)
	{
		for (int i = 0; i <= raw.Length - 4; i++)
		{
			if (raw[i] != 13 || raw[i + 1] != 10 || raw[i + 2] != 13 || raw[i + 3] != 10)
			{
				continue;
			}
			string[] array = Encoding.ASCII.GetString(raw, 0, i).Split(new string[1] { "\r\n" }, StringSplitOptions.None);
			string[] array2 = array[0].Split(new char[1] { ' ' });
			if (array2.Length < 2 || !int.TryParse(array2[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				return (StatusCode: 0, Body: "", Location: null);
			}
			string item = null;
			bool flag = false;
			foreach (string item2 in array.Skip(1))
			{
				int num = item2.IndexOf(':');
				if (num > 0)
				{
					string text = item2.Substring(0, num).Trim();
					string text2 = item2.Substring(num + 1).Trim();
					if (text.Equals("Location", StringComparison.OrdinalIgnoreCase))
					{
						item = text2;
					}
					else if (text.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && text2.IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						flag = true;
					}
				}
			}
			int num2 = i + 4;
			byte[] array3;
			if (flag)
			{
				array3 = DecodeChunked(raw, num2) ?? Array.Empty<byte>();
			}
			else
			{
				int num3 = raw.Length - num2;
				array3 = new byte[num3];
				Buffer.BlockCopy(raw, num2, array3, 0, num3);
			}
			string @string = Encoding.UTF8.GetString(array3);
			return (StatusCode: result, Body: @string, Location: item);
		}
		return (StatusCode: 0, Body: "", Location: null);
	}

	private static byte[] DecodeChunked(byte[] raw, int pos)
	{
		using MemoryStream memoryStream = new MemoryStream();
		while (pos < raw.Length)
		{
			int num = -1;
			for (int i = pos; i <= raw.Length - 2; i++)
			{
				if (raw[i] == 13 && raw[i + 1] == 10)
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				break;
			}
			string text = Encoding.ASCII.GetString(raw, pos, num - pos);
			int num2 = text.IndexOf(';');
			if (num2 >= 0)
			{
				text = text.Substring(0, num2);
			}
			if (!int.TryParse(text.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result) || result < 0)
			{
				break;
			}
			pos = num + 2;
			if (result == 0)
			{
				return memoryStream.ToArray();
			}
			if (pos + result > raw.Length)
			{
				break;
			}
			memoryStream.Write(raw, pos, result);
			pos += result + 2;
		}
		return memoryStream.ToArray();
	}
}
