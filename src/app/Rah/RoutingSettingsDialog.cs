using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Rah;

internal sealed class RoutingSettingsDialog : Form
{
	private readonly CheckBox smartIranDirectBox = new CheckBox
	{
		Text = "عبور مستقیم پیش\u200cفرض دامنه\u200cهای .ir و خدمات بانکی/داخلی (بدون عبور از تونل)",
		AutoSize = true,
		Font = new Font("Segoe UI", 9.5f, (FontStyle)1)
	};

	private readonly TextBox directSitesBox = CreateRuleTextBox();

	private readonly TextBox tunnelSitesBox = CreateRuleTextBox();

	private readonly TextBox directAppsBox = CreateRuleTextBox();

	private readonly TextBox tunnelAppsBox = CreateRuleTextBox();

	internal RoutingSettingsDialog(AppConfig config, ErrorStore errorStore)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_0033: Expected O, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected O, but got Unknown
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Expected O, but got Unknown
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Expected O, but got Unknown
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Expected O, but got Unknown
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Expected O, but got Unknown
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Expected O, but got Unknown
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Expected O, but got Unknown
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Expected O, but got Unknown
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Expected O, but got Unknown
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Expected O, but got Unknown
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Expected O, but got Unknown
		//IL_02fb: Expected O, but got Unknown
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Expected O, but got Unknown
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Expected O, but got Unknown
		//IL_035a: Unknown result type (might be due to invalid IL or missing references)
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Expected O, but got Unknown
		RoutingSettingsDialog routingSettingsDialog = this;
		((Control)this).Text = "مسیریابی هوشمند سایت\u200cها و برنامه\u200cها (Split Tunnel)";
		((Control)this).RightToLeft = (RightToLeft)1;
		((Form)this).RightToLeftLayout = true;
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Form)this).FormBorderStyle = (FormBorderStyle)4;
		((Control)this).MinimumSize = new Size(680, 480);
		((Form)this).ClientSize = new Size(720, 520);
		((Form)this).StartPosition = (FormStartPosition)4;
		((Control)this).Font = new Font("Segoe UI", 9.5f);
		RoutingProfileSnapshot routingSnapshot = config.GetRoutingSnapshot();
		smartIranDirectBox.Checked = routingSnapshot.SmartIranDirect;
		((Control)directSitesBox).Text = string.Join(Environment.NewLine, routingSnapshot.DirectSites);
		((Control)tunnelSitesBox).Text = string.Join(Environment.NewLine, routingSnapshot.TunnelSites);
		((Control)directAppsBox).Text = string.Join(Environment.NewLine, routingSnapshot.DirectApps);
		((Control)tunnelAppsBox).Text = string.Join(Environment.NewLine, routingSnapshot.TunnelApps);
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 1,
			RowCount = 4,
			Padding = new Padding(14)
		};
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		((Control)this).Controls.Add((Control)(object)val);
		val.Controls.Add((Control)(object)smartIranDirectBox, 0, 0);
		TabControl val2 = new TabControl
		{
			Dock = (DockStyle)5,
			Margin = new Padding(0, 8, 0, 8)
		};
		TabPage val3 = new TabPage("سایت\u200cها، دامنه\u200cها و IP / CIDR");
		((Control)val3).Controls.Add(BuildSitesPane());
		TabPage val4 = new TabPage("برنامه\u200cها (.exe)");
		((Control)val4).Controls.Add(BuildAppsPane());
		val2.TabPages.Add(val3);
		val2.TabPages.Add(val4);
		val.Controls.Add((Control)(object)val2, 0, 1);
		Label val5 = new Label
		{
			Text = "یادداشت فنی: قوانین «داخل تونل» اولویت بالاتری نسبت به «خارج از تونل» و استثنای پیش\u200cفرض .ir دارند. نشانی\u200cهای DNS تونل (۱.۱.۱.۱ و ۸.۸.۸.۸) همواره داخل تونل محافظت می\u200cشوند.",
			ForeColor = Color.DimGray,
			AutoSize = true,
			Padding = new Padding(0, 2, 0, 8)
		};
		val.Controls.Add((Control)(object)val5, 0, 2);
		Button val6 = new Button
		{
			Text = "ذخیره و اعمال",
			AutoSize = true,
			Font = new Font("Segoe UI", 9.5f, (FontStyle)1)
		};
		Button val7 = new Button
		{
			Text = "بازگردانی به پیش\u200cفرض (.ir مستقیم)",
			AutoSize = true
		};
		Button val8 = new Button
		{
			Text = "انصراف",
			AutoSize = true,
			DialogResult = (DialogResult)2
		};
		((Control)val7).Click += delegate
		{
			routingSettingsDialog.smartIranDirectBox.Checked = true;
			((TextBoxBase)routingSettingsDialog.directSitesBox).Clear();
			((TextBoxBase)routingSettingsDialog.tunnelSitesBox).Clear();
			((TextBoxBase)routingSettingsDialog.directAppsBox).Clear();
			((TextBoxBase)routingSettingsDialog.tunnelAppsBox).Clear();
		};
		((Control)val6).Click += delegate
		{
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				List<string> newDirectSites = ParseAndCheckTargets(((Control)routingSettingsDialog.directSitesBox).Text, isDirect: true);
				List<string> newTunnelSites = ParseAndCheckTargets(((Control)routingSettingsDialog.tunnelSitesBox).Text, isDirect: false);
				List<string> newDirectApps = ParseAndCheckApps(((Control)routingSettingsDialog.directAppsBox).Text);
				List<string> newTunnelApps = ParseAndCheckApps(((Control)routingSettingsDialog.tunnelAppsBox).Text);
				config.UpdateRoutingProfile(routingSettingsDialog.smartIranDirectBox.Checked, newDirectSites, newTunnelSites, newDirectApps, newTunnelApps);
				((Form)routingSettingsDialog).DialogResult = (DialogResult)1;
			}
			catch (Notice notice)
			{
				errorStore.Record(notice, "RoutingSettings", "SplitTunnel");
				MessageBox.Show((IWin32Window)(object)routingSettingsDialog, notice.Message, ((Control)routingSettingsDialog).Text);
			}
		};
		FlowLayoutPanel val9 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true
		};
		((Control)val9).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val6,
			(Control)val7,
			(Control)val8
		});
		val.Controls.Add((Control)(object)val9, 0, 3);
		((Form)this).CancelButton = (IButtonControl)(object)val8;
	}

	private Control BuildSitesPane()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected O, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Expected O, but got Unknown
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected O, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Expected O, but got Unknown
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 2,
			RowCount = 2,
			Padding = new Padding(8)
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 50f));
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 50f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)2, 100f));
		val.Controls.Add((Control)new Label
		{
			Text = "سایت\u200cها / IPهای خارج از تونل (مستقیم — هر خط یک مورد):\nمثال: example.com یا 185.88.152.0/22",
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 6)
		}, 0, 0);
		val.Controls.Add((Control)new Label
		{
			Text = "سایت\u200cها / IPهای داخل تونل (اجباری از مسیر WARP):\nمثال: myservice.ir یا api.example.com",
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 6)
		}, 1, 0);
		val.Controls.Add((Control)(object)directSitesBox, 0, 1);
		val.Controls.Add((Control)(object)tunnelSitesBox, 1, 1);
		return (Control)val;
	}

	private Control BuildAppsPane()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected O, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Expected O, but got Unknown
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Expected O, but got Unknown
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected O, but got Unknown
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Expected O, but got Unknown
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Expected O, but got Unknown
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Expected O, but got Unknown
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Expected O, but got Unknown
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Expected O, but got Unknown
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 2,
			RowCount = 4,
			Padding = new Padding(8)
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 50f));
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 50f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.Controls.Add((Control)new Label
		{
			Text = "برنامه\u200cهای خارج از تونل (مستقیم — نام یا مسیر .exe):",
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 6)
		}, 0, 0);
		val.Controls.Add((Control)new Label
		{
			Text = "برنامه\u200cهای داخل تونل (عبور از WARP — نام یا مسیر .exe):",
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 6)
		}, 1, 0);
		val.Controls.Add((Control)(object)directAppsBox, 0, 1);
		val.Controls.Add((Control)(object)tunnelAppsBox, 1, 1);
		Button val2 = new Button
		{
			Text = "انتخاب فایل .exe برای خارج تونل…",
			AutoSize = true
		};
		((Control)val2).Click += delegate
		{
			PickExecutableInto(directAppsBox);
		};
		val.Controls.Add((Control)(object)val2, 0, 2);
		Button val3 = new Button
		{
			Text = "انتخاب فایل .exe برای داخل تونل…",
			AutoSize = true
		};
		((Control)val3).Click += delegate
		{
			PickExecutableInto(tunnelAppsBox);
		};
		val.Controls.Add((Control)(object)val3, 1, 2);
		Label val4 = new Label
		{
			Text = "توجه: کلاینت رسمی warp-cli ویندوز در سطح مقصد (دامنه و IP/CIDR) مسیریابی می\u200cکند؛ راه برای برنامه\u200cهای انتخابی، دامنه\u200cهای شناخته\u200cشده (مانند Telegram، Discord، Steam، Spotify، Rubika، Bale، Eitaa) و مقاصد فعال TCP همان پردازش در حال اجرا را همگام می\u200cکند.",
			ForeColor = Color.DimGray,
			AutoSize = true,
			Padding = new Padding(0, 6, 0, 0)
		};
		val.Controls.Add((Control)(object)val4, 0, 3);
		val.SetColumnSpan((Control)(object)val4, 2);
		return (Control)val;
	}

	private void PickExecutableInto(TextBox targetBox)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected O, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Invalid comparison between Unknown and I4
		OpenFileDialog val = new OpenFileDialog
		{
			Filter = "برنامه\u200cهای ویندوز (*.exe)|*.exe|همه\u0654 فایل\u200cها (*.*)|*.*",
			Title = "انتخاب فایل اجرایی برنامه"
		};
		try
		{
			if ((int)((CommonDialog)val).ShowDialog((IWin32Window)(object)this) == 1 && !string.IsNullOrWhiteSpace(((FileDialog)val).FileName))
			{
				string fileName = Path.GetFileName(((FileDialog)val).FileName);
				string text = ((Control)targetBox).Text.Trim();
				((Control)targetBox).Text = ((text.Length == 0) ? fileName : (text + Environment.NewLine + fileName));
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private static List<string> ParseAndCheckTargets(string rawMultiline, bool isDirect)
	{
		List<string> list = new List<string>();
		string[] array = (rawMultiline ?? "").Split(new char[4] { '\r', '\n', ',', '،' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0 && !text.StartsWith("#", StringComparison.Ordinal))
			{
				var (isIpOrCidr, text2) = SplitTunnelManager.ParseAndValidateTargetRule(text);
				if (isDirect)
				{
					SplitTunnelManager.ValidateDirectTargetNotProtected(isIpOrCidr, text2);
				}
				if (!list.Contains<string>(text2, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(text2);
				}
			}
		}
		return list;
	}

	private static List<string> ParseAndCheckApps(string rawMultiline)
	{
		List<string> list = new List<string>();
		string[] array = (rawMultiline ?? "").Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0 && !text.StartsWith("#", StringComparison.Ordinal))
			{
				string text2 = SplitTunnelManager.NormalizeAndValidateAppRule(text);
				if (!list.Contains<string>(text2, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(text2);
				}
			}
		}
		return list;
	}

	private static TextBox CreateRuleTextBox()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Expected O, but got Unknown
		return new TextBox
		{
			Dock = (DockStyle)5,
			Multiline = true,
			ScrollBars = (ScrollBars)2,
			RightToLeft = (RightToLeft)0,
			AcceptsReturn = true
		};
	}
}
