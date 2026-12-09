using System.Linq;

namespace Rah;

internal sealed class PersonalGateway
{
	internal readonly string Country;

	internal readonly string Name;

	internal readonly Nat64Gateway Gateway;

	internal PersonalGateway(string country, string name, string cidr)
	{
		Country = ExitCountry.Known((country ?? "").Trim().ToUpperInvariant()) ?? throw new Notice("RAH-E4008", "کد دوحرفی کشور معتبر نیست.");
		Name = (name ?? "").Trim();
		if (Name.Length > 40 || Name.Any((char c) => !char.IsLetterOrDigit(c) && !Enumerable.Contains(" -_.\u200c", c)))
		{
			throw new Notice("RAH-E4009", "نام اختیاری تا ۴۰ نویسه است؛ از حرف، عدد، فاصله، خط تیره یا نقطه استفاده کنید.");
		}
		Gateway = Nat64Gateway.Parse(cidr);
	}

	public override string ToString()
	{
		return "شخصی · " + Country + " · " + ((Name.Length == 0) ? Gateway.Cidr : (Name + " · " + Gateway.Cidr));
	}
}
