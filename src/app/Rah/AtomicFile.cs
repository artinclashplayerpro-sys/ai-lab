using System;
using System.IO;
using System.Text;

namespace Rah;

internal static class AtomicFile
{
	internal static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal static void WriteAllText(string path, string content)
	{
		string directoryName = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text = Path.Combine(directoryName ?? ".", Guid.NewGuid().ToString("N") + ".tmp");
		try
		{
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				using StreamWriter streamWriter = new StreamWriter(fileStream, Utf8NoBom);
				streamWriter.Write(content ?? "");
				streamWriter.Flush();
				fileStream.Flush(flushToDisk: true);
			}
			if (File.Exists(path))
			{
				try
				{
					File.Replace(text, path, null);
					return;
				}
				catch (PlatformNotSupportedException)
				{
				}
				catch (IOException)
				{
				}
				File.Delete(path);
			}
			File.Move(text, path);
		}
		finally
		{
			if (File.Exists(text))
			{
				try
				{
					File.Delete(text);
				}
				catch
				{
				}
			}
		}
	}
}
