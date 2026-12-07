using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataSnapshot
	{
		private const ulong AmbiguousID = 0;

		private static readonly IReadOnlyList<Aid> NoEntries = Array.AsReadOnly(Array.Empty<Aid>());

		public static readonly AidMetadataSnapshot Empty = new(Array.Empty<AidRegistry>(),
			new Dictionary<ulong, AidMetadataEntry>(), new Dictionary<ulong, AidMetadataCategory>(),
			new Dictionary<ulong, IReadOnlyList<Aid>>(), new Dictionary<AidAliasKey, ulong>(),
			new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase));

		private readonly Dictionary<ulong, AidMetadataEntry> _entries;
		private readonly Dictionary<ulong, AidMetadataCategory> _categories;
		private readonly Dictionary<ulong, IReadOnlyList<Aid>> _entriesByCategory;
		private readonly Dictionary<AidAliasKey, ulong> _aliases;
		private readonly Dictionary<string, ulong> _qualifiedNames;

		public IReadOnlyList<AidRegistry> Registries { get; }

		public AidMetadataSnapshot(IReadOnlyList<AidRegistry> registries, Dictionary<ulong, AidMetadataEntry> entries,
			Dictionary<ulong, AidMetadataCategory> categories, Dictionary<ulong, IReadOnlyList<Aid>> entriesByCategory,
			Dictionary<AidAliasKey, ulong> aliases, Dictionary<string, ulong> qualifiedNames)
		{
			Registries = registries ?? throw new ArgumentNullException(nameof(registries));
			_entries = entries ?? throw new ArgumentNullException(nameof(entries));
			_categories = categories ?? throw new ArgumentNullException(nameof(categories));
			_entriesByCategory = entriesByCategory ?? throw new ArgumentNullException(nameof(entriesByCategory));
			_aliases = aliases ?? throw new ArgumentNullException(nameof(aliases));
			_qualifiedNames = qualifiedNames ?? throw new ArgumentNullException(nameof(qualifiedNames));
		}

		public bool TryGetEntry(ulong id, out AidMetadataEntry entry)
		{
			return _entries.TryGetValue(id, out entry);
		}

		public bool TryGetCategory(ulong id, out AidMetadataCategory category)
		{
			return _categories.TryGetValue(id, out category);
		}

		public bool Contains(ulong id)
		{
			return _entries.ContainsKey(id) || _categories.ContainsKey(id);
		}

		public IReadOnlyList<Aid> GetEntries(ulong categoryID)
		{
			return _entriesByCategory.TryGetValue(categoryID, out IReadOnlyList<Aid> entries) ? entries : NoEntries;
		}

		public bool TryGetID(ulong categoryID, string alias, out ulong id)
		{
			return _aliases.TryGetValue(new AidAliasKey(categoryID, alias), out id) && id != AmbiguousID;
		}

		public bool TryGetID(string qualifiedName, out ulong id)
		{
			return _qualifiedNames.TryGetValue(qualifiedName, out id) && id != AmbiguousID;
		}

		public string GetDisplayName(ulong id)
		{
			if (_entries.TryGetValue(id, out AidMetadataEntry entry))
			{
				return entry.DisplayName;
			}

			return _categories.TryGetValue(id, out AidMetadataCategory category) ? category.ClassName : null;
		}
	}
}
