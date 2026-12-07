using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidBuildCheck
	{
		public static IReadOnlyList<string> FindProblems(AidRegistrySnapshot snapshot, IEnumerable<string> members)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (members == null)
			{
				throw new ArgumentNullException(nameof(members));
			}

			var memberGuids = new HashSet<string>(members, StringComparer.Ordinal);
			var problems = new List<string>();
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (!BlocksBuild(memberGuids, record, DiagnosticSeverity.Error))
				{
					continue;
				}

				foreach (AidFileDiagnostic diagnostic in record.ParseResult.Diagnostics)
				{
					problems.Add(AidImport.FormatDiagnostic(record.AssetPath, diagnostic));
				}

				foreach (AidRegistryDiagnostic diagnostic in snapshot.Diagnostics)
				{
					if (ReferenceEquals(diagnostic.Record, record)
						&& BlocksBuild(memberGuids, record, diagnostic.Diagnostic.Severity))
					{
						problems.Add(diagnostic.FormatMessage());
					}
				}
			}

			return problems;
		}

		public static bool BlocksBuild(ISet<string> memberGuids, AidRegistryRecord record,
			DiagnosticSeverity severity)
		{
			if (memberGuids == null)
			{
				throw new ArgumentNullException(nameof(memberGuids));
			}

			if (record == null)
			{
				throw new ArgumentNullException(nameof(record));
			}

			return severity == DiagnosticSeverity.Error && memberGuids.Contains(record.AssetGuid);
		}

		public static string FormatFailure(IReadOnlyList<string> problems)
		{
			if (problems == null)
			{
				throw new ArgumentNullException(nameof(problems));
			}

			var header = "AID: registries included in the build failed to parse (they would ship empty) or have "
				+ "errors. Fix them, or set \"includeInBuild\" to false in their .aid files.";
			return header + "\n" + string.Join("\n", problems);
		}
	}
}
