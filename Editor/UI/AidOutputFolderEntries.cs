using System;
using System.Collections.Generic;
using System.IO;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidOutputFolderEntries
	{
		public static IReadOnlyList<AidOutputFolderEntry> Collect(AidRegistrySnapshot snapshot,
			AidAssemblyCollection assemblies, string projectSettingsPath)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (assemblies == null)
			{
				throw new ArgumentNullException(nameof(assemblies));
			}

			if (projectSettingsPath == null)
			{
				throw new ArgumentNullException(nameof(projectSettingsPath));
			}

			AidProjectSettingsParseResult projectSettings =
				AidOutputFolderSettings.ReadProjectSettings(projectSettingsPath);
			Dictionary<string, string> projectFolders = ProjectFolders(projectSettings);
			var names = new SortedSet<string>(StringComparer.Ordinal);
			foreach (GenerationRegistry registry in AidCodeGeneration.CreateRegistries(snapshot))
			{
				string targetName = registry.Model.Settings.TargetAssembly.Length > 0
					? registry.Model.Settings.TargetAssembly
					: registry.FolderAssembly;
				if (!registry.IsReadOnly && targetName.Length > 0)
				{
					names.Add(targetName);
				}
			}

			foreach (GenerationAssembly assembly in assemblies.Assemblies)
			{
				if (!assembly.IsPredefined && File.Exists(Path.GetFullPath(assembly.SettingsPath)))
				{
					names.Add(assembly.Name);
				}
			}

			names.UnionWith(projectFolders.Keys);
			var entries = new List<AidOutputFolderEntry>(names.Count);
			foreach (string name in names)
			{
				entries.Add(CreateEntry(name, assemblies.Find(name), projectSettings, projectFolders));
			}

			return entries;
		}

		private static AidOutputFolderEntry CreateEntry(string name, GenerationAssembly assembly,
			AidProjectSettingsParseResult projectSettings, Dictionary<string, string> projectFolders)
		{
			if (assembly == null && !projectFolders.ContainsKey(name))
			{
				var missingNote = "This assembly does not exist. Fix the target assembly of the registry.";
				return new AidOutputFolderEntry(name, string.Empty, string.Empty, false, missingNote);
			}

			if (assembly == null || assembly.IsPredefined)
			{
				return CreatePredefinedEntry(name, projectSettings, projectFolders);
			}

			if (AidRegistryLocation.IsReadOnly(assembly.AsmdefPath))
			{
				var readOnlyNote = "The assembly is in a read-only package, so its output folder cannot be changed.";
				return new AidOutputFolderEntry(name, assembly.AsmdefPath, ReadAidGenFolder(assembly), false,
					readOnlyNote);
			}

			AidGenParseResult result = AidOutputFolderSettings.ReadAidGen(assembly.SettingsPath);
			if (result != null && !result.IsValid)
			{
				string invalidNote = assembly.SettingsPath + " has errors. Saving a folder replaces the file.";
				return new AidOutputFolderEntry(name, assembly.AsmdefPath, string.Empty, true, invalidNote);
			}

			return new AidOutputFolderEntry(name, assembly.AsmdefPath, result?.OutputFolder ?? string.Empty, true,
				string.Empty);
		}

		private static AidOutputFolderEntry CreatePredefinedEntry(string name,
			AidProjectSettingsParseResult projectSettings, Dictionary<string, string> projectFolders)
		{
			if (projectSettings != null && !projectSettings.IsValid)
			{
				string invalidNote = AidProjectSettingsFile.Path + " has errors. Fix the file to change this folder.";
				return new AidOutputFolderEntry(name, string.Empty, string.Empty, false, invalidNote);
			}

			string folder = projectFolders.TryGetValue(name, out string value) ? value : string.Empty;
			return new AidOutputFolderEntry(name, string.Empty, folder, true, string.Empty);
		}

		private static string ReadAidGenFolder(GenerationAssembly assembly)
		{
			AidGenParseResult result = AidOutputFolderSettings.ReadAidGen(assembly.SettingsPath);
			return result != null && result.IsValid ? result.OutputFolder : string.Empty;
		}

		private static Dictionary<string, string> ProjectFolders(AidProjectSettingsParseResult projectSettings)
		{
			var folders = new Dictionary<string, string>(StringComparer.Ordinal);
			if (projectSettings == null || !projectSettings.IsValid)
			{
				return folders;
			}

			foreach (OutputFolderSetting setting in projectSettings.OutputFolders)
			{
				folders.Add(setting.AssemblyName, setting.Folder);
			}

			return folders;
		}
	}
}
