using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AssetDatabaseRegistrySource : IAidRegistrySource
	{
		private const string RegistryFilter = "t:" + nameof(AidRegistry);
		private const string RegistryExtension = ".aid";

		public static bool IsRegistryPath(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			return assetPath.EndsWith(RegistryExtension, StringComparison.OrdinalIgnoreCase);
		}

		public IReadOnlyList<string> FindRegistryPaths()
		{
			var paths = new List<string>();
			foreach (string guid in AssetDatabase.FindAssets(RegistryFilter))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				if (IsRegistryPath(path))
				{
					paths.Add(path);
				}
			}

			return paths;
		}

		public string GetAssetGuid(string assetPath)
		{
			return AssetDatabase.AssetPathToGUID(assetPath);
		}

		public string GetImportState(string assetPath)
		{
			return AssetDatabase.GetAssetDependencyHash(assetPath).ToString();
		}

		public byte[] ReadBytes(string assetPath)
		{
			return File.ReadAllBytes(Path.GetFullPath(assetPath));
		}

		public bool Exists(string assetPath)
		{
			return File.Exists(Path.GetFullPath(assetPath));
		}

		public bool IsReadOnly(string assetPath)
		{
			return AidRegistryLocation.IsReadOnly(assetPath);
		}
	}
}
