using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Rah;

internal sealed class AboutDialog : Form
{
	internal AboutDialog(AppConfig config)
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Expected O, but got Unknown
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected O, but got Unknown
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Expected O, but got Unknown
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Expected O, but got Unknown
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Expected O, but got Unknown
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Expected O, but got Unknown
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Expected O, but got Unknown
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Expected O, but got Unknown
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Expected O, but got Unknown
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Expected O, but got Unknown
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Expected O, but got Unknown
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Expected O, but got Unknown
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Expected O, but got Unknown
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0301: Expected O, but got Unknown
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Expected O, but got Unknown
		//IL_0323: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0345: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Expected O, but got Unknown
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_037c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Expected O, but got Unknown
		AboutDialog aboutDialog = this;
		((Control)this).Text = "درباره\u0654 ما — راه (Rah VPN)";
		((Control)this).RightToLeft = (RightToLeft)1;
		((Form)this).RightToLeftLayout = true;
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Form)this).FormBorderStyle = (FormBorderStyle)3;
		((Form)this).MinimizeBox = false;
		((Form)this).MaximizeBox = false;
		((Form)this).StartPosition = (FormStartPosition)4;
		((Form)this).ClientSize = new Size(520, 320);
		((Control)this).Font = new Font("Segoe UI", 9.5f);
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 1,
			RowCount = 6,
			Padding = new Padding(18)
		};
		((Control)this).Controls.Add((Control)(object)val);
		Label val2 = new Label
		{
			Text = "راه (Rah VPN) برای ویندوز • نسخه\u0654 0.8.0-beta-Standalone",
			Font = new Font("Segoe UI", 13f, (FontStyle)1),
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 8)
		};
		val.Controls.Add((Control)(object)val2, 0, 0);
		Label val3 = new Label();
		((Control)val3).Text = "رابط مستقل با موتور Aether + sing-box (بدون وابستگی به Cloudflare WARP)" + Environment.NewLine + "• حالت\u200cهای اتصال: خودکار هوشمند | مستقیم (Aether SOCKS5) | Gool (پروکسی داخلی) | رفع فیلتر کامل (NAT64 چندگانه)" + Environment.NewLine + "• سامانه\u0654 DNS بدون نشت: DoH امن با fallback‌های متعدد از داخل تونل" + Environment.NewLine + "• مسیریابی هوشمند: Split-Tunnel پیشرفته با مدیریت دامنه\u200cهای .ir و برنامه\u200cها";
		((Control)val3).AutoSize = true;
		((Control)val3).Padding = new Padding(0, 0, 0, 12);
		Label val4 = val3;
		val.Controls.Add((Control)(object)val4, 0, 1);
		Panel val5 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = Color.FromArgb(235, 245, 255),
			Padding = new Padding(12, 10, 12, 10),
			AutoSize = true
		};
		FlowLayoutPanel val6 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			FlowDirection = (FlowDirection)2
		};
		Label val7 = new Label
		{
			Text = "کانال رسمی تلگرام ما:",
			Font = new Font("Segoe UI", 9.5f, (FontStyle)1),
			AutoSize = true,
			Margin = new Padding(0, 4, 0, 0)
		};
		LinkLabel val8 = new LinkLabel
		{
			Text = "https://t.me/rahvpnconnect",
			RightToLeft = (RightToLeft)0,
			AutoSize = true,
			Font = new Font("Segoe UI", 10f, (FontStyle)1),
			Margin = new Padding(8, 3, 8, 0)
		};
		val8.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
		{
			aboutDialog.OpenExternalUrl("https://t.me/rahvpnconnect");
		};
		Button val9 = new Button
		{
			Text = "کپی لینک",
			AutoSize = true
		};
		((Control)val9).Click += delegate
		{
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				Clipboard.SetText("https://t.me/rahvpnconnect");
				MessageBox.Show((IWin32Window)(object)aboutDialog, "نشانی کانال تلگرام در حافظه کپی شد:\nhttps://t.me/rahvpnconnect", "درباره\u0654 ما");
			}
			catch
			{
			}
		};
		((Control)val6).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val7,
			(Control)val8,
			(Control)val9
		});
		((Control)val5).Controls.Add((Control)(object)val6);
		val.Controls.Add((Control)(object)val5, 0, 2);
		LinkLabel val10 = new LinkLabel
		{
			Text = "مشاهده\u0654 آخرین نسخه\u200cها و ریلیس\u200cهای رسمی در گیت\u200cهاب",
			AutoSize = true,
			Padding = new Padding(0, 10, 0, 6)
		};
		val10.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
		{
			aboutDialog.OpenExternalUrl(config.GitHubReleasesUrl);
		};
		val.Controls.Add((Control)(object)val10, 0, 3);
		Label val11 = new Label
		{
			Text = "حریم خصوصی: شناسه\u200cهای آماری کاملا\u064b تصادفی و بدون اطلاعات هویتی هستند.",
			ForeColor = Color.DimGray,
			AutoSize = true,
			Padding = new Padding(0, 4, 0, 8)
		};
		val.Controls.Add((Control)(object)val11, 0, 4);
		Button val12 = new Button
		{
			Text = "بستن",
			AutoSize = true,
			DialogResult = (DialogResult)1,
			Anchor = (AnchorStyles)4
		};
		val.Controls.Add((Control)(object)val12, 0, 5);
		((Form)this).AcceptButton = (IButtonControl)(object)val12;
		((Form)this).CancelButton = (IButtonControl)(object)val12;
	}

	private void OpenExternalUrl(string url)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		if (!AppConfig.ValidHttpsUrl(url))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch
		{
			MessageBox.Show((IWin32Window)(object)this, url, "نشانی اینترنتی");
		}
	}
}
