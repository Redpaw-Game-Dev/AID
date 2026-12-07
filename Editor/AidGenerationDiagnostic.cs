using System;
using System.Collections.Generic;
using System.Globalization;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidGenerationDiagnostic
	{
		public GenerationDiagnostic Diagnostic { get; }
		public string AssetPath { get; }
		public int Line { get; }
		public int Column { get; }
		public string Key { get; }

		public AidGenerationDiagnostic(GenerationDiagnostic diagnostic, AidRegistryRecord record)
		{
			Diagnostic = diagnostic ?? throw new ArgumentNullException(nameof(diagnostic));
			string owner;
			if (record != null)
			{
				AssetPath = record.AssetPath;
				Line = FindLine(record, diagnostic.CategoryID);
				owner = record.AssetGuid;
			}
			else
			{
				AssetPath = diagnostic.FilePath;
				Line = diagnostic.Line;
				Column = diagnostic.Column;
				owner = diagnostic.FilePath;
			}

			Key = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}", owner, diagnostic.Severity,
				diagnostic.Code, diagnostic.CategoryID, diagnostic.Message);
		}

		public static IReadOnlyList<AidGenerationDiagnostic> Create(AidRegistrySnapshot snapshot,
			IEnumerable<GenerationDiagnostic> diagnostics)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			var records = new Dictionary<RegistryModel, AidRegistryRecord>();
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (record.ParseResult.IsValid)
				{
					records[record.ParseResult.Registry] = record;
				}
			}

			var result = new List<AidGenerationDiagnostic>();
			foreach (GenerationDiagnostic diagnostic in diagnostics)
			{
				AidRegistryRecord record = null;
				if (diagnostic.Registry != null)
				{
					records.TryGetValue(diagnostic.Registry, out record);
				}

				result.Add(new AidGenerationDiagnostic(diagnostic, record));
			}

			return result;
		}

		public string FormatMessage()
		{
			string location = AssetPath;
			if (Line > 0)
			{
				location += Column > 0
					? string.Format(CultureInfo.InvariantCulture, "({0},{1})", Line, Column)
					: string.Format(CultureInfo.InvariantCulture, "({0})", Line);
			}

			return string.Format(CultureInfo.InvariantCulture, "{0}: {1}: {2}", location, Diagnostic.Code,
				Diagnostic.Message);
		}

		private static int FindLine(AidRegistryRecord record, ulong categoryID)
		{
			return categoryID != 0 && record.ParseResult.IDLines.TryGetValue(categoryID, out int line) ? line : 0;
		}
	}
}
