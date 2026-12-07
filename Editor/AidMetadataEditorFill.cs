using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[InitializeOnLoad]
	internal static class AidMetadataEditorFill
	{
		static AidMetadataEditorFill()
		{
			AidRegistryDatabase.Shared.Changed += OnSharedDatabaseChanged;
			AidMetadata.EditorRegistryProvider = LoadSharedRegistries;
			AidMetadata.IsUnknownIDWarningEnabled = EditorApplication.isPlaying;
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			try
			{
				FillAfterDomainReload(EditorApplication.isPlaying);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		public static IReadOnlyList<AidRegistry> LoadRegistries(IEnumerable<string> assetPaths)
		{
			if (assetPaths == null)
			{
				throw new ArgumentNullException(nameof(assetPaths));
			}

			var registries = new List<AidRegistry>();
			foreach (string assetPath in assetPaths)
			{
				if (AssetDatabase.LoadMainAssetAtPath(assetPath) is AidRegistry registry)
				{
					registries.Add(registry);
				}
			}

			return registries;
		}

		public static IReadOnlyList<AidRegistry> GetLoadedRegistries(IEnumerable<string> assetPaths)
		{
			if (assetPaths == null)
			{
				throw new ArgumentNullException(nameof(assetPaths));
			}

			var registries = new List<AidRegistry>();
			foreach (string assetPath in assetPaths)
			{
				if (AssetDatabase.IsMainAssetAtPathLoaded(assetPath)
					&& AssetDatabase.LoadMainAssetAtPath(assetPath) is AidRegistry registry)
				{
					registries.Add(registry);
				}
			}

			return registries;
		}

		public static IReadOnlyList<AidRegistry> LoadSharedRegistries()
		{
			return LoadRegistries(GetSharedRegistryPaths());
		}

		internal static void FillAfterDomainReload(bool isPlaying)
		{
			if (!isPlaying)
			{
				return;
			}

			AidMetadata.SetEditorRegistries(GetLoadedRegistries(GetSharedRegistryPaths()));
		}

		internal static void OnPlayModeStateChanged(PlayModeStateChange state)
		{
			if (state == PlayModeStateChange.ExitingPlayMode)
			{
				AidMetadata.IsUnknownIDWarningEnabled = false;
				AidMetadata.ResetForEditMode();
			}
		}

		private static IEnumerable<string> GetSharedRegistryPaths()
		{
			AidRegistryDatabase database = AidRegistryDatabase.Shared;
			AidRegistrySnapshot snapshot = database.Snapshot;
			if (snapshot != AidRegistrySnapshot.Empty)
			{
				return snapshot.Records.Select(r => r.AssetPath);
			}

			return database.Source.FindRegistryPaths().Distinct(StringComparer.Ordinal)
				.OrderBy(p => p, StringComparer.Ordinal);
		}

		private static void OnSharedDatabaseChanged(AidRegistrySnapshot snapshot)
		{
			AidMetadata.SetEditorRegistries(LoadRegistries(snapshot.Records.Select(r => r.AssetPath)));
		}
	}
}
