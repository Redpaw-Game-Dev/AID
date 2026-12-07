using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AidFileDiagnostic
	{
		public AidFileDiagnosticCode Code { get; }
		public string Message { get; }
		public int Line { get; }
		public int Column { get; }

		public AidFileDiagnostic(AidFileDiagnosticCode code, string message, int line, int column)
		{
			Code = code;
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Line = line;
			Column = column;
		}

		public override string ToString()
		{
			return string.Format(CultureInfo.InvariantCulture, "({0},{1}) {2}: {3}", Line, Column, Code, Message);
		}
	}
}
