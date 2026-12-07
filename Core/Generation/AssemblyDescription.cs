using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AssemblyDescription
	{
		public string Name { get; }
		public bool IsEditorOnly { get; }
		public IReadOnlyList<string> References { get; }
		public string AsmdefPath { get; }
		public string RootNamespace { get; }

		public AssemblyDescription(string name, bool isEditorOnly, IEnumerable<string> references, string asmdefPath,
			string rootNamespace)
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
		}
	}
}
