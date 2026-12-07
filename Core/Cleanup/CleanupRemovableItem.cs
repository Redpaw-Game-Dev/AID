using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupRemovableItem
	{
		public CleanupItem Item { get; }
		public IReadOnlyList<CleanupReference> StringWarnings { get; }

		public CleanupRemovableItem(CleanupItem item, IEnumerable<CleanupReference> stringWarnings)
		{
			Item = item ?? throw new ArgumentNullException(nameof(item));
			StringWarnings = ModelCollections.Copy(stringWarnings, nameof(stringWarnings));
		}
	}
}
