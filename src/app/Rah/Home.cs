using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rah;

internal sealed class Home : Form
{
	private enum Operation
	{
		Smart,
		WireGuard,
		Masque,
		Foreign,
		Stop,
		Test
	}

	private readonly Label connectionBadge = new Label
	{
		AutoSize = true,
		Font = new Font("Segoe UI", 9.5f, (FontStyle)1),
		Padding = new Padding(10, 5, 10, 5),
		BackColor = Color.FromArgb(240, 242, 246),
		ForeColor = Color.FromArgb(75, 85, 99),
		Text = "● قطع"
	};

	private readonly ComboBox modeSelector = new ComboBox
	{
		DropDownStyle = (ComboBoxStyle)2,
		Width = 285,
		DropDownWidth = 340,
		Font = new Font("Segoe UI", 10f)
	};

	private readonly Button connectBtn = new Button
	{
		Text = "اتصال",
		AutoSize = true,
		Font = new Font("Segoe UI", 10f, (FontStyle)1),
		BackColor = Color.FromArgb(224, 240, 255),
		Padding = new Padding(10, 2, 10, 2)
	};

	private readonly Button stopBtn = new Button
	{
		Text = "قطع",
		AutoSize = true,
		Padding = new Padding(8, 2, 8, 2)
	};

	private readonly Button testBtn = new Button
	{
		Text = "سنجش وضعیت",
		AutoSize = true,
		Padding = new Padding(8, 2, 8, 2)
	};

	private readonly Label infoStripLabel = new Label
	{
		Dock = (DockStyle)5,
		TextAlign = (ContentAlignment)64,
		ForeColor = Color.FromArgb(30, 80, 140)
	};

	private readonly Panel noticeBanner = new Panel
	{
		Dock = (DockStyle)5,
		Visible = false,
		BackColor = Color.FromArgb(255, 248, 225),
		Padding = new Padding(8, 4, 8, 4)
	};

	private readonly Label bannerLabel = new Label
	{
		Dock = (DockStyle)5,
		TextAlign = (ContentAlignment)64
	};

	private readonly LinkLabel bannerActionLink = new LinkLabel
	{
		Dock = (DockStyle)3,
		AutoSize = true,
		Visible = false,
		Padding = new Padding(4, 4, 8, 4)
	};

	private readonly Label status = new Label
	{
		Dock = (DockStyle)5,
		TextAlign = (ContentAlignment)64,
		Font = new Font("Segoe UI", 9.75f, (FontStyle)1)
	};

	private readonly TextBox result = new TextBox
	{
		Dock = (DockStyle)5,
		Multiline = true,
		ReadOnly = true,
		ScrollBars = (ScrollBars)2,
		BackColor = Color.FromArgb(250, 251, 253)
	};

	private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
	{
		Interval = 1000
	};

	private const string Empty = "در انتظار اتصال یا نتیجه\u0654 سنجش روی شبکه\u0654 فعلی…";

	private static readonly TimeSpan HourlyInterval = TimeSpan.FromHours(1.0);

	private readonly AppConfig config;

	private readonly ErrorStore errorStore;

	private readonly GatewayBook book;

	private readonly NetworkEpoch network;

	private readonly NetworkProtocolMemory protocolMemory;

	private readonly TunnelHttpClient http;

	private readonly RemoteControlService remoteControl;

	private readonly WorkerTelemetryClient telemetry;

	private Nat64Gateway[] remoteExtraGateways = Array.Empty<Nat64Gateway>();

	private string[] remoteExtraIranHosts = Array.Empty<string>();

	private string[] remoteExtraIranCidrs = Array.Empty<string>();

	private int observed;

	private int retries;

	private bool consent;

	private bool suppressModeChangeEvent;

	private bool foreignGoal;

	private bool offerReset;

	private bool monitor;

	private bool isConnectedVerified;

	private ConnectionMethod? currentConnectedMethod;

	private string currentActiveDns;

	private bool closing;

	private CancellationTokenSource active;

	private DateTime due = DateTime.MaxValue;

	private DateTime nextRemoteCheckUtc = DateTime.MaxValue;

	private DateTime nextHeartbeatUtc = DateTime.MaxValue;

	private DateTime nextErrorRetryUtc = DateTime.UtcNow.AddSeconds(30.0);

	private string bannerUrl = "";

	private WarpProtocol? expectedProtocol;

	private EngineOrchestrator engineOrchestrator;

