using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rah;

/// <summary>رنگ‌ها و فونت‌های رابط (v0.10.6: ساده‌تر و مدرن‌تر، فونت وزیرمتن).</summary>
internal static class Theme
{
	internal static readonly Color Bg = Color.FromArgb(11, 18, 32), Surface = Color.FromArgb(19, 28, 46), Line = Color.FromArgb(33, 45, 68),
		Fg = Color.FromArgb(230, 237, 247), Dim = Color.FromArgb(138, 151, 173),
		Green = Color.FromArgb(34, 197, 94), Red = Color.FromArgb(244, 63, 94), Amber = Color.FromArgb(245, 158, 11),
		Teal = Color.FromArgb(16, 185, 129), Sky = Color.FromArgb(14, 165, 233), Indigo = Color.FromArgb(79, 70, 229);

	static readonly PrivateFontCollection pfc = new();
	static readonly FontFamily family = LoadFamily();
	[DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr pb, uint cb, IntPtr pdv, ref uint pc);
	static FontFamily LoadFamily()
	{
		try
		{
			foreach (var n in new[] { "Rah.Vazirmatn-Regular.ttf", "Rah.Vazirmatn-Bold.ttf" })
			{
				using var s = typeof(Theme).Assembly.GetManifestResourceStream(n);
				if (s == null) continue;
				var b = new byte[s.Length]; s.Read(b, 0, b.Length);
				IntPtr p = Marshal.AllocCoTaskMem(b.Length); Marshal.Copy(b, 0, p, b.Length);
				uint c = 0; AddFontMemResourceEx(p, (uint)b.Length, IntPtr.Zero, ref c); // برای رندر GDI (Label/TextRenderer)
				pfc.AddMemoryFont(p, b.Length);                                         // برای GDI+
			}
			if (pfc.Families.Length > 0) return pfc.Families[0];
		}
		catch { }
		return new FontFamily("Segoe UI");
	}
	internal static Font F(float size, FontStyle st = FontStyle.Regular)
	{
		try { return new Font(family, size, st); } catch { return new Font("Segoe UI", size, st); }
	}
	internal static Image Logo()
	{
		try { using var s = typeof(Theme).Assembly.GetManifestResourceStream("Rah.logo.png"); return s == null ? null : new Bitmap(Image.FromStream(s)); } catch { return null; }
	}
	internal static GraphicsPath Round(Rectangle r, int rad)
	{
		var p = new GraphicsPath(); int d = rad * 2;
		p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
		p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
		return p;
	}
}

internal sealed class MainForm : Form
{
	internal const string Version = "0.10.6";
	const string Telegram = "https://t.me/rahvpnconnect";
	static readonly string[] ModeNames = { "خودکار — بهترین روش", "خروجی غیرایرانی (NAT64 / Psiphon)", "WireGuard — سریع", "MASQUE — پایدار", "Psiphon" };

	enum State { Off, Connecting, On, Reconnecting, Waiting, Stopping }

	readonly Label badge, method, info, uptime, errLine;
	readonly LinkLabel banner, details;
	readonly System.Windows.Forms.Timer remoteTimer = new() { Interval = 3600_000 }, beatTimer = new() { Interval = 600_000 };
	readonly System.Windows.Forms.Timer watch = new() { Interval = 5000 }, clock = new() { Interval = 1000 };
	Remote.Info remote; string bannerUrl; readonly System.Collections.Generic.HashSet<string> seen = new();
	readonly PowerOrb power;
	readonly ComboBox mode, region;
	readonly Panel modeCard;
	readonly TextBox logBox;
	readonly ToolStripMenuItem irItem;
	static readonly (string Code, string Name)[] Regions = {
		("", "کشور: خودکار"), ("DE", "آلمان"), ("NL", "هلند"), ("GB", "انگلستان"), ("FR", "فرانسه"), ("US", "آمریکا"), ("CA", "کانادا"),
		("SE", "سوئد"), ("FI", "فنلاند"), ("NO", "نروژ"), ("DK", "دانمارک"), ("CH", "سوئیس"), ("AT", "اتریش"), ("BE", "بلژیک"),
		("IE", "ایرلند"), ("ES", "اسپانیا"), ("IT", "ایتالیا"), ("PL", "لهستان"), ("CZ", "چک"), ("RO", "رومانی"), ("RS", "صربستان"),
		("LT", "لیتوانی"), ("JP", "ژاپن"), ("SG", "سنگاپور"), ("IN", "هند"), ("ID", "اندونزی"), ("AU", "استرالیا") };

