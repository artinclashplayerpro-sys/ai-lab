using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Rah;

/// <summary>
/// کلاس پایه برای مدیریت پروسه‌های engine (Aether و sing-box)
/// </summary>
internal abstract class EngineBase : IDisposable
{
	protected readonly string executablePath;
	protected readonly CancellationToken cancellationToken;
	protected Process process;
	protected readonly StringBuilder outputLog = new StringBuilder();
	protected readonly StringBuilder errorLog = new StringBuilder();
	private bool disposed;

	protected EngineBase(string exePath, CancellationToken token)
	{
		if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
		{
			throw new FileNotFoundException($"فایل اجرایی engine یافت نشد: {exePath}");
		}

		executablePath = exePath;
		cancellationToken = token;
	}

	/// <summary>
	/// نام engine برای لاگ و پیام‌های خطا
	/// </summary>
	protected abstract string EngineName { get; }

	/// <summary>
	/// آرگومان‌های خط فرمان برای راه‌اندازی engine
	/// </summary>
	protected abstract string GetArguments();

	/// <summary>
	/// بررسی سلامت engine پس از راه‌اندازی
	/// </summary>
	protected abstract Task<bool> VerifyHealthAsync();

	/// <summary>
	/// زمان انتظار برای راه‌اندازی (میلی‌ثانیه)
	/// </summary>
	protected virtual int StartupTimeoutMs => 10_000;

	/// <summary>
	/// راه‌اندازی engine
	/// </summary>
	internal async Task StartAsync()
	{
		System.Diagnostics.Debug.WriteLine($"[{EngineName}] StartAsync called");
		
		if (disposed)
		{
			throw new ObjectDisposedException(EngineName);
		}

		if (process != null && !process.HasExited)
		{
			throw new InvalidOperationException($"{EngineName} قبلاً راه‌اندازی شده است.");
		}

		outputLog.Clear();
		errorLog.Clear();

		string args = GetArguments();
		System.Diagnostics.Debug.WriteLine($"[{EngineName}] Executable: {executablePath}");
		System.Diagnostics.Debug.WriteLine($"[{EngineName}] Arguments: {args}");
		System.Diagnostics.Debug.WriteLine($"[{EngineName}] WorkingDirectory: {Path.GetDirectoryName(executablePath)}");

		ProcessStartInfo startInfo = new ProcessStartInfo(executablePath, args)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			RedirectStandardInput = true,
			WorkingDirectory = Path.GetDirectoryName(executablePath)
		};

		process = new Process { StartInfo = startInfo };
		process.OutputDataReceived += OnOutputReceived;
		process.ErrorDataReceived += OnErrorReceived;

		try
		{
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] Starting process...");
			
			if (!process.Start())
			{
				System.Diagnostics.Debug.WriteLine($"[{EngineName}] Process.Start() returned false");
				throw new Notice("RAH-E2014", $"راه‌اندازی {EngineName} ممکن نشد.");
			}

			System.Diagnostics.Debug.WriteLine($"[{EngineName}] Process started with PID: {process.Id}");

			process.BeginOutputReadLine();
			process.BeginErrorReadLine();

			// انتظار برای راه‌اندازی
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] Waiting 2 seconds for startup...");
			await Task.Delay(2000, cancellationToken);

			if (process.HasExited)
			{
				string logs = GetCombinedLogs();
				System.Diagnostics.Debug.WriteLine($"[{EngineName}] Process exited unexpectedly. Exit code: {process.ExitCode}");
				System.Diagnostics.Debug.WriteLine($"[{EngineName}] Logs:\n{logs}");
				throw new Notice("RAH-E2014", $"{EngineName} به طور غیرمنتظره متوقف شد. خروجی:\n{logs}");
			}

			// تأیید سلامت
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] Running health check...");
			bool healthy = await VerifyHealthAsync();
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] Health check result: {healthy}");
			
			if (!healthy)
			{
				string logs = GetCombinedLogs();
				System.Diagnostics.Debug.WriteLine($"[{EngineName}] Health check failed. Logs:\n{logs}");
				throw new Notice("RAH-E2015", $"{EngineName} راه‌اندازی شد اما تست سلامت ناموفق بود.");
			}
			
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] StartAsync completed successfully");
		}
		catch (Exception ex) when (!(ex is Notice))
		{
			System.Diagnostics.Debug.WriteLine($"[{EngineName}] StartAsync exception: {ex.GetType().Name}: {ex.Message}");
			Dispose();
			throw new Notice("RAH-E2014", $"خطا در راه‌اندازی {EngineName}: {ex.Message}");
		}
	}

	/// <summary>
	/// توقف engine
	/// </summary>
	internal void Stop()
	{
		if (process == null || process.HasExited)
		{
			return;
		}

		try
		{
			process.StandardInput.Close();
			
			if (!process.WaitForExit(5000))
			{
				process.Kill();
				process.WaitForExit(2000);
			}
		}
		catch
		{
			// Ignore cleanup errors
		}
	}

	/// <summary>
	/// بررسی وضعیت engine
	/// </summary>
	internal bool IsRunning()
	{
		return process != null && !process.HasExited;
	}

	/// <summary>
	/// دریافت لاگ‌های ترکیبی
	/// </summary>
	protected string GetCombinedLogs()
	{
		lock (outputLog)
		{
			string output = outputLog.ToString().Trim();
			string error = errorLog.ToString().Trim();
			
			if (string.IsNullOrEmpty(error))
			{
				return output;
			}
			if (string.IsNullOrEmpty(output))
			{
				return error;
			}
			return $"{output}\n---\n{error}";
		}
	}

	private void OnOutputReceived(object sender, DataReceivedEventArgs e)
	{
		if (!string.IsNullOrEmpty(e.Data))
		{
			lock (outputLog)
			{
				outputLog.AppendLine(e.Data);
				
				// محدود کردن حافظه (نگه‌داری آخرین 500 خط)
				if (outputLog.Length > 50_000)
				{
					string text = outputLog.ToString();
					int keepFrom = text.Length - 40_000;
					outputLog.Clear();
					outputLog.Append(text.Substring(keepFrom));
				}
			}
		}
	}

	private void OnErrorReceived(object sender, DataReceivedEventArgs e)
	{
		if (!string.IsNullOrEmpty(e.Data))
		{
			lock (errorLog)
			{
				errorLog.AppendLine(e.Data);
				
				if (errorLog.Length > 50_000)
				{
					string text = errorLog.ToString();
					int keepFrom = text.Length - 40_000;
					errorLog.Clear();
					errorLog.Append(text.Substring(keepFrom));
				}
			}
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		disposed = true;
		Stop();

		if (process != null)
		{
			process.OutputDataReceived -= OnOutputReceived;
			process.ErrorDataReceived -= OnErrorReceived;
			process.Dispose();
			process = null;
		}

		GC.SuppressFinalize(this);
	}
}
