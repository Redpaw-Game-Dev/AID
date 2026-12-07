using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidGenerationReport
	{
		public IReadOnlyList<AidGenerationDiagnostic> Diagnostics { get; }
		public IReadOnlyList<string> Orphans { get; }
		public bool AreOrphansDetermined { get; }

		public AidGenerationReport(IEnumerable<AidGenerationDiagnostic> diagnostics, IEnumerable<string> orphans,
			bool areOrphansDetermined)
		{
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
			Orphans = ModelCollections.Copy(orphans, nameof(orphans));
			AreOrphansDetermined = areOrphansDetermined;
		}

		public static AidGenerationReport Create(AidRegistrySnapshot snapshot, CodeGenerationPlan plan,
			bool hasUnparsedRegistries)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			return new AidGenerationReport(AidGenerationDiagnostic.Create(snapshot, plan.Diagnostics), plan.Orphans,
				!hasUnparsedRegistries);
		}
	}
}
