using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rah;

internal sealed class MainForm : Form
{
	internal const string Version = "0.9.0";
	const string Telegram = "https://t.me/rahvpnconnect";
	static readonly Color Bg = Color.FromArgb(15, 23, 42), Card = Color.FromArgb(30, 41, 59), Fg = Color.FromArgb(226, 232, 240),
		Dim = Color.FromArgb(148, 163, 184), Green = Color.FromArgb(34, 197, 94), Red = Color.FromArgb(239, 68, 68), Amber = Color.FromArgb(245, 158, 11), Blue = Color.FromArgb(59, 130, 246);
	static readonly string[] ModeNames = { "خودکار (اولویت با رفع فیلتر و تحریم)", "رفع فیلتر و تحریم کامل", "WireGuard (سریع)", "MASQUE (پایدار)", "Psiphon" };

	readonly Label badge, method, info;
	readonly RoundButton power;
	readonly ComboBox mode;
	readonly CheckBox irDirect;
	readonly TextBox logBox;
	readonly System.Windows.Forms.Timer watch = new() { Interval = 3000 };
	Tunnel tunnel; CancellationTokenSource cts; bool busy;
	static readonly string SettingsFile = Path.Combine(Paths.Root, "settings.txt");

	internal MainForm()
	{
		Text = "راه VPN " + Version;
		Font = new Font("Segoe UI", 10f);
		BackColor = Bg; ForeColor = Fg;
		RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
		FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
		ClientSize = new Size(420, 640); StartPosition = FormStartPosition.CenterScreen;
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

		Controls.Add(Lbl("راه", 22f, FontStyle.Bold, Fg, 24, 18, 200, 44));
		Controls.Add(Lbl("v" + Version, 9f, FontStyle.Regular, Dim, 24, 58, 200, 20));
		badge = Lbl("● قطع", 10f, FontStyle.Bold, Red, 250, 26, 146, 28); badge.TextAlign = ContentAlignment.MiddleLeft;
		Controls.Add(badge);

		power = new RoundButton { Text = "اتصال", Bounds = new Rectangle(110, 100, 200, 200) };
		power.Click += async (s, e) => await Toggle();
		Controls.Add(power);

		method = Lbl("", 12f, FontStyle.Bold, Fg, 20, 312, 380, 28); method.TextAlign = ContentAlignment.MiddleCenter;
		info = Lbl("روی دکمه بزنید", 9.5f, FontStyle.Regular, Dim, 20, 340, 380, 24); info.TextAlign = ContentAlignment.MiddleCenter;
		Controls.Add(method); Controls.Add(info);

		var panel = new Panel { Bounds = new Rectangle(20, 376, 380, 92), BackColor = Card };
		panel.Controls.Add(Lbl("حالت اتصال", 9f, FontStyle.Regular, Dim, 14, 8, 352, 20));
		mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Bg, ForeColor = Fg, Bounds = new Rectangle(14, 30, 352, 28) };
		mode.Items.AddRange(ModeNames);
		irDirect = new CheckBox { Text = "سایت‌های .ir مستقیم (بدون تونل)", Checked = true, ForeColor = Dim, Bounds = new Rectangle(14, 62, 352, 24) };
		panel.Controls.Add(mode); panel.Controls.Add(irDirect);
		Controls.Add(panel);

