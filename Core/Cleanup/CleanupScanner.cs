using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupScanner
	{
		private const string GeneratedFileSuffix = ".g.cs";
		private const int MaxBaseDepth = 32;

		private readonly CleanupScanInput _input;
		private readonly CurrentCodeClasses _classes;
		private readonly CleanupSearchScope _scope;
		private readonly List<ItemSearch> _searches = new();
		private readonly Dictionary<string, List<ItemSearch>> _searchesByName = new(StringComparer.Ordinal);
		private readonly List<ScannedFile> _candidates = new();
		private readonly Dictionary<string, ScannedFile> _candidatesByPath = new(StringComparer.Ordinal);
		private readonly Dictionary<string, bool> _declaredClassLike = new(StringComparer.Ordinal);
		private NameResolver _resolver;

		private CleanupScanner(CleanupScanInput input)
		{
			_input = input;
			_classes = new CurrentCodeClasses(input.Registries, input.GeneratedCategories);
			_scope = CleanupSearchScope.Create(_classes, input.Items);
			foreach (CleanupItem item in input.Items)
			{
				var search = new ItemSearch(item);
				_searches.Add(search);
				if (item.IsConstant || item.IsClass)
				{
					if (!_searchesByName.TryGetValue(item.Name, out List<ItemSearch> searches))
					{
						searches = new List<ItemSearch>();
						_searchesByName.Add(item.Name, searches);
					}

					searches.Add(search);
				}
			}
		}

		public static CleanupScan Scan(CleanupScanInput input)
		{
			if (input == null)
			{
				throw new ArgumentNullException(nameof(input));
			}

			return new CleanupScanner(input).Run();
		}

		private CleanupScan Run()
		{
			var writableGuids = new HashSet<Guid>(_input.Registries
				.Where(r => !r.IsReadOnly)
				.Select(r => r.Model.DataGuid));
			List<CleanupSourceFile> files = _input.Files
				.Where(f => !IsOwnedGeneratedFile(f, writableGuids))
				.OrderBy(f => f.Path, StringComparer.Ordinal)
				.ToList();
			foreach (CleanupSourceFile file in files)
			{
				if (!file.IsDecoded)
				{
					CheckUnreadable(file);
				}
			}

			List<CleanupSourceFile> decoded = files.Where(f => f.IsDecoded).ToList();
			SelectCandidates(decoded);
			BuildResolver();
			foreach (ItemSearch search in _searches)
			{
				if (search.Item.IsConstant)
				{
					FindReachingDeclarations(search);
				}
			}

			foreach (ScannedFile file in _candidates)
			{
				FindReferences(file);
			}

			FindStringWarnings(decoded);
			return BuildScan();
		}

		private static bool IsOwnedGeneratedFile(CleanupSourceFile file, HashSet<Guid> writableGuids)
		{
			if (!file.Path.EndsWith(GeneratedFileSuffix, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			GeneratedFileHeader header = GeneratedFileHeader.Read(file.Text);
			return header.IsAidFile && header.RegistryGuids.Any(writableGuids.Contains);
		}

		private void CheckUnreadable(CleanupSourceFile file)
		{
			foreach (ItemSearch search in _searches)
			{
				string name = search.Item.Name;
				bool isSearched = search.Item.IsConstant || search.Item.IsClass;
				if (isSearched && (!IsAscii(name) || file.Text.IndexOf(name, StringComparison.Ordinal) >= 0))
				{
					search.Files.Add(file.Path);
				}
			}
		}

		private void SelectCandidates(List<CleanupSourceFile> files)
		{
			var names = new HashSet<string>(_scope.SearchNames, StringComparer.Ordinal);
			List<string> newNames = names.ToList();
			List<CleanupSourceFile> pending = files;
			while (newNames.Count > 0 && pending.Count > 0)
			{
				var remaining = new List<CleanupSourceFile>();
				foreach (CleanupSourceFile file in pending)
				{
					if (newNames.Any(n => file.Text.IndexOf(n, StringComparison.Ordinal) >= 0))
					{
						var scanned = new ScannedFile(file);
						_candidates.Add(scanned);
						_candidatesByPath.Add(file.Path, scanned);
					}
					else
					{
						remaining.Add(file);
					}
				}

				pending = remaining;
				newNames = FindDerivedClassNames(names);
				names.UnionWith(newNames);
			}

			_candidates.Sort((left, right) => string.CompareOrdinal(left.Source.Path, right.Source.Path));
		}

		private List<string> FindDerivedClassNames(HashSet<string> names)
		{
			var derived = new List<string>();
			foreach (ScannedFile file in _candidates)
			{
				foreach (TypeDeclaration type in file.Structure.Types)
				{
					bool isDerived = type.IsClassLike && !names.Contains(type.Name)
						&& type.BaseTypes.Any(b => b.Segments.Any(names.Contains));
					if (isDerived && !derived.Contains(type.Name))
					{
						derived.Add(type.Name);
					}
				}
			}

			return derived;
		}

		private void BuildResolver()
		{
			var otherTypes = new List<string>();
			var namespaces = new List<string>();
			foreach (ScannedFile file in _candidates)
			{
				namespaces.AddRange(file.Structure.Namespaces.Select(n => n.FullName));
				foreach (TypeDeclaration type in file.Structure.Types)
				{
					if (type.Arity != 0)
					{
						continue;
					}

					string fullName = NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name);
					otherTypes.Add(fullName);
					_declaredClassLike[fullName] = type.IsClassLike
						|| (_declaredClassLike.TryGetValue(fullName, out bool isClassLike) && isClassLike);
				}
			}

			otherTypes.AddRange(_input.CompiledTypes.Select(t => t.FullName));
			var world = new NameWorld(_classes.Table, otherTypes, namespaces);
			_resolver = new NameResolver(world, new Dictionary<NamespaceDeclaration, string>());
		}

		private void FindReachingDeclarations(ItemSearch search)
		{
			bool isChanged = true;
			while (isChanged)
			{
				isChanged = false;
				foreach (ScannedFile file in _candidates)
				{
					foreach (TypeDeclaration type in file.Structure.Types)
					{
						string key = DeclarationKey(type);
						if (type.IsClassLike && !search.ReachingDeclarations.Contains(key)
							&& Reaches(file, type, search))
						{
							search.ReachingDeclarations.Add(key);
							isChanged = true;
						}
					}
				}
			}
		}

		private bool Reaches(ScannedFile file, TypeDeclaration type, ItemSearch search)
		{
			if (type.Arity == 0 && IsPartOfReachingClass(file, type, search))
			{
				return true;
			}

			foreach (QualifiedName baseType in type.BaseTypes)
			{
				if (BaseReaches(type.Declaration, baseType, search))
				{
					return true;
				}
			}

			return false;
		}

		private bool IsPartOfReachingClass(ScannedFile file, TypeDeclaration type, ItemSearch search)
		{
			string fullName = NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name);
			if (!_classes.Table.TryGet(fullName, out CodeClass codeClass))
			{
				return false;
			}

			string assemblyName = file.Source.AssemblyName;
			IReadOnlyCollection<string> assemblies = _classes.AssembliesOf(fullName);
			bool isSameAssembly = assemblyName.Length == 0 || assemblies.Count == 0
				|| assemblies.Contains(assemblyName, StringComparer.Ordinal);
			return isSameAssembly && _classes.Table.MayFind(codeClass, search.Item.Name, search.Item.EntryID);
		}

		private bool BaseReaches(NamespaceDeclaration scope, QualifiedName baseType, ItemSearch search)
		{
			if (baseType.IsAliasQualified)
			{
				return true;
			}

			if (baseType.IsGeneric)
			{
				return IsReachingGenericClass(baseType.Segments[baseType.Segments.Count - 1], search);
			}

			NameResolution resolution = _resolver.Resolve(scope, false, baseType.IsGlobal, baseType.Segments);
			return QualifierReaches(resolution, baseType.Segments, search, false);
		}

		private bool IsReachingGenericClass(string name, ItemSearch search)
		{
			foreach (ScannedFile file in _candidates)
			{
				foreach (TypeDeclaration type in file.Structure.Types)
				{
					if (type.Arity > 0 && string.Equals(type.Name, name, StringComparison.Ordinal)
						&& search.ReachingDeclarations.Contains(DeclarationKey(type)))
					{
						return true;
					}
				}
			}

			return false;
		}

		private bool QualifierReaches(NameResolution resolution, IReadOnlyList<string> segments, ItemSearch search,
			bool isAnyDeclaredClass)
		{
			switch (resolution.Kind)
			{
				case NameResolutionKind.Ambiguous:
					return true;
				case NameResolutionKind.GeneratedClass:
					if (resolution.SegmentCount < segments.Count)
					{
						return !DeclaresConstant(resolution.Class, segments[resolution.SegmentCount]);
					}

					return _classes.Table.MayFind(resolution.Class, search.Item.Name, search.Item.EntryID);
				case NameResolutionKind.OtherType:
					if (resolution.FullName.Length == 0 || resolution.SegmentCount < segments.Count
						|| !_declaredClassLike.TryGetValue(resolution.FullName, out bool isClassLike))
					{
						return true;
					}

					return isClassLike && (isAnyDeclaredClass
						|| search.ReachingDeclarations.Contains(resolution.FullName + "`0"));
				default:
					return false;
			}
		}

		private bool DeclaresConstant(CodeClass codeClass, string member)
		{
			CodeClass current = codeClass;
			for (int depth = 0; current != null && depth < MaxBaseDepth; depth++)
			{
				if (current.DeclaresConstant(member))
				{
					return true;
				}

				_classes.Table.TryGet(current.BaseFullName, out current);
			}

			return false;
		}

		private void FindReferences(ScannedFile file)
		{
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			bool[] excluded = FindExcludedTokens(file);
			UsingDirective[] usings = MapUsingDirectives(file);
			for (int i = 0; i < tokens.Count; i++)
			{
				if (excluded[i] || !tokens[i].IsIdentifier()
					|| !_searchesByName.TryGetValue(tokens[i].Text, out List<ItemSearch> searches))
				{
					continue;
				}

				foreach (ItemSearch search in searches)
				{
					if (search.Item.IsConstant && usings[i] != null)
					{
						continue;
					}

					int firstToken;
					bool isReference = search.Item.IsConstant
						? IsConstantReference(file, i, search, out firstToken)
						: IsClassReference(file, i, usings[i], search, out firstToken);
					if (isReference)
					{
						search.References.Add(file.CreateReference(firstToken, i));
					}
				}
			}
		}

		private static bool[] FindExcludedTokens(ScannedFile file)
		{
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			var excluded = new bool[tokens.Count];
			foreach (NamespaceDeclaration declaration in file.Structure.Namespaces)
			{
				for (int i = Math.Max(0, declaration.FirstNameToken); i <= declaration.LastNameToken; i++)
				{
					excluded[i] = true;
				}
			}

			foreach (UsingDirective directive in file.Structure.Usings)
			{
				if (directive.Kind != UsingDirectiveKind.Alias)
				{
					continue;
				}

				for (int i = directive.FirstToken; i < directive.Target.FirstToken; i++)
				{
					excluded[i] = true;
				}
			}

			return excluded;
		}

		private static UsingDirective[] MapUsingDirectives(ScannedFile file)
		{
			var usings = new UsingDirective[file.Tokens.Count];
			foreach (UsingDirective directive in file.Structure.Usings)
			{
				for (int i = directive.FirstToken; i <= directive.LastToken && i < usings.Length; i++)
				{
					usings[i] = directive;
				}
			}

			return usings;
		}

		private bool IsConstantReference(ScannedFile file, int index, ItemSearch search, out int firstToken)
		{
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			firstToken = index;
			CSharpToken previous = index > 0 ? tokens[index - 1] : null;
			if (previous == null)
			{
				return IsBareConstantReference(file, index, search);
			}

			if (previous.IsPunctuation("::"))
			{
				bool isQualified = index >= 2 && tokens[index - 2].IsIdentifier();
				firstToken = isQualified ? index - 2 : index;
				return isQualified && !tokens[index - 2].IsIdentifier("global");
			}

			if (previous.IsPunctuation("."))
			{
				return IsQualifiedConstantReference(file, index, search, out firstToken);
			}

			return !previous.IsPunctuation("->") && IsBareConstantReference(file, index, search);
		}

		private bool IsQualifiedConstantReference(ScannedFile file, int index, ItemSearch search, out int firstToken)
		{
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			firstToken = index;
			int j = index - 2;
			if (j < 0 || !tokens[j].IsIdentifier())
			{
				return j >= 0 && tokens[j].IsPunctuation(">");
			}

			while (j >= 2 && tokens[j - 1].IsPunctuation(".") && tokens[j - 2].IsIdentifier())
			{
				j -= 2;
			}

			firstToken = j;
			bool isGlobal = false;
			if (j >= 2 && tokens[j - 1].IsPunctuation("::") && tokens[j - 2].IsIdentifier())
			{
				firstToken = j - 2;
				if (!tokens[j - 2].IsIdentifier("global"))
				{
					return true;
				}

				isGlobal = true;
			}
			else if (j >= 1 && tokens[j - 1].IsPunctuation("."))
			{
				return j >= 2 && tokens[j - 2].IsPunctuation(">");
			}
			else if (j >= 1 && (tokens[j - 1].IsPunctuation("->") || tokens[j - 1].IsPunctuation("::")))
			{
				return false;
			}

			List<string> segments = Segments(tokens, j, index - 2);
			NameResolution resolution = _resolver.Resolve(file.Structure.GetScope(index), false, isGlobal, segments);
			return QualifierReaches(resolution, segments, search, true);
		}

		private bool IsBareConstantReference(ScannedFile file, int index, ItemSearch search)
		{
			foreach (UsingDirective directive in file.Structure.Usings)
			{
				if (directive.Kind == UsingDirectiveKind.Static && UsingStaticReaches(directive, search))
				{
					return true;
				}
			}

			foreach (TypeDeclaration type in file.Structure.Types)
			{
				bool isInBody = type.BodyOpenToken >= 0 && index > type.BodyOpenToken && index < type.BodyCloseToken;
				if (isInBody && type.IsClassLike && search.ReachingDeclarations.Contains(DeclarationKey(type)))
				{
					return true;
				}
			}

			return false;
		}

		private bool UsingStaticReaches(UsingDirective directive, ItemSearch search)
		{
			QualifiedName target = directive.Target;
			if (target.IsAliasQualified || target.IsGeneric)
			{
				return true;
			}

			NameResolution resolution = _resolver.Resolve(directive.Declaration, true, target.IsGlobal,
				target.Segments);
			return QualifierReaches(resolution, target.Segments, search, true);
		}

		private bool IsClassReference(ScannedFile file, int index, UsingDirective directive, ItemSearch search,
			out int firstToken)
		{
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			int j = index;
			while (j >= 2 && tokens[j - 1].IsPunctuation(".") && tokens[j - 2].IsIdentifier())
			{
				j -= 2;
			}

			firstToken = j;
			bool isGlobal = false;
			if (j >= 2 && tokens[j - 1].IsPunctuation("::") && tokens[j - 2].IsIdentifier())
			{
				firstToken = j - 2;
				if (!tokens[j - 2].IsIdentifier("global"))
				{
					return true;
				}

				isGlobal = true;
			}
			else if (j >= 1 && (tokens[j - 1].IsPunctuation(".") || tokens[j - 1].IsPunctuation("->")
				|| tokens[j - 1].IsPunctuation("::")))
			{
				return false;
			}

			List<string> segments = Segments(tokens, j, index);
			NamespaceDeclaration scope = directive != null ? directive.Declaration : file.Structure.GetScope(index);
			NameResolution resolution = _resolver.Resolve(scope, directive != null, isGlobal, segments);
			if (resolution.Kind == NameResolutionKind.Ambiguous)
			{
				return segments.Count == 1 && resolution.Candidates.Contains(search.Item.FullName);
			}

			return resolution.IsClass(search.Item.FullName, segments.Count);
		}

		private void FindStringWarnings(List<CleanupSourceFile> files)
		{
			List<ItemSearch> aliases = _searches.Where(s => s.Item.Kind == CleanupItemKind.ObsoleteAlias).ToList();
			if (aliases.Count == 0)
			{
				return;
			}

			foreach (CleanupSourceFile source in files)
			{
				List<ItemSearch> present = aliases
					.Where(s => source.Text.IndexOf(s.Item.Name, StringComparison.OrdinalIgnoreCase) >= 0)
					.ToList();
				if (present.Count == 0)
				{
					continue;
				}

				ScannedFile file = _candidatesByPath.TryGetValue(source.Path, out ScannedFile candidate)
					? candidate
					: new ScannedFile(source);
				foreach (ItemSearch search in present)
				{
					FindStringWarnings(file, search);
				}
			}
		}

		private static void FindStringWarnings(ScannedFile file, ItemSearch search)
		{
			string text = file.Source.Text;
			var literalStarts = new HashSet<int>();
			foreach (StringLiteralText literal in file.Strings)
			{
				if (!literalStarts.Contains(literal.LiteralStart)
					&& StringLiteralDecoder.ContainsWord(StringLiteralDecoder.Decode(text, literal), search.Item.Name))
				{
					literalStarts.Add(literal.LiteralStart);
					search.Warnings.Add(file.CreateReference(literal.LiteralStart,
						text.Substring(literal.Start, literal.End - literal.Start)));
				}
			}
		}

		private CleanupScan BuildScan()
		{
			var removable = new List<CleanupRemovableItem>();
			var kept = new List<CleanupKeptItem>();
			foreach (ItemSearch search in _searches)
			{
				if (search.References.Count > 0)
				{
					kept.Add(new CleanupKeptItem(search.Item, CleanupKeepReason.References,
						CleanupTexts.References(search.References), search.References, search.Files));
				}
				else if (search.Files.Count > 0)
				{
					kept.Add(new CleanupKeptItem(search.Item, CleanupKeepReason.UnreadableFile,
						CleanupTexts.UnreadableFiles(search.Files), search.References, search.Files));
				}
				else
				{
					removable.Add(new CleanupRemovableItem(search.Item, search.Warnings));
				}
			}

			KeepClassesOfKeptConstants(removable, kept);
			return new CleanupScan(removable, kept, _scope);
		}

		private static void KeepClassesOfKeptConstants(List<CleanupRemovableItem> removable,
			List<CleanupKeptItem> kept)
		{
			foreach (CleanupRemovableItem item in removable.ToList())
			{
				CleanupKeptItem constant = kept.FirstOrDefault(k => item.Item.Carries(k.Item));
				if (constant != null)
				{
					removable.Remove(item);
					kept.Add(CleanupKeptItem.Because(item.Item, CleanupKeepReason.Dependency,
						CleanupTexts.KeptConstant(constant.Item)));
				}
			}
		}

		private static List<string> Segments(IReadOnlyList<CSharpToken> tokens, int first, int last)
		{
			var segments = new List<string>();
			for (int k = first; k <= last; k += 2)
			{
				segments.Add(tokens[k].Text);
			}

			return segments;
		}

		private static string DeclarationKey(TypeDeclaration type)
		{
			return NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name) + "`"
				+ type.Arity.ToString(CultureInfo.InvariantCulture);
		}

		private static bool IsAscii(string name)
		{
			return name.All(c => c < 128);
		}

		private sealed class ItemSearch
		{
			public CleanupItem Item { get; }
			public List<CleanupReference> References { get; } = new();
			public List<string> Files { get; } = new();
			public List<CleanupReference> Warnings { get; } = new();
			public HashSet<string> ReachingDeclarations { get; } = new(StringComparer.Ordinal);

			public ItemSearch(CleanupItem item)
			{
				Item = item;
			}
		}

		private sealed class ScannedFile
		{
			public CleanupSourceFile Source { get; }
			public IReadOnlyList<CSharpToken> Tokens { get; }
			public IReadOnlyList<StringLiteralText> Strings { get; }
			public SourceStructure Structure { get; }
			public LineMap Lines { get; }

			public ScannedFile(CleanupSourceFile source)
			{
				Source = source;
				CSharpLexResult lexed = CSharpLexer.Lex(source.Text);
				Tokens = lexed.Tokens;
				Strings = lexed.Strings;
				Structure = SourceStructure.Parse(Tokens);
				Lines = new LineMap(source.Text);
			}

			public CleanupReference CreateReference(int firstToken, int lastToken)
			{
				int start = Tokens[firstToken].Start;
				return CreateReference(start, Source.Text.Substring(start, Tokens[lastToken].End - start));
			}

			public CleanupReference CreateReference(int position, string text)
			{
				return new CleanupReference(Source.Path, Lines.GetLine(position), Lines.GetColumn(position), text);
			}
		}
	}
}
