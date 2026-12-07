using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupReference
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string Text { get; }

		public string Location
		{
			get { return string.Format(CultureInfo.InvariantCulture, "{0}({1},{2})", Path, Line, Column); }
		}

		public CleanupReference(string path, int line, int column, string text)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Line = line;
			Column = column;
		}
	}
}
