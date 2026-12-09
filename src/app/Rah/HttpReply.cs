namespace Rah;

internal sealed class HttpReply
{
	internal int StatusCode { get; }

	internal string Body { get; }

	internal string FinalUrl { get; }

	internal bool IsSuccess
	{
		get
		{
			if (StatusCode >= 200)
			{
				return StatusCode < 300;
			}
			return false;
		}
	}

	internal HttpReply(int statusCode, string body, string finalUrl = null)
	{
		StatusCode = statusCode;
		Body = body ?? "";
		FinalUrl = finalUrl ?? "";
	}
}
