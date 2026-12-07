using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupScan
	{
		private readonly Dictionary<CleanupKey, CleanupRemovableItem> _removable = new();
		private readonly Dictionary<CleanupKey, CleanupKeptItem> _kept = new();

		public IReadOnlyList<CleanupRemovableItem> Removable { get; }
		public IReadOnlyList<CleanupKeptItem> Kept { get; }
		public CleanupSearchScope SearchScope { get; }

		public IReadOnlyList<CleanupKey> RemovableKeys
		{
			get
			{
				var keys = new List<CleanupKey>(Removable.Count);
				foreach (CleanupRemovableItem item in Removable)
				{
					keys.Add(item.Item.Key);
				}

				return keys;
			}
		}

		public CleanupScan(IEnumerable<CleanupRemovableItem> removable, IEnumerable<CleanupKeptItem> kept,
			CleanupSearchScope searchScope)
		{
			Removable = ModelCollections.Copy(removable, nameof(removable));
			Kept = ModelCollections.Copy(kept, nameof(kept));
			SearchScope = searchScope ?? throw new ArgumentNullException(nameof(searchScope));
			foreach (CleanupRemovableItem item in Removable)
			{
				_removable[item.Item.Key] = item;
			}

			foreach (CleanupKeptItem item in Kept)
			{
				_kept[item.Item.Key] = item;
			}
		}

		public bool TryGetRemovable(CleanupKey key, out CleanupRemovableItem item)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}

			return _removable.TryGetValue(key, out item);
		}

		public bool TryGetKept(CleanupKey key, out CleanupKeptItem item)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}

			return _kept.TryGetValue(key, out item);
		}
	}
}
