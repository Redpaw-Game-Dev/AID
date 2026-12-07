using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class BaseClassConstants
	{
		public static IReadOnlyCollection<string> CollectLiveAliases(ValidationContext context, ulong categoryID)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			var names = new HashSet<string>(StringComparer.Ordinal);
			context.TryGetBaseCategory(categoryID, out CategoryModel baseCategory);
			foreach (RegistryModel registry in context.Registries)
			{
				if (!registry.Settings.IsCodeGenerationEnabled)
				{
					continue;
				}

				foreach (CategoryModel category in registry.Categories)
				{
					if (category.ID == categoryID && (category == baseCategory || context.IsPartialExtension(category)))
					{
						foreach (EntryModel entry in category.Entries)
						{
							names.Add(entry.Alias);
						}
					}
				}
			}

			return names;
		}

		public static IReadOnlyCollection<string> Collect(ValidationContext context, ulong categoryID)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			var names = new HashSet<string>(StringComparer.Ordinal);
			bool isBaseLive = context.TryGetBaseCategory(categoryID, out CategoryModel baseCategory);
			context.TryGetDeletedCategory(categoryID, out CategoryTombstoneModel baseTombstone);
			foreach (RegistryModel registry in context.Registries)
			{
				if (!registry.Settings.IsCodeGenerationEnabled)
				{
					continue;
				}

				foreach (CategoryModel category in registry.Categories)
				{
					if (category.ID == categoryID && (category == baseCategory || context.IsPartialExtension(category)))
					{
						AddEntries(names, category);
						AddDeletedConstants(names, registry, categoryID);
					}
				}

				if (!isBaseLive && baseTombstone != null && baseTombstone.HasObsoleteClass
					&& Contains(registry.CategoryTombstones, baseTombstone))
				{
					AddDeletedConstants(names, registry, categoryID);
				}
			}

			return names;
		}

		private static void AddEntries(HashSet<string> names, CategoryModel category)
		{
			foreach (EntryModel entry in category.Entries)
			{
				names.Add(entry.Alias);
				names.UnionWith(entry.ObsoleteAliases);
			}
		}

		private static void AddDeletedConstants(HashSet<string> names, RegistryModel registry, ulong categoryID)
		{
			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.HasObsoleteConstant && tombstone.CategoryID == categoryID)
				{
					names.Add(tombstone.Alias);
				}
			}
		}

		private static bool Contains(IReadOnlyList<CategoryTombstoneModel> tombstones, CategoryTombstoneModel tombstone)
		{
			foreach (CategoryTombstoneModel candidate in tombstones)
			{
				if (candidate == tombstone)
				{
					return true;
				}
			}

			return false;
		}
	}
}
