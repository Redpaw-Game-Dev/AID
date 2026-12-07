using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NamespaceDeclaration
	{
		private readonly List<UsingDirective> _usings = new();
		private readonly List<TypeDeclaration> _types = new();
		private readonly List<NamespaceDeclaration> _children = new();

		public NamespaceDeclaration Parent { get; }
		public string Name { get; }
		public string FullName { get; }
		public int FirstNameToken { get; }
		public int LastNameToken { get; }
		public int BodyStartToken { get; }
		public int BodyEndToken { get; }
		public bool IsFileScoped { get; }

		public bool IsCompilationUnit
		{
			get { return Parent == null; }
		}

		public IReadOnlyList<UsingDirective> Usings
		{
			get { return _usings; }
		}

		public IReadOnlyList<TypeDeclaration> Types
		{
			get { return _types; }
		}

		public IReadOnlyList<NamespaceDeclaration> Children
		{
			get { return _children; }
		}

		public NamespaceDeclaration(NamespaceDeclaration parent, string name, int firstNameToken, int lastNameToken,
			int bodyStartToken, int bodyEndToken, bool isFileScoped)
		{
			Parent = parent;
			Name = name ?? throw new ArgumentNullException(nameof(name));
			FullName = parent == null ? string.Empty : Combine(parent.FullName, name);
			FirstNameToken = firstNameToken;
			LastNameToken = lastNameToken;
			BodyStartToken = bodyStartToken;
			BodyEndToken = bodyEndToken;
			IsFileScoped = isFileScoped;
			parent?._children.Add(this);
		}

		public static string Combine(string namespaceName, string name)
		{
			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return namespaceName.Length == 0 ? name : namespaceName + "." + name;
		}

		public void AddUsing(UsingDirective directive)
		{
			if (directive == null)
			{
				throw new ArgumentNullException(nameof(directive));
			}

			_usings.Add(directive);
		}

		public void AddType(TypeDeclaration type)
		{
			if (type == null)
			{
				throw new ArgumentNullException(nameof(type));
			}

			_types.Add(type);
		}
	}
}
