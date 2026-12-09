using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace Rah;

internal sealed class WarpSession
{
	private sealed class AttemptStatus
	{
		private string last;

		internal string Note => "آخرین وضعیت خوانده\u200cشده\u0654 کلاینت پیش از پاک\u200cسازی: " + (last ?? "وضعیت خوانایی دریافت نشد.");

		internal void BeginWait()
		{
			last = null;
		}

		internal Reply Observe(Reply r)
		{
			string text = Regex.Replace(WarpPolicy.StatusValue(r), "[\\p{C}\\p{Z}]+", " ").Trim();
			if (text.Length > 0)
			{
				last = ((text.Length <= 80) ? text : (text.Substring(0, 79) + "…"));
			}
			return r;
		}
	}

	private readonly IWarpIO io;

	private readonly Action<string> progress;

	private readonly Func<Func<string, Reply>, SplitTunnelSyncResult> syncSplitTunnel;

	private SplitTunnelSyncResult lastSplitSync;

	internal const int MasqueReadyMs = 60000;

	internal WarpSession(IWarpIO io, Action<string> progress, Func<Func<string, Reply>, SplitTunnelSyncResult> syncSplitTunnel = null)
	{
		this.io = io;
		this.progress = progress;
		this.syncSplitTunnel = syncSplitTunnel;
	}

	private Reply Read(string command)
	{
		return io.Call(command);
	}

	private void Must(string command, string code, string error)
	{
		if (!Read(command).OK)
		{
			throw new Notice(code, error);
		}
	}

	private void Consumer()
	{
		if (!WarpPolicy.Personal(Read("registration show")))
		{
			throw new Notice("RAH-E2003", "ثبت شخصی WARP شناسایی نشد. برای حساب سازمانی یا بررسی ثبت، کلاینت رسمی را باز کنید.");
		}
	}

	private SplitTunnelSyncResult EnsureSplitTunnelSynced(bool forceRefresh = false)
	{
		if (syncSplitTunnel == null)
		{
			return null;
		}
		if (!forceRefresh && lastSplitSync != null)
		{
			return lastSplitSync;
		}
		io.Guard();
		progress("در حال همگام\u200cسازی قوانین مسیریابی هوشمند (.ir و برنامه\u200cها)…");
		lastSplitSync = syncSplitTunnel(Read);
		return lastSplitSync;
	}

	internal SplitTunnelSyncResult SyncSplitTunnelOnly()
	{
		io.Guard();
		Consumer();
		return EnsureSplitTunnelSynced(forceRefresh: true);
	}

	private WarpProtocol RequireSettings(WarpProtocol? expected)
	{
		WarpProtocol? warpProtocol = WarpPolicy.EffectiveProtocol(Read("settings"));
		if (!warpProtocol.HasValue || (expected.HasValue && warpProtocol != expected))
		{
			throw new Notice("RAH-E2007", "کلاینت رسمی، حالت تونل و پروتکل " + (expected?.ToString() ?? "WARP") + " را تأیید نکرد. تنظیمات WARP را بررسی کنید.");
		}
		return warpProtocol.Value;
	}

	private Reply ReadStatus(AttemptStatus seen)
	{
		Reply reply = Read("status");
		if (seen == null)
		{
			return reply;
		}
		return seen.Observe(reply);
	}

	private string Status(AttemptStatus seen = null)
	{
		return WarpPolicy.State(ReadStatus(seen));
	}

	private bool WaitConnected(AttemptStatus seen)
	{
		if (seen == null)
		{
			return Wait(up: true);
		}
		seen.BeginWait();
		long num = io.ElapsedMs + 60000;
		progress("در انتظار اتصال MASQUE؛ حداکثر ۶۰ ثانیه. برای توقف «لغو» را بزنید.");
		while (true)
		{
			io.Guard();
			int num2 = (int)(num - io.ElapsedMs);
			if (num2 <= 0)
			{
				break;
			}
			Reply r = seen.Observe(io.PollStatus(num2));
			io.Guard();
			num2 = (int)(num - io.ElapsedMs);
			if (num2 <= 0)
			{
				break;
			}
			if (WarpPolicy.State(r) == "connected")
			{
				return true;
			}
			io.DelayPoll(Math.Min(num2, 750));
		}
		throw new Notice("RAH-E3007", "مهلت ۶۰ ثانیه\u200cای انتظار برای اتصال MASQUE تمام شد؛ آزمون HTTPS برای اتصال تازه اجرا نشد.");
	}

