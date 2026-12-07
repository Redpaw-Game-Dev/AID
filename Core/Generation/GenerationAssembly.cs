using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GenerationAssembly
	{
		public string Name { get; }
		public bool IsEditorOnly { get; }
		public IReadOnlyList<string> References { get; }
		public string AsmdefPath { get; }
		public string RootNamespace { get; }
		public string OutputFolder { get; }
		public string OutputFolderAssembly { get; }
		public bool IsOutputFolderReadOnly { get; }

		public bool IsPredefined
		{
			get { return AsmdefPath.Length == 0; }
		}

		public string SettingsPath
		{
			get { return IsPredefined ? AidProjectSettingsFile.Path : AidGenFile.GetPath(AsmdefPath); }
		}

		public GenerationAssembly(string name, bool isEditorOnly, IEnumerable<string> references, string asmdefPath,
			string rootNamespace, string outputFolder, string outputFolderAssembly, bool isOutputFolderReadOnly)
		{
			Name = name ?? throw new ArgumentNullException(nameof(name));
			if (name.Length == 0)
			{
				throw new ArgumentException("An assembly needs a name.", nameof(name));
			}

			IsEditorOnly = isEditorOnly;
			References = ModelCollections.Copy(references, nameof(references));
			AsmdefPath = asmdefPath ?? throw new ArgumentNullException(nameof(asmdefPath));
			RootNamespace = rootNamespace ?? throw new ArgumentNullException(nameof(rootNamespace));
			OutputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
			OutputFolderAssembly = outputFolderAssembly
				?? throw new ArgumentNullException(nameof(outputFolderAssembly));
			IsOutputFolderReadOnly = isOutputFolderReadOnly;
		}

		public bool HasReference(string assemblyName)
		{
			if (assemblyName == null)
			{
				throw new ArgumentNullException(nameof(assemblyName));
			}

			foreach (string reference in References)
			{
				if (string.Equals(reference, assemblyName, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}
	}
}
