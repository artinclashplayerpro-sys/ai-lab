using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rah;

internal sealed class MainForm : Form
{
	internal const string Version = "0.10.5";
	const string Telegram = "https://t.me/rahvpnconnect";
	static readonly Color Bg = Color.FromArgb(15, 23, 42), Card = Color.FromArgb(30, 41, 59), Fg = Color.FromArgb(226, 232, 240),
		Dim = Color.FromArgb(148, 163, 184), Green = Color.FromArgb(34, 197, 94), Red = Color.FromArgb(239, 68, 68), Amber = Color.FromArgb(245, 158, 11), Blue = Color.FromArgb(59, 130, 246);
	static readonly string[] ModeNames = { "خودکار (اولویت با خروجی غیرایرانی)", "اتصال با NAT64 (نیاز به IPv6)", "WireGuard (سریع)", "MASQUE (پایدار)", "Psiphon" };

	readonly Label badge, method, info;
	readonly LinkLabel banner;
	readonly System.Windows.Forms.Timer remoteTimer = new() { Interval = 3600_000 }, beatTimer = new() { Interval = 600_000 };
	Remote.Info remote; string bannerUrl; readonly System.Collections.Generic.HashSet<string> seen = new();
	readonly RoundButton power;
	readonly ComboBox mode, region;
	static readonly (string Code, string Name)[] Regions = {
		("", "کشور: خودکار"), ("DE", "آلمان"), ("NL", "هلند"), ("GB", "انگلستان"), ("FR", "فرانسه"), ("US", "آمریکا"), ("CA", "کانادا"),
		("SE", "سوئد"), ("FI", "فنلاند"), ("NO", "نروژ"), ("DK", "دانمارک"), ("CH", "سوئیس"), ("AT", "اتریش"), ("BE", "بلژیک"),
		("IE", "ایرلند"), ("ES", "اسپانیا"), ("IT", "ایتالیا"), ("PL", "لهستان"), ("CZ", "چک"), ("RO", "رومانی"), ("RS", "صربستان"),
		("LT", "لیتوانی"), ("JP", "ژاپن"), ("SG", "سنگاپور"), ("IN", "هند"), ("ID", "اندونزی"), ("AU", "استرالیا") };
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

		banner = new LinkLabel { Visible = false, Bounds = new Rectangle(20, 82, 380, 20), TextAlign = ContentAlignment.MiddleCenter, LinkColor = Amber, ActiveLinkColor = Fg, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
		banner.LinkClicked += (s, e) => { if (bannerUrl != null) try { System.Diagnostics.Process.Start(bannerUrl); } catch { } };
		Controls.Add(banner);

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
		region = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Bg, ForeColor = Fg, Bounds = new Rectangle(14, 60, 160, 26), Visible = false };
		foreach (var rg in Regions) region.Items.Add(rg.Code == "" ? rg.Name : $"{rg.Name} ({rg.Code})");
		region.SelectedIndex = 0;
		mode.SelectedIndexChanged += (s, e) => UpdateRegion();
		panel.Controls.Add(mode); panel.Controls.Add(region); panel.Controls.Add(irDirect);
		Controls.Add(panel);

