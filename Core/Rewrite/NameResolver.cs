using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NameResolver
	{
		private readonly NameWorld _world;
		private readonly IReadOnlyDictionary<NamespaceDeclaration, string> _renamedNamespaces;
		private readonly Dictionary<NamespaceDeclaration, List<NameLevel>> _levels = new();

		public NameResolver(NameWorld world, IReadOnlyDictionary<NamespaceDeclaration, string> renamedNamespaces)
		{
			_world = world ?? throw new ArgumentNullException(nameof(world));
			_renamedNamespaces = renamedNamespaces ?? throw new ArgumentNullException(nameof(renamedNamespaces));
		}

		public string GetFullName(NamespaceDeclaration declaration)
		{
			if (declaration == null)
			{
				throw new ArgumentNullException(nameof(declaration));
			}

			if (declaration.IsCompilationUnit)
			{
				return string.Empty;
			}

			string name = _renamedNamespaces.TryGetValue(declaration, out string renamed) ? renamed : declaration.Name;
			return NamespaceDeclaration.Combine(GetFullName(declaration.Parent), name);
		}

		public NameResolution Resolve(NamespaceDeclaration scope, bool isUsingTarget, bool isGlobal,
			IReadOnlyList<string> segments)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			if (segments == null)
			{
				throw new ArgumentNullException(nameof(segments));
			}

			if (segments.Count == 0)
			{
				return NameResolution.NotFound;
			}

			NameResolution current = isGlobal
				? ResolveMember(string.Empty, segments[0], 1)
				: ResolveSimpleName(scope, isUsingTarget, segments[0]);
			for (int k = 1; current.Kind == NameResolutionKind.Namespace && k < segments.Count; k++)
			{
				current = ResolveMember(current.FullName, segments[k], k + 1);
			}

			return current.Kind == NameResolutionKind.Namespace ? NameResolution.NotFound : current;
		}

		public bool IsNamespace(NamespaceDeclaration scope, string name)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return ResolveSimpleName(scope, false, name).Kind == NameResolutionKind.Namespace;
		}

		private NameResolution ResolveSimpleName(NamespaceDeclaration scope, bool isUsingTarget, string name)
		{
			foreach (NameLevel level in GetLevels(scope))
			{
				NameResolution member = ResolveMember(level.Namespace, name, 1);
				if (member.Kind != NameResolutionKind.NotFound)
				{
					return member;
				}

				if (level.Declaration == null || (isUsingTarget && level.Declaration == scope))
				{
					continue;
				}

				NameResolution imported = ResolveImported(level.Declaration, name);
				if (imported.Kind != NameResolutionKind.NotFound)
				{
					return imported;
				}
			}

			return NameResolution.NotFound;
		}

		private NameResolution ResolveImported(NamespaceDeclaration declaration, string name)
		{
			var matches = new List<string>();
			foreach (UsingDirective directive in declaration.Usings)
			{
				if (directive.Kind == UsingDirectiveKind.Alias
					&& string.Equals(directive.Alias, name, StringComparison.Ordinal))
				{
					return NameResolution.ForOtherType(string.Empty, 1);
				}

				if (directive.Kind != UsingDirectiveKind.Namespace || directive.Target.IsAliasQualified
					|| directive.Target.IsGeneric)
				{
					continue;
				}

				string fullName = NamespaceDeclaration.Combine(ResolveNamespaceTarget(directive), name);
				if (_world.IsType(fullName) && !matches.Contains(fullName))
				{
					matches.Add(fullName);
				}
			}

			if (matches.Count == 0)
			{
				return NameResolution.NotFound;
			}

			if (matches.Count > 1)
			{
				return NameResolution.ForAmbiguity(matches.OrderBy(m => m, StringComparer.Ordinal).ToList());
			}

			return _world.TryGetClass(matches[0], out CodeClass codeClass)
				? NameResolution.ForClass(codeClass, 1)
				: NameResolution.ForOtherType(matches[0], 1);
		}

		private NameResolution ResolveMember(string namespaceName, string name, int segmentCount)
		{
			string fullName = NamespaceDeclaration.Combine(namespaceName, name);
			if (_world.TryGetClass(fullName, out CodeClass codeClass))
			{
				return NameResolution.ForClass(codeClass, segmentCount);
			}

			if (_world.IsOtherType(fullName))
			{
				return NameResolution.ForOtherType(fullName, segmentCount);
			}

			return _world.IsNamespace(fullName)
				? NameResolution.ForNamespace(fullName, segmentCount)
				: NameResolution.NotFound;
		}

		private string ResolveNamespaceTarget(UsingDirective directive)
		{
			string written = string.Join(".", directive.Target.Segments);
			if (directive.Target.IsGlobal)
			{
				return written;
			}

			foreach (NameLevel level in GetLevels(directive.Declaration))
			{
				string candidate = NamespaceDeclaration.Combine(level.Namespace, written);
				if (_world.IsNamespace(candidate))
				{
					return candidate;
				}
			}

			return written;
		}

		private List<NameLevel> GetLevels(NamespaceDeclaration scope)
		{
			if (_levels.TryGetValue(scope, out List<NameLevel> levels))
			{
				return levels;
			}

			levels = new List<NameLevel>();
			for (NamespaceDeclaration declaration = scope; declaration != null; declaration = declaration.Parent)
			{
				string fullName = GetFullName(declaration);
				levels.Add(new NameLevel(fullName, declaration));
				if (declaration.IsCompilationUnit)
				{
					break;
				}

				int parentLength = GetFullName(declaration.Parent).Length;
				for (int dot = fullName.LastIndexOf('.'); dot > parentLength; dot = fullName.LastIndexOf('.', dot - 1))
				{
					levels.Add(new NameLevel(fullName.Substring(0, dot), null));
				}
			}

			_levels.Add(scope, levels);
			return levels;
		}

		private sealed class NameLevel
		{
			public string Namespace { get; }
			public NamespaceDeclaration Declaration { get; }

			public NameLevel(string namespaceName, NamespaceDeclaration declaration)
			{
				Namespace = namespaceName;
				Declaration = declaration;
			}
		}
	}
}
