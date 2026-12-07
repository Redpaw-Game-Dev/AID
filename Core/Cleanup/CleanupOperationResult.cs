using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupOperationResult
	{
		public RegistryOperationResult Result { get; }
		public IReadOnlyList<CleanupItem> Removed { get; }
		public IReadOnlyList<CleanupKeptItem> Kept { get; }
		public IReadOnlyList<CleanupKey> Missing { get; }

		public CleanupOperationResult(RegistryOperationResult result, IEnumerable<CleanupItem> removed,
			IEnumerable<CleanupKeptItem> kept, IEnumerable<CleanupKey> missing)
		{
			Result = result ?? throw new ArgumentNullException(nameof(result));
			Removed = ModelCollections.Copy(removed, nameof(removed));
			Kept = ModelCollections.Copy(kept, nameof(kept));
			Missing = ModelCollections.Copy(missing, nameof(missing));
		}
	}
}
