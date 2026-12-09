using System;

namespace Rah;

internal sealed class Notice : Exception
{
	internal string Code { get; }

	internal string RawMessage { get; }

	internal Notice(string code, string message)
		: base(FormatMessage(code, message))
	{
		Code = (ErrorCode.IsKnown(code) ? code : "RAH-E5099");
		RawMessage = (message ?? "").Trim();
	}

	private static string FormatMessage(string code, string message)
	{
		string text = (ErrorCode.IsKnown(code) ? code : "RAH-E5099");
		string text2 = (message ?? "").Trim();
		if (text2.StartsWith("[" + text + "]", StringComparison.Ordinal))
		{
			return text2;
		}
		return "[" + text + "] " + text2;
	}
}
