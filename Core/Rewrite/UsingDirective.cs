using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class UsingDirective
	{
		public NamespaceDeclaration Declaration { get; }
		public UsingDirectiveKind Kind { get; }
		public string Alias { get; }
		public QualifiedName Target { get; }
		public int FirstToken { get; }
		public int LastToken { get; }

		public UsingDirective(NamespaceDeclaration declaration, UsingDirectiveKind kind, string alias,
			QualifiedName target, int firstToken, int lastToken)
		{
			Declaration = declaration ?? throw new ArgumentNullException(nameof(declaration));
			Kind = kind;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			Target = target ?? throw new ArgumentNullException(nameof(target));
			FirstToken = firstToken;
			LastToken = lastToken;
		}
	}
}
