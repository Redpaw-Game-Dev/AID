using System;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.PackageManager;

namespace LazyRedpaw.AID.Editor
{
	[InitializeOnLoad]
	internal sealed class AidRegistryPostprocessor : AssetPostprocessor
	{
		static AidRegistryPostprocessor()
		{
			Events.registeredPackages += OnRegisteredPackages;
		}

		private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
			string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
		{
			if (!didDomainReload && !ContainsRelevantPath(importedAssets) && !ContainsRelevantPath(deletedAssets)
				&& !ContainsRelevantPath(movedAssets) && !ContainsRelevantPath(movedFromAssetPaths))
			{
				return;
			}

			RefreshAndGenerate();
		}

		private static void OnRegisteredPackages(PackageRegistrationEventArgs args)
		{
			RefreshAndGenerate();
		}

		private static void RefreshAndGenerate()
		{
			AidRegistryDatabase database = AidRegistryDatabase.Shared;
			AidRegistrySnapshot previous = database.Snapshot;
			database.Refresh();
			AidRegistrySnapshot current = database.Snapshot;
			CodeGenerationPlan plan = AidCodeGeneration.Run(current);
			AidRegistryConsole.LogNew(previous, current);
			if (plan != null)
			{
				AidGenerationConsole.LogNew(current, plan);
			}
		}

		private static bool ContainsRelevantPath(string[] assetPaths)
		{
			foreach (string assetPath in assetPaths)
			{
				if (AssetDatabaseRegistrySource.IsRegistryPath(assetPath)
					|| assetPath.EndsWith(AidGenFile.Extension, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}
	}
}
