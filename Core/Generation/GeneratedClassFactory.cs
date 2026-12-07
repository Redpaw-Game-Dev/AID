using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class GeneratedClassFactory
	{
		public static IReadOnlyList<GeneratedClass> Create(RegistryModel registry, ValidationContext context)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			var result = new List<GeneratedClass>();
			foreach (CategoryModel category in registry.Categories)
			{
				result.Add(CreateContribution(registry, category, context));
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				if (tombstone.HasObsoleteClass)
				{
					result.Add(new GeneratedClass(registry.DataGuid, tombstone.ID, GeneratedClassKind.DeletedCategory,
						tombstone.Namespace, tombstone.ClassName, string.Empty, Array.Empty<EntryModel>(),
						DeletedEntries(registry, tombstone.ID), Array.Empty<ObsoleteClassModel>(),
						Array.Empty<ObsoleteClassModel>(), Array.Empty<string>(), Array.Empty<EntryTombstoneModel>()));
				}
			}

			return result;
		}

		private static GeneratedClass CreateContribution(RegistryModel registry, CategoryModel category,
			ValidationContext context)
		{
			IReadOnlyList<EntryTombstoneModel> deletedEntries = DeletedEntries(registry, category.ID);
			if (!category.IsExtension)
			{
				return new GeneratedClass(registry.DataGuid, category.ID, GeneratedClassKind.BaseCategory,
					category.Namespace, category.ClassName, string.Empty, category.Entries, deletedEntries,
					category.ObsoleteClasses, Array.Empty<ObsoleteClassModel>(), Array.Empty<string>(),
					DeletedPartialEntries(context, category.ID));
			}

			string baseClassName = string.Empty;
			IReadOnlyList<ObsoleteClassModel> baseObsoleteClasses = Array.Empty<ObsoleteClassModel>();
			if (context.TryGetBaseCategory(category.ID, out CategoryModel baseCategory))
			{
				baseClassName = baseCategory.ClassName;
				baseObsoleteClasses = baseCategory.ObsoleteClasses;
			}
			else if (context.TryGetDeletedCategory(category.ID, out CategoryTombstoneModel tombstone))
			{
				baseClassName = tombstone.ClassName;
			}

			if (context.IsPartialExtension(category))
			{
				GeneratedClassKind partialKind = category.IsDeleted
					? GeneratedClassKind.DeletedPartialExtension
					: GeneratedClassKind.PartialExtension;
				IReadOnlyList<ObsoleteClassModel> obsoleteParts = category.IsDeleted
					? Array.Empty<ObsoleteClassModel>()
					: baseObsoleteClasses;
				return new GeneratedClass(registry.DataGuid, category.ID, partialKind, category.Namespace,
					category.ClassName, string.Empty, category.Entries, deletedEntries, category.ObsoleteClasses,
					obsoleteParts, Array.Empty<string>(), Array.Empty<EntryTombstoneModel>());
			}

			IReadOnlyCollection<string> baseConstantNames = BaseClassConstants.Collect(context, category.ID);
			if (category.IsDeleted)
			{
				return new GeneratedClass(registry.DataGuid, category.ID, GeneratedClassKind.DeletedDerivedExtension,
					category.Namespace, category.ClassName, baseClassName, category.Entries, deletedEntries,
					category.ObsoleteClasses, Array.Empty<ObsoleteClassModel>(), baseConstantNames,
					Array.Empty<EntryTombstoneModel>());
			}

			InheritedNameShields shields = InheritedNameShields.Collect(registry, category, baseConstantNames,
				BaseClassConstants.CollectLiveAliases(context, category.ID));
			return new GeneratedClass(registry.DataGuid, category.ID, GeneratedClassKind.DerivedExtension,
				category.Namespace, category.ClassName, baseClassName, shields.ApplyTo(category.Entries),
				deletedEntries.Concat(shields.DeletedEntries), category.ObsoleteClasses,
				Array.Empty<ObsoleteClassModel>(), baseConstantNames, Array.Empty<EntryTombstoneModel>());
		}

		private static IReadOnlyList<EntryTombstoneModel> DeletedEntries(RegistryModel registry, ulong categoryID)
		{
			var result = new List<EntryTombstoneModel>();
			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.HasObsoleteConstant && tombstone.CategoryID == categoryID)
				{
					result.Add(tombstone);
				}
			}

			return result;
		}

		private static IReadOnlyList<EntryTombstoneModel> DeletedPartialEntries(ValidationContext context,
			ulong categoryID)
		{
			var result = new List<EntryTombstoneModel>();
			foreach (RegistryModel registry in context.Registries)
			{
				if (!registry.Settings.IsCodeGenerationEnabled)
				{
					continue;
				}

				foreach (CategoryModel category in registry.Categories)
				{
					if (category.ID == categoryID && category.IsDeleted && context.IsPartialExtension(category))
					{
						result.AddRange(DeletedEntries(registry, categoryID));
					}
				}
			}

			return result;
		}
	}
}
