using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class AssemblyCatalog
	{
		private const string GuidReferencePrefix = "GUID:";

		public static IReadOnlyList<AssemblyDescription> Complete(IReadOnlyList<AssemblyDescription> compiled,
			IReadOnlyList<AsmdefFileData> asmdefFiles, string predefinedRootNamespace)
		{
			if (compiled == null)
			{
				throw new ArgumentNullException(nameof(compiled));
			}

			if (asmdefFiles == null)
			{
				throw new ArgumentNullException(nameof(asmdefFiles));
			}

			if (predefinedRootNamespace == null)
			{
				throw new ArgumentNullException(nameof(predefinedRootNamespace));
			}

			var assemblies = new List<AssemblyDescription>(compiled);
			var names = new HashSet<string>(compiled.Select(a => a.Name), StringComparer.Ordinal);
			List<AsmdefFileData> files = asmdefFiles.OrderBy(f => f.Path, StringComparer.Ordinal).ToList();
			Dictionary<string, string> guidNames = IndexGuidNames(files);
			foreach (AsmdefFileData file in files)
			{
				if (names.Add(file.Name))
				{
					assemblies.Add(Synthesize(file, guidNames));
				}
			}

			AddMissingPredefinedAssemblies(assemblies, names, AutoReferenced(assemblies, files),
				predefinedRootNamespace);
			return assemblies.OrderBy(a => a.Name, StringComparer.Ordinal).ToList();
		}

		private static Dictionary<string, string> IndexGuidNames(List<AsmdefFileData> files)
		{
			var guidNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (AsmdefFileData file in files)
			{
				if (file.Guid.Length > 0 && !guidNames.ContainsKey(file.Guid))
				{
					guidNames.Add(file.Guid, file.Name);
				}
			}

			return guidNames;
		}

		private static AssemblyDescription Synthesize(AsmdefFileData file, Dictionary<string, string> guidNames)
		{
			var references = new List<string>();
			foreach (string reference in file.References)
			{
				string name = ResolveReference(reference, guidNames);
				if (name.Length > 0 && !references.Contains(name))
				{
					references.Add(name);
				}
			}

			return new AssemblyDescription(file.Name, file.IsEditorOnly, references, file.Path, file.RootNamespace);
		}

		private static string ResolveReference(string reference, Dictionary<string, string> guidNames)
		{
			if (!reference.StartsWith(GuidReferencePrefix, StringComparison.OrdinalIgnoreCase))
			{
				return reference;
			}

			string guid = reference.Substring(GuidReferencePrefix.Length);
			return guidNames.TryGetValue(guid, out string name) ? name : string.Empty;
		}

		private static List<AssemblyDescription> AutoReferenced(List<AssemblyDescription> assemblies,
			List<AsmdefFileData> files)
		{
			var filesByPath = new Dictionary<string, AsmdefFileData>(StringComparer.OrdinalIgnoreCase);
			foreach (AsmdefFileData file in files)
			{
				filesByPath[file.Path] = file;
			}

			return assemblies
				.Where(a => a.AsmdefPath.Length > 0)
				.Where(a => !filesByPath.TryGetValue(a.AsmdefPath, out AsmdefFileData file) || file.IsAutoReferenced)
				.ToList();
		}

		private static void AddMissingPredefinedAssemblies(List<AssemblyDescription> assemblies,
			HashSet<string> names, List<AssemblyDescription> autoReferenced, string rootNamespace)
		{
			AddPredefinedAssembly(assemblies, names, autoReferenced, rootNamespace,
				PredefinedAssemblies.RuntimeFirstpass, false);
			AddPredefinedAssembly(assemblies, names, autoReferenced, rootNamespace, PredefinedAssemblies.Runtime, false,
				PredefinedAssemblies.RuntimeFirstpass);
			AddPredefinedAssembly(assemblies, names, autoReferenced, rootNamespace,
				PredefinedAssemblies.EditorFirstpass, true, PredefinedAssemblies.RuntimeFirstpass);
			AddPredefinedAssembly(assemblies, names, autoReferenced, rootNamespace, PredefinedAssemblies.Editor, true,
				PredefinedAssemblies.RuntimeFirstpass, PredefinedAssemblies.Runtime,
				PredefinedAssemblies.EditorFirstpass);
		}

		private static void AddPredefinedAssembly(List<AssemblyDescription> assemblies, HashSet<string> names,
			List<AssemblyDescription> autoReferenced, string rootNamespace, string name, bool isEditorOnly,
			params string[] predefinedReferences)
		{
			if (!names.Add(name))
			{
				return;
			}

			IEnumerable<string> references = predefinedReferences.Concat(autoReferenced
				.Where(a => isEditorOnly || !a.IsEditorOnly)
				.Select(a => a.Name));
			assemblies.Add(new AssemblyDescription(name, isEditorOnly, references, string.Empty, rootNamespace));
		}
	}
}
