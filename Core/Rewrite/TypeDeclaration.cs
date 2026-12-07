using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class TypeDeclaration
	{
		public NamespaceDeclaration Declaration { get; }
		public TypeDeclarationKind Kind { get; }
		public string Name { get; }
		public int NameToken { get; }
		public bool IsPartial { get; }
		public int Arity { get; }
		public int BodyOpenToken { get; }
		public int BodyCloseToken { get; }
		public IReadOnlyList<int> ConstructorNameTokens { get; }
		public IReadOnlyList<QualifiedName> BaseTypes { get; }

		public bool IsClassLike
		{
			get { return Kind == TypeDeclarationKind.Class || Kind == TypeDeclarationKind.Record; }
		}

		public TypeDeclaration(NamespaceDeclaration declaration, TypeDeclarationKind kind, string name, int nameToken,
			bool isPartial, int arity, int bodyOpenToken, int bodyCloseToken, IEnumerable<int> constructorNameTokens,
			IEnumerable<QualifiedName> baseTypes)
		{
			if (constructorNameTokens == null)
			{
				throw new ArgumentNullException(nameof(constructorNameTokens));
			}

			Declaration = declaration ?? throw new ArgumentNullException(nameof(declaration));
			Kind = kind;
			Name = name ?? throw new ArgumentNullException(nameof(name));
			NameToken = nameToken;
			IsPartial = isPartial;
			Arity = arity;
			BodyOpenToken = bodyOpenToken;
			BodyCloseToken = bodyCloseToken;
			ConstructorNameTokens = new List<int>(constructorNameTokens);
			BaseTypes = ModelCollections.Copy(baseTypes, nameof(baseTypes));
		}
	}
}
