using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidOrphanRemoval
	{
		public static AidOrphanRemovalResult RemoveConfirmed(IEnumerable<string> confirmedPaths)
		{
			if (confirmedPaths == null)
			{
				throw new ArgumentNullException(nameof(confirmedPaths));
			}

			AidRegistryDatabase database = AidRegistryDatabase.Shared;
			database.Refresh();
			CodeGenerationPlan plan = AidCodeGeneration.PlanWithoutApplying(database.Snapshot);
			AidOrphanRemovalResult result = Delete(confirmedPaths, plan.Orphans);
			AidCodeGeneration.GenerateAndLogNew();
			return result;
		}

		public static AidOrphanRemovalResult Delete(IEnumerable<string> confirmedPaths,
			IEnumerable<string> currentOrphans)
		{
			if (confirmedPaths == null)
			{
				throw new ArgumentNullException(nameof(confirmedPaths));
			}

			if (currentOrphans == null)
			{
				throw new ArgumentNullException(nameof(currentOrphans));
			}

			var orphans = new HashSet<string>(currentOrphans, StringComparer.Ordinal);
			List<string> paths = confirmedPaths.Distinct(StringComparer.Ordinal)
				.OrderBy(p => p, StringComparer.Ordinal)
				.ToList();
			var deleted = new List<string>();
			var skipped = new List<string>();
			if (!paths.Any(orphans.Contains))
			{
				return new AidOrphanRemovalResult(deleted, paths);
			}

			AssetDatabase.StartAssetEditing();
			try
			{
				foreach (string path in paths)
				{
					(orphans.Contains(path) && AssetDatabase.DeleteAsset(path) ? deleted : skipped).Add(path);
				}
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}

			return new AidOrphanRemovalResult(deleted, skipped);
		}
	}
}
