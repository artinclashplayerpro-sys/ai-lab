using System;
using System.Threading;
using System.Windows.Forms;

namespace Rah;

internal static class Program
{
	[STAThread]
	static void Main(string[] args)
	{
		using var m = new Mutex(true, "Global\\RahVpn.Single", out bool first);
		if (!first) { MessageBox.Show("راه از قبل باز است.", "راه"); return; }
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Application.ThreadException += (s, e) => MessageBox.Show(e.Exception.Message, "راه");
		if (Array.IndexOf(args, "--split-ui") >= 0) { Split.Load(); Application.Run(new SplitForm()); return; } // برای تست/اسکرین‌شات
		Application.Run(new MainForm());
	}
}
