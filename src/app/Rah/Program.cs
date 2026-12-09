using System;
using System.Threading;
using System.Windows.Forms;

namespace Rah;

internal static class Program
{
	[STAThread]
	private static void Main()
	{
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		AppConfig appConfig = new AppConfig();
		ErrorStore errorStore = new ErrorStore(appConfig.ErrorsDirectory);
		TunnelHttpClient http = new TunnelHttpClient();
		WorkerTelemetryClient telemetry = new WorkerTelemetryClient(appConfig, errorStore, http);
		Application.SetUnhandledExceptionMode((UnhandledExceptionMode)2);
		Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
		{
			Notice notice = ErrorCode.Classify(e.Exception, "RAH-E5099", "خطای پیش\u200cبینی\u200cنشده در رابط کاربری رخ داد.");
			errorStore.Record(notice, "UIThread", "None");
			telemetry.TriggerFlushErrorsBackground();
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
		{
			Notice notice2 = ErrorCode.Classify(e.ExceptionObject as Exception, "RAH-E5099", "خطای پیش\u200cبینی\u200cنشده در اجرای برنامه رخ داد.");
			errorStore.Record(notice2, "AppDomain", "None");
			telemetry.TriggerFlushErrorsBackground();
		};
		try
		{
			bool createdNew;
			using (new Mutex(initiallyOwned: true, "Global\\RahVpnBeta.Control.3144b", out createdNew))
			{
				if (!createdNew)
				{
					Notice notice3 = new Notice("RAH-E1005", "یک پنجره\u0654 راه از قبل باز است.");
					errorStore.Record(notice3, "Startup", "None");
					telemetry.TriggerFlushErrorsBackground();
					MessageBox.Show(notice3.Message, "راه");
				}
				else
				{
					Application.Run((Form)(object)new Home(appConfig, errorStore));
				}
			}
		}
		catch (Exception ex)
		{
			Notice notice4 = ErrorCode.Classify(ex, "RAH-E1006", "باز کردن راه ممکن نشد.");
			errorStore.Record(notice4, "Startup", "None");
			try
			{
				telemetry.FlushErrorsAsync().Wait(1500);
			}
			catch
			{
			}
			MessageBox.Show(notice4.Message, "راه");
		}
	}
}