	Tunnel tunnel; CancellationTokenSource cts, retryCts; bool busy;
	bool irDirect = true;
	// نگهبان اتصال
	bool wantConnected, probing; int deadProbes, retries, tick; DateTime connectedAt;
	// گزارش خطا به ورکر: حداکثر ۲۰ بار در هر اجرا و هر کد حداکثر یک بار در دقیقه
	int reported; readonly System.Collections.Generic.Dictionary<string, DateTime> lastReport = new();
	static readonly string SettingsFile = Path.Combine(Paths.Root, "settings.txt");
	const int W = 400, HCompact = 600, HDetails = 760;

	internal MainForm()
	{
		Text = "راه VPN " + Version;
		Font = Theme.F(10f);
		BackColor = Theme.Bg; ForeColor = Theme.Fg;
		RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
		FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; DoubleBuffered = true;
		ClientSize = new Size(W, HCompact); StartPosition = FormStartPosition.CenterScreen;
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

		// ── سربرگ: لوگو، نام، نسخه، چرخ‌دنده ──
		var logo = new PictureBox { Image = Theme.Logo(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(22, 20, 38, 38), BackColor = Color.Transparent };
		Controls.Add(logo);
		Controls.Add(Lbl("راه", Theme.F(17f, FontStyle.Bold), Theme.Fg, 68, 16, 120, 32));
		Controls.Add(Lbl("نسخهٔ " + Version, Theme.F(8.5f), Theme.Dim, 68, 44, 160, 18));

		var settingsMenu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = Theme.F(9.5f), ShowCheckMargin = true, ShowImageMargin = false };
		irItem = new ToolStripMenuItem("سایت‌ها و IPهای ایرانی مستقیم (بدون تونل)") { CheckOnClick = true, Checked = true };
		irItem.CheckedChanged += async (s, e) =>
		{
			irDirect = irItem.Checked; SaveSettings();
			Log(irDirect ? "سایت‌های ایرانی مستقیم می‌روند (دامنه‌های ایرانی + IPهای ایران)" : "همهٔ سایت‌ها از تونل می‌روند");
			if (tunnel != null && !busy) { Log("اعمال روی اتصال فعلی…"); await Reconnect(); }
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
		var fix = new ToolStripMenuItem("ترمیم اینترنت سیستم") { ToolTipText = "اگر بعد از قطع، اینترنت یا VPNهای دیگر مختل شدند" };
		fix.Click += async (s, e) =>
		{
			if (busy) return;
			wantConnected = false; retryCts?.Cancel();
			if (tunnel != null) await DisconnectAsync();
			fix.Enabled = false; Log("ترمیم شبکه: موتورهای جامانده، مسیرها، DNS، کارت مجازی و در صورت نیاز کارت شبکه…");
			await Task.Run(() => NetFix.Cleanup(true, new Progress<string>(Log)));
			Log(NetFix.Probe() ? "ترمیم شبکه انجام شد؛ اینترنت مستقیم کار می‌کند ✓" : Err.Note(Err.NetRestartFail)); fix.Enabled = true;
		};
		var copy = new ToolStripMenuItem("کپی گزارش عیب‌یابی");
		copy.Click += (s, e) => { try { Clipboard.SetText(DiagReport()); Log("گزارش عیب‌یابی کپی شد؛ در تلگرام برای ما بفرستید."); } catch { } };
		var logs = new ToolStripMenuItem("باز کردن پوشهٔ لاگ‌ها");
		logs.Click += (s, e) => { try { Directory.CreateDirectory(Paths.Logs); System.Diagnostics.Process.Start("explorer.exe", Paths.Logs); } catch { } };
		settingsMenu.Items.AddRange(new ToolStripItem[] { irItem, split, new ToolStripSeparator(), fix, copy, logs });
		settingsMenu.Renderer = new DarkRenderer();
		var gear = new Button { Text = "⚙", Font = new Font("Segoe UI Symbol", 13f), ForeColor = Theme.Dim, BackColor = Theme.Bg, FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(W - 58, 20, 38, 36), TabStop = false, Cursor = Cursors.Hand };
		gear.FlatAppearance.BorderSize = 0; gear.FlatAppearance.MouseOverBackColor = Theme.Surface; gear.AccessibleName = "تنظیمات";
		new ToolTip().SetToolTip(gear, "تنظیمات");
		gear.Click += (s, e) => settingsMenu.Show(gear, new Point(0, gear.Height));
		Controls.Add(gear);

		banner = new LinkLabel { Visible = false, Bounds = new Rectangle(20, 70, W - 40, 22), TextAlign = ContentAlignment.MiddleCenter, LinkColor = Theme.Amber, ActiveLinkColor = Theme.Fg, Font = Theme.F(9f, FontStyle.Bold) };
		banner.LinkClicked += (s, e) => { if (bannerUrl != null) try { System.Diagnostics.Process.Start(bannerUrl); } catch { } };
		Controls.Add(banner);

		// ── دکمهٔ اصلی ──
		power = new PowerOrb { Text = "اتصال", Bounds = new Rectangle((W - 210) / 2, 100, 210, 210) };
		power.Click += async (s, e) => await Toggle();
		Controls.Add(power);

		// ── وضعیت ──
		badge = Lbl("● قطع", Theme.F(15f, FontStyle.Bold), Theme.Red, 20, 322, W - 40, 34); badge.TextAlign = ContentAlignment.MiddleCenter;
		method = Lbl("", Theme.F(10.5f, FontStyle.Bold), Theme.Fg, 20, 356, W - 40, 24); method.TextAlign = ContentAlignment.MiddleCenter;
		info = Lbl("برای اتصال روی دکمه بزنید", Theme.F(9f), Theme.Dim, 20, 380, W - 40, 22); info.TextAlign = ContentAlignment.MiddleCenter;
		uptime = Lbl("", Theme.F(9f), Theme.Dim, 20, 402, W - 40, 20); uptime.TextAlign = ContentAlignment.MiddleCenter;
		errLine = Lbl("", Theme.F(8.5f), Theme.Red, 20, 402, W - 40, 20); errLine.TextAlign = ContentAlignment.MiddleCenter; errLine.Visible = false;
		Controls.AddRange(new Control[] { badge, method, info, uptime, errLine });

		// ── کارت حالت اتصال ──
		modeCard = new RoundPanel { Bounds = new Rectangle(24, 436, W - 48, 58), BackColor = Theme.Surface };
		modeCard.Controls.Add(Lbl("حالت", Theme.F(8.5f), Theme.Dim, 14, 6, 80, 18));
		mode = Combo(new Rectangle(14, 25, W - 48 - 28, 26));
		mode.Items.AddRange(ModeNames);
		region = Combo(new Rectangle(14, 60, W - 48 - 28, 26)); region.Visible = false;
		foreach (var rg in Regions) region.Items.Add(rg.Code == "" ? rg.Name : $"{rg.Name} ({rg.Code})");
		region.SelectedIndex = 0;
		mode.SelectedIndexChanged += (s, e) => { UpdateRegion(); SaveSettings(); };
		region.SelectedIndexChanged += (s, e) => SaveSettings();
		modeCard.Controls.Add(mode); modeCard.Controls.Add(region);
		Controls.Add(modeCard);

		// ── پایین: جزئیات، تلگرام ──
		details = new LinkLabel { Text = "نمایش جزئیات ▾", LinkColor = Theme.Dim, ActiveLinkColor = Theme.Fg, LinkBehavior = LinkBehavior.HoverUnderline, Font = Theme.F(9f), TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(20, 0, W - 40, 22) };
		details.LinkClicked += (s, e) => ToggleDetails();
		Controls.Add(details);
		logBox = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Theme.Surface, ForeColor = Theme.Dim,
			Font = Theme.F(8.5f), Bounds = new Rectangle(24, 0, W - 48, 140), RightToLeft = RightToLeft.Yes, Visible = false };
		Controls.Add(logBox);
		var about = new LinkLabel { Text = "کانال تلگرام راه", LinkColor = Theme.Sky, ActiveLinkColor = Theme.Fg, LinkBehavior = LinkBehavior.HoverUnderline, Font = Theme.F(9f), Bounds = new Rectangle(20, 0, W - 40, 22), TextAlign = ContentAlignment.MiddleCenter, Name = "about" };
		about.LinkClicked += (s, e) => { try { System.Diagnostics.Process.Start(Telegram); } catch { Clipboard.SetText(Telegram); } };
		Controls.Add(about);
		Layout2();

		LoadSettings(); Split.Load();
		Err.Reporter = ReportToWorker;
		Task.Run(() => { int k = Proc.KillStrays(); if (k > 0) Err.Note(Err.StraysKilled, $"{k} پردازش (بعد از کرش قبلی)"); NetFix.Cleanup(false); });
		watch.Tick += async (s, e) => await Watchdog();
		clock.Tick += (s, e) => { if (tunnel != null && !busy) uptime.Text = "مدت اتصال " + (DateTime.Now - connectedAt).ToString(@"hh\:mm\:ss"); };
		remoteTimer.Tick += async (s, e) => await CheckRemote();
		beatTimer.Tick += async (s, e) => await Beat();
		Shown += async (s, e) => { remoteTimer.Start(); beatTimer.Start(); await CheckRemote(); await Beat(); };
		FormClosing += (s, e) => { SaveSettings(); wantConnected = false; retryCts?.Cancel(); cts?.Cancel(); tunnel?.Dispose(null, false); };
	}

