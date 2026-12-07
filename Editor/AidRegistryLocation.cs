using System;
using UnityEditor.PackageManager;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidRegistryLocation
	{
		public static bool IsReadOnly(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			PackageInfo package = PackageInfo.FindForAssetPath(assetPath);
			return package != null && IsReadOnlySource(package.source);
		}

		public static bool IsReadOnlySource(PackageSource source)
		{
			return source != PackageSource.Embedded && source != PackageSource.Local;
		}
	}
}
