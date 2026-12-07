using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GenerationDiagnostic
	{
		public DiagnosticSeverity Severity { get; }
		public GenerationDiagnosticCode Code { get; }
		public string Message { get; }
		public RegistryModel Registry { get; }
		public ulong CategoryID { get; }
		public string FilePath { get; }
		public int Line { get; }
		public int Column { get; }

		public GenerationDiagnostic(DiagnosticSeverity severity, GenerationDiagnosticCode code, string message,
			RegistryModel registry, ulong categoryID, string filePath, int line, int column)
		{
			Message = message ?? throw new ArgumentNullException(nameof(message));
			FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
			if (registry == null && filePath.Length == 0)
			{
				var text = "A generation diagnostic refers to a registry, a file or both.";
				throw new ArgumentException(text, nameof(filePath));
			}

			Severity = severity;
			Code = code;
			Registry = registry;
			CategoryID = categoryID;
			Line = line;
			Column = column;
		}

		public static GenerationDiagnostic ForRegistry(DiagnosticSeverity severity, GenerationDiagnosticCode code,
			RegistryModel registry, ulong categoryID, string format, params object[] args)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			string message = string.Format(CultureInfo.InvariantCulture, format, args);
			return new GenerationDiagnostic(severity, code, message, registry, categoryID, string.Empty, 0, 0);
		}

		public static GenerationDiagnostic ForFile(DiagnosticSeverity severity, GenerationDiagnosticCode code,
			string filePath, int line, int column, string message)
		{
			if (filePath == null)
			{
				throw new ArgumentNullException(nameof(filePath));
			}

			return new GenerationDiagnostic(severity, code, message, null, 0, filePath, line, column);
		}

		public override string ToString()
		{
			return string.Format(CultureInfo.InvariantCulture, "{0} {1}: {2}", Severity, Code, Message);
		}
	}
}
