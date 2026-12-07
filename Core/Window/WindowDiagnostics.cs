using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class WindowDiagnostics
	{
		public static IReadOnlyList<WindowDiagnostic> Sort(IEnumerable<WindowDiagnostic> diagnostics)
		{
			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			return ModelCollections.Copy(diagnostics, nameof(diagnostics))
				.OrderBy(d => d.Severity == DiagnosticSeverity.Error ? 0 : 1)
				.ThenBy(d => d.Path, StringComparer.Ordinal)
				.ThenBy(d => d.Line)
				.ThenBy(d => d.Column)
				.ThenBy(d => d.Source)
				.ThenBy(d => d.Code, StringComparer.Ordinal)
				.ToList();
		}

		public static IReadOnlyList<WindowDiagnostic> Filter(IReadOnlyList<WindowDiagnostic> diagnostics,
			bool showErrors, bool showWarnings, string query)
		{
			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			if (query == null)
			{
				throw new ArgumentNullException(nameof(query));
			}

			string trimmed = query.Trim();
			var result = new List<WindowDiagnostic>();
			foreach (WindowDiagnostic diagnostic in diagnostics)
			{
				bool isError = diagnostic.Severity == DiagnosticSeverity.Error;
				if ((isError ? showErrors : showWarnings) && Matches(diagnostic, trimmed))
				{
					result.Add(diagnostic);
				}
			}

			return result;
		}

		public static int Count(IReadOnlyList<WindowDiagnostic> diagnostics, DiagnosticSeverity severity)
		{
			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			int count = 0;
			foreach (WindowDiagnostic diagnostic in diagnostics)
			{
				if (diagnostic.Severity == severity)
				{
					count++;
				}
			}

			return count;
		}

		public static IReadOnlyList<WindowDiagnostic> For(IReadOnlyList<WindowDiagnostic> diagnostics,
			string assetPath)
		{
			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			return diagnostics.Where(d => d.Concerns(assetPath)).ToList();
		}

		private static bool Matches(WindowDiagnostic diagnostic, string query)
		{
			return query.Length == 0 || Contains(diagnostic.Message, query) || Contains(diagnostic.Code, query)
				|| Contains(diagnostic.LocationText, query) || Contains(diagnostic.SourceText, query);
		}

		private static bool Contains(string text, string query)
		{
			return text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}
}
