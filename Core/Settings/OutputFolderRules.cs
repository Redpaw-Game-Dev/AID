using System;

namespace LazyRedpaw.AID.Core
{
	internal static class OutputFolderRules
	{
		public const string AssetsFolder = "Assets";

		private const string InvalidCharacters = "\\:<>\"|?*";
		private const string AssetsPrefix = AssetsFolder + "/";

		public static bool IsValidRelativeFolder(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			if (folder.Length == 0)
			{
				return false;
			}

			foreach (char c in folder)
			{
				if (c < ' ' || InvalidCharacters.IndexOf(c) >= 0)
				{
					return false;
				}
			}

			foreach (string segment in folder.Split('/'))
			{
				if (segment.Length == 0 || segment == "." || segment == "..")
				{
					return false;
				}
			}

			return true;
		}

		public static bool IsValidProjectFolder(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			return folder.StartsWith(AssetsPrefix, StringComparison.Ordinal)
				&& IsValidRelativeFolder(folder.Substring(AssetsPrefix.Length));
		}
	}
}
