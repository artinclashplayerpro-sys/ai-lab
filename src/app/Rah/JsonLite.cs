using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rah;

internal static class JsonLite
{
	internal static object Parse(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			throw new FormatException("Empty JSON");
		}
		int i = 0;
		object result = ReadValue(json, ref i);
		SkipWs(json, ref i);
		if (i != json.Length)
		{
			throw new FormatException("Trailing JSON characters");
		}
		return result;
	}

	internal static Dictionary<string, object> ParseObject(string json)
	{
		return (Parse(json) as Dictionary<string, object>) ?? throw new FormatException("Expected JSON object");
	}

	internal static List<object> ParseArray(string json)
	{
		return (Parse(json) as List<object>) ?? throw new FormatException("Expected JSON array");
	}

	internal static string GetString(Dictionary<string, object> obj, string key, string fallback = null)
	{
		if (obj != null && obj.TryGetValue(key, out var value) && value != null)
		{
			if (value is string result)
			{
				return result;
			}
			if (value is IFormattable formattable)
			{
				return formattable.ToString(null, CultureInfo.InvariantCulture);
			}
			return value.ToString();
		}
		return fallback;
	}

	internal static bool GetBool(Dictionary<string, object> obj, string key, bool fallback = false)
	{
		if (obj != null && obj.TryGetValue(key, out var value))
		{
			if (value is bool)
			{
				return (bool)value;
			}
			if (value is string value2 && bool.TryParse(value2, out var result))
			{
				return result;
			}
		}
		return fallback;
	}

	internal static long GetLong(Dictionary<string, object> obj, string key, long fallback = 0L)
	{
		if (obj != null && obj.TryGetValue(key, out var value))
		{
			if (value is long)
			{
				return (long)value;
			}
			if (value is double num)
			{
				return (long)num;
			}
			if (value is int num2)
			{
				return num2;
			}
			if (value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				return result;
			}
		}
		return fallback;
	}

	internal static List<string> GetStringList(Dictionary<string, object> obj, string key)
	{
		List<string> list = new List<string>();
		if (obj != null && obj.TryGetValue(key, out var value) && value is List<object> list2)
		{
			foreach (object item in list2)
			{
				if (item is string text && !string.IsNullOrWhiteSpace(text))
				{
					list.Add(text.Trim());
				}
			}
		}
		return list;
	}

	internal static string Stringify(object value)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		WriteValue(stringBuilder, value);
		return stringBuilder.ToString();
	}

	private static void WriteValue(StringBuilder sb, object value)
	{
		if (value == null)
		{
			sb.Append("null");
		}
		else if (value is string s)
		{
			WriteString(sb, s);
		}
		else if (value is bool flag)
		{
			sb.Append(flag ? "true" : "false");
		}
		else if (value is int || value is long || value is short || value is byte)
		{
			sb.Append(Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
		}
		else if (value is double || value is float || value is decimal)
		{
			sb.Append(Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture));
		}
		else if (value is IDictionary<string, object> dictionary)
		{
			sb.Append('{');
			bool flag2 = true;
			foreach (KeyValuePair<string, object> item in dictionary)
			{
				if (!flag2)
				{
					sb.Append(',');
				}
				flag2 = false;
				WriteString(sb, item.Key);
				sb.Append(':');
				WriteValue(sb, item.Value);
			}
			sb.Append('}');
		}
		else if (value is IEnumerable enumerable)
		{
			sb.Append('[');
			bool flag3 = true;
			foreach (object item2 in enumerable)
			{
				if (!flag3)
				{
					sb.Append(',');
				}
				flag3 = false;
				WriteValue(sb, item2);
			}
			sb.Append(']');
		}
		else
		{
			WriteString(sb, value.ToString());
		}
	}

	private static void WriteString(StringBuilder sb, string s)
	{
		sb.Append('"');
		foreach (char c in s)
		{
			switch (c)
			{
			case '"':
				sb.Append("\\\"");
				continue;
			case '\\':
				sb.Append("\\\\");
				continue;
			case '\b':
				sb.Append("\\b");
				continue;
			case '\f':
				sb.Append("\\f");
				continue;
			case '\n':
				sb.Append("\\n");
				continue;
			case '\r':
				sb.Append("\\r");
				continue;
			case '\t':
				sb.Append("\\t");
				continue;
			}
			if (c < ' ')
			{
				sb.Append("\\u");
				int num = c;
				sb.Append(num.ToString("x4", CultureInfo.InvariantCulture));
			}
			else
			{
				sb.Append(c);
			}
		}
		sb.Append('"');
	}

	private static void SkipWs(string s, ref int i)
	{
		while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n'))
		{
			i++;
		}
	}

	private static object ReadValue(string s, ref int i)
	{
		SkipWs(s, ref i);
		if (i >= s.Length)
		{
			throw new FormatException("Unexpected end of JSON");
		}
		char c = s[i];
		switch (c)
		{
		case '{':
			return ReadObject(s, ref i);
		case '[':
			return ReadArray(s, ref i);
		case '"':
			return ReadString(s, ref i);
		case 't':
			if (i + 4 <= s.Length && string.CompareOrdinal(s, i, "true", 0, 4) == 0)
			{
				i += 4;
				return true;
			}
			break;
		}
		if (c == 'f' && i + 5 <= s.Length && string.CompareOrdinal(s, i, "false", 0, 5) == 0)
		{
			i += 5;
			return false;
		}
		if (c == 'n' && i + 4 <= s.Length && string.CompareOrdinal(s, i, "null", 0, 4) == 0)
		{
			i += 4;
			return null;
		}
		switch (c)
		{
		case '-':
		case '0':
		case '1':
		case '2':
		case '3':
		case '4':
		case '5':
		case '6':
		case '7':
		case '8':
		case '9':
			return ReadNumber(s, ref i);
		default:
			throw new FormatException("Unexpected JSON token");
		}
	}

	private static Dictionary<string, object> ReadObject(string s, ref int i)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
		i++;
		SkipWs(s, ref i);
		if (i < s.Length && s[i] == '}')
		{
			i++;
			return dictionary;
		}
		while (true)
		{
			SkipWs(s, ref i);
			if (i >= s.Length || s[i] != '"')
			{
				throw new FormatException("Expected object key");
			}
			string key = ReadString(s, ref i);
			SkipWs(s, ref i);
			if (i >= s.Length || s[i] != ':')
			{
				throw new FormatException("Expected ':'");
			}
			i++;
			object value = ReadValue(s, ref i);
			dictionary[key] = value;
			SkipWs(s, ref i);
			if (i < s.Length && s[i] == '}')
			{
				i++;
				return dictionary;
			}
			if (i >= s.Length || s[i] != ',')
			{
				break;
			}
			i++;
		}
		throw new FormatException("Expected ',' or '}'");
	}

	private static List<object> ReadArray(string s, ref int i)
	{
		List<object> list = new List<object>();
		i++;
		SkipWs(s, ref i);
		if (i < s.Length && s[i] == ']')
		{
			i++;
			return list;
		}
		while (true)
		{
			list.Add(ReadValue(s, ref i));
			SkipWs(s, ref i);
			if (i < s.Length && s[i] == ']')
			{
				i++;
				return list;
			}
			if (i >= s.Length || s[i] != ',')
			{
				break;
			}
			i++;
		}
		throw new FormatException("Expected ',' or ']'");
	}

	private static string ReadString(string s, ref int i)
	{
		i++;
		StringBuilder stringBuilder = new StringBuilder();
		while (i < s.Length)
		{
			char c = s[i++];
			switch (c)
			{
			case '"':
				return stringBuilder.ToString();
			case '\\':
			{
				if (i >= s.Length)
				{
					throw new FormatException("Unterminated escape");
				}
				char c2 = s[i++];
				switch (c2)
				{
				case '"':
				case '/':
				case '\\':
					stringBuilder.Append(c2);
					break;
				case 'b':
					stringBuilder.Append('\b');
					break;
				case 'f':
					stringBuilder.Append('\f');
					break;
				case 'n':
					stringBuilder.Append('\n');
					break;
				case 'r':
					stringBuilder.Append('\r');
					break;
				case 't':
					stringBuilder.Append('\t');
					break;
				case 'u':
				{
					if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
					{
						throw new FormatException("Invalid unicode escape");
					}
					stringBuilder.Append((char)result);
					i += 4;
					break;
				}
				default:
					throw new FormatException("Invalid escape sequence");
				}
				break;
			}
			default:
				stringBuilder.Append(c);
				break;
			}
		}
		throw new FormatException("Unterminated string");
	}

	private static object ReadNumber(string s, ref int i)
	{
		int num = i;
		if (s[i] == '-')
		{
			i++;
		}
		while (i < s.Length && s[i] >= '0' && s[i] <= '9')
		{
			i++;
		}
		bool flag = false;
		if (i < s.Length && s[i] == '.')
		{
			flag = true;
			i++;
			while (i < s.Length && s[i] >= '0' && s[i] <= '9')
			{
				i++;
			}
		}
		if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
		{
			flag = true;
			i++;
			if (i < s.Length && (s[i] == '+' || s[i] == '-'))
			{
				i++;
			}
			while (i < s.Length && s[i] >= '0' && s[i] <= '9')
			{
				i++;
			}
		}
		string s2 = s.Substring(num, i - num);
		if (!flag && long.TryParse(s2, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		if (double.TryParse(s2, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return result2;
		}
		throw new FormatException("Invalid number");
	}
}
