using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class WindowDiagnostic
	{
		public DiagnosticSeverity Severity { get; }
		public WindowDiagnosticSource Source { get; }
		public string Path { get; }
		public int Line { get; }
		public int Column { get; }
		public string Code { get; }
		public string Message { get; }
		public string RegistryPath { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }
		public string SourceText { get; }
		public string LocationText { get; }
		public string SeverityText { get; }

		public WindowDiagnostic(DiagnosticSeverity severity, WindowDiagnosticSource source, string path, int line,
			int column, string code, string message, string registryPath, ulong categoryID, ulong entryID)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Code = code ?? throw new ArgumentNullException(nameof(code));
			Message = message ?? throw new ArgumentNullException(nameof(message));
			RegistryPath = registryPath ?? throw new ArgumentNullException(nameof(registryPath));
			Severity = severity;
			Source = source;
			Line = line;
			Column = column;
			CategoryID = categoryID;
			EntryID = entryID;
			SourceText = source.ToString();
			SeverityText = severity == DiagnosticSeverity.Error ? "Error" : "Warning";
			LocationText = FormatLocation(path, line, column);
		}

		public bool Concerns(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			return string.Equals(RegistryPath, assetPath, StringComparison.Ordinal)
				|| string.Equals(Path, assetPath, StringComparison.Ordinal);
		}

		private static string FormatLocation(string path, int line, int column)
		{
			if (line <= 0)
			{
				return path;
			}

			return column > 0
				? string.Format(CultureInfo.InvariantCulture, "{0}({1},{2})", path, line, column)
				: string.Format(CultureInfo.InvariantCulture, "{0}({1})", path, line);
		}
	}
}
