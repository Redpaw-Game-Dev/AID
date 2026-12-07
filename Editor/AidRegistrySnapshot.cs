using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistrySnapshot
	{
		public static readonly AidRegistrySnapshot Empty = new(Array.Empty<AidRegistryRecord>(),
			Array.Empty<AidRegistryDiagnostic>());

		public IReadOnlyList<AidRegistryRecord> Records { get; }
		public IReadOnlyList<AidRegistryDiagnostic> Diagnostics { get; }

		public AidRegistrySnapshot(IEnumerable<AidRegistryRecord> records,
			IEnumerable<AidRegistryDiagnostic> diagnostics)
		{
			Records = ModelCollections.Copy(records, nameof(records));
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
		}
	}
}
