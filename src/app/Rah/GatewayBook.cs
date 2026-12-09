using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Rah;

internal sealed class GatewayBook
{
	private const int Limit = 128;

	private const string Header = "Rah NAT64 v1";

	private readonly string path;

	internal GatewayBook(string path)
	{
		this.path = path;
	}

	private static void Append(List<PersonalGateway> rows, PersonalGateway row)
	{
		if (rows.Count >= 128)
		{
			throw new Notice("RAH-E4010", "ظرفیت فهرست شخصی ۱۲۸ دروازه است.");
		}
		if (rows.Any((PersonalGateway x) => x.Gateway.Cidr == row.Gateway.Cidr) || Nat64Gateway.PublicGateways().Any((Nat64Gateway g) => g.Cidr == row.Gateway.Cidr))
		{
			throw new Notice("RAH-E4011", "این پیشوند از قبل در فهرست عمومی یا شخصی هست.");
		}
		rows.Add(row);
	}

	internal PersonalGateway[] Load()
	{
		List<PersonalGateway> list = new List<PersonalGateway>();
		try
		{
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
			if (fileStream.Length > 65536)
			{
				throw Invalid();
			}
			using StreamReader streamReader = new StreamReader(fileStream, AtomicFile.Utf8NoBom, detectEncodingFromByteOrderMarks: false);
			if (streamReader.ReadLine() != "Rah NAT64 v1")
			{
				throw Invalid();
			}
			string text;
			while ((text = streamReader.ReadLine()) != null)
			{
				string[] array = text.Split(new char[1] { '\t' });
				if (array.Length != 3)
				{
					throw Invalid();
				}
				Append(list, new PersonalGateway(array[0], array[1], array[2]));
			}
		}
		catch (FileNotFoundException)
		{
		}
		catch (DirectoryNotFoundException)
		{
		}
		return list.ToArray();
	}

	private static Notice Invalid()
	{
		return new Notice("RAH-E4013", "قالب فایل فهرست شخصی معتبر نیست.");
	}

	internal void Add(PersonalGateway row)
	{
		List<PersonalGateway> rows = Load().ToList();
		Append(rows, row);
		Save(rows);
	}

	internal void Remove(string cidr)
	{
		List<PersonalGateway> list = Load().ToList();
		if (list.RemoveAll((PersonalGateway r) => r.Gateway.Cidr == cidr) == 0)
		{
			throw new Notice("RAH-E4012", "دروازه در فهرست نیست.");
		}
		Save(list);
	}

	private void Save(IEnumerable<PersonalGateway> rows)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Rah NAT64 v1");
		foreach (PersonalGateway row in rows)
		{
			stringBuilder.AppendLine(row.Country + "\t" + row.Name + "\t" + row.Gateway.Cidr);
		}
		AtomicFile.WriteAllText(path, stringBuilder.ToString());
	}
}
