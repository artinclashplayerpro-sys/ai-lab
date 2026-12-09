namespace Rah;

internal sealed class Reply
{
	internal readonly bool OK;

	internal readonly string Text;

	internal Reply(bool ok, string text)
	{
		OK = ok;
		Text = text ?? "";
	}
}
