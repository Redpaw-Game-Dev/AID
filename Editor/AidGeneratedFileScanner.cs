using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidGeneratedFileScanner
	{
		public const string GeneratedFileSuffix = ".g.cs";

		private const string AssetsFolder = "Assets";

		public static IReadOnlyList<string> FindPaths()
		{
			return FindPaths(GeneratedFileSuffix, GetWritableRoots());
		}

		public static IReadOnlyList<string> FindPaths(string fileSuffix, IReadOnlyList<string> folders)
		{
			if (fileSuffix == null)
			{
				throw new ArgumentNullException(nameof(fileSuffix));
			}

			if (folders == null)
			{
				throw new ArgumentNullException(nameof(folders));
			}

			string filter = "glob:\"**/*" + fileSuffix + "\"";
			return AssetDatabase.FindAssets(filter, folders.ToArray())
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(p => p.EndsWith(fileSuffix, StringComparison.OrdinalIgnoreCase))
				.Distinct(StringComparer.Ordinal)
				.OrderBy(p => p, StringComparer.Ordinal)
				.ToList();
		}

		public static IReadOnlyList<ExistingGeneratedFile> Read(IEnumerable<string> paths)
		{
			if (paths == null)
			{
				throw new ArgumentNullException(nameof(paths));
			}

			var files = new List<ExistingGeneratedFile>();
			foreach (string path in paths)
			{
				files.Add(new ExistingGeneratedFile(path, File.ReadAllText(Path.GetFullPath(path), Encoding.UTF8)));
			}

			return files;
		}

		public static IReadOnlyList<string> GetWritableRoots()
		{
			var roots = new List<string> { AssetsFolder };
			foreach (PackageInfo package in PackageInfo.GetAllRegisteredPackages())
			{
				if (!AidRegistryLocation.IsReadOnlySource(package.source))
				{
					roots.Add(package.assetPath);
				}
			}

			return roots;
		}

		public static IReadOnlyList<string> GetAllRoots()
		{
			var roots = new List<string> { AssetsFolder };
			foreach (PackageInfo package in PackageInfo.GetAllRegisteredPackages())
			{
				roots.Add(package.assetPath);
			}

			return roots;
		}
	}
}
