using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class IdentityIndex
	{
		public static readonly IdentityIndex Empty = new(new Dictionary<ulong, IdentityRecord>(),
			Array.Empty<IdentityRecord>(), new Dictionary<ulong, IReadOnlyList<IdentityRecord>>(), 0);

		private readonly Dictionary<ulong, IdentityRecord> _records;
		private readonly Dictionary<ulong, IReadOnlyList<IdentityRecord>> _entriesByCategory;

		public IReadOnlyList<IdentityRecord> Categories { get; }
		public int UnparsedRegistryCount { get; }

		public int Count
		{
			get { return _records.Count; }
		}

		private IdentityIndex(Dictionary<ulong, IdentityRecord> records, IReadOnlyList<IdentityRecord> categories,
			Dictionary<ulong, IReadOnlyList<IdentityRecord>> entriesByCategory, int unparsedRegistryCount)
		{
			_records = records;
			Categories = categories;
			_entriesByCategory = entriesByCategory;
			UnparsedRegistryCount = unparsedRegistryCount;
		}

		public static IdentityIndex Build(IEnumerable<RegistryModel> registries, int unparsedRegistryCount)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (unparsedRegistryCount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(unparsedRegistryCount));
			}

			var collector = new Collector();
			foreach (RegistryModel registry in registries)
			{
				if (registry == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(registries));
				}

				collector.Add(registry);
			}

			return collector.Build(unparsedRegistryCount);
		}

		public bool TryGet(ulong id, out IdentityRecord record)
		{
			return _records.TryGetValue(id, out record);
		}

		public IReadOnlyList<IdentityRecord> GetEntries(ulong categoryID)
		{
			return _entriesByCategory.TryGetValue(categoryID, out IReadOnlyList<IdentityRecord> entries)
				? entries
				: Array.Empty<IdentityRecord>();
		}

		public bool TryGetLiveCategory(ulong categoryID, out IdentityRecord category)
		{
			if (_records.TryGetValue(categoryID, out category) && category.Kind == IdentityKind.Category)
			{
				return true;
			}

			category = null;
			return false;
		}

		public string GetCategoryName(ulong categoryID)
		{
			if (_records.TryGetValue(categoryID, out IdentityRecord record))
			{
				if (record.Kind == IdentityKind.Category)
				{
					return record.Label;
				}

				if (record.Kind == IdentityKind.DeletedCategory && record.Name.Length > 0)
				{
					return record.Name;
				}
			}

			return "category " + categoryID.ToString(CultureInfo.InvariantCulture);
		}

		private sealed class Collector
		{
			private readonly Dictionary<ulong, Draft> _drafts = new();
			private readonly List<Draft> _order = new();

			public void Add(RegistryModel registry)
			{
				foreach (CategoryModel category in registry.Categories)
				{
					if (category.IsDeleted)
					{
						continue;
					}

					if (!category.IsExtension)
					{
						Add(new Draft(category.ID, IdentityKind.Category, category.ClassName, category.Namespace,
							category.ID, string.Empty));
					}

					foreach (EntryModel entry in category.Entries)
					{
						Add(new Draft(entry.ID, IdentityKind.Entry, entry.Alias, string.Empty, category.ID,
							category.ClassName));
					}
				}

				foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
				{
					Add(new Draft(tombstone.ID, IdentityKind.DeletedEntry, tombstone.Alias, string.Empty,
						tombstone.CategoryID, string.Empty));
				}

				foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
				{
					Add(new Draft(tombstone.ID, IdentityKind.DeletedCategory, tombstone.ClassName, tombstone.Namespace,
						tombstone.ID, string.Empty));
				}
			}

			public IdentityIndex Build(int unparsedRegistryCount)
			{
				var categoryDrafts = new List<Draft>();
				var entryDrafts = new Dictionary<ulong, List<Draft>>();
				var entryCategoryOrder = new List<ulong>();
				foreach (Draft draft in _order)
				{
					if (draft.Kind == IdentityKind.Category)
					{
						categoryDrafts.Add(draft);
					}
					else if (draft.Kind == IdentityKind.Entry)
					{
						if (!entryDrafts.TryGetValue(draft.CategoryID, out List<Draft> entries))
						{
							entries = new List<Draft>();
							entryDrafts.Add(draft.CategoryID, entries);
							entryCategoryOrder.Add(draft.CategoryID);
						}

						entries.Add(draft);
					}
				}

				AssignCategoryLabels(categoryDrafts);
				foreach (ulong categoryID in entryCategoryOrder)
				{
					AssignEntryLabels(entryDrafts[categoryID]);
				}

				var records = new Dictionary<ulong, IdentityRecord>(_order.Count);
				foreach (Draft draft in _order)
				{
					if (draft.Kind != IdentityKind.Entry && draft.Kind != IdentityKind.DeletedEntry)
					{
						records.Add(draft.ID, draft.ToRecord(string.Empty));
					}
				}

				foreach (Draft draft in _order)
				{
					if (draft.Kind == IdentityKind.Entry)
					{
						records.Add(draft.ID, draft.ToRecord(EntryGroupLabel(draft, records)));
					}
					else if (draft.Kind == IdentityKind.DeletedEntry)
					{
						records.Add(draft.ID, draft.ToRecord(DeletedEntryClassName(draft, records)));
					}
				}

				var categories = new List<IdentityRecord>(categoryDrafts.Count);
				foreach (Draft draft in categoryDrafts)
				{
					categories.Add(records[draft.ID]);
				}

				var entriesByCategory = new Dictionary<ulong, IReadOnlyList<IdentityRecord>>(entryDrafts.Count);
				foreach (ulong categoryID in entryCategoryOrder)
				{
					var entries = new List<IdentityRecord>(entryDrafts[categoryID].Count);
					foreach (Draft draft in entryDrafts[categoryID])
					{
						entries.Add(records[draft.ID]);
					}

					entriesByCategory.Add(categoryID, new ReadOnlyCollection<IdentityRecord>(entries));
				}

				return new IdentityIndex(records, new ReadOnlyCollection<IdentityRecord>(categories),
					entriesByCategory, unparsedRegistryCount);
			}

			private void Add(Draft draft)
			{
				if (_drafts.ContainsKey(draft.ID))
				{
					return;
				}

				_drafts.Add(draft.ID, draft);
				_order.Add(draft);
			}

			private static void AssignCategoryLabels(List<Draft> categories)
			{
				var namespaces = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
				foreach (Draft category in categories)
				{
					if (!namespaces.TryGetValue(category.Name, out HashSet<string> names))
					{
						names = new HashSet<string>(StringComparer.Ordinal);
						namespaces.Add(category.Name, names);
					}

					names.Add(category.Namespace);
				}

				foreach (Draft category in categories)
				{
					bool isQualified = namespaces[category.Name].Count > 1 && category.Namespace.Length > 0;
					category.Label = isQualified ? category.Namespace + "." + category.Name : category.Name;
				}

				AppendIDsToEqualLabels(categories);
			}

			private static void AssignEntryLabels(List<Draft> entries)
			{
				var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
				foreach (Draft entry in entries)
				{
					counts[entry.Name] = counts.TryGetValue(entry.Name, out int count) ? count + 1 : 1;
				}

				foreach (Draft entry in entries)
				{
					entry.Label = counts[entry.Name] > 1 ? entry.ContributingClass + "." + entry.Name : entry.Name;
				}

				AppendIDsToEqualLabels(entries);
			}

			private static void AppendIDsToEqualLabels(List<Draft> drafts)
			{
				var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
				foreach (Draft draft in drafts)
				{
					counts[draft.Label] = counts.TryGetValue(draft.Label, out int count) ? count + 1 : 1;
				}

				foreach (Draft draft in drafts)
				{
					if (counts[draft.Label] > 1)
					{
						draft.Label = draft.Label + " (" + draft.ID.ToString(CultureInfo.InvariantCulture) + ")";
					}
				}
			}

			private static string EntryGroupLabel(Draft entry, Dictionary<ulong, IdentityRecord> records)
			{
				if (records.TryGetValue(entry.CategoryID, out IdentityRecord category))
				{
					if (category.Kind == IdentityKind.Category)
					{
						return category.Label;
					}

					if (category.Kind == IdentityKind.DeletedCategory && category.Name.Length > 0)
					{
						return category.Name;
					}
				}

				return entry.ContributingClass;
			}

			private static string DeletedEntryClassName(Draft entry, Dictionary<ulong, IdentityRecord> records)
			{
				if (records.TryGetValue(entry.CategoryID, out IdentityRecord category)
					&& (category.Kind == IdentityKind.Category || category.Kind == IdentityKind.DeletedCategory))
				{
					return category.Name;
				}

				return string.Empty;
			}
		}

		private sealed class Draft
		{
			public ulong ID { get; }
			public IdentityKind Kind { get; }
			public string Name { get; }
			public string Namespace { get; }
			public ulong CategoryID { get; }
			public string ContributingClass { get; }
			public string Label { get; set; } = string.Empty;

			public Draft(ulong id, IdentityKind kind, string name, string namespaceName, ulong categoryID,
				string contributingClass)
			{
				ID = id;
				Kind = kind;
				Name = name;
				Namespace = namespaceName;
				CategoryID = categoryID;
				ContributingClass = contributingClass;
			}

			public IdentityRecord ToRecord(string groupLabel)
			{
				return new IdentityRecord(ID, Kind, Name, Namespace, CategoryID, ContributingClass, Label, groupLabel);
			}
		}
	}
}
