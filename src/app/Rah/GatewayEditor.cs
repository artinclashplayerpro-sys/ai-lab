using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Rah;

internal sealed class GatewayEditor : Form
{
	private readonly ComboBox country = new ComboBox
	{
		DropDownStyle = (ComboBoxStyle)2,
		Dock = (DockStyle)5
	};

	private readonly TextBox name = new TextBox
	{
		MaxLength = 40,
		Dock = (DockStyle)5
	};

	private readonly TextBox cidr = new TextBox
	{
		MaxLength = 64,
		Dock = (DockStyle)5,
		RightToLeft = (RightToLeft)0
	};

	internal PersonalGateway Entry { get; private set; }

	internal GatewayEditor(Action<Notice> onError = null)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected O, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected O, but got Unknown
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected O, but got Unknown
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Expected O, but got Unknown
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Expected O, but got Unknown
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Expected O, but got Unknown
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Expected O, but got Unknown
		GatewayEditor gatewayEditor = this;
		((Control)this).Text = "افزودن دروازه\u0654 شخصی";
		((Control)this).RightToLeft = (RightToLeft)1;
		((Form)this).RightToLeftLayout = true;
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Form)this).FormBorderStyle = (FormBorderStyle)3;
		((Form)this).MinimizeBox = false;
		((Form)this).MaximizeBox = false;
		((Form)this).StartPosition = (FormStartPosition)4;
		((Form)this).ClientSize = new Size(485, 232);
		TableLayoutPanel layout = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 2,
			RowCount = 5,
			Padding = new Padding(12)
		};
		layout.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		layout.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		((Control)this).Controls.Add((Control)(object)layout);
		Label val = new Label
		{
			Text = "کشور را شما مشخص می\u200cکنید؛ کشور خروجی WARP جداگانه سنجیده می\u200cشود.",
			AutoSize = true
		};
		layout.Controls.Add((Control)(object)val, 0, 0);
		layout.SetColumnSpan((Control)(object)val, 2);
		foreach (string countryCode in ExitCountry.CountryCodes)
		{
			string text = countryCode;
			try
			{
				text = text + " — " + new RegionInfo(countryCode).DisplayName;
			}
			catch (ArgumentException)
			{
			}
			country.Items.Add((object)text);
		}
		Row(1, "کشور / منطقه:", (Control)(object)country);
		Row(2, "نام (اختیاری):", (Control)(object)name);
		Row(3, "پیشوند عمومی \u200e/96:", (Control)(object)cidr);
		Button val2 = new Button
		{
			Text = "ذخیره",
			AutoSize = true
		};
		Button val3 = new Button
		{
			Text = "انصراف",
			AutoSize = true,
			DialogResult = (DialogResult)2
		};
		FlowLayoutPanel val4 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5
		};
		((Control)val4).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)val2,
			(Control)val3
		});
		layout.Controls.Add((Control)(object)val4, 1, 4);
		((Form)this).AcceptButton = (IButtonControl)(object)val2;
		((Form)this).CancelButton = (IButtonControl)(object)val3;
		((Control)val2).Click += delegate
		{
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				gatewayEditor.Entry = new PersonalGateway((gatewayEditor.country.SelectedItem as string)?.Substring(0, 2), ((Control)gatewayEditor.name).Text, ((Control)gatewayEditor.cidr).Text);
				((Form)gatewayEditor).DialogResult = (DialogResult)1;
			}
			catch (Notice notice)
			{
				onError?.Invoke(notice);
				MessageBox.Show((IWin32Window)(object)gatewayEditor, notice.Message, ((Control)gatewayEditor).Text);
			}
		};
		void Row(int index, string title, Control input)
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Expected O, but got Unknown
			layout.Controls.Add((Control)new Label
			{
				Text = title,
				AutoSize = true
			}, 0, index);
			layout.Controls.Add(input, 1, index);
		}
	}
}
