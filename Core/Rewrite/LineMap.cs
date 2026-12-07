using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class LineMap
	{
		private readonly List<int> _lineStarts = new() { 0 };

		public LineMap(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			for (int i = 0; i < text.Length; i++)
			{
				char c = text[i];
				if (!CSharpLexer.IsLineBreak(c))
				{
					continue;
				}

				if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
				{
					i++;
				}

				_lineStarts.Add(i + 1);
			}
		}

		public int GetLine(int position)
		{
			int index = _lineStarts.BinarySearch(position);
			return index >= 0 ? index + 1 : ~index;
		}

		public int GetColumn(int position)
		{
			return position - _lineStarts[GetLine(position) - 1] + 1;
		}
	}
}
