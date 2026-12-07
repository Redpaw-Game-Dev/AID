using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class JsonReadError
	{
		public string Message { get; }
		public int Line { get; }
		public int Column { get; }

		public JsonReadError(string message, int line, int column)
		{
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Line = line;
			Column = column;
		}
	}
}
