using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCleanupPreview
	{
		public static readonly AidCleanupPreview Canceled = new(true, CleanupScope.Project,
			Array.Empty<CleanupRemovableItem>(), Array.Empty<CleanupKeptItem>());

		public bool IsCanceled { get; }
		public CleanupScope Scope { get; }
		public IReadOnlyList<CleanupRemovableItem> Removable { get; }
		public IReadOnlyList<CleanupKeptItem> Kept { get; }

		private AidCleanupPreview(bool isCanceled, CleanupScope scope, IEnumerable<CleanupRemovableItem> removable,
			IEnumerable<CleanupKeptItem> kept)
		{
			IsCanceled = isCanceled;
			Scope = scope ?? throw new ArgumentNullException(nameof(scope));
			Removable = ModelCollections.Copy(removable, nameof(removable));
			Kept = ModelCollections.Copy(kept, nameof(kept));
		}

		public static AidCleanupPreview Scanned(CleanupScope scope, IEnumerable<CleanupRemovableItem> removable,
			IEnumerable<CleanupKeptItem> kept)
		{
			return new AidCleanupPreview(false, scope, removable, kept);
		}
	}
}
