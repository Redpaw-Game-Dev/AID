using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RewriteProblem
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string Message { get; }

		public RewriteProblem(string path, int line, int column, string message)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Line = line;
			Column = column;
			Message = message ?? throw new ArgumentNullException(nameof(message));
		}
	}
}
