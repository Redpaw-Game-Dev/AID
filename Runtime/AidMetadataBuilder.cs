using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataBuilder
	{
		private const ulong AmbiguousID = 0;

		private readonly List<AidRegistry> _registries = new();
		private readonly List<AidMetadataEntry> _entryOrder = new();
		private readonly Dictionary<ulong, AidMetadataEntry> _entries = new();
		private readonly Dictionary<ulong, AidMetadataCategory> _categories = new();
		private readonly List<AidMetadataConflict> _conflicts = new();

		public IReadOnlyList<AidMetadataConflict> Conflicts
		{
			get { return _conflicts; }
		}

		public void Add(AidRegistry registry, bool isReported)
		{
			if (registry is null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (ContainsRegistry(registry))
			{
				return;
			}

			_registries.Add(registry);
			if (!registry.IsValid)
			{
				return;
			}

			foreach (AidRegistryCategory category in registry.Categories)
			{
				AddCategory(category, registry, isReported);
			}

			foreach (AidRegistryEntry entry in registry.Entries)
			{
				AddEntry(entry, registry, isReported);
			}
		}

		public AidMetadataSnapshot Build()
		{
			var registries = Array.AsReadOnly(_registries.ToArray());
			return new AidMetadataSnapshot(registries, new Dictionary<ulong, AidMetadataEntry>(_entries),
				new Dictionary<ulong, AidMetadataCategory>(_categories), BuildEntriesByCategory(), BuildAliases(),
				BuildQualifiedNames());
		}

		private static void AddKey<TKey>(Dictionary<TKey, ulong> keys, TKey key, ulong id)
		{
			if (keys.TryGetValue(key, out ulong existing))
			{
				if (existing != id)
				{
					keys[key] = AmbiguousID;
				}

				return;
			}

			keys.Add(key, id);
		}

		private static int CompareByValue(Aid left, Aid right)
		{
			return left.Value.CompareTo(right.Value);
		}

		private static string Describe(AidRegistryEntry entry)
		{
			return DescribeEntry(entry.ClassName, entry.Alias, entry.CategoryID);
		}

		private static string Describe(AidRegistryCategory category)
		{
			return DescribeCategory(category.Namespace, category.ClassName);
		}

		private static string Describe(AidMetadataEntry entry)
		{
			return DescribeEntry(entry.ClassName, entry.Alias, entry.CategoryID);
		}

		private static string Describe(AidMetadataCategory category)
		{
			return DescribeCategory(category.Namespace, category.ClassName);
		}

		private static string DescribeEntry(string className, string alias, ulong categoryID)
		{
			var format = "entry {0}.{1} of category {2}";
			return string.Format(CultureInfo.InvariantCulture, format, className, alias, categoryID);
		}

		private static string DescribeCategory(string namespaceName, string className)
		{
			return string.Format(CultureInfo.InvariantCulture, "category {0}.{1}", namespaceName, className);
		}

		private bool ContainsRegistry(AidRegistry registry)
		{
			foreach (AidRegistry existing in _registries)
			{
				if (ReferenceEquals(existing, registry))
				{
					return true;
				}
			}

			return false;
		}

		private void AddCategory(AidRegistryCategory category, AidRegistry registry, bool isReported)
		{
			if (_categories.TryGetValue(category.ID, out AidMetadataCategory existing))
			{
				if (isReported && !existing.HasSameData(category))
				{
					ReportConflict(category.ID, existing.Source, Describe(existing), registry, Describe(category));
				}

				return;
			}

			if (_entries.TryGetValue(category.ID, out AidMetadataEntry existingEntry))
			{
				if (isReported)
				{
					ReportConflict(category.ID, existingEntry.Source, Describe(existingEntry), registry,
						Describe(category));
				}

				return;
			}

			_categories.Add(category.ID, new AidMetadataCategory(category, registry));
		}

		private void AddEntry(AidRegistryEntry entry, AidRegistry registry, bool isReported)
		{
			if (_entries.TryGetValue(entry.ID, out AidMetadataEntry existing))
			{
				if (isReported && !existing.HasSameData(entry))
				{
					ReportConflict(entry.ID, existing.Source, Describe(existing), registry, Describe(entry));
				}

				return;
			}

			if (_categories.TryGetValue(entry.ID, out AidMetadataCategory existingCategory))
			{
				if (isReported)
				{
					ReportConflict(entry.ID, existingCategory.Source, Describe(existingCategory), registry,
						Describe(entry));
				}

				return;
			}

			var metadataEntry = new AidMetadataEntry(entry, registry);
			_entries.Add(entry.ID, metadataEntry);
			_entryOrder.Add(metadataEntry);
		}

		private void ReportConflict(ulong id, AidRegistry existingSource, string existingData, AidRegistry newSource,
			string newData)
		{
			bool isError = !string.Equals(existingSource.DataGuid, newSource.DataGuid,
				StringComparison.OrdinalIgnoreCase);
			_conflicts.Add(new AidMetadataConflict(id, isError, existingSource, existingData, newSource, newData));
		}

		private Dictionary<ulong, IReadOnlyList<Aid>> BuildEntriesByCategory()
		{
			var lists = new Dictionary<ulong, List<Aid>>();
			foreach (AidMetadataEntry entry in _entryOrder)
			{
				if (!lists.TryGetValue(entry.CategoryID, out List<Aid> list))
				{
					list = new List<Aid>();
					lists.Add(entry.CategoryID, list);
				}

				list.Add(entry.ID);
			}

			var result = new Dictionary<ulong, IReadOnlyList<Aid>>(lists.Count);
			foreach (KeyValuePair<ulong, List<Aid>> pair in lists)
			{
				pair.Value.Sort(CompareByValue);
				result.Add(pair.Key, pair.Value.AsReadOnly());
			}

			return result;
		}

		private Dictionary<AidAliasKey, ulong> BuildAliases()
		{
			var aliases = new Dictionary<AidAliasKey, ulong>();
			foreach (AidMetadataEntry entry in _entryOrder)
			{
				AddKey(aliases, new AidAliasKey(entry.CategoryID, entry.Alias), entry.ID);
				foreach (string alias in entry.ObsoleteAliases)
				{
					AddKey(aliases, new AidAliasKey(entry.CategoryID, alias), entry.ID);
				}
			}

			return aliases;
		}

		private Dictionary<string, ulong> BuildQualifiedNames()
		{
			HashSet<string> ambiguousClasses = FindClassesInSeveralNamespaces();
			var names = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
			foreach (AidMetadataEntry entry in _entryOrder)
			{
				string namespaceName = null;
				if (_categories.TryGetValue(entry.CategoryID, out AidMetadataCategory category))
				{
					namespaceName = category.Namespace;
				}

				AddQualifiedNames(names, entry, entry.ClassName, namespaceName, ambiguousClasses);
				if (category != null && !string.Equals(category.ClassName, entry.ClassName, StringComparison.Ordinal))
				{
					AddQualifiedNames(names, entry, category.ClassName, namespaceName, ambiguousClasses);
				}
			}

			return names;
		}

		private HashSet<string> FindClassesInSeveralNamespaces()
		{
			var namespaces = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			var ambiguous = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (AidMetadataCategory category in _categories.Values)
			{
				NoteClass(namespaces, ambiguous, category.ClassName, category.Namespace);
			}

			foreach (AidMetadataEntry entry in _entryOrder)
			{
				string namespaceName = _categories.TryGetValue(entry.CategoryID, out AidMetadataCategory category)
					? category.Namespace
					: null;
				NoteClass(namespaces, ambiguous, entry.ClassName, namespaceName);
			}

			return ambiguous;
		}

		private static void NoteClass(Dictionary<string, string> namespaces, HashSet<string> ambiguous,
			string className, string namespaceName)
		{
			if (!namespaces.TryGetValue(className, out string existing))
			{
				namespaces.Add(className, namespaceName);
				return;
			}

			if (!string.Equals(existing, namespaceName, StringComparison.OrdinalIgnoreCase))
			{
				ambiguous.Add(className);
			}
		}

		private static void AddQualifiedNames(Dictionary<string, ulong> names, AidMetadataEntry entry,
			string className, string namespaceName, HashSet<string> ambiguousClasses)
		{
			ulong shortFormID = ambiguousClasses.Contains(className) ? AmbiguousID : entry.ID;
			AddQualifiedName(names, className + "." + entry.Alias, namespaceName, shortFormID, entry.ID);
			foreach (string alias in entry.ObsoleteAliases)
			{
				AddQualifiedName(names, className + "." + alias, namespaceName, shortFormID, entry.ID);
			}
		}

		private static void AddQualifiedName(Dictionary<string, ulong> names, string shortName, string namespaceName,
			ulong shortFormID, ulong id)
		{
			AddKey(names, shortName, shortFormID);
			if (!string.IsNullOrEmpty(namespaceName))
			{
				AddKey(names, namespaceName + "." + shortName, id);
			}
		}
	}
}
