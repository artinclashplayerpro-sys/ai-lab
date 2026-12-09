using System.Net;

namespace Rah;

internal sealed class WarpExit
{
	internal readonly IPAddress Ip;

	internal readonly string Country;

	internal bool OutsideIran
	{
		get
		{
			if (Country != null)
			{
				return Country != "IR";
			}
			return false;
		}
	}

	internal WarpExit(IPAddress ip, string country)
	{
		Ip = ip;
		Country = ExitCountry.Known(country);
	}

	public override string ToString()
	{
		return Ip?.ToString() + "   |   " + ((Country == null) ? "کشور نامشخص" : ((Country == "IR") ? "ایران (IR)" : ("خارج از ایران (" + Country + ")")));
	}
}
