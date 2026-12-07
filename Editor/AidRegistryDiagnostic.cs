using System;
using System.Collections.Generic;
using System.Globalization;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistryDiagnostic
	{
		public AidRegistryRecord Record { get; }
		public Diagnostic Diagnostic { get; }
		public int Line { get; }
		public string Key { get; }

		public AidRegistryDiagnostic(AidRegistryRecord record, Diagnostic diagnostic)
		{
			Record = record ?? throw new ArgumentNullException(nameof(record));
			Diagnostic = diagnostic ?? throw new ArgumentNullException(nameof(diagnostic));
			Line = FindLine(record, diagnostic);
			Key = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}", record.AssetGuid,
				diagnostic.Severity, diagnostic.Code, diagnostic.CategoryID, diagnostic.EntryID, diagnostic.Message);
		}

		public string FormatMessage()
		{
			if (Line > 0)
			{
				return string.Format(CultureInfo.InvariantCulture, "{0}({1}): {2}: {3}", Record.AssetPath, Line,
					Diagnostic.Code, Diagnostic.Message);
			}

			return string.Format(CultureInfo.InvariantCulture, "{0}: {1}: {2}", Record.AssetPath, Diagnostic.Code,
				Diagnostic.Message);
		}

		private static int FindLine(AidRegistryRecord record, Diagnostic diagnostic)
		{
			IReadOnlyDictionary<ulong, int> idLines = record.ParseResult.IDLines;
			if (diagnostic.EntryID != 0 && idLines.TryGetValue(diagnostic.EntryID, out int entryLine))
			{
				return entryLine;
			}

			if (diagnostic.CategoryID != 0 && idLines.TryGetValue(diagnostic.CategoryID, out int categoryLine))
			{
				return categoryLine;
			}

			return 0;
		}
	}
}
