using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.Compilation;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidAssemblyCollector
	{
		private const string ProbeScriptName = "AidProbe.cs";
		private const string AssemblyFileExtension = ".dll";
		private const string AsmdefFilter = "t:AssemblyDefinitionAsset";

		public static AidAssemblyCollection Collect()
		{
			return Collect(AidProjectSettingsFile.Path);
		}

		public static AidAssemblyCollection Collect(string projectSettingsPath)
		{
			if (projectSettingsPath == null)
			{
				throw new ArgumentNullException(nameof(projectSettingsPath));
			}

			string rootNamespace = EditorSettings.projectGenerationRootNamespace ?? string.Empty;
			IReadOnlyList<AssemblyDescription> descriptions = AssemblyCatalog.Complete(ReadCompiledAssemblies(),
				ReadAsmdefFiles(), rootNamespace);
			var diagnostics = new List<SettingsFileDiagnostic>();
			Dictionary<string, string> projectFolders = ReadProjectFolders(projectSettingsPath, diagnostics);
			var assemblies = new List<GenerationAssembly>(descriptions.Count);
			foreach (AssemblyDescription description in descriptions)
			{
				string folder = description.AsmdefPath.Length == 0
					? ProjectFolder(projectFolders, description.Name)
					: ReadAidGenFolder(description.AsmdefPath, diagnostics);
				string folderAssembly = folder.Length == 0 ? string.Empty : GetFolderAssembly(folder);
				bool isFolderReadOnly = folder.Length > 0 && AidRegistryLocation.IsReadOnly(folder);
				assemblies.Add(new GenerationAssembly(description.Name, description.IsEditorOnly,
					description.References, description.AsmdefPath, description.RootNamespace, folder, folderAssembly,
					isFolderReadOnly));
			}

			return new AidAssemblyCollection(assemblies, diagnostics);
		}

		public static string GetFolderAssembly(string folder)
		{
			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			return GetScriptAssembly(folder.TrimEnd('/') + "/" + ProbeScriptName);
		}

		public static string GetScriptAssembly(string scriptPath)
		{
			if (scriptPath == null)
			{
				throw new ArgumentNullException(nameof(scriptPath));
			}

			string name = CompilationPipeline.GetAssemblyNameFromScriptPath(scriptPath);
			if (name == null)
			{
				return string.Empty;
			}

			return name.EndsWith(AssemblyFileExtension, StringComparison.OrdinalIgnoreCase)
				? name.Substring(0, name.Length - AssemblyFileExtension.Length)
				: name;
		}

		public static string GetFolder(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			int separator = assetPath.LastIndexOf('/');
			return separator < 0 ? string.Empty : assetPath.Substring(0, separator);
		}

		public static IReadOnlyList<AssemblyDescription> ReadCompiledAssemblies()
		{
			var descriptions = new List<AssemblyDescription>();
			foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.Editor))
			{
				IEnumerable<string> references = assembly.assemblyReferences.Select(r => r.name);
				string asmdefPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly.name)
					?? string.Empty;
				bool isEditorOnly = (assembly.flags & AssemblyFlags.EditorAssembly) != 0;
				descriptions.Add(new AssemblyDescription(assembly.name, isEditorOnly, references, asmdefPath,
					assembly.rootNamespace ?? string.Empty));
			}

			return descriptions;
		}

		public static IReadOnlyList<AsmdefFileData> ReadAsmdefFiles()
		{
			var files = new List<AsmdefFileData>();
			foreach (string guid in AssetDatabase.FindAssets(AsmdefFilter))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				string fullPath = Path.GetFullPath(path);
				if (!File.Exists(fullPath))
				{
					continue;
				}

				AsmdefFileData file = AsmdefFile.Parse(path, guid, File.ReadAllText(fullPath, Encoding.UTF8));
				if (file != null)
				{
					files.Add(file);
				}
			}

			return files;
		}

		private static Dictionary<string, string> ReadProjectFolders(string path,
			List<SettingsFileDiagnostic> diagnostics)
		{
			var folders = new Dictionary<string, string>(StringComparer.Ordinal);
			AidProjectSettingsParseResult result = AidOutputFolderSettings.ReadProjectSettings(path);
			if (result == null)
			{
				return folders;
			}

			if (!result.IsValid)
			{
				AddDiagnostics(diagnostics, path, result.Diagnostics);
				return folders;
			}

			foreach (OutputFolderSetting setting in result.OutputFolders)
			{
				folders.Add(setting.AssemblyName, setting.Folder);
			}

			return folders;
		}

		private static string ProjectFolder(Dictionary<string, string> projectFolders, string assemblyName)
		{
			return projectFolders.TryGetValue(assemblyName, out string folder) ? folder : string.Empty;
		}

		private static string ReadAidGenFolder(string asmdefPath, List<SettingsFileDiagnostic> diagnostics)
		{
			string aidGenPath = AidGenFile.GetPath(asmdefPath);
			AidGenParseResult result = AidOutputFolderSettings.ReadAidGen(aidGenPath);
			if (result == null)
			{
				return string.Empty;
			}

			if (!result.IsValid)
			{
				AddDiagnostics(diagnostics, aidGenPath, result.Diagnostics);
				return string.Empty;
			}

			return AidGenFile.ResolveOutputFolder(asmdefPath, result.OutputFolder);
		}

		private static void AddDiagnostics(List<SettingsFileDiagnostic> diagnostics, string path,
			IEnumerable<AidFileDiagnostic> fileDiagnostics)
		{
			foreach (AidFileDiagnostic diagnostic in fileDiagnostics)
			{
				diagnostics.Add(new SettingsFileDiagnostic(path, diagnostic));
			}
		}
	}
}
