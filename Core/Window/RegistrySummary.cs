using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistrySummary
	{
		public int BaseCategoryCount { get; }
		public int ExtensionCount { get; }
		public int DeletedExtensionCount { get; }
		public int EntryCount { get; }
		public int EntryTombstoneCount { get; }
		public int CategoryTombstoneCount { get; }
		public IReadOnlyList<string> ReservedAliases { get; }
		public IReadOnlyList<string> ReservedClassNames { get; }

		private RegistrySummary(RegistryModel model, IReadOnlyList<string> reservedAliases,
			IReadOnlyList<string> reservedClassNames)
		{
			BaseCategoryCount = model.Categories.Count(c => !c.IsExtension);
			ExtensionCount = model.Categories.Count(c => c.IsExtension && !c.IsDeleted);
			DeletedExtensionCount = model.Categories.Count(c => c.IsExtension && c.IsDeleted);
			EntryCount = model.Categories.Sum(c => c.Entries.Count);
			EntryTombstoneCount = model.EntryTombstones.Count;
			CategoryTombstoneCount = model.CategoryTombstones.Count;
			ReservedAliases = reservedAliases;
			ReservedClassNames = reservedClassNames;
		}

		public static RegistrySummary Create(RegistryModel model, IdentityIndex index)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			List<string> aliases = model.ReservedAliases
				.Select(r => r.Alias + " (" + index.GetCategoryName(r.CategoryID) + ", entry "
					+ InspectorTexts.FormatID(r.EntryID) + ")")
				.ToList();
			List<string> classNames = model.ReservedClassNames
				.Select(r => QualifiedName(r.Namespace, r.ClassName) + " (" + index.GetCategoryName(r.CategoryID) + ")")
				.ToList();
			return new RegistrySummary(model, aliases, classNames);
		}

		private static string QualifiedName(string namespaceName, string className)
		{
			return namespaceName.Length > 0 ? namespaceName + "." + className : className;
		}
	}
}
