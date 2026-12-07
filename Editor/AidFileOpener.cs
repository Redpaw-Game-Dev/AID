using System;
using System.IO;
using UnityEditor;
using UnityEditorInternal;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidFileOpener
	{
		public static bool Open(string path, int line, int column)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (path.Length == 0)
			{
				return false;
			}

			UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
			if (asset != null)
			{
				return AssetDatabase.OpenAsset(asset, line > 0 ? line : -1, column > 0 ? column : -1);
			}

			string fullPath = Path.GetFullPath(path);
			return File.Exists(fullPath)
				&& InternalEditorUtility.OpenFileAtLineExternal(fullPath, Math.Max(line, 1), Math.Max(column, 0));
		}
	}
}