		logBox = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Card, ForeColor = Dim,
			Font = new Font("Segoe UI", 8.5f), Bounds = new Rectangle(20, 480, 380, 112), RightToLeft = RightToLeft.Yes };
		Controls.Add(logBox);

		var about = new LinkLabel { Text = "درباره ما (کانال تلگرام)", LinkColor = Blue, ActiveLinkColor = Fg, Bounds = new Rectangle(20, 604, 380, 24), TextAlign = ContentAlignment.MiddleCenter };
		about.LinkClicked += (s, e) => { try { System.Diagnostics.Process.Start(Telegram); } catch { Clipboard.SetText(Telegram); } };
		Controls.Add(about);

		LoadSettings();
		watch.Tick += (s, e) => { if (tunnel != null && !busy && !tunnel.Alive) { Log("اتصال افتاد؛ اتصال دوباره…"); _ = Reconnect(); } };
		FormClosing += (s, e) => { SaveSettings(); cts?.Cancel(); tunnel?.Dispose(); };
	}

	static Label Lbl(string t, float size, FontStyle st, Color c, int x, int y, int w, int h) =>
		new() { Text = t, Font = new Font("Segoe UI", size, st), ForeColor = c, BackColor = Color.Transparent, Bounds = new Rectangle(x, y, w, h) };

	void Log(string m)
	{
		if (InvokeRequired) { BeginInvoke(new Action(() => Log(m))); return; }
		logBox.AppendText($"{DateTime.Now:HH:mm:ss}  {m}\r\n");
	}

	void SetState(string b, Color c, string btn, Color ring)
	{
		badge.Text = "● " + b; badge.ForeColor = c; power.Text = btn; power.Ring = ring; power.Invalidate();
	}

	async Task Toggle()
	{
		if (busy) { cts?.Cancel(); return; }
		if (tunnel != null) { Disconnect(); return; }
		await Connect();
	}

	async Task Reconnect() { Disconnect(); await Connect(); }

	async Task Connect()
	{
		busy = true; mode.Enabled = irDirect.Enabled = false;
		SetState("در حال اتصال", Amber, "لغو", Amber);
		method.Text = ""; info.Text = "همهٔ روش‌ها هم‌زمان امتحان می‌شوند…";
		cts = new CancellationTokenSource(TimeSpan.FromMinutes(4));
		tunnel = new Tunnel();
		try
		{
			var t = await Task.Run(() => tunnel.ConnectAsync((Mode)mode.SelectedIndex, irDirect.Checked, new Progress<string>(Log), cts.Token));
			var a = tunnel.Active;
			SetState("متصل", Green, "قطع", Green);
			method.Text = a.Title;
			info.Text = $"روش {a.Name} • {a.Took.TotalSeconds:0} ثانیه • IP {t?.Ip} ({t?.Loc})";
			Log($"متصل: {a.Title} از طریق {a.Name} — خروجی {t?.Loc}/{t?.Colo} warp={t?.Warp}");
			watch.Start();
		}
		catch (Exception ex)
		{
			tunnel?.Dispose(); tunnel = null;
			SetState("قطع", Red, "اتصال", Red);
			info.Text = ex is OperationCanceledException ? "لغو شد" : "وصل نشد";
			if (!(ex is OperationCanceledException)) Log("خطا: " + ex.Message);
		}
		finally { busy = false; mode.Enabled = irDirect.Enabled = true; }
	}

	void Disconnect()
	{
		watch.Stop(); tunnel?.Dispose(); tunnel = null;
		SetState("قطع", Red, "اتصال", Red); method.Text = ""; info.Text = "قطع شد"; Log("قطع شد");
	}

	void LoadSettings()
	{
		mode.SelectedIndex = 0;
		try { var s = File.ReadAllLines(SettingsFile); mode.SelectedIndex = Math.Min(int.Parse(s[0]), ModeNames.Length - 1); irDirect.Checked = s[1] == "1"; } catch { }
	}
	void SaveSettings()
	{
		try { Directory.CreateDirectory(Paths.Root); File.WriteAllLines(SettingsFile, new[] { mode.SelectedIndex.ToString(), irDirect.Checked ? "1" : "0" }); } catch { }
	}
}

/// <summary>دکمهٔ گرد بزرگ (کلاس BUTTON ویندوز حفظ می‌شود تا تست خودکار هم کلیکش کند).</summary>
internal sealed class RoundButton : Button
{
	internal Color Ring = Color.FromArgb(239, 68, 68);
	public RoundButton()
	{
		FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
	}
	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		using var p = new GraphicsPath(); p.AddEllipse(0, 0, Width, Height); Region = new Region(p);
	}
	protected override void OnPaint(PaintEventArgs e)
	{
		var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
		g.Clear(Parent?.BackColor ?? Color.Black);
		var r = new Rectangle(6, 6, Width - 13, Height - 13);
		using (var b = new LinearGradientBrush(r, Color.FromArgb(51, 65, 85), Color.FromArgb(30, 41, 59), 90f)) g.FillEllipse(b, r);
		using (var pen = new Pen(Ring, 6f)) g.DrawEllipse(pen, r);
		var icon = new Rectangle(Width / 2 - 22, Height / 2 - 48, 44, 44);
		using (var pen = new Pen(Ring, 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
		{
			g.DrawArc(pen, icon, -60, 300);
			g.DrawLine(pen, Width / 2, icon.Top - 6, Width / 2, icon.Top + 16);
		}
		TextRenderer.DrawText(g, Text, new Font("Segoe UI", 16f, FontStyle.Bold), new Rectangle(0, Height / 2 + 8, Width, 40), Color.FromArgb(226, 232, 240),
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