	private bool Wait(bool up)
	{
		for (int i = 0; i < 12; i++)
		{
			io.Guard();
			if (Status() == (up ? "connected" : "disconnected"))
			{
				return true;
			}
			if (i < 11)
			{
				io.Pause();
			}
		}
		return false;
	}

	private WarpSample Verify(WarpProtocol? expected, AttemptStatus seen = null)
	{
		WarpProtocol value = RequireSettings(expected);
		if (Status(seen) != "connected")
		{
			throw new Notice("RAH-E3003", "سرویس WARP متصل نیست؛ آزمون اجرا نشد.");
		}
		io.Guard();
		WarpSample warpSample = io.Sample();
		io.Guard();
		RequireSettings(value);
		if (Status(seen) != "connected")
		{
			throw new Notice("RAH-E3004", "اتصال WARP هنگام آزمون تغییر کرد؛ نتیجه معتبر نیست.");
		}
		warpSample.Tunnel = value;
		if (lastSplitSync != null)
		{
			warpSample.RoutingSummary = lastSplitSync.DescribeShort();
		}
		return warpSample;
	}

	internal WarpSample Test(WarpProtocol? expected = null)
	{
		io.Guard();
		Consumer();
		return Verify(expected);
	}

	private void Stop()
	{
		Must("disconnect", "RAH-E2011", "کلاینت WARP قطع را نپذیرفت؛ وضعیت را در برنامه\u0654 رسمی بررسی کنید.");
	}

	internal void Disconnect(bool reset = false)
	{
		Consumer();
		if (Status() != "disconnected")
		{
			StopAndConfirm();
		}
		if (reset)
		{
			Consumer();
			Must("tunnel endpoint reset", "RAH-E2009", "بازگردانی Endpoint تأیید نشد؛ تنظیمات کلاینت رسمی را بررسی کنید.");
		}
	}

	private void StopAndConfirm(AttemptStatus seen = null)
	{
		Stop();
		for (int i = 0; i < 12; i++)
		{
			if (Status(seen) == "disconnected")
			{
				return;
			}
			if (i < 11)
			{
				io.Pause();
			}
		}
		throw new Notice("RAH-E2012", "توقف WARP تأیید نشد؛ وضعیت را در کلاینت رسمی بررسی کنید.");
	}

	internal WarpSample Connect(bool scan, params Nat64Gateway[] gateways)
	{
		WarpSample warpSample = ConnectCore(scan, gateways, null);
		warpSample.MethodUsed = ((gateways != null && gateways.Length != 0) ? ConnectionMethod.ForeignNat64 : ConnectionMethod.WireGuard);
		return warpSample;
	}

	internal WarpSample ConnectMasque()
	{
		AttemptStatus attemptStatus = new AttemptStatus();
		try
		{
			WarpSample warpSample = ConnectCore(scan: false, Array.Empty<Nat64Gateway>(), null, WarpProtocol.MASQUE, attemptStatus);
			warpSample.MethodUsed = ConnectionMethod.Masque;
			if (!warpSample.Passed)
			{
				warpSample.FailureStatus = attemptStatus.Note;
			}
			return warpSample;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2) when (ex2 is Notice || ex2 is Win32Exception || ex2 is IOException || ex2 is UnauthorizedAccessException)
		{
			Notice notice = ErrorCode.Classify(ex2, "RAH-E2016", "ارتباط با کلاینت رسمی WARP ممکن نشد.");
			throw new Notice(notice.Code, notice.RawMessage + Environment.NewLine + attemptStatus.Note);
		}
	}

