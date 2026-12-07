using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidRegistryDiagnosticDiff
	{
		public static IReadOnlyList<AidRegistryDiagnostic> FindNew(IReadOnlyList<AidRegistryDiagnostic> previous,
			IReadOnlyList<AidRegistryDiagnostic> current)
		{
			if (previous == null)
			{
				throw new ArgumentNullException(nameof(previous));
			}

			if (current == null)
			{
				throw new ArgumentNullException(nameof(current));
			}

			var previousKeys = new HashSet<string>(StringComparer.Ordinal);
			foreach (AidRegistryDiagnostic diagnostic in previous)
			{
				previousKeys.Add(diagnostic.Key);
			}

			var result = new List<AidRegistryDiagnostic>();
			foreach (AidRegistryDiagnostic diagnostic in current)
			{
				if (!previousKeys.Contains(diagnostic.Key))
				{
					result.Add(diagnostic);
				}
			}

			return result;
		}
	}
}
