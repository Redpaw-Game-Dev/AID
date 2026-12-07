using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class CleanupChanges
	{
		public static CleanupOperationResult Apply(RegistryOperationContext context, CleanupScan scan,
			IEnumerable<CleanupKey> keys)
		{
			Dictionary<CleanupKey, CleanupItem> current = CleanupItems.Collect(context.Registries, CleanupScope.Project)
				.ToDictionary(i => i.Key);
			var chosen = new List<CleanupItem>();
			var kept = new List<CleanupKeptItem>();
			var missing = new List<CleanupKey>();
			var seen = new HashSet<CleanupKey>();
			foreach (CleanupKey key in keys)
			{
				if (key == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(keys));
				}

				if (!seen.Add(key))
				{
					continue;
				}

				if (!current.TryGetValue(key, out CleanupItem item))
				{
					missing.Add(key);
				}
				else if (scan.TryGetKept(key, out CleanupKeptItem keptItem))
				{
					kept.Add(keptItem);
				}
				else if (!scan.TryGetRemovable(key, out _))
				{
					missing.Add(key);
				}
				else
				{
					chosen.Add(item);
				}
			}

			HashSet<string> removedContributions = FindRemovedContributions(context, current, chosen);
			foreach (CleanupItem item in chosen.ToList())
			{
				if (item.Kind == CleanupItemKind.DeletedCategoryClass
					&& TryFindDependentExtension(context, item, removedContributions, out string path,
						out string className))
				{
					chosen.Remove(item);
					kept.Add(CleanupKeptItem.Because(item, CleanupKeepReason.Dependency,
						CleanupTexts.Dependency(path, className)));
				}
			}

			if (chosen.Count == 0)
			{
				RegistryOperationResult refusal = RegistryOperationResult.Refused(OperationRefusal.NothingToCleanUp,
					"There is nothing to clean up.");
				return new CleanupOperationResult(refusal, chosen, kept, missing);
			}

			var changes = new List<RegistryChange>();
			foreach (GenerationRegistry registry in context.Registries)
			{
				List<CleanupItem> items = chosen
					.Where(i => string.Equals(i.RegistryPath, registry.Path, StringComparison.Ordinal))
					.ToList();
				if (items.Count > 0)
				{
					RegistryModel model = Remove(registry.Path, registry.Model, items, removedContributions);
					changes.Add(new RegistryChange(registry.WithModel(model), false));
				}
			}

			return new CleanupOperationResult(RegistryOperationResult.Changed(changes, 0), chosen, kept, missing);
		}

		private static HashSet<string> FindRemovedContributions(RegistryOperationContext context,
			Dictionary<CleanupKey, CleanupItem> current, List<CleanupItem> chosen)
		{
			var removed = new HashSet<string>(StringComparer.Ordinal);
			foreach (CleanupItem item in chosen)
			{
				if (item.Kind == CleanupItemKind.DeletedExtensionClass
					|| item.Kind == CleanupItemKind.DeletedPartialExtension)
				{
					removed.Add(PathKey(item.RegistryPath, item.CategoryID));
				}
			}

			var chosenConstants = new HashSet<string>(chosen
				.Where(i => i.Kind == CleanupItemKind.DeletedConstant)
				.Select(i => PathKey(i.RegistryPath, i.EntryID)), StringComparer.Ordinal);
			foreach (GenerationRegistry registry in context.Registries)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					if (!category.IsDeleted || HasClassItem(current, registry.Path, category.ID))
					{
						continue;
					}

					List<string> constants = registry.Model.EntryTombstones
						.Where(t => t.HasObsoleteConstant && t.CategoryID == category.ID)
						.Select(t => PathKey(registry.Path, t.ID))
						.ToList();
					if (constants.Count > 0 && constants.All(chosenConstants.Contains))
					{
						removed.Add(PathKey(registry.Path, category.ID));
					}
				}
			}

			return removed;
		}

		private static bool HasClassItem(Dictionary<CleanupKey, CleanupItem> current, string path, ulong categoryID)
		{
			return current.Values.Any(i => i.Kind == CleanupItemKind.DeletedExtensionClass && i.CategoryID == categoryID
				&& string.Equals(i.RegistryPath, path, StringComparison.Ordinal));
		}

		private static bool TryFindDependentExtension(RegistryOperationContext context, CleanupItem item,
			HashSet<string> removedContributions, out string path, out string className)
		{
			foreach (GenerationRegistry registry in context.Registries)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					if (category.IsExtension && category.ID == item.CategoryID
						&& !removedContributions.Contains(PathKey(registry.Path, category.ID)))
					{
						path = registry.Path;
						className = category.ClassName;
						return true;
					}
				}
			}

			path = string.Empty;
			className = string.Empty;
			return false;
		}

		private static RegistryModel Remove(string path, RegistryModel model, List<CleanupItem> items,
			HashSet<string> removedContributions)
		{
			var constantsOff = new HashSet<ulong>();
			var categoryClassesOff = new HashSet<ulong>();
			var reservedAliases = new List<ReservedAliasModel>(model.ReservedAliases);
			var reservedClassNames = new List<ReservedClassNameModel>(model.ReservedClassNames);
			foreach (CleanupItem item in items)
			{
				switch (item.Kind)
				{
					case CleanupItemKind.ObsoleteAlias:
						AddReservedAlias(reservedAliases, item);
						break;
					case CleanupItemKind.ObsoleteClass:
						AddReservedClassName(reservedClassNames, item);
						break;
					case CleanupItemKind.DeletedConstant:
						constantsOff.Add(item.EntryID);
						break;
					case CleanupItemKind.DeletedCategoryClass:
						categoryClassesOff.Add(item.CategoryID);
						constantsOff.UnionWith(item.CarriedEntryIDs);
						break;
					case CleanupItemKind.DeletedExtensionClass:
						AddReservedClassName(reservedClassNames, item);
						constantsOff.UnionWith(item.CarriedEntryIDs);
						break;
				}
			}

			List<CategoryModel> categories = model.Categories
				.Where(c => !c.IsDeleted || !removedContributions.Contains(PathKey(path, c.ID)))
				.Select(c => RemoveNames(c, items))
				.ToList();
			IEnumerable<EntryTombstoneModel> entryTombstones = model.EntryTombstones.Select(t =>
				constantsOff.Contains(t.ID)
					? new EntryTombstoneModel(t.ID, t.CategoryID, t.Alias, t.IsAliasReserved, false)
					: t);
			IEnumerable<CategoryTombstoneModel> categoryTombstones = model.CategoryTombstones.Select(t =>
				categoryClassesOff.Contains(t.ID)
					? new CategoryTombstoneModel(t.ID, t.ClassName, t.Namespace, t.IsClassNameReserved, false)
					: t);
			return new RegistryModel(model.DataGuid, model.Settings, categories, entryTombstones, categoryTombstones,
				reservedAliases, reservedClassNames);
		}

		private static CategoryModel RemoveNames(CategoryModel category, List<CleanupItem> items)
		{
			List<CleanupItem> own = items.Where(i => i.CategoryID == category.ID).ToList();
			bool hasAliases = own.Any(i => i.Kind == CleanupItemKind.ObsoleteAlias);
			bool hasClasses = own.Any(i => i.Kind == CleanupItemKind.ObsoleteClass);
			if (!hasAliases && !hasClasses)
			{
				return category;
			}

			IEnumerable<ObsoleteClassModel> obsoleteClasses = category.ObsoleteClasses.Where(o => !own.Any(i =>
				i.Kind == CleanupItemKind.ObsoleteClass && IsSame(i.Namespace, o.Namespace)
				&& IsSame(i.Name, o.ClassName)));
			IEnumerable<EntryModel> entries = category.Entries.Select(e => new EntryModel(e.ID, e.Alias,
				e.ObsoleteAliases.Where(a => !own.Any(i => i.Kind == CleanupItemKind.ObsoleteAlias && i.EntryID == e.ID
					&& IsSame(i.Name, a)))));
			return new CategoryModel(category.ID, category.ClassName, category.Namespace, category.IsExtension,
				category.IsDeleted, obsoleteClasses, entries);
		}

		private static void AddReservedAlias(List<ReservedAliasModel> reservedAliases, CleanupItem item)
		{
			bool exists = reservedAliases.Any(r => r.CategoryID == item.CategoryID && r.EntryID == item.EntryID
				&& IsSame(r.Alias, item.Name));
			if (!exists)
			{
				reservedAliases.Add(new ReservedAliasModel(item.CategoryID, item.EntryID, item.Name));
			}
		}

		private static void AddReservedClassName(List<ReservedClassNameModel> reservedClassNames, CleanupItem item)
		{
			bool exists = reservedClassNames.Any(r => r.CategoryID == item.CategoryID
				&& IsSame(r.Namespace, item.Namespace) && IsSame(r.ClassName, item.Name));
			if (!exists)
			{
				reservedClassNames.Add(new ReservedClassNameModel(item.CategoryID, item.Namespace, item.Name));
			}
		}

		private static string PathKey(string path, ulong id)
		{
			return path + "|" + id.ToString(CultureInfo.InvariantCulture);
		}

		private static bool IsSame(string name, string other)
		{
			return string.Equals(name, other, StringComparison.Ordinal);
		}
	}
}