	internal WarpSample ConnectDirect(string scanInputs)
	{
		WarpSample warpSample = ConnectCore(scan: false, Array.Empty<Nat64Gateway>(), WarpPolicy.ParseCandidates(scanInputs));
		warpSample.MethodUsed = ConnectionMethod.WireGuard;
		return warpSample;
	}

	internal WarpSample ConnectNat64(Nat64Gateway[] gateways, string scanInputs)
	{
		if (gateways == null || gateways.Length == 0)
		{
			throw new Notice("RAH-E4002", "یک دروازه\u0654 NAT64 انتخاب کنید.");
		}
		WarpSample warpSample = ConnectCore(scan: false, gateways, (scanInputs == null) ? null : WarpPolicy.ParseCandidates(scanInputs));
		warpSample.MethodUsed = ConnectionMethod.ForeignNat64;
		return warpSample;
	}

	internal WarpSample ConnectSmart(ConnectionMethod[] order, Nat64Gateway[] gateways, string nat64Inputs, Action<ConnectionMethod, Notice> onAttemptFailed = null)
	{
		ConnectionMethod[] array = ((order != null && order.Length != 0) ? order : new ConnectionMethod[3]
		{
			ConnectionMethod.ForeignNat64,
			ConnectionMethod.WireGuard,
			ConnectionMethod.Masque
		});
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			io.Guard();
			ConnectionMethod connectionMethod = array[i];
			progress("اتصال هوشمند (" + (i + 1) + "/" + array.Length + "): در حال امتحان " + connectionMethod.DisplayName() + "…");
			try
			{
				switch (connectionMethod)
				{
				case ConnectionMethod.ForeignNat64:
				{
					Nat64Gateway[] gateways2 = ((gateways != null && gateways.Length != 0) ? gateways : Nat64Gateway.AutoGateways());
					WarpSample warpSample = ConnectNat64(gateways2, nat64Inputs);
					if (warpSample.ForeignIPv6Verified)
					{
						warpSample.MethodUsed = ConnectionMethod.ForeignNat64;
						return warpSample;
					}
					throw new Notice("RAH-E3011", "خروجی IPv6 غیرایرانی در وارپ به خارج تأیید نشد.");
				}
				case ConnectionMethod.WireGuard:
				{
					WarpSample warpSample = Connect(true);
					if (warpSample.Passed)
					{
						warpSample.MethodUsed = ConnectionMethod.WireGuard;
						return warpSample;
					}
					throw new Notice("RAH-E3010", "عبور ترافیک از WireGuard تأیید نشد.");
				}
				default:
				{
					WarpSample warpSample = ConnectMasque();
					if (warpSample.Passed)
					{
						warpSample.MethodUsed = ConnectionMethod.Masque;
						return warpSample;
					}
					throw new Notice("RAH-E3010", "عبور ترافیک از MASQUE تأیید نشد.");
				}
				}
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Notice notice) when (notice.Code == "RAH-E3005" || notice.Code == "RAH-E1004" || notice.Code == "RAH-E1001" || notice.Code == "RAH-E1002" || notice.Code == "RAH-E1003" || notice.Code == "RAH-E2001")
			{
				throw;
			}
			catch (Exception ex2)
			{
				Notice notice2 = ErrorCode.Classify(ex2);
				onAttemptFailed?.Invoke(connectionMethod, notice2);
				list.Add(connectionMethod.DisplayName() + ": [" + notice2.Code + "] " + notice2.RawMessage);
				if (i + 1 < array.Length)
				{
					progress(connectionMethod.DisplayName() + " برقرار نشد؛ جابه\u200cجایی خودکار به " + array[i + 1].DisplayName() + "…");
				}
			}
		}
		throw new Notice("RAH-E3009", "اتصال در هیچ\u200cیک از روش\u200cها (وارپ به خارج، WireGuard و MASQUE) برقرار نشد:" + Environment.NewLine + string.Join(Environment.NewLine, list));
	}

	private WarpSample ConnectCore(bool scan, Nat64Gateway[] gateways, IPAddress[] specified, WarpProtocol protocol = WarpProtocol.WireGuard, AttemptStatus seen = null)
	{
		bool flag = gateways.Length != 0;
		bool flag2 = flag || specified != null;
		string[] array = Array.Empty<string>();
		string[] array2 = Array.Empty<string>();
		io.Guard();
		Reply reply = Read("registration show");
		Reply reply2 = ReadStatus(seen);
		string[] array3 = Array.Empty<string>();
		if (flag2)
		{
			if (!WarpPolicy.Personal(reply) && !WarpPolicy.Missing(reply, reply2))
			{
				throw new Notice("RAH-E2001", "تنها نصب شخصی WARP پشتیبانی می\u200cشود.");
			}
			if (flag && !io.HasBaseV6())
			{
				throw new Notice("RAH-E4001", "روی رابط فعال شبکه\u0654 پایه نشانی IPv6 عمومی پیدا نشد؛ اتصال فعلی تغییر نکرد.");
			}
			IPAddress[] answers = ((specified != null && specified.Length != 0) ? specified : io.Discover());
			if (flag)
			{
				(string Endpoint, string Gateway, string Ingress)[] source = Nat64Gateway.Plan(gateways, answers, specified != null);
				array = source.Select(((string Endpoint, string Gateway, string Ingress) p) => p.Gateway).ToArray();
				array2 = source.Select(((string Endpoint, string Gateway, string Ingress) p) => p.Ingress).ToArray();
				array3 = source.Select(((string Endpoint, string Gateway, string Ingress) p) => p.Endpoint).ToArray();
			}
			else
			{
				array3 = WarpPolicy.Routes(answers, standalone: true);
			}
			if (array3.Length == 0)
			{
				throw new Notice("RAH-E4004", "ورودی مجاز WARP برای این مسیر پیدا نشد؛ اتصال فعلی تغییر نکرد.");
			}
			io.Guard();
		}
		if (WarpPolicy.Missing(reply, reply2))
		{
			progress("در حال ثبت این دستگاه با Cloudflare…");
			Must("registration new", "RAH-E2002", "ثبت دستگاه انجام نشد؛ وضعیت ثبت و دسترسی به Cloudflare را در کلاینت رسمی بررسی کنید.");
			Consumer();
			reply2 = ReadStatus(seen);
		}
		else if (!WarpPolicy.Personal(reply))
		{
			throw new Notice("RAH-E2001", "حساب شخصی یا نصب تازه\u0654 WARP شناسایی نشد؛ ثبت دستگاه را در کلاینت رسمی بررسی کنید. حسابی جایگزین نشد.");
		}
		string text = WarpPolicy.State(reply2);
		if (text == "connected")
		{
			Reply reply3 = Read("settings");
			if (!reply3.OK)
			{
				throw new Notice("RAH-E2004", "تنظیمات کلاینت رسمی خوانده نشد؛ اتصال فعلی تغییر نکرد.");
			}
			if (!flag2 && WarpPolicy.EffectiveProtocol(reply3) == protocol)
			{
				EnsureSplitTunnelSynced();
				try
				{
					WarpSample warpSample = Verify(protocol, seen);
					if (warpSample.Passed || (!scan && protocol != WarpProtocol.MASQUE))
					{
						return warpSample;
					}
				}
				catch (Notice notice) when (notice.Code == "RAH-E3002" || notice.Code == "RAH-E3001")
				{
				}
			}
			io.Guard();
			Consumer();
			StopAndConfirm(seen);
			text = "disconnected";
		}
		if (text != "disconnected")
		{
			throw new Notice("RAH-E2013", "وضعیت WARP برای شروع آماده نیست. در کلاینت رسمی «قطع» را بزنید و دوباره تلاش کنید.");
		}
		io.Guard();
		Consumer();
		Must("mode warp+doh", "RAH-E2005", "کلاینت رسمی حالت WARP + DoH (پیش\u200cفرض ۱.۱.۱.۱ داخل تونل) را نپذیرفت.");
		Must("tunnel protocol set " + protocol, "RAH-E2006", "انتخاب " + protocol.ToString() + " انجام نشد؛ نسخه و سیاست\u200cهای کلاینت رسمی را بررسی کنید.");
		RequireSettings(protocol);
		if (protocol == WarpProtocol.MASQUE || !flag2)
		{
			io.Guard();
			Consumer();
			Must("tunnel endpoint reset", "RAH-E2009", "بازگردانی Endpoint تأیید نشد؛ تنظیمات کلاینت رسمی را بررسی کنید.");
		}
		EnsureSplitTunnelSynced();
		bool flag3 = false;
		bool flag4 = false;
		bool flag5 = false;
		WarpSample warpSample2 = null;
		try
		{
			for (int i = (flag2 ? 1 : 0); i <= array3.Length; i++)
			{
				io.Guard();
				Consumer();
				if (i > 0)
				{
					flag4 = true;
					Must("tunnel endpoint set " + array3[i - 1], "RAH-E2008", "کلاینت رسمی تغییر Endpoint را نپذیرفت.");
				}
				progress(flag ? ("آزمون NAT64 — " + array[i - 1] + " — " + array2[i - 1] + " — " + i + " / " + array3.Length) : ((i == 0) ? ("در حال آزمودن مسیر " + protocol.ToString() + " در کلاینت رسمی…") : ("آزمون ورودی مستقیم WARP: " + array3[i - 1] + " — " + i + " / " + array3.Length)));
				io.Guard();
				flag3 = true;
				Must("connect", "RAH-E2010", "درخواست اتصال WARP پذیرفته نشد.");
				if (WaitConnected(seen))
				{
					try
					{
						warpSample2 = Verify(protocol, seen);
						if (i > 0)
						{
							warpSample2.AttemptedGateway = (flag ? array[i - 1] : null);
							warpSample2.AttemptedIngress = (flag ? array2[i - 1] : array3[i - 1]);
						}
						if (flag ? warpSample2.ForeignIPv6Verified : warpSample2.Passed)
						{
							io.Guard();
							flag5 = true;
							return warpSample2;
						}
					}
					catch (Notice notice2) when (notice2.Code == "RAH-E3002" || notice2.Code == "RAH-E3001")
					{
						if (!scan && !flag2)
						{
							throw;
						}
					}
				}
				if (i == 0 && scan)
				{
					io.Guard();
					Stop();
					if (!Wait(up: false))
					{
						throw new Notice("RAH-E3008", "قطع مسیر فعلی تأیید نشد؛ اسکن متوقف شد.");
					}
					flag3 = false;
					array3 = WarpPolicy.Routes(io.Discover());
				}
				else if (i < array3.Length)
				{
					Stop();
					if (!Wait(up: false))
					{
						throw new Notice("RAH-E3008", "قطع مسیر قبلی تأیید نشد؛ اسکن متوقف شد.");
					}
					flag3 = false;
				}
			}
			if (warpSample2 != null)
			{
				return warpSample2;
			}
			throw new Notice(flag ? "RAH-E4003" : "RAH-E3006", flag ? ("کلاینت WARP روی هیچ\u200cیک از مسیرهای NAT64 در مهلت آزمون متصل نشد: " + string.Join("، ", array.Distinct()) + ". خروجی IPv6 سنجیده نشد.") : "در مهلت آزمون، تونل WARP آماده نشد؛ مسیر تأیید نشد.");
		}
		finally
		{
			if (!flag5 && (flag3 || flag4))
			{
				Consumer();
				try
				{
					if (flag3)
					{
						StopAndConfirm();
					}
				}
				finally
				{
					if (flag4)
					{
						Consumer();
						Must("tunnel endpoint reset", "RAH-E2009", "بازگردانی Endpoint تأیید نشد؛ تنظیمات کلاینت رسمی را بررسی کنید.");
					}
				}
			}
		}
	}
}