		logBox = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Card, ForeColor = Dim,
			Font = new Font("Segoe UI", 8.5f), Bounds = new Rectangle(20, 480, 380, 112), RightToLeft = RightToLeft.Yes };
		Controls.Add(logBox);

		var about = new LinkLabel { Text = "درباره ما (کانال تلگرام)", LinkColor = Blue, ActiveLinkColor = Fg, Bounds = new Rectangle(20, 604, 380, 24), TextAlign = ContentAlignment.MiddleCenter };
		about.LinkClicked += (s, e) => { try { System.Diagnostics.Process.Start(Telegram); } catch { Clipboard.SetText(Telegram); } };
		Controls.Add(about);
		// تنظیمات (چرخ‌دنده): کارهای کم‌کاربرد مثل ترمیم اینترنت اینجا هستند تا جلوی چشم نباشند
		var settingsMenu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = new Font("Segoe UI", 9.5f) };
		var fix = new ToolStripMenuItem("ترمیم اینترنت سیستم");
		fix.ToolTipText = "اگر بعد از قطع، اینترنت یا VPNهای دیگر مختل شدند";
		fix.Click += async (s, e) =>
		{
			if (busy) return;
			if (tunnel != null) Disconnect();
			fix.Enabled = false; Log("ترمیم شبکه: بستن موتورهای جامانده، پاک کردن مسیرها و DNS…");
			await Task.Run(() => NetFix.Cleanup(true));
			Log("ترمیم شبکه انجام شد."); fix.Enabled = true;
		};
		var split = new ToolStripMenuItem("جداسازی تونل (برنامه‌ها و سایت‌ها)…");
		split.Click += async (s, e) =>
		{
			using var f = new SplitForm();
			f.ShowDialog(this);
			if (!f.Changed) return;
			Log(Split.Active ? $"جداسازی تونل: {Split.Apps.Count} برنامه، {Split.Domains.Count} سایت ({(Split.OnlyMode ? "فقط این‌ها از تونل" : "این‌ها مستقیم")})" : "جداسازی تونل خاموش شد");
			if (tunnel != null && !busy) { Log("اعمال روی اتصال فعلی…"); await Reconnect(); }
		};
		settingsMenu.Items.Add(split);
		settingsMenu.Items.Add(fix);
		var gear = new Button { Text = "⚙", Font = new Font("Segoe UI Symbol", 12f), ForeColor = Dim, BackColor = Bg, FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(360, 56, 36, 30), TabStop = false, Cursor = Cursors.Hand };
		gear.FlatAppearance.BorderSize = 0; gear.AccessibleName = "تنظیمات";
		new ToolTip().SetToolTip(gear, "تنظیمات");
		gear.Click += (s, e) => settingsMenu.Show(gear, new Point(0, gear.Height));
		Controls.Add(gear);

		LoadSettings(); Split.Load();
		Task.Run(() => { Proc.KillStrays(); NetFix.Cleanup(false); }); // بعد از کرش قبلی
		watch.Tick += (s, e) => { if (tunnel != null && !busy && !tunnel.Alive) { Log("اتصال افتاد؛ اتصال دوباره…"); _ = Reconnect(); } };
		remoteTimer.Tick += async (s, e) => await CheckRemote();
		beatTimer.Tick += async (s, e) => await Beat();
		Shown += async (s, e) => { remoteTimer.Start(); beatTimer.Start(); await CheckRemote(); await Beat(); };
		FormClosing += (s, e) => { SaveSettings(); cts?.Cancel(); tunnel?.Dispose(); };
	}

	Task Beat() => Remote.HeartbeatAsync(remote?.WorkerUrl ?? Remote.DefaultWorker, tunnel != null && tunnel.Alive, tunnel?.Active?.Name);

	async Task CheckRemote()
	{
		var r = await Remote.CheckAsync(); remote = r;
		if (r.Deprecated)
		{
			Disconnect(); power.Enabled = false;
			ShowBanner("این نسخه منسوخ شده؛ برای دریافت نسخهٔ جدید بزنید", r.Download);
			info.Text = r.DeprecatedMsg ?? "این نسخه دیگر پشتیبانی نمی‌شود.";
			if (seen.Add("dep")) MessageBox.Show(this, (r.DeprecatedMsg ?? "این نسخه منسوخ شده است.") + "\n\n" + r.Download, "راه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		if (Remote.IsNewer(r.Latest))
		{
			ShowBanner($"نسخهٔ جدید {r.Latest} آمد — دانلود", r.Download);
			if (seen.Add("v" + r.Latest)) Log($"نسخهٔ جدید {r.Latest}: {r.Changelog?.Split('\n').FirstOrDefault()}");
		}
		else if (r.AnnMsg != null) ShowBanner(r.AnnTitle ?? r.AnnMsg, r.AnnUrl);
		if (r.AnnId != null && !Seen("a:" + r.AnnId))
			MessageBox.Show(this, r.AnnMsg ?? "", r.AnnTitle ?? "اعلان راه", MessageBoxButtons.OK, MessageBoxIcon.Information);
		if (r.CmdId != null && !Seen("c:" + r.CmdId))
		{
			Log($"دستور از سرور: {r.CmdAction}");
			if (r.CmdAction == "disconnect") Disconnect();
			else if (r.CmdAction == "reconnect" && tunnel != null) await Reconnect();
			else if (r.CmdAction == "message" && r.CmdMsg != null) MessageBox.Show(this, r.CmdMsg, "راه");
		}
	}

	void ShowBanner(string text, string url) { banner.Text = text; bannerUrl = url; banner.Visible = true; }

	/// <summary>هر اعلان/دستور فقط یک بار (بین اجراها هم) نمایش/اجرا می‌شود.</summary>
	static bool Seen(string key)
	{
		string f = Path.Combine(Paths.Root, "seen.txt");
		try { if (File.Exists(f) && File.ReadAllLines(f).Contains(key)) return true; Directory.CreateDirectory(Paths.Root); File.AppendAllLines(f, new[] { key }); } catch { }
		return false;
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
		busy = true; mode.Enabled = irDirect.Enabled = region.Enabled = false;
		SetState("در حال اتصال", Amber, "لغو", Amber);
		method.Text = ""; info.Text = "همهٔ روش‌ها هم‌زمان امتحان می‌شوند…";
		cts = new CancellationTokenSource(TimeSpan.FromMinutes(4));
		tunnel = new Tunnel();
		try
		{
			Candidate.PsiphonRegion = region.SelectedIndex > 0 ? Regions[region.SelectedIndex].Code : null;
			if (Candidate.PsiphonRegion != null && (Mode)mode.SelectedIndex == Mode.Psiphon) Log($"کشور سایفون: {Regions[region.SelectedIndex].Name}");
			var t = await Task.Run(() => tunnel.ConnectAsync((Mode)mode.SelectedIndex, irDirect.Checked, new Progress<string>(Log), cts.Token));
			var a = tunnel.Active;
			SetState("متصل", Green, "قطع", Green);
			method.Text = a.Title;
			info.Text = $"روش {a.Name} • {a.Took.TotalSeconds:0} ثانیه • IP {t?.Ip} ({t?.Loc})";
			Log($"متصل: {a.Title} از طریق {a.Name} — خروجی {t?.Loc}/{t?.Colo} warp={t?.Warp}");
			watch.Start(); _ = Beat();
		}
		catch (Exception ex)
		{
			tunnel?.Dispose(); tunnel = null;
			SetState("قطع", Red, "اتصال", Red);
			info.Text = ex is OperationCanceledException ? "لغو شد" : "وصل نشد";
			if (!(ex is OperationCanceledException)) Log("خطا: " + ex.Message);
		}
		finally { busy = false; mode.Enabled = irDirect.Enabled = region.Enabled = true; }
	}

	void Disconnect()
	{
		watch.Stop(); tunnel?.Dispose(); tunnel = null;
		SetState("قطع", Red, "اتصال", Red); method.Text = ""; info.Text = "قطع شد"; Log("قطع شد");
	}

	void UpdateRegion()
	{
		bool ps = (Mode)mode.SelectedIndex == Mode.Psiphon;
		region.Visible = ps;
		irDirect.Bounds = ps ? new Rectangle(182, 62, 184, 24) : new Rectangle(14, 62, 352, 24);
		irDirect.Text = ps ? ".ir مستقیم (بدون تونل)" : "سایت‌های .ir مستقیم (بدون تونل)";
	}
	void LoadSettings()
	{
		mode.SelectedIndex = 0;
		try { var s = File.ReadAllLines(SettingsFile); mode.SelectedIndex = Math.Min(int.Parse(s[0]), ModeNames.Length - 1); irDirect.Checked = s[1] == "1";
			if (s.Length > 2) { int i = Array.FindIndex(Regions, x => x.Code == s[2]); if (i >= 0) region.SelectedIndex = i; } } catch { }
		UpdateRegion();
	}
	void SaveSettings()
	{
		try { Directory.CreateDirectory(Paths.Root); File.WriteAllLines(SettingsFile, new[] { mode.SelectedIndex.ToString(), irDirect.Checked ? "1" : "0", Regions[Math.Max(0, region.SelectedIndex)].Code }); } catch { }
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
