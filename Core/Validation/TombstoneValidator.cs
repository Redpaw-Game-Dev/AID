using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class TombstoneValidator
	{
		public static void Validate(ValidationContext context)
		{
			foreach (RegistryModel registry in context.Registries)
			{
				HashSet<ulong> classCategoryIDs = CollectClassCategoryIDs(registry);
				foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
				{
					ValidateEntryTombstone(context, registry, tombstone, classCategoryIDs);
				}

				foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
				{
					ValidateCategoryTombstone(context, registry, tombstone);
				}
			}
		}

		private static HashSet<ulong> CollectClassCategoryIDs(RegistryModel registry)
		{
			var categoryIDs = new HashSet<ulong>();
			foreach (CategoryModel category in registry.Categories)
			{
				categoryIDs.Add(category.ID);
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				if (tombstone.HasObsoleteClass)
				{
					categoryIDs.Add(tombstone.ID);
				}
			}

			return categoryIDs;
		}

		private static void ValidateEntryTombstone(ValidationContext context, RegistryModel registry,
			EntryTombstoneModel tombstone, HashSet<ulong> classCategoryIDs)
		{
			bool hasAlias = tombstone.Alias.Length > 0;
			if (tombstone.HasObsoleteConstant && !(hasAlias && tombstone.IsAliasReserved))
			{
				var format = "Deleted entry {0} keeps an obsolete constant, so it needs a stored and reserved alias.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidTombstone, registry,
					tombstone.CategoryID, tombstone.ID, format, tombstone.ID);
				return;
			}

			if (tombstone.HasObsoleteConstant && !classCategoryIDs.Contains(tombstone.CategoryID))
			{
				var format = "Deleted entry {0} keeps an obsolete constant, but this registry has no class of category "
					+ "{1} to generate it into.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidTombstone, registry,
					tombstone.CategoryID, tombstone.ID, format, tombstone.ID, tombstone.CategoryID);
				return;
			}

			if (tombstone.IsAliasReserved && !hasAlias)
			{
				var format = "Deleted entry {0} reserves an alias but stores none.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidTombstone, registry,
					tombstone.CategoryID, tombstone.ID, format, tombstone.ID);
			}
		}

		private static void ValidateCategoryTombstone(ValidationContext context, RegistryModel registry,
			CategoryTombstoneModel tombstone)
		{
			bool hasName = tombstone.ClassName.Length > 0 && tombstone.Namespace.Length > 0;
			if (tombstone.HasObsoleteClass && !(hasName && tombstone.IsClassNameReserved))
			{
				var format = "Deleted category {0} keeps an obsolete class, so it needs a stored and reserved class "
					+ "name and namespace.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidTombstone, registry, tombstone.ID, 0,
					format, tombstone.ID);
				return;
			}

			if (tombstone.IsClassNameReserved && !hasName)
			{
				var format = "Deleted category {0} reserves a class name but stores no class name or namespace.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidTombstone, registry, tombstone.ID, 0,
					format, tombstone.ID);
			}
		}
	}
}
