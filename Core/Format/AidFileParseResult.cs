using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AidFileParseResult
	{
		public RegistryModel Registry { get; }
		public IReadOnlyList<AidFileDiagnostic> Diagnostics { get; }
		public IReadOnlyDictionary<ulong, int> IDLines { get; }

		public bool IsValid
		{
			get { return Registry != null; }
		}

		public AidFileParseResult(RegistryModel registry, IEnumerable<AidFileDiagnostic> diagnostics,
			IReadOnlyDictionary<ulong, int> idLines)
		{
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
			if ((registry == null) == (Diagnostics.Count == 0))
			{
				var message = "A parse result holds either a registry or diagnostics.";
				throw new ArgumentException(message, nameof(registry));
			}

			if (idLines == null)
			{
				throw new ArgumentNullException(nameof(idLines));
			}

			if (registry == null && idLines.Count > 0)
			{
				var message = "An invalid parse result has no ID lines.";
				throw new ArgumentException(message, nameof(idLines));
			}

			Registry = registry;
			IDLines = new ReadOnlyDictionary<ulong, int>(Copy(idLines));
		}

		private static Dictionary<ulong, int> Copy(IReadOnlyDictionary<ulong, int> idLines)
		{
			var copy = new Dictionary<ulong, int>(idLines.Count);
			foreach (KeyValuePair<ulong, int> pair in idLines)
			{
				copy.Add(pair.Key, pair.Value);
			}

			return copy;
		}
	}
}
