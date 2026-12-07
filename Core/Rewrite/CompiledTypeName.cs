using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CompiledTypeName
	{
		public string Namespace { get; }
		public string Name { get; }

		public string FullName
		{
			get { return NamespaceDeclaration.Combine(Namespace, Name); }
		}

		public CompiledTypeName(string namespaceName, string name)
		{
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			Name = name ?? throw new ArgumentNullException(nameof(name));
		}
	}
}
