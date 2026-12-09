using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rah;

internal sealed class EndpointSettingsDialog : Form
{
	private readonly TextBox configsUrlBox = new TextBox
	{
		Dock = (DockStyle)5,
		RightToLeft = (RightToLeft)0,
		MaxLength = 340
	};

	private readonly TextBox releasesUrlBox = new TextBox
	{
		Dock = (DockStyle)5,
		RightToLeft = (RightToLeft)0,
		MaxLength = 340
	};

	private readonly TextBox workerUrlBox = new TextBox
	{
		Dock = (DockStyle)5,
		RightToLeft = (RightToLeft)0,
		MaxLength = 340
	};

	internal EndpointSettingsDialog(AppConfig config, ErrorStore errorStore, Func<Task> onManualSync)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Expected O, but got Unknown
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected O, but got Unknown
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Expected O, but got Unknown
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Expected O, but got Unknown
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Expected O, but got Unknown
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Expected O, but got Unknown
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected O, but got Unknown
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Expected O, but got Unknown
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Expected O, but got Unknown
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Expected O, but got Unknown
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Expected O, but got Unknown
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Expected O, but got Unknown
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_0340: Expected O, but got Unknown
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Expected O, but got Unknown
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Expected O, but got Unknown
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cb: Expected O, but got Unknown
		EndpointSettingsDialog endpointSettingsDialog = this;
		((Control)this).Text = "تنظیمات سرور، بروزرسانی ساعتی و گزارش خطاها";
		((Control)this).RightToLeft = (RightToLeft)1;
		((Form)this).RightToLeftLayout = true;
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Form)this).FormBorderStyle = (FormBorderStyle)3;
		((Form)this).MinimizeBox = false;
		((Form)this).MaximizeBox = false;
		((Form)this).StartPosition = (FormStartPosition)4;
		((Form)this).ClientSize = new Size(640, 345);
		((Control)this).Font = new Font("Segoe UI", 9.5f);
		((Control)configsUrlBox).Text = config.GitHubConfigsUrl;
		((Control)releasesUrlBox).Text = config.GitHubReleasesUrl;
		((Control)workerUrlBox).Text = config.WorkerUrl;
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 2,
			RowCount = 7,
			Padding = new Padding(14)
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		((Control)this).Controls.Add((Control)(object)val);
		Label infoLabel = new Label
		{
			Text = BuildInfoSummary(config, errorStore),
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 8)
		};
		val.Controls.Add((Control)(object)infoLabel, 0, 0);
		val.SetColumnSpan((Control)(object)infoLabel, 2);
		AddRow(val, 1, "نشانی پیکربندی و دستورات (configs.json):", (Control)(object)configsUrlBox);
		AddRow(val, 2, "نشانی بررسی ساعتی ریلیس\u200cها (Releases):", (Control)(object)releasesUrlBox);
		AddRow(val, 3, "نشانی ورکر کلادفلر (آمار و خطاها):", (Control)(object)workerUrlBox);
		Label val2 = new Label
		{
			Text = "نکته: اگر در فایل configs.json مقدار workerUrl تنظیم شود، آدرس ورکر به صورت خودکار روی کلاینت\u200cها به\u200cروز می\u200cشود. خطاهای تکراری با کد یکتا تجمیع می\u200cشوند.",
			AutoSize = true,
			ForeColor = Color.DimGray,
			Padding = new Padding(0, 6, 0, 8)
		};
		val.Controls.Add((Control)(object)val2, 0, 4);
		val.SetColumnSpan((Control)(object)val2, 2);
		Button val3 = new Button
		{
			Text = "باز کردن پوشه\u0654 محلی خطاها",
			AutoSize = true
		};
		((Control)val3).Click += delegate
		{
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				Directory.CreateDirectory(errorStore.DirectoryPath);
				Process.Start("explorer.exe", errorStore.DirectoryPath);
			}
			catch
			{
				MessageBox.Show((IWin32Window)(object)endpointSettingsDialog, errorStore.DirectoryPath, "مسیر پوشه\u0654 خطاها");
			}
		};
		Button syncNowBtn = new Button
		{
			Text = "بررسی بروزرسانی و ارسال صف خطا هم\u200cاکنون",
			AutoSize = true
		};
		((Control)syncNowBtn).Click += async delegate
		{
			((Control)syncNowBtn).Enabled = false;
			try
			{
				if (onManualSync != null)
				{
					await onManualSync();
				}
				((Control)endpointSettingsDialog.workerUrlBox).Text = config.WorkerUrl;
				((Control)infoLabel).Text = BuildInfoSummary(config, errorStore);
			}
			finally
			{
				((Control)syncNowBtn).Enabled = true;
			}
		};
		Button val4 = new Button
		{
			Text = "نشانی\u200cهای پیش\u200cفرض گیت\u200cهاب",
			AutoSize = true
		};
		((Control)val4).Click += delegate
		{
			((Control)endpointSettingsDialog.configsUrlBox).Text = "https://raw.githubusercontent.com/godplayerat-debug/my-configs/refs/heads/main/configs.json";
			((Control)endpointSettingsDialog.releasesUrlBox).Text = "https://github.com/godplayerat-debug/my-configs/releases/";
		};
		FlowLayoutPanel val5 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true
		};
		((Control)val5).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val3,
			(Control)syncNowBtn,
			(Control)val4
		});
		val.Controls.Add((Control)(object)val5, 0, 5);
		val.SetColumnSpan((Control)(object)val5, 2);
		Button val6 = new Button
		{
			Text = "ذخیره",
			AutoSize = true
		};
		Button val7 = new Button
		{
			Text = "بستن",
			AutoSize = true,
			DialogResult = (DialogResult)2
		};
		FlowLayoutPanel val8 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true
		};
		((Control)val8).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)val6,
			(Control)val7
		});
		val.Controls.Add((Control)(object)val8, 1, 6);
		((Form)this).AcceptButton = (IButtonControl)(object)val6;
		((Form)this).CancelButton = (IButtonControl)(object)val7;
		((Control)val6).Click += delegate
		{
			//IL_007d: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				config.UpdateEndpoints(((Control)endpointSettingsDialog.configsUrlBox).Text, ((Control)endpointSettingsDialog.releasesUrlBox).Text, ((Control)endpointSettingsDialog.workerUrlBox).Text);
				((Form)endpointSettingsDialog).DialogResult = (DialogResult)1;
			}
			catch (Notice notice)
			{
				errorStore.Record(notice, "Settings", "None");
				MessageBox.Show((IWin32Window)(object)endpointSettingsDialog, notice.Message, ((Control)endpointSettingsDialog).Text);
			}
		};
	}

	private static string BuildInfoSummary(AppConfig config, ErrorStore errorStore)
	{
		return "شناسه\u0654 یکتای کلاینت (بدون داده\u0654 هویتی): " + config.GetOrCreateClientId() + Environment.NewLine + "صف خطاهای ذخیره\u200cشده\u0654 محلی در انتظار ارسال به ورکر: " + errorStore.PendingDistinctCount + " کد/اثرانگشت یکتا (" + errorStore.PendingTotalOccurrences + " رخداد کل)";
	}

	private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		layout.Controls.Add((Control)new Label
		{
			Text = label,
			AutoSize = true,
			Anchor = (AnchorStyles)8,
			Padding = new Padding(0, 5, 0, 0)
		}, 0, row);
		layout.Controls.Add(control, 1, row);
	}
}
