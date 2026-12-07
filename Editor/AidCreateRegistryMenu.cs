using System;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCreateRegistryMenu
	{
		public const string DefaultFileName = "NewRegistry.aid";

		private const string MenuPath = "Assets/Create/AID/Registry";
		private const string AssetsFolder = "Assets";

		public static bool CanCreateIn(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			return AssetDatabase.IsValidFolder(folder) && !AidRegistryLocation.IsReadOnly(folder);
		}

		public static string GetNamespace(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			string assemblyName = AidAssemblyCollector.GetFolderAssembly(folder);
			if (assemblyName.Length == 0)
			{
				return string.Empty;
			}

			GenerationAssembly assembly = AidAssemblyCollector.Collect().Find(assemblyName);
			return assembly != null ? assembly.RootNamespace : string.Empty;
		}

		public static AidOperationResult CreateRegistry(AidOperations operations, string path)
		{
			if (operations == null)
			{
				throw new ArgumentNullException(nameof(operations));
			}

			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			return operations.CreateRegistry(path, GetNamespace(AidAssemblyCollector.GetFolder(path)));
		}

		public static void CompleteCreation(string path)
		{
			AidOperationResult result = CreateRegistry(AidOperations.Shared, path);
			if (!result.IsApplied)
			{
				Debug.LogError(result.Message);
				return;
			}

			ProjectWindowUtil.ShowCreatedAsset(AssetDatabase.LoadMainAssetAtPath(path));
		}

		[MenuItem(MenuPath)]
		private static void Create()
		{
			string path = AssetDatabase.GenerateUniqueAssetPath(GetSelectedFolder() + "/" + DefaultFileName);
			var action = ScriptableObject.CreateInstance<AidCreateRegistryAction>();
			Texture2D icon = AssetPreview.GetMiniTypeThumbnail(typeof(AidRegistry));
			ProjectWindowUtil.StartNameEditingIfProjectWindowExists(EntityId.None, action, path, icon, null);
		}

		[MenuItem(MenuPath, true)]
		private static bool CanCreate()
		{
			return CanCreateIn(GetSelectedFolder());
		}

		private static string GetSelectedFolder()
		{
			foreach (string guid in Selection.assetGUIDs)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				if (path.Length == 0)
				{
					continue;
				}

				return AssetDatabase.IsValidFolder(path) ? path : AidAssemblyCollector.GetFolder(path);
			}

			return AssetsFolder;
		}
	}
}
