using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class ConflictMarkers
	{
		private const int MarkerLength = 7;

		private static readonly string[] Markers = { "<<<<<<<", "|||||||", "=======", ">>>>>>>" };

		public static IReadOnlyList<ConflictMarkerLine> Find(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var result = new List<ConflictMarkerLine>();
			int line = 1;
			int lineStart = 0;
			for (int i = 0; i <= text.Length; i++)
			{
				bool isEnd = i == text.Length;
				if (!isEnd && text[i] != '\n' && text[i] != '\r')
				{
					continue;
				}

				if (IsMarkerLine(text, lineStart, i))
				{
					result.Add(new ConflictMarkerLine(line, text.Substring(lineStart, MarkerLength)));
				}

				if (isEnd)
				{
					break;
				}

				if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
				{
					i++;
				}

				line++;
				lineStart = i + 1;
			}

			return result;
		}

		public static bool IsMarkerLine(string line)
		{
			if (line == null)
			{
				throw new ArgumentNullException(nameof(line));
			}

			return IsMarkerLine(line, 0, line.Length);
		}

		private static bool IsMarkerLine(string text, int start, int end)
		{
			int length = end - start;
			if (length < MarkerLength)
			{
				return false;
			}

			if (length > MarkerLength && text[start + MarkerLength] != ' ')
			{
				return false;
			}

			foreach (string marker in Markers)
			{
				if (string.CompareOrdinal(text, start, marker, 0, MarkerLength) == 0)
				{
					return true;
				}
			}

			return false;
		}
	}
}
