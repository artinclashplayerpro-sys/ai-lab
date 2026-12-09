using System;

namespace Rah;

internal sealed class WarpSample
{
	internal bool A;

	internal bool AAAA;

	internal WarpExit Exit4;

	internal WarpExit Exit6;

	internal int Generation;

	internal string AttemptedGateway;

	internal string AttemptedIngress;

	internal WarpProtocol? Tunnel;

	internal ConnectionMethod? MethodUsed;

	internal string ActiveDns;

	internal string RoutingSummary;

	internal string FailureStatus;

	internal bool V4 => Exit4 != null;

	internal bool V6 => Exit6 != null;

	internal bool Passed
	{
		get
		{
			if (!V4)
			{
				return V6;
			}
			return true;
		}
	}

	internal bool ForeignIPv6Verified
	{
		get
		{
			if (V6 && Exit6.OutsideIran)
			{
				if (Exit4 != null)
				{
					return Exit4.OutsideIran;
				}
				return true;
			}
			return false;
		}
	}

	private static string Flag(bool yes)
	{
		if (!yes)
		{
			return "دریافت نشد";
		}
		return "دریافت شد";
	}

	public override string ToString()
	{
		string text = (MethodUsed.HasValue ? ("حالت اتصال: " + MethodUsed.Value.DisplayName() + Environment.NewLine) : "");
		string text2 = (Tunnel.HasValue ? ("پروتکل گزارش\u200cشده\u0654 کلاینت: " + Tunnel.Value.ToString() + Environment.NewLine) : "");
		string text3 = (string.IsNullOrEmpty(ActiveDns) ? "" : ("DNS فعال داخل تونل (بدون نشت): " + ((ActiveDns == "8.8.8.8") ? "8.8.8.8 (فالبک داخل تونل)" : (ActiveDns + " (پیش\u200cفرض داخل تونل)")) + Environment.NewLine));
		string text4 = (string.IsNullOrEmpty(RoutingSummary) ? "" : ("مسیریابی هوشمند: " + RoutingSummary + Environment.NewLine));
		string text5 = ((AttemptedGateway == null) ? "" : ("دروازه\u0654 درخواستی این نمونه: " + AttemptedGateway + Environment.NewLine));
		string text6 = ((AttemptedIngress == null) ? "" : ("ورودی درخواستی WARP (UDP، نه IP خروج): " + AttemptedIngress + Environment.NewLine));
		string text7 = "خروجی IPv4:  " + (Exit4?.ToString() ?? "عبور از WARP تأیید نشد") + Environment.NewLine;
		string text8 = "خروجی IPv6:  " + (Exit6?.ToString() ?? "عبور از WARP تأیید نشد") + Environment.NewLine;
		string text9 = "پاسخ DNS داخل تونل برای مقصد آزمون:   A: " + Flag(A) + "   AAAA: " + Flag(AAAA);
		string text10 = ((FailureStatus == null) ? "" : (Environment.NewLine + FailureStatus));
		return text + text2 + text3 + text4 + text5 + text6 + text7 + text8 + text9 + text10;
	}
}
