using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class CleanupItems
	{
		public static IReadOnlyList<CleanupItem> Collect(IReadOnlyList<GenerationRegistry> registries,
			CleanupScope scope)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			List<RegistryModel> models = registries.Select(r => r.Model).ToList();
			var context = new ValidationContext(models);
			var items = new List<CleanupItem>();
			foreach (GenerationRegistry registry in registries)
			{
				if (!registry.IsReadOnly && scope.IncludesRegistry(registry.Path))
				{
					AddItems(items, context, registry.Path, registry.Model, scope);
				}
			}

			return items;
		}

		public static IReadOnlyList<CleanupItem> Collect(IReadOnlyList<RegistryModel> models, string path,
			RegistryModel model, CleanupScope scope)
		{
			if (models == null)
			{
				throw new ArgumentNullException(nameof(models));
			}

			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			if (!models.Contains(model))
			{
				throw new ArgumentException("The registry is not in the list.", nameof(model));
			}

			var items = new List<CleanupItem>();
			if (scope.IncludesRegistry(path))
			{
				AddItems(items, new ValidationContext(models), path, model, scope);
			}

			return items;
		}

		public static bool HasItems(string path, RegistryModel model, CleanupScope scope)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			return Collect(new[] { model }, path, model, scope).Count > 0;
		}

		private static void AddItems(List<CleanupItem> items, ValidationContext context, string path,
			RegistryModel model, CleanupScope scope)
		{
			var all = new List<CleanupItem>();
			var classCategoryIDs = new HashSet<ulong>();
			foreach (CategoryModel category in model.Categories)
			{
				classCategoryIDs.Add(category.ID);
				if (category.IsDeleted)
				{
					AddDeletedExtension(all, context, path, model, category);
				}
				else
				{
					AddLiveContribution(all, context, path, model, category);
				}
			}

			foreach (CategoryTombstoneModel tombstone in model.CategoryTombstones)
			{
				if (tombstone.HasObsoleteClass && classCategoryIDs.Add(tombstone.ID))
				{
					AddCategoryTombstone(all, path, model, tombstone);
				}
			}

			foreach (EntryTombstoneModel tombstone in model.EntryTombstones)
			{
				if (tombstone.HasObsoleteConstant && !classCategoryIDs.Contains(tombstone.CategoryID))
				{
					all.Add(CreateDeletedConstant(path, tombstone, string.Empty, false));
				}
			}

			items.AddRange(all.Where(scope.Includes));
		}

		private static void AddLiveContribution(List<CleanupItem> items, ValidationContext context, string path,
			RegistryModel model, CategoryModel category)
		{
			HashSet<string> inherited = InheritedNames(context, category);
			foreach (ObsoleteClassModel obsoleteClass in category.ObsoleteClasses)
			{
				var key = new CleanupKey(CleanupItemKind.ObsoleteClass, path, category.ID, 0, obsoleteClass.Namespace,
					obsoleteClass.ClassName);
				items.Add(new CleanupItem(key, obsoleteClass.ClassName, Array.Empty<ulong>(), Array.Empty<string>(),
					CleanupTexts.ObsoleteClass(obsoleteClass, category), CleanupTexts.ObsoleteClassOutcome(category)));
			}

			foreach (EntryModel entry in category.Entries)
			{
				foreach (string obsoleteAlias in entry.ObsoleteAliases.Where(a => !inherited.Contains(a)))
				{
					var key = new CleanupKey(CleanupItemKind.ObsoleteAlias, path, category.ID, entry.ID, string.Empty,
						obsoleteAlias);
					items.Add(new CleanupItem(key, category.ClassName, Array.Empty<ulong>(), Array.Empty<string>(),
						CleanupTexts.ObsoleteAlias(category.ClassName, obsoleteAlias, entry),
						CleanupTexts.ObsoleteAliasOutcome(category.ClassName, entry)));
				}
			}

			foreach (EntryTombstoneModel tombstone in ConstantsOf(model, category.ID))
			{
				if (!inherited.Contains(tombstone.Alias))
				{
					items.Add(CreateDeletedConstant(path, tombstone, category.ClassName, false));
				}
			}
		}

		private static HashSet<string> InheritedNames(ValidationContext context, CategoryModel category)
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			if (category.IsExtension && !context.IsPartialExtension(category))
			{
				names.UnionWith(BaseClassConstants.Collect(context, category.ID));
			}

			return names;
		}

		private static void AddDeletedExtension(List<CleanupItem> items, ValidationContext context, string path,
			RegistryModel model, CategoryModel category)
		{
			List<EntryTombstoneModel> carried = ConstantsOf(model, category.ID);
			if (context.IsPartialExtension(category))
			{
				if (carried.Count == 0)
				{
					var key = new CleanupKey(CleanupItemKind.DeletedPartialExtension, path, category.ID, 0,
						category.Namespace, category.ClassName);
					items.Add(new CleanupItem(key, category.ClassName, Array.Empty<ulong>(), Array.Empty<string>(),
						CleanupTexts.DeletedPartialExtension(category), CleanupTexts.DeletedPartialExtensionOutcome));
				}

				AddDeletedConstants(items, path, model, category.ID, category.ClassName, true);
				return;
			}

			var classKey = new CleanupKey(CleanupItemKind.DeletedExtensionClass, path, category.ID, 0,
				category.Namespace, category.ClassName);
			items.Add(new CleanupItem(classKey, category.ClassName, carried.Select(t => t.ID),
				carried.Select(t => t.Alias), CleanupTexts.DeletedExtension(category),
				CleanupTexts.DeletedExtensionOutcome(carried.Count)));
			AddDeletedConstants(items, path, model, category.ID, category.ClassName, false);
		}

		private static void AddCategoryTombstone(List<CleanupItem> items, string path, RegistryModel model,
			CategoryTombstoneModel tombstone)
		{
			List<EntryTombstoneModel> carried = ConstantsOf(model, tombstone.ID);
			var key = new CleanupKey(CleanupItemKind.DeletedCategoryClass, path, tombstone.ID, 0, tombstone.Namespace,
				tombstone.ClassName);
			items.Add(new CleanupItem(key, tombstone.ClassName, carried.Select(t => t.ID), carried.Select(t => t.Alias),
				CleanupTexts.DeletedCategoryClass(tombstone), CleanupTexts.DeletedCategoryClassOutcome(carried.Count)));
			AddDeletedConstants(items, path, model, tombstone.ID, tombstone.ClassName, false);
		}

		private static void AddDeletedConstants(List<CleanupItem> items, string path, RegistryModel model,
			ulong categoryID, string className, bool isInDeletedPartial)
		{
			foreach (EntryTombstoneModel tombstone in ConstantsOf(model, categoryID))
			{
				items.Add(CreateDeletedConstant(path, tombstone, className, isInDeletedPartial));
			}
		}

		private static CleanupItem CreateDeletedConstant(string path, EntryTombstoneModel tombstone, string className,
			bool isInDeletedPartial)
		{
			var key = new CleanupKey(CleanupItemKind.DeletedConstant, path, tombstone.CategoryID, tombstone.ID,
				string.Empty, tombstone.Alias);
			return new CleanupItem(key, className, Array.Empty<ulong>(), Array.Empty<string>(),
				CleanupTexts.DeletedConstant(className, tombstone),
				CleanupTexts.DeletedConstantOutcome(isInDeletedPartial));
		}

		private static List<EntryTombstoneModel> ConstantsOf(RegistryModel model, ulong categoryID)
		{
			return model.EntryTombstones.Where(t => t.HasObsoleteConstant && t.CategoryID == categoryID).ToList();
		}
	}
}
