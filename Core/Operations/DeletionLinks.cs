using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class DeletionLinks
	{
		public static IReadOnlyList<RegistryModel> FindLiveExtensions(IEnumerable<RegistryModel> models,
			RegistryModel owner, ulong categoryID)
		{
			ValidateArguments(models, owner);
			return models
				.Where(m => m != owner && m.Categories.Any(c => c.IsExtension && !c.IsDeleted && c.ID == categoryID))
				.ToList();
		}

		public static IReadOnlyList<RegistryModel> FindRegistryExtensions(IEnumerable<RegistryModel> models,
			RegistryModel deleted)
		{
			ValidateArguments(models, deleted);
			List<RegistryModel> remaining = models.Where(m => m != deleted).ToList();
			HashSet<ulong> orphanedIDs = DefinedCategoryIDs(deleted);
			orphanedIDs.ExceptWith(remaining.SelectMany(DefinedCategoryIDs));
			return remaining
				.Where(m => m.Categories.Any(c => c.IsExtension && orphanedIDs.Contains(c.ID)))
				.ToList();
		}

		private static HashSet<ulong> DefinedCategoryIDs(RegistryModel model)
		{
			var ids = new HashSet<ulong>(model.Categories.Where(c => !c.IsExtension).Select(c => c.ID));
			ids.UnionWith(model.CategoryTombstones.Select(t => t.ID));
			return ids;
		}

		private static void ValidateArguments(IEnumerable<RegistryModel> models, RegistryModel owner)
		{
			if (models == null)
			{
				throw new ArgumentNullException(nameof(models));
			}

			if (owner == null)
			{
				throw new ArgumentNullException(nameof(owner));
			}
		}
	}
}
