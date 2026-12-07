using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCleanupResult
	{
		public AidOperationResult Operation { get; }
		public IReadOnlyList<CleanupRemovableItem> Removed { get; }
		public IReadOnlyList<CleanupKeptItem> Kept { get; }
		public IReadOnlyList<CleanupKey> Missing { get; }

		public bool IsApplied
		{
			get { return Operation.IsApplied; }
		}

		public bool HasOutcome
		{
			get { return Operation.IsAccepted || Operation.Refusal == OperationRefusal.NothingToCleanUp; }
		}

		public string Status
		{
			get { return HasOutcome ? OperationTexts.CleanedUp(Removed.Count, Kept, Missing) : Operation.Message; }
		}

		private AidCleanupResult(AidOperationResult operation, IEnumerable<CleanupRemovableItem> removed,
			IEnumerable<CleanupKeptItem> kept, IEnumerable<CleanupKey> missing)
		{
			Operation = operation ?? throw new ArgumentNullException(nameof(operation));
			Removed = ModelCollections.Copy(removed, nameof(removed));
			Kept = ModelCollections.Copy(kept, nameof(kept));
			Missing = ModelCollections.Copy(missing, nameof(missing));
		}

		public static AidCleanupResult Refused(AidOperationResult operation)
		{
			return new AidCleanupResult(operation, Array.Empty<CleanupRemovableItem>(), Array.Empty<CleanupKeptItem>(),
				Array.Empty<CleanupKey>());
		}

		public static AidCleanupResult Completed(AidOperationResult operation,
			IEnumerable<CleanupRemovableItem> removed, IEnumerable<CleanupKeptItem> kept,
			IEnumerable<CleanupKey> missing)
		{
			return new AidCleanupResult(operation, removed, kept, missing);
		}
	}
}