	ComboBox Combo(Rectangle r)
	{
		var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Theme.Surface, ForeColor = Theme.Fg, Bounds = r,
			Font = Theme.F(10f, FontStyle.Bold), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24 };
		c.DrawItem += (s, e) =>
		{
			if (e.Index < 0) return;
			bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
			using (var b = new SolidBrush(sel ? Theme.Line : Theme.Surface)) e.Graphics.FillRectangle(b, e.Bounds);
			TextRenderer.DrawText(e.Graphics, c.Items[e.Index].ToString(), c.Font, e.Bounds, Theme.Fg,
				TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.EndEllipsis);
		};
		return c;
	}

	void ToggleDetails()
	{
		logBox.Visible = !logBox.Visible;
		details.Text = logBox.Visible ? "پنهان کردن جزئیات ▴" : "نمایش جزئیات ▾";
		Layout2();
	}

	/// <summary>چیدمان عمودی بخش پایین (بسته به Psiphon و جزئیات).</summary>
	void Layout2()
	{
		bool ps = region.Visible;
		modeCard.Height = ps ? 94 : 58;
		int y = modeCard.Bottom + 14;
		details.Top = y; y += 26;
		if (logBox.Visible) { logBox.Top = y; y += logBox.Height + 10; }
		var about = Controls["about"]; about.Top = y; y += 30;
		ClientSize = new Size(W, Math.Max(y + 4, HCompact));
		modeCard.Invalidate();
	}

	// ─────────────── ورکر و دستورات از راه دور ───────────────
	Task Beat() => Remote.HeartbeatAsync(remote?.WorkerUrl ?? Remote.DefaultWorker, tunnel != null && tunnel.Alive, tunnel?.Active?.Name);

	void ReportToWorker(string code, string detail)
	{
		if (code == Err.Cancelled) return;
		lock (lastReport)
		{
			if (reported >= 20) return;
			if (lastReport.TryGetValue(code, out var t) && (DateTime.UtcNow - t).TotalSeconds < 60) return;
			lastReport[code] = DateTime.UtcNow; reported++;
		}
		string m = ModeNames[Math.Max(0, CurrentModeIndex)];
		_ = Remote.ReportErrorAsync(remote?.WorkerUrl ?? Remote.DefaultWorker, code, detail, m, tunnel?.Active?.Name);
	}
	volatile int CurrentModeIndex;

	async Task CheckRemote()
	{
		var r = await Remote.CheckAsync(); remote = r;
		if (r.Deprecated)
		{
			wantConnected = false; retryCts?.Cancel();
			await DisconnectAsync(); power.Enabled = false;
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
			if (r.CmdAction == "disconnect") { wantConnected = false; retryCts?.Cancel(); await DisconnectAsync(); }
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

	static Label Lbl(string t, Font f, Color c, int x, int y, int w, int h) =>
		new() { Text = t, Font = f, ForeColor = c, BackColor = Color.Transparent, Bounds = new Rectangle(x, y, w, h), UseMnemonic = false };

	void Log(string m)
	{
		if (IsDisposed) return;
		if (InvokeRequired) { try { BeginInvoke(new Action(() => Log(m))); } catch { } return; }
		logBox.AppendText($"{DateTime.Now:HH:mm:ss}  {m}\r\n");
		try { Directory.CreateDirectory(Paths.Logs); File.AppendAllText(Path.Combine(Paths.Logs, "app.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {m}\r\n"); } catch { }
	}

	string DiagReport()
	{
		var sb = new System.Text.StringBuilder();
		sb.AppendLine($"RahVPN {Version} • {Environment.OSVersion.VersionString} • {(Environment.Is64BitOperatingSystem ? "x64" : "x86")} • {DateTime.Now:yyyy-MM-dd HH:mm}");
		sb.AppendLine($"حالت: {ModeNames[Math.Max(0, mode.SelectedIndex)]} • ایران مستقیم: {irDirect} • جداسازی: {Split.Apps.Count} برنامه/{Split.Domains.Count} سایت • IPv6: {Tunnel.HasIPv6()}");
		sb.AppendLine("— کدهای خطا —"); sb.AppendLine(Err.Report());
		sb.AppendLine("— sing-box —"); sb.AppendLine(Tunnel.LastLines("sing-box", 8));
		sb.AppendLine("— لاگ برنامه —"); sb.AppendLine(string.Join("\r\n", logBox.Lines.Skip(Math.Max(0, logBox.Lines.Length - 40))));
		return sb.ToString();
	}

	// ─────────────── وضعیت و اتصال ───────────────
	void SetState(State st, string sub = null)
	{
		switch (st)
		{
			case State.Off: badge.Text = "● قطع"; badge.ForeColor = Theme.Red; power.Text = "اتصال"; power.Mode = PowerOrb.Look.Off; break;
			case State.Connecting: badge.Text = "● در حال اتصال"; badge.ForeColor = Theme.Amber; power.Text = "لغو"; power.Mode = PowerOrb.Look.Busy; break;
			case State.Reconnecting: badge.Text = "● اتصال دوباره"; badge.ForeColor = Theme.Amber; power.Text = "لغو"; power.Mode = PowerOrb.Look.Busy; break;
			case State.Waiting: badge.Text = "● منتظر تلاش بعدی"; badge.ForeColor = Theme.Amber; power.Text = "لغو"; power.Mode = PowerOrb.Look.Busy; break;
			case State.Stopping: badge.Text = "● در حال قطع"; badge.ForeColor = Theme.Dim; power.Text = "صبر کنید"; power.Mode = PowerOrb.Look.Busy; break;
			case State.On: badge.Text = "● متصل"; badge.ForeColor = Theme.Green; power.Text = "قطع"; power.Mode = PowerOrb.Look.On; break;
		}
		if (sub != null) info.Text = sub;
		uptime.Visible = st == State.On; if (st != State.On) uptime.Text = "";
		power.Invalidate();
	}

	void ShowError(string msg)
	{
		errLine.Text = msg; errLine.Visible = !string.IsNullOrEmpty(msg);
		if (errLine.Visible) uptime.Visible = false;
	}

	async Task Toggle()
	{
		if (busy && cts != null) { wantConnected = false; cts.Cancel(); return; }  // لغو اتصال در جریان
		if (busy) return;                                                          // در حال قطع
		if (retryCts != null) { wantConnected = false; retryCts.Cancel(); return; } // لغو تلاش بعدی
		if (tunnel != null) { wantConnected = false; await DisconnectAsync(); return; }
		wantConnected = true; retries = 0;
		await Connect(false);
	}

	async Task Reconnect() { await DisconnectAsync(); await Connect(true); }

	async Task Connect(bool auto)
	{
		busy = true; mode.Enabled = region.Enabled = false; ShowError(null);
		SetState(auto ? State.Reconnecting : State.Connecting, "همهٔ روش‌ها هم‌زمان امتحان می‌شوند…");
		method.Text = "";
		cts = new CancellationTokenSource(TimeSpan.FromMinutes(4));
		var t0 = new Tunnel(); tunnel = t0;
		bool ok = false;
		try
		{
			CurrentModeIndex = mode.SelectedIndex;
			Candidate.PsiphonRegion = region.SelectedIndex > 0 ? Regions[region.SelectedIndex].Code : null;
			if (Candidate.PsiphonRegion != null && (Mode)mode.SelectedIndex == Mode.Psiphon) Log($"کشور سایفون: {Regions[region.SelectedIndex].Name}");
			var t = await Task.Run(() => t0.ConnectAsync((Mode)mode.SelectedIndex, irDirect, new Progress<string>(Log), cts.Token));
			var a = t0.Active;
			connectedAt = DateTime.Now; deadProbes = 0; retries = 0; ok = true;
			SetState(State.On, $"{a.Name} • {a.Took.TotalSeconds:0} ثانیه • IP {t?.Ip} ({t?.Loc})");
			method.Text = a.Title;
			Log($"متصل: {a.Title} از طریق {a.Name} — خروجی {t?.Loc}/{t?.Colo} warp={t?.Warp}");
			watch.Start(); clock.Start(); _ = Beat();
		}
		catch (Exception ex)
		{
			tunnel = null;
			busy = true; // تا پاک‌سازی تمام شود
			await Task.Run(() => t0.Dispose(new Progress<string>(Log)));
			bool cancelled = ex is OperationCanceledException;
			string code = ex is RahException re ? re.Code : cancelled ? (wantConnected ? Err.Timeout : Err.Cancelled) : Err.Unexpected;
			string msg = ex is RahException ? ex.Message : Err.Note(code, cancelled ? null : ex.GetType().Name + ": " + ex.Message);
			SetState(State.Off, code == Err.Cancelled ? "لغو شد" : "وصل نشد");
			if (code != Err.Cancelled) { Log("خطا: " + msg); ShowError(msg.Length > 70 ? msg.Substring(0, 70) + "…" : msg); }
		}
		finally { busy = false; cts = null; mode.Enabled = region.Enabled = true; }
		// اتصال دوبارهٔ خودکار: فقط وقتی کاربر هنوز وصل بودن را می‌خواهد و قبلاً وصل بوده (نه اولین تلاش دستی)
		if (!ok && auto && wantConnected) ScheduleRetry();
		else if (!ok) wantConnected = false;
	}

	/// <summary>تلاش دوباره با فاصلهٔ فزاینده: ۵، ۱۰، ۲۰، ۴۰، ۶۰، ۶۰… ثانیه؛ هر بار مسابقه از اول.</summary>
	async void ScheduleRetry()
	{
		retries++;
		int delay = (int)Math.Min(60, 5 * Math.Pow(2, retries - 1));
		Log(Err.Note(Err.RetryFailed, $"تلاش {retries}؛ تلاش بعدی {delay} ثانیه دیگر"));
		retryCts = new CancellationTokenSource();
		var ct = retryCts.Token;
		try
		{
			for (int s = delay; s > 0; s--)
			{
				SetState(State.Waiting, $"تلاش دوباره تا {s} ثانیهٔ دیگر (تلاش {retries + 1})");
				await Task.Delay(1000, ct);
			}
		}
		catch (OperationCanceledException) { }
		retryCts = null;
		if (ct.IsCancellationRequested || !wantConnected) { SetState(State.Off, "تلاش دوباره لغو شد"); return; }
		if (tunnel == null && !busy) await Connect(true);
	}

	/// <summary>
	/// نگهبان (هر ۵ ثانیه): ۱) پردازش‌ها زنده‌اند؟ ۲) هر ۱۰ ثانیه درخواست واقعی از تونل.
	/// سه پاسخ ناموفق پشت سر هم (حدود ۳۰ ثانیه) = تونل داده رد نمی‌کند → قطع تمیز و مسابقه از اول.
	/// </summary>
	async Task Watchdog()
	{
		if (tunnel == null || busy) return;
		string h = tunnel.ProcessHealth();
		if (h != null) { await AutoReconnect(h, h == Err.SingBoxDied ? Tunnel.LastLines("sing-box", 2) : tunnel.Active?.Name); return; }
		if (probing || ++tick % 2 != 0) return;
		probing = true;
		try
		{
			bool okData = await Tunnel.PassesDataAsync();
			if (tunnel == null || busy) return;
			if (okData) { if (deadProbes > 0) Log("تونل دوباره داده رد می‌کند ✓"); deadProbes = 0; return; }
			deadProbes++;
			Log($"تونل پاسخ نداد ({deadProbes}/3)");
			if (deadProbes >= 3) await AutoReconnect(Err.DeadTunnel, $"روش {tunnel.Active?.Name}، ۳ آزمون ناموفق");
		}
		finally { probing = false; }
	}

	async Task AutoReconnect(string code, string detail)
	{
		watch.Stop(); clock.Stop();
		Log(Err.Note(code, detail) + " → اتصال دوباره و مسابقه از اول");
		wantConnected = true;
		await DisconnectAsync(quiet: true);
		await Connect(true);
	}

	async Task DisconnectAsync(bool quiet = false)
	{
		watch.Stop(); clock.Stop(); deadProbes = 0;
		var t = tunnel; tunnel = null;
		if (t == null) { if (!quiet) SetState(State.Off, "قطع شد"); return; }
		busy = true;
		SetState(State.Stopping, "بستن تونل و پاک‌سازی شبکه…");
		try { await Task.Run(() => t.Dispose(new Progress<string>(Log))); }
		finally { busy = false; }
		method.Text = "";
		if (!quiet) { SetState(State.Off, "قطع شد"); Log("قطع شد"); }
	}

	void UpdateRegion()
	{
		region.Visible = (Mode)mode.SelectedIndex == Mode.Psiphon;
		Layout2();
	}
	void LoadSettings()
	{
		mode.SelectedIndex = 0;
		try
		{
			var s = File.ReadAllLines(SettingsFile);
			mode.SelectedIndex = Math.Min(int.Parse(s[0]), ModeNames.Length - 1);
			irDirect = s[1] == "1";
			if (s.Length > 2) { int i = Array.FindIndex(Regions, x => x.Code == s[2]); if (i >= 0) region.SelectedIndex = i; }
		}
		catch { }
		irItem.Checked = irDirect;
		UpdateRegion();
	}
	void SaveSettings()
	{
		try { Directory.CreateDirectory(Paths.Root); File.WriteAllLines(SettingsFile, new[] { Math.Max(0, mode.SelectedIndex).ToString(), irDirect ? "1" : "0", Regions[Math.Max(0, region.SelectedIndex)].Code }); } catch { }
	}
}

/// <summary>پنل با گوشه‌های گرد.</summary>
internal sealed class RoundPanel : Panel
{
	public RoundPanel() { DoubleBuffered = true; }
	protected override void OnPaintBackground(PaintEventArgs e)
	{
		e.Graphics.Clear(Parent?.BackColor ?? Theme.Bg);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using var p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 14);
		using var b = new SolidBrush(BackColor); e.Graphics.FillPath(b, p);
		using var pen = new Pen(Theme.Line); e.Graphics.DrawPath(pen, p);
	}
}

/// <summary>منوی تیره.</summary>
internal sealed class DarkRenderer : ToolStripProfessionalRenderer
{
	public DarkRenderer() : base(new DarkColors()) { }
	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? Theme.Fg : Theme.Dim; base.OnRenderItemText(e); }
	protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
	{
		var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
		var r = new Rectangle(e.ImageRectangle.X + 2, e.ImageRectangle.Y + 2, 14, 14);
		using var b = new SolidBrush(Theme.Teal); g.FillEllipse(b, r);
		using var pen = new Pen(Color.White, 2f);
		g.DrawLines(pen, new[] { new Point(r.X + 3, r.Y + 7), new Point(r.X + 6, r.Y + 10), new Point(r.X + 11, r.Y + 4) });
	}
	sealed class DarkColors : ProfessionalColorTable
	{
		public override Color ToolStripDropDownBackground => Theme.Surface;
		public override Color ImageMarginGradientBegin => Theme.Surface;
		public override Color ImageMarginGradientMiddle => Theme.Surface;
		public override Color ImageMarginGradientEnd => Theme.Surface;
		public override Color MenuBorder => Theme.Line;
		public override Color MenuItemBorder => Theme.Line;
		public override Color MenuItemSelected => Theme.Line;
		public override Color SeparatorDark => Theme.Line;
		public override Color SeparatorLight => Theme.Surface;
		public override Color CheckBackground => Theme.Surface;
		public override Color CheckSelectedBackground => Theme.Line;
	}
}

