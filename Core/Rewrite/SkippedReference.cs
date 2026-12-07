using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class SkippedReference
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string Text { get; }
		public string Reason { get; }

		public SkippedReference(string path, int line, int column, string text, string reason)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Line = line;
			Column = column;
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Reason = reason ?? throw new ArgumentNullException(nameof(reason));
		}
	}
}
