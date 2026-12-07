using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class RuntimeRegistryProjection
	{
		public static RuntimeRegistryData Project(RegistryModel registry)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			var entries = new List<RuntimeEntryData>();
			var categories = new List<RuntimeCategoryData>();
			foreach (CategoryModel category in registry.Categories)
			{
				if (category.IsDeleted)
				{
					continue;
				}

				if (!category.IsExtension)
				{
					categories.Add(new RuntimeCategoryData(category.ID, category.ClassName, category.Namespace));
				}

				foreach (EntryModel entry in category.Entries)
				{
					entries.Add(ProjectEntry(entry, category));
				}
			}

			return new RuntimeRegistryData(registry.DataGuid, entries.OrderBy(e => e.ID),
				categories.OrderBy(c => c.ID));
		}

		private static RuntimeEntryData ProjectEntry(EntryModel entry, CategoryModel category)
		{
			IEnumerable<string> obsoleteAliases = entry.ObsoleteAliases.OrderBy(a => a, StringComparer.Ordinal);
			return new RuntimeEntryData(entry.ID, entry.Alias, category.ID, category.ClassName, obsoleteAliases);
		}
	}
}
