using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RenamedPartialPart
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string OldFullName { get; }
		public string NewFullName { get; }

		public RenamedPartialPart(string path, int line, int column, string oldFullName, string newFullName)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Line = line;
			Column = column;
			OldFullName = oldFullName ?? throw new ArgumentNullException(nameof(oldFullName));
			NewFullName = newFullName ?? throw new ArgumentNullException(nameof(newFullName));
		}
	}
}
