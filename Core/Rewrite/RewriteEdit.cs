using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RewriteEdit
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string OldText { get; }
		public string NewText { get; }

		public RewriteEdit(string path, int line, int column, string oldText, string newText)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Line = line;
			Column = column;
			OldText = oldText ?? throw new ArgumentNullException(nameof(oldText));
			NewText = newText ?? throw new ArgumentNullException(nameof(newText));
		}
	}
}
