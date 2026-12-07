using System;
using System.IO;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOutputFolderEntry
	{
		public string AssemblyName { get; }
		public string AsmdefPath { get; }
		public string Folder { get; }
		public bool IsEditable { get; }
		public string Note { get; }

		public bool IsPredefined
		{
			get { return AsmdefPath.Length == 0; }
		}

		public string SettingsPath
		{
			get { return IsPredefined ? AidProjectSettingsFile.Path : AidGenFile.GetPath(AsmdefPath); }
		}

		public string BaseFolder
		{
			get { return IsPredefined ? OutputFolderRules.AssetsFolder : AidAssemblyCollector.GetFolder(AsmdefPath); }
		}

		public AidOutputFolderEntry(string assemblyName, string asmdefPath, string folder, bool isEditable,
			string note)
		{
			AssemblyName = assemblyName ?? throw new ArgumentNullException(nameof(assemblyName));
			AsmdefPath = asmdefPath ?? throw new ArgumentNullException(nameof(asmdefPath));
			Folder = folder ?? throw new ArgumentNullException(nameof(folder));
			IsEditable = isEditable;
			Note = note ?? throw new ArgumentNullException(nameof(note));
		}

		public string Validate(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			if (folder.Length == 0)
			{
				return string.Empty;
			}

			bool isValid = IsPredefined
				? OutputFolderRules.IsValidProjectFolder(folder)
				: OutputFolderRules.IsValidRelativeFolder(folder);
			if (!isValid)
			{
				return IsPredefined
					? "Enter a folder under Assets/, separated by '/', without '.' or '..'."
					: "Enter a folder inside the assembly definition folder, relative to it, separated by '/', "
						+ "without '.' or '..'.";
			}

			string projectFolder = IsPredefined ? folder : AidGenFile.ResolveOutputFolder(AsmdefPath, folder);
			string owner = AidAssemblyCollector.GetFolderAssembly(projectFolder);
			if (!string.Equals(owner, AssemblyName, StringComparison.Ordinal))
			{
				string ownerText = owner.Length == 0 ? "no assembly" : "assembly '" + owner + "'";
				return "Scripts in " + projectFolder + " belong to " + ownerText + ", not to '" + AssemblyName
					+ "'. Choose a folder without its own assembly definition or Editor folder.";
			}

			return string.Empty;
		}

		public bool TryConvertFromFullPath(string fullPath, out string folder)
		{
			if (fullPath == null)
			{
				throw new ArgumentNullException(nameof(fullPath));
			}

			string baseFullPath = Normalize(Path.GetFullPath(BaseFolder));
			string selected = Normalize(fullPath);
			if (!selected.StartsWith(baseFullPath + "/", StringComparison.OrdinalIgnoreCase))
			{
				folder = null;
				return false;
			}

			string relative = selected.Substring(baseFullPath.Length + 1);
			folder = IsPredefined ? OutputFolderRules.AssetsFolder + "/" + relative : relative;
			return true;
		}

		private static string Normalize(string path)
		{
			return path.Replace('\\', '/').TrimEnd('/');
		}
	}
}
