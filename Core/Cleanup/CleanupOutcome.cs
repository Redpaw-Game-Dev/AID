using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupOutcome
	{
		public RegistryOperationOutcome Outcome { get; }
		public IReadOnlyList<CleanupItem> Removed { get; }
		public IReadOnlyList<CleanupKeptItem> Kept { get; }
		public IReadOnlyList<CleanupKey> Missing { get; }

		public bool IsAccepted
		{
			get { return Outcome.IsAccepted; }
		}

		public CleanupOutcome(RegistryOperationOutcome outcome, IEnumerable<CleanupItem> removed,
			IEnumerable<CleanupKeptItem> kept, IEnumerable<CleanupKey> missing)
		{
			Outcome = outcome ?? throw new ArgumentNullException(nameof(outcome));
			Removed = ModelCollections.Copy(removed, nameof(removed));
			Kept = ModelCollections.Copy(kept, nameof(kept));
			Missing = ModelCollections.Copy(missing, nameof(missing));
		}
	}
}