	internal Home(AppConfig config, ErrorStore errorStore)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected O, but got Unknown
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected O, but got Unknown
		//IL_00ac: Expected O, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Expected O, but got Unknown
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Expected O, but got Unknown
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Expected O, but got Unknown
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected O, but got Unknown
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Expected O, but got Unknown
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Expected O, but got Unknown
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Expected O, but got Unknown
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Expected O, but got Unknown
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Expected O, but got Unknown
		//IL_024b: Expected O, but got Unknown
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Expected O, but got Unknown
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Expected O, but got Unknown
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Expected O, but got Unknown
		//IL_048b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Expected O, but got Unknown
		//IL_0495: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bd: Expected O, but got Unknown
		//IL_051d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0522: Unknown result type (might be due to invalid IL or missing references)
		//IL_0529: Unknown result type (might be due to invalid IL or missing references)
		//IL_0530: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Expected O, but got Unknown
		//IL_0544: Unknown result type (might be due to invalid IL or missing references)
		//IL_054e: Expected O, but got Unknown
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_0560: Expected O, but got Unknown
		//IL_0567: Unknown result type (might be due to invalid IL or missing references)
		//IL_056c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0577: Unknown result type (might be due to invalid IL or missing references)
		//IL_057e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0590: Unknown result type (might be due to invalid IL or missing references)
		//IL_059a: Expected O, but got Unknown
		//IL_059a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a9: Expected O, but got Unknown
		//IL_0605: Unknown result type (might be due to invalid IL or missing references)
		//IL_060a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_061d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Expected O, but got Unknown
		//IL_0638: Unknown result type (might be due to invalid IL or missing references)
		//IL_063d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0648: Unknown result type (might be due to invalid IL or missing references)
		//IL_064f: Unknown result type (might be due to invalid IL or missing references)
		//IL_065b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0665: Expected O, but got Unknown
		//IL_0665: Unknown result type (might be due to invalid IL or missing references)
		//IL_066a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Expected O, but got Unknown
		//IL_06ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0703: Unknown result type (might be due to invalid IL or missing references)
		//IL_070e: Unknown result type (might be due to invalid IL or missing references)
		//IL_071d: Expected O, but got Unknown
		//IL_071d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0722: Unknown result type (might be due to invalid IL or missing references)
		//IL_0729: Unknown result type (might be due to invalid IL or missing references)
		//IL_0732: Expected O, but got Unknown
		//IL_0732: Unknown result type (might be due to invalid IL or missing references)
		//IL_0737: Unknown result type (might be due to invalid IL or missing references)
		//IL_0742: Unknown result type (might be due to invalid IL or missing references)
		//IL_0749: Unknown result type (might be due to invalid IL or missing references)
		//IL_0755: Unknown result type (might be due to invalid IL or missing references)
		//IL_075f: Expected O, but got Unknown
		//IL_075f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0765: Unknown result type (might be due to invalid IL or missing references)
		//IL_0771: Expected O, but got Unknown
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0784: Expected O, but got Unknown
		//IL_0784: Unknown result type (might be due to invalid IL or missing references)
		//IL_0789: Unknown result type (might be due to invalid IL or missing references)
		//IL_0794: Unknown result type (might be due to invalid IL or missing references)
		//IL_079b: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ad: Expected O, but got Unknown
		//IL_07b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c0: Expected O, but got Unknown
		//IL_07c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e9: Expected O, but got Unknown
		//IL_07f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_07fc: Expected O, but got Unknown
		//IL_08f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0900: Expected O, but got Unknown
		//IL_0504: Unknown result type (might be due to invalid IL or missing references)
		//IL_050e: Expected O, but got Unknown
		Home home = this;
		this.config = config;
		this.errorStore = errorStore;
		consent = config.WarpConsentAccepted;
		book = new GatewayBook(config.GatewayBookPath);
		network = new NetworkEpoch(() => NetworkHelper.GetUnderlaySignature());
		observed = network.Read();
		protocolMemory = new NetworkProtocolMemory(observed);
		http = new TunnelHttpClient();
		remoteControl = new RemoteControlService(config, http);
		telemetry = new WorkerTelemetryClient(config, errorStore, http);
		engineOrchestrator = new EngineOrchestrator(config.AetherEnginePath, config.SingBoxEnginePath);
		((Control)this).Text = "راه | Standalone Engine — 0.8.0-beta HOTFIX3";
		((Control)this).Font = new Font("Segoe UI", 9.75f);
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Control)this).RightToLeft = (RightToLeft)1;
		((Form)this).StartPosition = (FormStartPosition)1;
		((Form)this).ClientSize = new Size(760, 540);
		((Control)this).MinimumSize = new Size(700, 490);
		((Control)noticeBanner).Controls.Add((Control)(object)bannerLabel);
		((Control)noticeBanner).Controls.Add((Control)(object)bannerActionLink);
		bannerActionLink.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
		{
			OpenExternalHttps(home.bannerUrl);
		};
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			Padding = new Padding(16),
			ColumnCount = 1,
			RowCount = 8
		};
		((Control)this).Controls.Add((Control)(object)val);
		int[] array = new int[8] { 44, 36, 50, 32, 48, 0, 34, 34 };
		foreach (int num in array)
		{
			val.RowStyles.Add(new RowStyle((SizeType)((num != 0) ? 1 : 2), (num == 0) ? 100f : ((float)num)));
		}
		TableLayoutPanel val2 = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 2,
			RowCount = 1
		};
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		val2.Controls.Add((Control)new Label
		{
			Text = "راه  |  Standalone Engine  •  0.8.0-beta HOTFIX3",
			Dock = (DockStyle)5,
			Font = new Font(((Control)this).Font.FontFamily, 14.5f, (FontStyle)1),
			TextAlign = (ContentAlignment)64
		}, 0, 0);
		val2.Controls.Add((Control)(object)connectionBadge, 1, 0);
		val.Controls.Add((Control)(object)val2, 0, 0);
		val.Controls.Add((Control)(object)noticeBanner, 0, 1);
		PopulateModeSelector(config.SelectedProtocolMode);
		modeSelector.SelectedIndexChanged += async delegate
		{
			if (!home.suppressModeChangeEvent)
			{
				ProtocolMode selectedMode = home.GetSelectedMode();
				config.SetSelectedProtocolMode(selectedMode);
				home.RefreshInfoStrip();
				if (home.active == null && !config.IsDeprecated && home.IsEngineReady())
				{
					await home.Run(OperationFromMode(selectedMode));
				}
			}
		};
		FlowLayoutPanel val3 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			RightToLeft = (RightToLeft)1,
			Padding = new Padding(0, 4, 0, 0)
		};
		((Control)val3).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)new Label
			{
				Text = "حالت اتصال:",
				AutoSize = true,
				Font = new Font("Segoe UI", 10f, (FontStyle)1),
				Margin = new Padding(0, 6, 6, 0)
			},
			(Control)modeSelector,
			(Control)connectBtn,
			(Control)stopBtn,
			(Control)testBtn
		});
		val.Controls.Add((Control)(object)val3, 0, 2);
		val.Controls.Add((Control)(object)infoStripLabel, 0, 3);
		val.Controls.Add((Control)(object)status, 0, 4);
		val.Controls.Add((Control)(object)result, 0, 5);
		val.Controls.Add((Control)new Label
		{
			Dock = (DockStyle)5,
			ForeColor = Color.DimGray,
			Text = "DNS بدون نشت: پیش\u200cفرض ۱.۱.۱.۱ و پشتیبان ۸.۸.۸.۸ صرفا\u064b از داخل تونل • سایت\u200cهای .ir به\u200cطور پیش\u200cفرض مستقیم باز می\u200cشوند.",
			TextAlign = (ContentAlignment)64
		}, 0, 6);
		FlowLayoutPanel val4 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			RightToLeft = (RightToLeft)1
		};
		LinkLabel val5 = new LinkLabel
		{
			Text = "مسیریابی هوشمند سایت\u200cها و برنامه\u200cها (.ir)…",
			AutoSize = true,
			Font = new Font("Segoe UI", 9.5f, (FontStyle)1),
			Margin = new Padding(0, 5, 18, 0)
		};
		val5.LinkClicked += (LinkLabelLinkClickedEventHandler)async delegate
		{
			RoutingSettingsDialog dlg = new RoutingSettingsDialog(config, errorStore);
			try
			{
				if ((int)((Form)dlg).ShowDialog((IWin32Window)(object)home) == 1)
				{
					home.RefreshInfoStrip();
					await home.ApplyRoutingRulesLiveAsync();
				}
			}
			finally
			{
				((IDisposable)(object)dlg)?.Dispose();
			}
		};
		LinkLabel val6 = new LinkLabel
		{
			Text = "تنظیمات سرور و گزارش خطاها…",
			AutoSize = true,
			Margin = new Padding(0, 5, 18, 0)
		};
		val6.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
		{
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Invalid comparison between Unknown and I4
			EndpointSettingsDialog endpointSettingsDialog = new EndpointSettingsDialog(config, errorStore, async delegate
			{
				await home.CheckRemoteUpdatesAsync(showFailureAsError: true);
				await home.telemetry.FlushErrorsAsync();
				await home.SendPresenceIfOnlineAsync();
			});
			try
			{
				if ((int)((Form)endpointSettingsDialog).ShowDialog((IWin32Window)(object)home) == 1)
				{
					home.CheckRemoteUpdatesAsync(showFailureAsError: false);
					home.telemetry.TriggerFlushErrorsBackground();
				}
			}
			finally
			{
				((IDisposable)(object)endpointSettingsDialog)?.Dispose();
			}
		};
		LinkLabel val7 = new LinkLabel
		{
			Text = "درباره\u0654 ما (کانال تلگرام)",
			AutoSize = true,
			Margin = new Padding(0, 5, 18, 0)
		};
		val7.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			AboutDialog aboutDialog = new AboutDialog(config);
			try
			{
				((Form)aboutDialog).ShowDialog((IWin32Window)(object)home);
			}
			finally
			{
				((IDisposable)(object)aboutDialog)?.Dispose();
			}
		};
		((Control)val4).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val5,
			(Control)val6,
			(Control)val7
		});
		val.Controls.Add((Control)(object)val4, 0, 7);
		RefreshInfoStrip();
		UpdateConnectionBadge();
		ApplyDeprecationUiIfLocked();
		if (!config.IsDeprecated)
		{
			((Control)status).Text = "در حال آماده\u200cسازی اتصال خودکار در حالت «" + GetSelectedMode().DisplayTitle() + "»…";
		}
		((Control)result).Text = "در انتظار اتصال یا نتیجه\u0654 سنجش روی شبکه\u0654 فعلی…";
		((Control)connectBtn).Click += async delegate
		{
			await home.Run(OperationFromMode(home.GetSelectedMode()));
		};
		((Control)testBtn).Click += async delegate
		{
			await home.Run(Operation.Test);
		};
		((Control)stopBtn).Click += async delegate
		{
			if (home.active != null)
			{
				home.active.Cancel();
				((Control)home.stopBtn).Enabled = false;
				((Control)home.status).Text = "در حال لغو؛ منتظر پاسخ سرویس بمانید…";
			}
			else
			{
				await home.Run(Operation.Stop);
			}
		};
		((Form)this).Shown += async delegate
		{
			NetworkChange.NetworkAddressChanged += home.Changed;
			NetworkChange.NetworkAvailabilityChanged += home.Availability;
			home.nextRemoteCheckUtc = DateTime.UtcNow.Add(HourlyInterval);
			home.nextHeartbeatUtc = DateTime.UtcNow.Add(HourlyInterval);
			home.timer.Start();
			if (config.IsDeprecated)
			{
				await home.CheckRemoteUpdatesAsync(showFailureAsError: false);
				await home.SendPresenceIfOnlineAsync();
				await home.telemetry.FlushErrorsAsync();
			}
			else
			{
				if (IsEngineReady())
				{
					await home.Run(OperationFromMode(home.GetSelectedMode()), automatic: true);
				}
				else
				{
					Notice notice = new Notice("RAH-E1001", "کلاینت رسمی Cloudflare WARP پیدا نشد؛ فایل Install-WARP.cmd کنار برنامه را اجرا کنید.");
					home.RecordError(notice, "Startup", "None");
					((Control)home.status).Text = notice.Message;
				}
				if (!home.isConnectedVerified)
				{
					await home.CheckRemoteUpdatesAsync(showFailureAsError: false);
					await home.SendPresenceIfOnlineAsync();
					await home.telemetry.FlushErrorsAsync();
				}
			}
		};
		timer.Tick += async delegate
		{
			home.Observe();
			DateTime now = DateTime.UtcNow;
			if (home.monitor && home.active == null && now >= home.due && !config.IsDeprecated)
			{
				home.due = DateTime.MaxValue;
				await home.Run(Operation.Test, automatic: true);
			}
			if (now >= home.nextRemoteCheckUtc)
			{
				home.nextRemoteCheckUtc = now.Add(HourlyInterval);
				await home.CheckRemoteUpdatesAsync(showFailureAsError: false);
			}
			if (now >= home.nextHeartbeatUtc)
			{
				home.nextHeartbeatUtc = now.Add(HourlyInterval);
				await home.SendPresenceIfOnlineAsync();
			}
			if (now >= home.nextErrorRetryUtc && errorStore.PendingDistinctCount > 0 && NetworkHelper.IsNetworkOnline())
			{
				home.nextErrorRetryUtc = now.AddMinutes(2.0);
				home.telemetry.TriggerFlushErrorsBackground();
			}
		};
		((Form)this).FormClosing += (FormClosingEventHandler)delegate(object s, FormClosingEventArgs e)
		{
			if (home.active != null)
			{
				((CancelEventArgs)(object)e).Cancel = true;
				((Control)home.status).Text = "ابتدا عملیات جاری را به پایان برسانید یا لغو کنید.";
			}
			else
			{
				if (!home.monitor || home.Ask("بستن پنجره لزوما\u064b WARP را قطع نمی\u200cکند. پنجره بسته شود؟"))
				{
					home.closing = true;
					home.timer.Stop();
					NetworkChange.NetworkAddressChanged -= home.Changed;
					NetworkChange.NetworkAvailabilityChanged -= home.Availability;
					try
					{
						Task.Run(() => home.telemetry.SendHeartbeatAsync("offline", null, null, 1400)).Wait(1500);
						return;
					}
					catch
					{
						return;
					}
				}
				((CancelEventArgs)(object)e).Cancel = true;
			}
		};
	}

	private void PopulateModeSelector(ProtocolMode selected)
	{
		suppressModeChangeEvent = true;
		try
		{
			modeSelector.Items.Clear();
			ProtocolModeOption protocolModeOption = null;
			ProtocolMode[] orderedModes = ProtocolModeInfo.OrderedModes;
			foreach (ProtocolMode num in orderedModes)
			{
				ProtocolModeOption protocolModeOption2 = new ProtocolModeOption(num);
				modeSelector.Items.Add((object)protocolModeOption2);
				if (num == selected)
				{
					protocolModeOption = protocolModeOption2;
				}
			}
			modeSelector.SelectedItem = protocolModeOption ?? modeSelector.Items[0];
		}
		finally
		{
			suppressModeChangeEvent = false;
		}
	}

	private ProtocolMode GetSelectedMode()
	{
		if (modeSelector.SelectedItem is ProtocolModeOption protocolModeOption)
		{
			return protocolModeOption.Mode;
		}
		return config.SelectedProtocolMode;
	}

	private static Operation OperationFromMode(ProtocolMode mode)
	{
		return mode switch
		{
			ProtocolMode.WireGuard => Operation.WireGuard, 
			ProtocolMode.Masque => Operation.Masque, 
			ProtocolMode.ForeignNat64 => Operation.Foreign, 
			_ => Operation.Smart, 
		};
	}

	private static void OpenExternalHttps(string url)
	{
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
		}
	}

	private void UpdateConnectionBadge()
	{
		if (isConnectedVerified)
		{
			((Control)connectionBadge).BackColor = Color.FromArgb(220, 247, 230);
			((Control)connectionBadge).ForeColor = Color.FromArgb(18, 112, 58);
			((Control)connectionBadge).Text = "● متصل (" + (currentConnectedMethod?.ShortName() ?? "WARP") + ")";
			((Control)connectBtn).Text = "اتصال مجدد";
		}
		else
		{
			((Control)connectionBadge).BackColor = Color.FromArgb(240, 242, 246);
			((Control)connectionBadge).ForeColor = Color.FromArgb(75, 85, 99);
			((Control)connectionBadge).Text = "● قطع";
			((Control)connectBtn).Text = "اتصال";
		}
	}

	private void RefreshInfoStrip()
	{
		RoutingProfileSnapshot routingSnapshot = config.GetRoutingSnapshot();
		int num = routingSnapshot.DirectSites.Length + routingSnapshot.TunnelSites.Length + routingSnapshot.DirectApps.Length + routingSnapshot.TunnelApps.Length;
		string text = ((!routingSnapshot.SmartIranDirect) ? ((num > 0) ? ("مسیریابی: سفارشی (" + num + " قانون)") : "مسیریابی: تمام ترافیک از داخل تونل") : ((num > 0) ? ("مسیریابی: .ir مستقیم + " + num + " قانون سفارشی") : "مسیریابی: عبور مستقیم پیش\u200cفرض .ir و بانک\u200cها"));
		ProtocolMode selectedMode = GetSelectedMode();
		string text2 = ((selectedMode == ProtocolMode.AutoSmart) ? protocolMemory.DescribeOrder(observed) : ("حالت انتخاب\u200cشده: " + selectedMode.DisplayTitle()));
		((Control)infoStripLabel).Text = text2 + "   |   " + text;
	}

	private async Task ApplyRoutingRulesLiveAsync()
	{
		// با معماری جدید (Aether + sing-box)، routing rules نمی‌توانند به صورت live اعمال شوند
		// کاربر باید اتصال را قطع و دوباره وصل کند تا تغییرات اعمال شوند
		await Task.CompletedTask;
		
		if (closing || !consent)
		{
			((Control)status).Text = "تنظیمات مسیریابی ذخیره شد.";
			return;
		}
		
		if (active != null)
		{
			// اتصال فعال است - باید reconnect کند
			((Control)status).Text = "تنظیمات ذخیره شد. برای اعمال تغییرات، لطفاً اتصال را قطع و دوباره برقرار کنید.";
		}
		else
		{
			// اتصال فعال نیست
			((Control)status).Text = "تنظیمات مسیریابی ذخیره شد و در اتصال بعدی اعمال می\u200cشود.";
		}
	}

	private void RecordError(Notice notice, string op, string proto)
	{
		errorStore.Record(notice, op, proto);
		nextErrorRetryUtc = DateTime.UtcNow.AddSeconds(15.0);
		telemetry.TriggerFlushErrorsBackground();
	}

	/// <summary>
	/// بررسی آمادگی موتورهای VPN (Wintun + Aether + sing-box)
	/// جایگزین WindowsWarp.Installed
	/// </summary>
	private bool IsEngineReady()
	{
		return WintunHelper.IsWintunInstalled() &&
		       System.IO.File.Exists(config.AetherEnginePath) &&
		       System.IO.File.Exists(config.SingBoxEnginePath);
	}

	private async Task SendPresenceIfOnlineAsync()
	{
		if (NetworkHelper.IsNetworkOnline() || (engineOrchestrator?.IsConnected() ?? false))
		{
			bool num = isConnectedVerified || (engineOrchestrator?.IsConnected() ?? false);
			string state = (num ? "connected" : "online");
			string protocol = ((!num) ? "" : (currentConnectedMethod?.TelemetryName() ?? expectedProtocol?.ToString() ?? "WARP"));
			await telemetry.SendHeartbeatAsync(state, protocol, currentActiveDns);
		}
	}

	private async Task CheckRemoteUpdatesAsync(bool showFailureAsError)
	{
		_ = 4;
		try
		{
			RemoteManifestResult manifest = await remoteControl.CheckAsync();
			if (!manifest.FetchedOk)
			{
				if (showFailureAsError)
				{
					RecordError(new Notice("RAH-E5001", "دسترسی به مخزن گیت\u200cهاب برای بررسی بروزرسانی و دستورات ممکن نشد."), "UpdateCheck", "None");
				}
				return;
			}
			remoteExtraGateways = manifest.ExtraNat64Gateways ?? Array.Empty<Nat64Gateway>();
			remoteExtraIranHosts = manifest.ExtraIranDirectHosts ?? Array.Empty<string>();
			remoteExtraIranCidrs = manifest.ExtraIranDirectCidrs ?? Array.Empty<string>();
			bool triggerReconnectCommand = false;
			if (manifest.Command != null && config.TryMarkCommandExecuted(manifest.Command.Id))
			{
				string action = manifest.Command.Action;
				switch (action)
				{
				case "clear_deprecation":
					config.SetDeprecationState(deprecated: false, "", manifest.DownloadUrl);
					break;
				case "disconnect":
				case "reset_endpoints":
					if (active == null && IsEngineReady())
					{
						// Forced cleanup - حتی اگر UI disconnect نشان می‌دهد، ممکن است engine هنوز running باشد
						try
						{
							await engineOrchestrator.DisconnectAsync();
						}
						catch
						{
							// Ignore cleanup errors
						}
						isConnectedVerified = false;
						currentConnectedMethod = null;
						currentActiveDns = null;
						monitor = false;
						UpdateConnectionBadge();
						if (!string.IsNullOrWhiteSpace(manifest.Command.Message))
						{
							((Control)status).Text = manifest.Command.Message;
						}
						break;
					}
					goto default;
				default:
					switch (action)
					{
					case "reset_split_tunnel":
						config.UpdateRoutingProfile(iranDirect: true, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
						RefreshInfoStrip();
						// با معماری جدید، routing rules در config ذخیره می‌شوند و در اتصال بعدی اعمال می‌شوند
						// نیازی به sync با CLI نیست
						break;
					case "set_protocol":
					{
						ProtocolMode protocolMode = ProtocolModeInfo.ParseConfigKey(manifest.Command.ProtocolMode);
						config.SetSelectedProtocolMode(protocolMode);
						PopulateModeSelector(protocolMode);
						RefreshInfoStrip();
						if (isConnectedVerified && active == null && IsEngineReady() && !manifest.IsDeprecated)
						{
							triggerReconnectCommand = true;
						}
						break;
					}
					case "reconnect":
						if (active == null && IsEngineReady() && !manifest.IsDeprecated)
						{
							triggerReconnectCommand = true;
						}
						break;
					}
					break;
				}
				if (!string.IsNullOrWhiteSpace(manifest.Command.Message) && active == null)
				{
					((Control)status).Text = manifest.Command.Message;
				}
			}
			if (manifest.IsDeprecated)
			{
				Notice notice = new Notice("RAH-E5003", manifest.DeprecatedMessage);
				RecordError(notice, "Deprecation", "None");
				ShowBanner("نسخه\u0654 منسوخ\u200cشده: " + manifest.DeprecatedMessage, Color.FromArgb(255, 228, 228), manifest.DownloadUrl, "دریافت نسخه\u0654 جدید");
				ApplyDeprecationUiIfLocked();
				if (!manifest.DisconnectOnDeprecate || active != null || !IsEngineReady())
				{
					return;
				}
				// Forced cleanup on deprecation
				try
				{
					await engineOrchestrator.DisconnectAsync();
				}
				catch
				{
					// Ignore cleanup errors
				}
				isConnectedVerified = false;
				currentConnectedMethod = null;
				currentActiveDns = null;
				monitor = false;
				UpdateConnectionBadge();
				return;
			}
			ApplyDeprecationUiIfLocked();
			if (manifest.UpdateAvailable)
			{
				string text = "بروزرسانی جدید (" + manifest.LatestVersion + ") منتشر شده است." + (string.IsNullOrWhiteSpace(manifest.Changelog) ? "" : (" تغییرات: " + manifest.Changelog));
				ShowBanner(text, Color.FromArgb(225, 245, 232), manifest.DownloadUrl, "دانلود بروزرسانی");
			}
			else if (manifest.Announcement != null)
			{
				Color bg = ((manifest.Announcement.Level == "critical") ? Color.FromArgb(255, 230, 230) : ((manifest.Announcement.Level == "warning") ? Color.FromArgb(255, 246, 218) : Color.FromArgb(232, 244, 255)));
				ShowBanner(manifest.Announcement.Title + ": " + manifest.Announcement.Message, bg, manifest.Announcement.Url, "مشاهده");
				if (manifest.Announcement.ShowPopup && config.LastSeenAnnouncementId != manifest.Announcement.Id)
				{
					config.MarkAnnouncementSeen(manifest.Announcement.Id);
					MessageBox.Show((IWin32Window)(object)this, manifest.Announcement.Message, manifest.Announcement.Title);
				}
			}
			else
			{
				((Control)noticeBanner).Visible = false;
			}
			telemetry.TriggerFlushErrorsBackground();
			if (triggerReconnectCommand && active == null && !config.IsDeprecated)
			{
				await Run(OperationFromMode(GetSelectedMode()), automatic: true);
			}
		}
		catch (Exception ex)
		{
			Notice notice2 = ErrorCode.Classify(ex, "RAH-E5001", "بررسی وضعیت از مخزن گیت\u200cهاب با خطا روبه\u200cرو شد.");
			RecordError(notice2, "UpdateCheck", "None");
		}
	}

	private void ShowBanner(string text, Color bg, string actionUrl, string actionTitle)
	{
		((Control)noticeBanner).BackColor = bg;
		((Control)bannerLabel).Text = text;
		bannerUrl = actionUrl ?? "";
		((Control)bannerActionLink).Text = actionTitle;
		((Control)bannerActionLink).Visible = AppConfig.ValidHttpsUrl(bannerUrl);
		((Control)noticeBanner).Visible = true;
	}

	private void ApplyDeprecationUiIfLocked()
	{
		if (config.IsDeprecated)
		{
			((Control)modeSelector).Enabled = false;
			((Control)connectBtn).Enabled = false;
			((Control)testBtn).Enabled = false;
			((Control)status).Text = "[RAH-E5003] " + config.DeprecatedReason;
			if (!((Control)noticeBanner).Visible)
			{
				ShowBanner(config.DeprecatedReason, Color.FromArgb(255, 228, 228), config.UpdateDownloadUrl, "دریافت نسخه\u0654 جدید");
			}
		}
		else if (active == null)
		{
			SetControlsEnabled(enabled: true);
		}
	}

	private Nat64Gateway[] ResolveAutoAndPersonalGateways()
	{
		List<Nat64Gateway> list = new List<Nat64Gateway>(Nat64Gateway.AutoGateways(remoteExtraGateways));
		try
		{
			PersonalGateway[] array = book.Load();
			foreach (PersonalGateway pg in array)
			{
				if (!pg.Gateway.Regional && !list.Any((Nat64Gateway g) => g.Cidr == pg.Gateway.Cidr))
				{
					list.Add(pg.Gateway);
				}
			}
		}
		catch
		{
		}
		return list.ToArray();
	}

	private bool Ask(string msg)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		return (int)MessageBox.Show((IWin32Window)(object)this, msg, "راه", (MessageBoxButtons)4, (MessageBoxIcon)32, (MessageBoxDefaultButton)256, (MessageBoxOptions)1572864) == 6;
	}

	private void Changed(object sender, EventArgs e)
	{
		network.Read();
		if (NetworkHelper.IsNetworkOnline())
		{
			telemetry.TriggerFlushErrorsBackground();
		}
	}

	private void Availability(object sender, NetworkAvailabilityEventArgs e)
	{
		Changed(sender, e);
	}

	private void Observe()
	{
		int num = network.Read();
		if (observed == num)
		{
			return;
		}
		observed = num;
		protocolMemory.Reset(num);
		RefreshInfoStrip();
		((Control)result).Text = "در انتظار اتصال یا نتیجه\u0654 سنجش روی شبکه\u0654 فعلی…";
		if (monitor)
		{
			retries = 2;
			due = DateTime.UtcNow.AddSeconds(3.0);
			if (active == null)
			{
				((Control)status).Text = "شبکه تغییر کرد؛ حافظه\u0654 هوشمند شبکه ریست شد و اتصال دوباره سنجیده می\u200cشود.";
			}
		}
		else if (active == null && !config.IsDeprecated)
		{
			((Control)status).Text = "شبکه تغییر کرد؛ ترتیب هوشمند این شبکه بازنشانی شد.";
		}
	}

	private async Task<string> DiscoverWarpEndpointAsync(CancellationToken cancellationToken)
	{
		return await Task.Run(() =>
		{
			IPAddress[] discovered = WarpTrace.PreTunnelAddresses("engage.cloudflareclient.com");
			IPAddress[] endpoints = WarpPolicy.EnsureDiscoveryOrFallback(discovered);
			
			if (endpoints == null || endpoints.Length == 0)
			{
				throw new Notice("RAH-E2001", "نتوانستیم آدرس WARP را پیدا کنیم");
			}
			
			// استفاده از اولین endpoint با پورت پیش‌فرض 2408
			return $"{endpoints[0]}:2408";
		}, cancellationToken);
	}

	private async Task Run(Operation op, bool automatic = false)
	{
		if (closing || active != null)
		{
			return;
		}
		if (config.IsDeprecated && op != Operation.Stop)
		{
			ApplyDeprecationUiIfLocked();
			return;
		}
		if (!IsEngineReady())
		{
			Notice notice = new Notice("RAH-E1001", "موتورهای Aether و sing-box پیدا نشدند؛ لطفاً نسخه Standalone را دانلود کنید.");
			RecordError(notice, op.ToString(), "None");
			((Control)status).Text = notice.Message;
			((Control)result).Text = "در انتظار اتصال یا نتیجه\u0654 سنجش روی شبکه\u0654 فعلی…";
			return;
		}
		bool connecting = op == Operation.Smart || op == Operation.WireGuard || op == Operation.Masque || op == Operation.Foreign;
		WarpProtocol value = ((op == Operation.Masque) ? WarpProtocol.MASQUE : WarpProtocol.WireGuard);
		Nat64Gateway[] gateways = ((op == Operation.Foreign || op == Operation.Smart) ? ResolveAutoAndPersonalGateways() : Array.Empty<Nat64Gateway>());
		if (connecting && !consent)
		{
			string text = GetSelectedMode().DisplayTitle();
			string msg = "«راه» به\u200cصورت خودکار با حالت انتخابی («" + text + "») متصل می\u200cشود، DNS بدون نشت (۱.۱.۱.۱ و پشتیبان ۸.۸.۸.۸ داخل تونل) را به کار می\u200cگیرد و عبور مستقیم دامنه\u200cهای .ir را تنظیم می\u200cکند.\n\nبرنامه می\u200cتواند دستگاه را نزد Cloudflare ثبت کند و حالت، پروتکل و استثناهای تونل کلاینت رسمی را تنظیم نماید (در حالت وارپ به خارج، اپراتور دروازه\u0654 عمومی NAT64 می\u200cتواند IP مبدأ شما را ببیند).\n\nآیا با این تنظیمات و شرایط https://www.cloudflare.com/application/terms/ موافقید؟ (این تأیید ذخیره می\u200cشود و دفعات بعد اتصال کاملا\u064b خودکار خواهد بود)";
			if (!Ask(msg))
			{
				((Control)status).Text = "اتصال خودکار تا زمان تأیید شرایط متوقف ماند. هر زمان آماده بودید دکمه\u0654 «اتصال» را بزنید.";
				return;
			}
			consent = true;
			config.SetWarpConsentAccepted(accepted: true);
		}
		bool reset = op == Operation.Stop && offerReset && Ask("نشانی ورودی WARP هم به پیش\u200cفرض Cloudflare بازگردد؟ «خیر» فقط اتصال را قطع می\u200cکند.");
		if (connecting && op != 0)
		{
			foreignGoal = op == Operation.Foreign;
			expectedProtocol = value;
		}
		CancellationTokenSource src = new CancellationTokenSource();
		try
		{
			active = src;
			SetControlsEnabled(enabled: false);
			((Control)stopBtn).Enabled = op != Operation.Stop;
			((Control)stopBtn).Text = ((op == Operation.Stop) ? "قطع" : "لغو");
			((Control)result).Text = "در انتظار اتصال یا نتیجه\u0654 سنجش روی شبکه\u0654 فعلی…";
			due = DateTime.MaxValue;
			if (connecting || op == Operation.Stop)
			{
				monitor = false;
			}
			((Control)status).Text = ((op == Operation.Stop) ? "در حال قطع WARP…" : "در حال برقراری اتصال خودکار و سنجش مسیر تونل…");
			IProgress<string> progress = new Progress<string>(delegate(string m)
			{
				if (active == src && !src.IsCancellationRequested)
				{
					((Control)status).Text = m;
				}
			});
			try
			{
				ConnectionResult connectionResult = null;
				
				if (op == Operation.Stop)
				{
					// قطع اتصال
					await engineOrchestrator.DisconnectAsync();
					// connectionResult = null برای نشان دادن disconnect
				}
				else if (op == Operation.Test)
				{
					// حالت Test: فقط وضعیت فعلی را بررسی می‌کنیم
					bool isConnected = engineOrchestrator.IsConnected();
					if (isConnected)
					{
						connectionResult = new ConnectionResult
						{
							Success = true,
							Mode = engineOrchestrator.GetCurrentMode(),
							ActiveDns = engineOrchestrator.GetActiveDns(),
							Generation = network.Read(),
							IsForeign = foreignGoal
						};
					}
					else
					{
						connectionResult = new ConnectionResult
						{
							Success = false,
							ErrorMessage = "اتصال فعال نیست",
							Generation = network.Read()
						};
					}
				}
				else
				{
					// حالت‌های اتصال: Smart, WireGuard, Masque, Foreign
					string endpoint = await DiscoverWarpEndpointAsync(src.Token);
					RoutingProfileSnapshot routing = config.GetRoutingSnapshot();
					
					// تبدیل Operation به ProtocolMode
					ProtocolMode mode;
					switch (op)
					{
						case Operation.Smart:
							mode = ProtocolMode.AutoSmart;
							break;
						case Operation.WireGuard:
							mode = ProtocolMode.WireGuard;
							break;
						case Operation.Masque:
							mode = ProtocolMode.Masque;
							break;
						case Operation.Foreign:
							mode = ProtocolMode.ForeignNat64;
							break;
						default:
							throw new Notice("RAH-E1001", $"حالت عملیاتی پشتیبانی نمی‌شود: {op}");
					}
					
					int gen0 = network.Read();
					connectionResult = await engineOrchestrator.ConnectAsync(mode, endpoint, routing, progress, src.Token);
					// HOTFIX3: orchestrator همیشه Generation=0 برمی‌گرداند و نتیجهٔ موفق «شبکه تغییر کرد» دور ریخته می‌شد
					if (connectionResult != null) connectionResult.Generation = gen0;
				}
				if (connectionResult == null)
				{
					expectedProtocol = null;
					foreignGoal = false;
					isConnectedVerified = false;
					currentConnectedMethod = null;
					currentActiveDns = null;
					UpdateConnectionBadge();
					if (reset)
					{
						offerReset = false;
					}
					((Control)status).Text = "اتصال WARP قطع شد.";
					SendPresenceIfOnlineAsync();
					return;
				}
				if (op == Operation.Smart && connectionResult.Mode.HasValue)
				{
					foreignGoal = connectionResult.Mode.Value == ProtocolMode.ForeignNat64;
					expectedProtocol = (connectionResult.Mode.Value == ProtocolMode.Masque) ? WarpProtocol.MASQUE : WarpProtocol.WireGuard;
				}
				bool flag = connectionResult.Success;
				if (connecting && flag)
				{
					offerReset = true;
				}
				monitor = flag || op == Operation.Test;
				Observe();
				if (!network.IsCurrent(connectionResult.Generation))
				{
					((Control)status).Text = "شبکه\u0654 پایه هنگام سنجش تغییر کرد؛ نتیجه کنار گذاشته شد.";
					if (monitor)
					{
						due = DateTime.UtcNow.AddSeconds(3.0);
					}
					return;
				}
				if (src.IsCancellationRequested)
				{
					((Control)status).Text = "عملیات لغو شد. وضعیت اتصال را بررسی کنید.";
					return;
				}
				due = DateTime.MaxValue;
				isConnectedVerified = flag;
				currentActiveDns = connectionResult.ActiveDns;
				if (connecting && flag)
				{
					// تبدیل ProtocolMode به ConnectionMethod برای ثبت در حافظه
					ConnectionMethod connectionMethod;
					switch (connectionResult.Mode)
					{
						case ProtocolMode.WireGuard:
							connectionMethod = ConnectionMethod.WireGuard;
							break;
						case ProtocolMode.Masque:
							connectionMethod = ConnectionMethod.Masque;
							break;
						case ProtocolMode.ForeignNat64:
							connectionMethod = ConnectionMethod.ForeignNat64;
							break;
						default:
							connectionMethod = ConnectionMethod.WireGuard;
							break;
					}
					currentConnectedMethod = connectionMethod;
					protocolMemory.RecordSuccess(connectionResult.Generation, connectionMethod);
					RefreshInfoStrip();
					UpdateConnectionBadge();
					SendPresenceIfOnlineAsync();
					telemetry.TriggerFlushErrorsBackground();
					CheckRemoteUpdatesAsync(showFailureAsError: false);
				}
				else if (!flag)
				{
					currentConnectedMethod = null;
					UpdateConnectionBadge();
					Notice notice2 = (foreignGoal ? new Notice("RAH-E3011", "شرط رفع فیلتر و تحریم کامل (خروجی IPv6 غیرایرانی) تأیید نشد.") : new Notice("RAH-E3010", "عبور ترافیک از WARP در هیچ\u200cیک از دو خانواده تأیید نشد."));
					RecordError(notice2, op.ToString(), expectedProtocol?.ToString() ?? "WARP");
				}
				else
				{
					UpdateConnectionBadge();
				}
				string resultSummary = $"موتور: {connectionResult.Mode?.DisplayTitle() ?? "نامشخص"}\nDNS: {connectionResult.ActiveDns ?? "1.1.1.1"}\nموفقیت: {(flag ? "بله" : "خیر")}";
				((Control)result).Text = ((connecting && !flag) ? "آخرین نمونه\u0654 آزمون (اتصال حفظ نشد) — " : "گزارش سنجش اتصال — ") + DateTime.Now.ToString("T") + Environment.NewLine + resultSummary;
				((Control)status).Text = (foreignGoal ? (flag ? ("متصل شد • رفع فیلتر و تحریم کامل تأیید شد • DNS داخل تونل: " + (connectionResult.ActiveDns ?? "1.1.1.1")) : "[RAH-E3011] خروجی غیرایرانی تأیید نشد؛ جزئیات در کادر پایین آمده است.") : (flag ? ("متصل شد • " + (connectionResult.Mode?.DisplayTitle() ?? expectedProtocol?.ToString() ?? "WARP") + " • DNS داخل تونل: " + (connectionResult.ActiveDns ?? "1.1.1.1")) : "[RAH-E3010] عبور ترافیک از WARP تأیید نشد."));
			}
			catch (OperationCanceledException)
			{
				((Control)status).Text = "عملیات لغو شد.";
			}
			catch (Exception ex2)
			{
				isConnectedVerified = false;
				currentConnectedMethod = null;
				UpdateConnectionBadge();
				Notice notice3 = ErrorCode.Classify(ex2, "RAH-E2016", "ارتباط با سرویس WARP ممکن نشد؛ وضعیت را در کلاینت رسمی بررسی کنید.");
				RecordError(notice3, op.ToString(), expectedProtocol?.ToString() ?? "Smart");
				((Control)status).Text = notice3.Message;
				if (op == Operation.Masque || op == Operation.Smart)
				{
					((Control)result).Text = notice3.Message;
					((Control)status).Text = "[" + notice3.Code + "] برقراری اتصال تأیید نشد؛ جزئیات کامل در کادر نتیجه درج شد.";
				}
				if (automatic && monitor && retries > 0)
				{
					retries--;
					due = DateTime.UtcNow.AddSeconds(4.0);
				}
			}
			finally
			{
				active = null;
				((Control)stopBtn).Text = "قطع";
				((Control)stopBtn).Enabled = true;
				if (!config.IsDeprecated)
				{
					SetControlsEnabled(enabled: true);
				}
			}
		}
		finally
		{
			src.Dispose();
		}
	}

	private void SetControlsEnabled(bool enabled)
	{
		((Control)modeSelector).Enabled = enabled;
		((Control)connectBtn).Enabled = enabled;
		((Control)testBtn).Enabled = enabled;
	}
}
