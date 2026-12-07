using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidGenerationDiagnosticLog
	{
		private readonly HashSet<string> _previousKeys = new(StringComparer.Ordinal);

		public IReadOnlyList<AidGenerationDiagnostic> Update(IReadOnlyList<AidGenerationDiagnostic> current,
			bool isFullReport)
		{
			if (current == null)
			{
				throw new ArgumentNullException(nameof(current));
			}

			var result = new List<AidGenerationDiagnostic>();
			var currentKeys = new HashSet<string>(StringComparer.Ordinal);
			foreach (AidGenerationDiagnostic diagnostic in current)
			{
				if (currentKeys.Add(diagnostic.Key) && (isFullReport || !_previousKeys.Contains(diagnostic.Key)))
				{
					result.Add(diagnostic);
				}
			}

			_previousKeys.Clear();
			_previousKeys.UnionWith(currentKeys);
			return result;
		}
	}
}