/// <summary>
/// دکمهٔ گرد اصلی (کلاس BUTTON ویندوز حفظ می‌شود تا تست خودکار هم کلیکش کند).
/// خاموش: حلقهٔ خاکستری • در حال اتصال: کمان چرخان • متصل: حلقهٔ گرادیانی سبز با هالهٔ نرم.
/// </summary>
internal sealed class PowerOrb : Button
{
	internal enum Look { Off, Busy, On }
	internal Look Mode = Look.Off;
	readonly System.Windows.Forms.Timer anim = new() { Interval = 33 };
	float angle, pulse;
	public PowerOrb()
	{
		FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; TabStop = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		anim.Tick += (s, e) => { angle = (angle + 6) % 360; pulse = (pulse + 0.04f) % 1f; if (Mode != Look.Off) Invalidate(); };
		anim.Start();
	}
	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		using var p = new GraphicsPath(); p.AddEllipse(0, 0, Width, Height); Region = new Region(p);
	}
	protected override void Dispose(bool d) { if (d) anim.Dispose(); base.Dispose(d); }
	protected override void OnPaint(PaintEventArgs e)
	{
		var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
		g.Clear(Parent?.BackColor ?? Theme.Bg);
		int pad = 18;
		var outer = new Rectangle(pad, pad, Width - 2 * pad - 1, Height - 2 * pad - 1);

		// هالهٔ نرم وقتی متصل است
		if (Mode == Look.On)
		{
			float k = 0.5f + 0.5f * (float)Math.Sin(pulse * Math.PI * 2);
			for (int i = 0; i < 4; i++)
			{
				var gr = Rectangle.Inflate(outer, 4 + i * 4, 4 + i * 4);
				using var hp = new Pen(Color.FromArgb((int)(28 - i * 6 + k * 10), Theme.Green), 4f);
				g.DrawEllipse(hp, gr);
			}
		}
		// بدنه
		using (var b = new LinearGradientBrush(outer, Color.FromArgb(28, 40, 64), Color.FromArgb(17, 25, 41), 90f)) g.FillEllipse(b, outer);
		// حلقه
		var ring = Rectangle.Inflate(outer, -6, -6);
		using (var track = new Pen(Theme.Line, 7f)) g.DrawEllipse(track, ring);
		if (Mode == Look.On)
			using (var lg = new LinearGradientBrush(ring, Theme.Teal, Theme.Green, 45f)) using (var p = new Pen(lg, 7f)) g.DrawEllipse(p, ring);
		else if (Mode == Look.Busy)
			using (var lg = new LinearGradientBrush(ring, Theme.Sky, Theme.Indigo, 45f)) using (var p = new Pen(lg, 7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
				g.DrawArc(p, ring, angle, 110);
		// آیکون پاور
		Color ic = Mode == Look.On ? Theme.Green : Mode == Look.Busy ? Theme.Sky : Theme.Dim;
		int cx = Width / 2, cy = Height / 2 - 14;
		var icon = new Rectangle(cx - 22, cy - 22, 44, 44);
		using (var pen = new Pen(ic, 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
		{
			g.DrawArc(pen, icon, -60, 300);
			g.DrawLine(pen, cx, icon.Top - 6, cx, icon.Top + 16);
		}
		TextRenderer.DrawText(g, Text, Theme.F(13f, FontStyle.Bold), new Rectangle(0, cy + 30, Width, 32), Theme.Fg,
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
