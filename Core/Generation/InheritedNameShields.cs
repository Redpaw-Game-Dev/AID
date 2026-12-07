using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class InheritedNameShields
	{
		public static readonly InheritedNameShields None = new(Array.Empty<EntryTombstoneModel>(),
			new Dictionary<ulong, List<string>>());

		private readonly Dictionary<ulong, List<string>> _liveOwnerNames;

		public IReadOnlyList<EntryTombstoneModel> DeletedEntries { get; }
		public IReadOnlyList<KeyValuePair<ulong, string>> Names { get; }

		private InheritedNameShields(IReadOnlyList<EntryTombstoneModel> deletedEntries,
			Dictionary<ulong, List<string>> liveOwnerNames)
		{
			DeletedEntries = deletedEntries;
			_liveOwnerNames = liveOwnerNames;
			Names = deletedEntries
				.Select(t => new KeyValuePair<ulong, string>(t.ID, t.Alias))
				.Concat(liveOwnerNames.SelectMany(o => o.Value.Select(n => new KeyValuePair<ulong, string>(o.Key, n))))
				.OrderBy(n => n.Key)
				.ThenBy(n => n.Value, StringComparer.Ordinal)
				.ToList();
		}

		public static InheritedNameShields For(ValidationContext context, RegistryModel registry,
			CategoryModel category)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (category == null)
			{
				throw new ArgumentNullException(nameof(category));
			}

			if (!registry.Settings.IsCodeGenerationEnabled || !category.IsExtension || category.IsDeleted
				|| context.IsPartialExtension(category))
			{
				return None;
			}

			return Collect(registry, category, BaseClassConstants.Collect(context, category.ID),
				BaseClassConstants.CollectLiveAliases(context, category.ID));
		}

		public static InheritedNameShields Collect(RegistryModel registry, CategoryModel category,
			IReadOnlyCollection<string> baseConstantNames, IReadOnlyCollection<string> liveBaseAliases)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (category == null)
			{
				throw new ArgumentNullException(nameof(category));
			}

			if (baseConstantNames == null)
			{
				throw new ArgumentNullException(nameof(baseConstantNames));
			}

			if (liveBaseAliases == null)
			{
				throw new ArgumentNullException(nameof(liveBaseAliases));
			}

			if (baseConstantNames.Count == 0)
			{
				return None;
			}

			var inherited = new HashSet<string>(baseConstantNames, StringComparer.Ordinal);
			var liveBase = new HashSet<string>(liveBaseAliases, StringComparer.Ordinal);
			HashSet<string> declared = DeclaredNames(registry, category);
			var liveIDs = new HashSet<ulong>(category.Entries.Select(e => e.ID));
			var deletedIDs = new HashSet<ulong>(registry.EntryTombstones
				.Where(t => t.CategoryID == category.ID)
				.Select(t => t.ID));
			var deletedEntries = new List<EntryTombstoneModel>();
			var liveOwnerNames = new Dictionary<ulong, List<string>>();
			foreach (KeyValuePair<ulong, string> reservation in Reservations(registry, category.ID))
			{
				string name = reservation.Value;
				bool isLiveOwner = liveIDs.Contains(reservation.Key);
				bool isShielded = isLiveOwner ? !liveBase.Contains(name) : deletedIDs.Contains(reservation.Key);
				if (!isShielded || !inherited.Contains(name) || !declared.Add(name))
				{
					continue;
				}

				if (isLiveOwner)
				{
					AddLiveOwnerName(liveOwnerNames, reservation.Key, name);
				}
				else
				{
					deletedEntries.Add(new EntryTombstoneModel(reservation.Key, category.ID, name, true, true));
				}
			}

			if (deletedEntries.Count == 0 && liveOwnerNames.Count == 0)
			{
				return None;
			}

			return new InheritedNameShields(deletedEntries, liveOwnerNames);
		}

		public bool Contains(string name, out ulong ownerID)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			foreach (KeyValuePair<ulong, string> shield in Names)
			{
				if (string.Equals(shield.Value, name, StringComparison.Ordinal))
				{
					ownerID = shield.Key;
					return true;
				}
			}

			ownerID = 0;
			return false;
		}

		public IReadOnlyList<string> NamesOf(ulong entryID)
		{
			return _liveOwnerNames.TryGetValue(entryID, out List<string> names)
				? names
				: (IReadOnlyList<string>)Array.Empty<string>();
		}

		public IReadOnlyList<EntryModel> ApplyTo(IReadOnlyList<EntryModel> entries)
		{
			if (entries == null)
			{
				throw new ArgumentNullException(nameof(entries));
			}

			if (_liveOwnerNames.Count == 0)
			{
				return entries;
			}

			var result = new List<EntryModel>(entries.Count);
			foreach (EntryModel entry in entries)
			{
				IReadOnlyList<string> names = NamesOf(entry.ID);
				result.Add(names.Count == 0
					? entry
					: new EntryModel(entry.ID, entry.Alias, entry.ObsoleteAliases.Concat(names)));
			}

			return result;
		}

		private static void AddLiveOwnerName(Dictionary<ulong, List<string>> liveOwnerNames, ulong ownerID,
			string name)
		{
			if (!liveOwnerNames.TryGetValue(ownerID, out List<string> names))
			{
				names = new List<string>();
				liveOwnerNames.Add(ownerID, names);
			}

			names.Add(name);
		}

		private static HashSet<string> DeclaredNames(RegistryModel registry, CategoryModel category)
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (EntryModel entry in category.Entries)
			{
				names.Add(entry.Alias);
				names.UnionWith(entry.ObsoleteAliases);
			}

			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.HasObsoleteConstant && tombstone.CategoryID == category.ID)
				{
					names.Add(tombstone.Alias);
				}
			}

			return names;
		}

		private static IEnumerable<KeyValuePair<ulong, string>> Reservations(RegistryModel registry, ulong categoryID)
		{
			var reservations = new List<KeyValuePair<ulong, string>>();
			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.CategoryID == categoryID && tombstone.IsAliasReserved && !tombstone.HasObsoleteConstant
					&& tombstone.Alias.Length > 0)
				{
					reservations.Add(new KeyValuePair<ulong, string>(tombstone.ID, tombstone.Alias));
				}
			}

			foreach (ReservedAliasModel reserved in registry.ReservedAliases)
			{
				if (reserved.CategoryID == categoryID && reserved.Alias.Length > 0)
				{
					reservations.Add(new KeyValuePair<ulong, string>(reserved.EntryID, reserved.Alias));
				}
			}

			return reservations
				.OrderBy(r => r.Key)
				.ThenBy(r => r.Value, StringComparer.Ordinal);
		}
	}
}
