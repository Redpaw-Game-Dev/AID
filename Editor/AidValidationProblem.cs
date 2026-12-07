using System;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidValidationProblem
	{
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public DiagnosticSeverity Severity { get; }
		public AidValidationSource Source { get; }
		public string Code { get; }
		public string Message { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }
		public bool BlocksBuild { get; }

		public AidValidationProblem(string path, int line, int column, DiagnosticSeverity severity,
			AidValidationSource source, string code, string message, ulong categoryID, ulong entryID, bool blocksBuild)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Code = code ?? throw new ArgumentNullException(nameof(code));
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Line = line;
			Column = column;
			Severity = severity;
			Source = source;
			CategoryID = categoryID;
			EntryID = entryID;
			BlocksBuild = blocksBuild;
		}

		public static int Compare(AidValidationProblem left, AidValidationProblem right)
		{
			if (left == null)
			{
				throw new ArgumentNullException(nameof(left));
			}

			if (right == null)
			{
				throw new ArgumentNullException(nameof(right));
			}

			int result = string.CompareOrdinal(left.Path, right.Path);
			if (result == 0)
			{
				result = left.Line.CompareTo(right.Line);
			}

			if (result == 0)
			{
				result = left.Column.CompareTo(right.Column);
			}

			if (result == 0)
			{
				result = left.Source.CompareTo(right.Source);
			}

			if (result == 0)
			{
				result = right.Severity.CompareTo(left.Severity);
			}

			if (result == 0)
			{
				result = string.CompareOrdinal(left.Code, right.Code);
			}

			return result != 0 ? result : string.CompareOrdinal(left.Message, right.Message);
		}
	}
}
