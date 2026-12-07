using System;

namespace LazyRedpaw.AID.Core
{
	internal static class LineEndings
	{
		public const string LF = "\n";
		public const string CRLF = "\r\n";
		public const string CR = "\r";

		public static string Normalize(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			if (text.IndexOf('\r') < 0)
			{
				return text;
			}

			return text.Replace(CRLF, LF).Replace(CR, LF);
		}

		public static bool AreEquivalent(string first, string second)
		{
			return string.Equals(Normalize(first), Normalize(second), StringComparison.Ordinal);
		}

		public static string Detect(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			int index = text.IndexOfAny(new[] { '\r', '\n' });
			if (index < 0 || text[index] == '\n')
			{
				return LF;
			}

			return index + 1 < text.Length && text[index + 1] == '\n' ? CRLF : CR;
		}

		public static string Convert(string text, string newLine)
		{
			if (newLine == null)
			{
				throw new ArgumentNullException(nameof(newLine));
			}

			if (newLine != LF && newLine != CRLF && newLine != CR)
			{
				throw new ArgumentException("Unknown line ending.", nameof(newLine));
			}

			string normalized = Normalize(text);
			return newLine == LF ? normalized : normalized.Replace(LF, newLine);
		}
	}
}
