using System;
using System.Globalization;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class StringLiteralDecoder
	{
		public static string Decode(string source, StringLiteralText literal)
		{
			if (source == null)
			{
				throw new ArgumentNullException(nameof(source));
			}

			if (literal == null)
			{
				throw new ArgumentNullException(nameof(literal));
			}

			var builder = new StringBuilder(literal.End - literal.Start);
			int i = literal.Start;
			while (i < literal.End)
			{
				char c = source[i];
				bool hasNext = i + 1 < literal.End;
				if (literal.IsInterpolated && (c == '{' || c == '}') && hasNext && source[i + 1] == c)
				{
					builder.Append(c);
					i += 2;
				}
				else if (literal.IsVerbatim && c == '"' && hasNext && source[i + 1] == '"')
				{
					builder.Append(c);
					i += 2;
				}
				else if (!literal.IsVerbatim && c == '\\' && hasNext)
				{
					i = AppendEscape(builder, source, i, literal.End);
				}
				else
				{
					builder.Append(c);
					i++;
				}
			}

			return builder.ToString();
		}

		public static bool ContainsWord(string text, string word)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			if (word == null)
			{
				throw new ArgumentNullException(nameof(word));
			}

			if (word.Length == 0)
			{
				return false;
			}

			int index = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
			while (index >= 0)
			{
				int end = index + word.Length;
				bool isStart = index == 0 || !IsWordCharacter(text[index - 1]);
				bool isEnd = end >= text.Length || !IsWordCharacter(text[end]);
				if (isStart && isEnd)
				{
					return true;
				}

				index = text.IndexOf(word, index + 1, StringComparison.OrdinalIgnoreCase);
			}

			return false;
		}

		private static int AppendEscape(StringBuilder builder, string source, int start, int end)
		{
			char marker = source[start + 1];
			switch (marker)
			{
				case 'x':
					return AppendHex(builder, source, start, end, 1, 4);
				case 'u':
					return AppendHex(builder, source, start, end, 4, 4);
				case 'U':
					return AppendHex(builder, source, start, end, 8, 8);
				default:
					builder.Append(SimpleEscape(marker));
					return start + 2;
			}
		}

		private static int AppendHex(StringBuilder builder, string source, int start, int end, int minDigits,
			int maxDigits)
		{
			int digitStart = start + 2;
			int count = 0;
			while (count < maxDigits && digitStart + count < end && IsHexDigit(source[digitStart + count]))
			{
				count++;
			}

			if (count < minDigits)
			{
				builder.Append(source[start + 1]);
				return start + 2;
			}

			int value = int.Parse(source.Substring(digitStart, count), NumberStyles.AllowHexSpecifier,
				CultureInfo.InvariantCulture);
			bool isScalar = value >= 0 && value <= 0x10FFFF && (value < 0xD800 || value > 0xDFFF);
			builder.Append(isScalar ? char.ConvertFromUtf32(value) : "?");
			return digitStart + count;
		}

		private static char SimpleEscape(char marker)
		{
			switch (marker)
			{
				case '0':
					return '\0';
				case 'a':
					return '\a';
				case 'b':
					return '\b';
				case 'f':
					return '\f';
				case 'n':
					return '\n';
				case 'r':
					return '\r';
				case 't':
					return '\t';
				case 'v':
					return '\v';
				default:
					return marker;
			}
		}

		private static bool IsHexDigit(char c)
		{
			return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
		}

		private static bool IsWordCharacter(char c)
		{
			return char.IsLetterOrDigit(c) || c == '_';
		}
	}
}
