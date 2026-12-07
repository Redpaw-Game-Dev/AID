using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeRewritePlanner
	{
		private const string GlobalPrefix = "global::";
		private const string GeneratedFileSuffix = ".g.cs";
		private const int MaxBaseDepth = 32;

		private readonly CodeRewriteInput _input;
		private readonly CodeRewriteTransition _transition;
		private readonly Dictionary<ulong, EntryRename> _entryRenames = new();
		private readonly Dictionary<string, ClassRename> _classRenames = new(StringComparer.Ordinal);
		private readonly Dictionary<ulong, EntryMove> _entryMoves = new();
		private readonly List<SourceFile> _files = new();
		private readonly Dictionary<NamespaceDeclaration, string> _renamedNamespaces = new();
		private readonly List<RenamedPartialPart> _renamedPartials = new();
		private readonly List<SkippedReference> _skipped = new();
		private readonly List<RewriteProblem> _problems = new();
		private readonly HashSet<string> _movedNames = new(StringComparer.Ordinal);
		private readonly Dictionary<string, WrittenClass> _writtenClasses = new(StringComparer.Ordinal);
		private readonly Dictionary<string, List<WrittenClass>> _writtenClassesByName = new(StringComparer.Ordinal);
		private readonly Dictionary<SourceFile, HashSet<string>> _freeNames = new();
		private readonly Dictionary<string, bool> _declaredInTypes = new(StringComparer.Ordinal);
		private NameResolver _before;
		private NameResolver _after;

		private CodeRewritePlanner(CodeRewriteInput input)
		{
			_input = input;
			_transition = input.Transition;
			foreach (EntryRename rename in _transition.EntryRenames)
			{
				_entryRenames.TryAdd(rename.EntryID, rename);
			}

			foreach (ClassRename rename in _transition.ClassRenames)
			{
				_classRenames.TryAdd(rename.OldFullName, rename);
			}

			foreach (EntryMove move in _transition.EntryMoves)
			{
				_entryMoves.TryAdd(move.EntryID, move);
			}

			CollectMovedNames();
		}

		public static CodeRewritePlan Plan(CodeRewriteInput input)
		{
			if (input == null)
			{
				throw new ArgumentNullException(nameof(input));
			}

			return input.Transition.HasRenames ? new CodeRewritePlanner(input).CreatePlan() : CodeRewritePlan.Empty;
		}

		private CodeRewritePlan CreatePlan()
		{
			foreach (RewriteSourceFile source in _input.Files.OrderBy(f => f.Path, StringComparer.Ordinal))
			{
				if (!IsOwnedGeneratedFile(source))
				{
					_files.Add(new SourceFile(source));
				}
			}

			List<string> otherTypes = CollectDeclaredTypes()
				.Concat(_input.CompiledTypes.Select(t => t.FullName))
				.ToList();
			List<string> namespaces = _files
				.SelectMany(f => f.Structure.Namespaces)
				.Select(n => n.FullName)
				.ToList();
			var noRenamedNamespaces = new Dictionary<NamespaceDeclaration, string>();
			_before = new NameResolver(new NameWorld(_transition.BeforeClasses, otherTypes, namespaces),
				noRenamedNamespaces);
			foreach (SourceFile file in _files)
			{
				RenamePartials(file);
			}

			_after = new NameResolver(new NameWorld(_transition.AfterClasses, otherTypes, namespaces),
				_renamedNamespaces);
			CollectWrittenClasses();
			foreach (SourceFile file in _files)
			{
				RewriteReferences(file);
			}

			QualifyMovedSimpleNames();
			return BuildPlan();
		}

		private void CollectMovedNames()
		{
			if (_entryMoves.Count == 0)
			{
				return;
			}

			foreach (GenerationRegistry registry in _transition.Before)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					foreach (EntryModel entry in category.Entries)
					{
						if (_entryMoves.ContainsKey(entry.ID))
						{
							_movedNames.Add(entry.Alias);
							_movedNames.UnionWith(entry.ObsoleteAliases);
						}
					}
				}
			}
		}

		private IEnumerable<string> CollectDeclaredTypes()
		{
			foreach (SourceFile file in _files)
			{
				foreach (TypeDeclaration type in file.Structure.Types)
				{
					if (type.Arity == 0)
					{
						yield return NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name);
					}
				}
			}
		}

		private void RenamePartials(SourceFile file)
		{
			foreach (TypeDeclaration type in file.Structure.Types)
			{
				if (type.Kind != TypeDeclarationKind.Class || !type.IsPartial || type.Arity != 0)
				{
					continue;
				}

				string fullName = NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name);
				if (_classRenames.TryGetValue(fullName, out ClassRename rename)
					&& string.Equals(file.Source.AssemblyName, rename.TargetAssembly, StringComparison.Ordinal))
				{
					RenamePartial(file, type, rename);
				}
			}
		}

		private void RenamePartial(SourceFile file, TypeDeclaration type, ClassRename rename)
		{
			if (!file.Source.IsWritable)
			{
				var format = "Partial class {0} is in a file AID cannot write, so it cannot be renamed to {1} with "
					+ "its generated part.";
				AddProblem(file, type.NameToken, format, rename.OldFullName, rename.NewFullName);
				return;
			}

			if (rename.IsNamespaceChanged && !TryMoveNamespace(file, type, rename))
			{
				return;
			}

			if (rename.IsNameChanged)
			{
				file.ReplaceIdentifier(type.NameToken, rename.NewName);
				foreach (int constructorToken in type.ConstructorNameTokens)
				{
					file.ReplaceIdentifier(constructorToken, rename.NewName);
				}
			}

			CSharpToken nameToken = file.Tokens[type.NameToken];
			_renamedPartials.Add(new RenamedPartialPart(file.Source.Path, file.Lines.GetLine(nameToken.Start),
				file.Lines.GetColumn(nameToken.Start), rename.OldFullName, rename.NewFullName));
		}

		private bool TryMoveNamespace(SourceFile file, TypeDeclaration type, ClassRename rename)
		{
			NamespaceDeclaration declaration = type.Declaration;
			string outer = declaration.IsCompilationUnit ? string.Empty : declaration.Parent.FullName;
			string reason = null;
			if (declaration.IsCompilationUnit)
			{
				reason = "it is declared outside a namespace declaration";
			}
			else if (declaration.Types.Count > 1 || declaration.Children.Count > 0)
			{
				reason = "its namespace declaration also contains other declarations";
			}
			else if (outer.Length > 0 && !rename.NewNamespace.StartsWith(outer + ".", StringComparison.Ordinal))
			{
				reason = "the new namespace does not start with the enclosing namespace " + outer;
			}
			else if (rename.NewNamespace.Length == 0)
			{
				reason = "the new namespace is the global namespace";
			}

			if (reason != null)
			{
				var format = "Partial class {0} cannot move to namespace {1}: {2}. Move it into a namespace "
					+ "declaration of its own first.";
				AddProblem(file, type.NameToken, format, rename.OldFullName, rename.NewNamespace, reason);
				return false;
			}

			string relative = outer.Length == 0 ? rename.NewNamespace : rename.NewNamespace.Substring(outer.Length + 1);
			file.Replace(declaration.FirstNameToken, declaration.LastNameToken, relative);
			_renamedNamespaces[declaration] = relative;
			return true;
		}

		private void RewriteReferences(SourceFile file)
		{
			TypePositions positions = file.Positions;
			IReadOnlyList<bool> excluded = file.ExcludedTokens;
			foreach (UsingDirective directive in file.Structure.Usings)
			{
				QualifiedName target = directive.Target;
				if (directive.Kind != UsingDirectiveKind.Namespace && !target.IsAliasQualified && !target.IsGeneric)
				{
					var site = new NameSite(directive.Declaration, true, target.FirstToken, target.IsGlobal,
						target.SegmentTokens);
					RewriteName(file, positions, site);
				}
			}

			for (int i = 0; i < file.Tokens.Count; i++)
			{
				if (!excluded[i] && TryCreateSite(file, positions, i, out NameSite site))
				{
					RewriteName(file, positions, site);
				}
			}
		}

		private void CollectWrittenClasses()
		{
			if (_entryMoves.Count == 0)
			{
				return;
			}

			foreach (SourceFile file in _files)
			{
				foreach (TypeDeclaration type in file.Structure.Types)
				{
					if (!type.IsClassLike || type.BodyOpenToken < 0)
					{
						continue;
					}

					string fullName = NamespaceDeclaration.Combine(type.Declaration.FullName, type.Name);
					string key = WrittenClass.CreateKey(file.Source.AssemblyName, fullName, type.Arity);
					if (!_writtenClasses.TryGetValue(key, out WrittenClass writtenClass))
					{
						writtenClass = new WrittenClass(key, type.Name, fullName, file.Source.AssemblyName, type.Arity);
						AddWrittenClass(writtenClass);
					}

					writtenClass.AddPart(ClassifyPart(file, type, writtenClass));
				}
			}

			foreach (WrittenClass writtenClass in _writtenClasses.Values)
			{
				ResolveWrittenClass(writtenClass, 0);
			}
		}

		private WrittenPart ClassifyPart(SourceFile file, TypeDeclaration type, WrittenClass writtenClass)
		{
			var part = new WrittenPart(file, type);
			int end = Math.Min(type.BodyCloseToken, file.Tokens.Count);
			for (int i = type.BodyOpenToken + 1; i < end; i++)
			{
				CSharpToken token = file.Tokens[i];
				if (!token.IsIdentifier() || !_movedNames.Contains(token.Text))
				{
					continue;
				}

				SimpleNameUse use = SimpleNameContext.Classify(file.Tokens, file.Positions, i);
				switch (use)
				{
					case SimpleNameUse.Declaration:
						writtenClass.Declared.Add(token.Text);
						break;
					case SimpleNameUse.Type:
						writtenClass.Types.Add(token.Text);
						break;
					case SimpleNameUse.Value:
					case SimpleNameUse.ValueOrType:
					case SimpleNameUse.Unsure:
						part.AddUse(i, use);
						break;
				}
			}

			return part;
		}

		private void ResolveWrittenClass(WrittenClass writtenClass, int depth)
		{
			if (writtenClass.IsResolved || writtenClass.IsResolving || depth > MaxBaseDepth)
			{
				return;
			}

			writtenClass.IsResolving = true;
			writtenClass.MemberClass = FindMemberClass(writtenClass, depth);
			writtenClass.IsResolving = false;
			writtenClass.IsResolved = true;
		}

		private void AddWrittenClass(WrittenClass writtenClass)
		{
			_writtenClasses.Add(writtenClass.Key, writtenClass);
			if (!_writtenClassesByName.TryGetValue(writtenClass.FullName, out List<WrittenClass> sameName))
			{
				sameName = new List<WrittenClass>();
				_writtenClassesByName.Add(writtenClass.FullName, sameName);
			}

			sameName.Add(writtenClass);
		}

		private CodeClass FindMemberClass(WrittenClass writtenClass, int depth)
		{
			string fullName = writtenClass.FullName;
			bool isGeneratedPart = writtenClass.Arity == 0 && writtenClass.Parts.Any(IsPartialClass)
				&& _transition.IsGeneratedBeforeIn(fullName, writtenClass.AssemblyName);
			if (isGeneratedPart && _transition.BeforeClasses.TryGet(fullName, out CodeClass generated))
			{
				PoolGeneratedParts(writtenClass, generated);
				return generated;
			}

			foreach (WrittenPart part in writtenClass.Parts)
			{
				if (part.Type.BaseTypes.Count == 0)
				{
					continue;
				}

				CodeClass memberClass = FindBaseMemberClass(writtenClass, part, depth);
				if (memberClass != null)
				{
					return memberClass;
				}
			}

			return null;
		}

		private CodeClass FindBaseMemberClass(WrittenClass writtenClass, WrittenPart part, int depth)
		{
			QualifiedName baseType = part.Type.BaseTypes[0];
			if (baseType.IsAliasQualified || baseType.IsGeneric)
			{
				return null;
			}

			NameResolution resolution = _before.Resolve(part.Type.Declaration, false, baseType.IsGlobal,
				baseType.Segments);
			if (resolution.SegmentCount != baseType.Segments.Count)
			{
				return null;
			}

			if (resolution.Kind == NameResolutionKind.GeneratedClass)
			{
				PoolGeneratedParts(writtenClass, resolution.Class);
				return resolution.Class;
			}

			if (resolution.Kind != NameResolutionKind.OtherType)
			{
				return null;
			}

			WrittenClass baseClass = FindWrittenClass(resolution.FullName, writtenClass.AssemblyName);
			if (baseClass == null || baseClass == writtenClass)
			{
				return null;
			}

			ResolveWrittenClass(baseClass, depth + 1);
			if (baseClass.MemberClass == null)
			{
				return null;
			}

			writtenClass.Declared.UnionWith(baseClass.Declared);
			writtenClass.Types.UnionWith(baseClass.Types);
			return baseClass.MemberClass;
		}

		private void PoolGeneratedParts(WrittenClass writtenClass, CodeClass generated)
		{
			CodeClass current = generated;
			for (int depth = 0; current != null && depth < MaxBaseDepth; depth++)
			{
				if (_writtenClassesByName.TryGetValue(current.FullName, out List<WrittenClass> sameName))
				{
					foreach (WrittenClass generatedPart in sameName)
					{
						if (generatedPart != writtenClass && generatedPart.Arity == 0
							&& generatedPart.Parts.Any(IsPartialClass)
							&& _transition.IsGeneratedBeforeIn(current.FullName, generatedPart.AssemblyName))
						{
							writtenClass.Declared.UnionWith(generatedPart.Declared);
							writtenClass.Types.UnionWith(generatedPart.Types);
						}
					}
				}

				_transition.BeforeClasses.TryGet(current.BaseFullName, out current);
			}
		}

		private static bool IsPartialClass(WrittenPart part)
		{
			return part.Type.Kind == TypeDeclarationKind.Class && part.Type.IsPartial;
		}

		private WrittenClass FindWrittenClass(string fullName, string assemblyName)
		{
			string key = WrittenClass.CreateKey(assemblyName, fullName, 0);
			if (_writtenClasses.TryGetValue(key, out WrittenClass found))
			{
				return found;
			}

			if (!_writtenClassesByName.TryGetValue(fullName, out List<WrittenClass> sameName))
			{
				return null;
			}

			WrittenClass match = null;
			foreach (WrittenClass candidate in sameName)
			{
				if (candidate.Arity != 0)
				{
					continue;
				}

				if (match != null)
				{
					return null;
				}

				match = candidate;
			}

			return match;
		}

		private void QualifyMovedSimpleNames()
		{
			foreach (WrittenClass writtenClass in _writtenClasses.Values.OrderBy(c => c.Key, StringComparer.Ordinal))
			{
				if (writtenClass.MemberClass == null)
				{
					continue;
				}

				foreach (WrittenPart part in writtenClass.Parts)
				{
					foreach (KeyValuePair<int, SimpleNameUse> use in part.Uses)
					{
						QualifyMovedSimpleName(writtenClass, part.File, use.Key, use.Value);
					}
				}
			}
		}

		private void QualifyMovedSimpleName(WrittenClass writtenClass, SourceFile file, int index, SimpleNameUse use)
		{
			string alias = file.Tokens[index].Text;
			if (!IsMoved(writtenClass.MemberClass, alias, out EntryMove move))
			{
				return;
			}

			string format = null;
			if (writtenClass.Declared.Contains(alias))
			{
				format = "{0} may refer to a local, parameter or member named {0} in {1} instead of the constant that "
					+ "moved to {2}; the reference is left unchanged.";
			}
			else if (use == SimpleNameUse.Unsure)
			{
				format = "{0} in {1} cannot be told apart from a type or another symbol here, so it is not qualified "
					+ "as the constant that moved to {2}; the reference is left unchanged.";
			}
			else if (use == SimpleNameUse.ValueOrType && (writtenClass.Types.Contains(alias)
				|| IsTypeKnown(file.Structure.GetScope(index), alias)))
			{
				format = "{0} in {1} may refer to the type {0} here instead of the constant that moved to {2}; the "
					+ "reference is left unchanged.";
			}

			if (format != null)
			{
				AddSkipped(file, index, index, format, alias, writtenClass.Name, move.NewFullName);
				return;
			}

			AddMovedQualifier(file, index, move);
		}

		private bool IsTypeKnown(NamespaceDeclaration scope, string name)
		{
			NameResolution resolution = _before.Resolve(scope, false, false, new[] { name });
			return resolution.Kind == NameResolutionKind.GeneratedClass
				|| resolution.Kind == NameResolutionKind.OtherType || resolution.Kind == NameResolutionKind.Ambiguous;
		}

		private void AddMovedQualifier(SourceFile file, int index, EntryMove move)
		{
			NamespaceDeclaration scope = file.Structure.GetScope(index);
			string alias = file.Tokens[index].Text;
			foreach (WrittenName option in CreateMovedQualifiers(move, false, true))
			{
				if (RefersToMovedEntry(scope, option, alias, move))
				{
					string prefix = option.IsGlobal ? GlobalPrefix : string.Empty;
					string qualifier = prefix + string.Join(".", option.Segments);
					file.Replace(index, index, qualifier + "." + file.TextOf(index, index));
					return;
				}
			}

			var format = "{0} moved to {1}, but no qualifier refers to {1} here; the reference is left unchanged.";
			AddSkipped(file, index, index, format, alias, move.NewFullName);
		}

		private static bool[] FindExcludedTokens(SourceFile file)
		{
			var excluded = new bool[file.Tokens.Count];
			foreach (UsingDirective directive in file.Structure.Usings)
			{
				IReadOnlyList<int> segments = directive.Target.SegmentTokens;
				MarkRange(excluded, directive.FirstToken, segments[segments.Count - 1]);
			}

			foreach (NamespaceDeclaration declaration in file.Structure.Namespaces)
			{
				if (!declaration.IsCompilationUnit)
				{
					MarkRange(excluded, declaration.FirstNameToken, declaration.LastNameToken);
				}
			}

			return excluded;
		}

		private static void MarkRange(bool[] marks, int first, int last)
		{
			for (int i = Math.Max(0, first); i <= last && i < marks.Length; i++)
			{
				marks[i] = true;
			}
		}

		private static bool TryCreateSite(SourceFile file, TypePositions positions, int index, out NameSite site)
		{
			site = null;
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			if (!tokens[index].IsIdentifier())
			{
				return false;
			}

			if (index > 0)
			{
				CSharpToken previous = tokens[index - 1];
				if (IsMemberSeparator(previous))
				{
					return false;
				}
			}

			bool isGlobal = false;
			int segmentStart = index;
			if (index + 1 < tokens.Count && tokens[index + 1].IsPunctuation("::"))
			{
				if (!tokens[index].IsIdentifier("global") || index + 2 >= tokens.Count
					|| !tokens[index + 2].IsIdentifier())
				{
					return false;
				}

				isGlobal = true;
				segmentStart = index + 2;
			}

			var segmentTokens = new List<int>();
			for (int k = segmentStart; !positions.IsTypeArgumentListStart(k + 1); k += 2)
			{
				segmentTokens.Add(k);
				if (k + 2 >= tokens.Count || !tokens[k + 1].IsPunctuation(".") || !tokens[k + 2].IsIdentifier())
				{
					break;
				}
			}

			if (segmentTokens.Count == 0)
			{
				return false;
			}

			site = new NameSite(file.Structure.GetScope(index), false, index, isGlobal, segmentTokens);
			return true;
		}

		private void RewriteName(SourceFile file, TypePositions positions, NameSite site)
		{
			List<string> segments = site.SegmentTokens.Select(t => file.Tokens[t].Text).ToList();
			NameResolution resolution = _before.Resolve(site.Scope, site.IsUsingTarget, site.IsGlobal, segments);
			if (resolution.Kind == NameResolutionKind.Ambiguous)
			{
				ReportAmbiguity(file, positions, site, resolution);
				return;
			}

			if (resolution.Kind == NameResolutionKind.OtherType)
			{
				RewriteMovedThroughWrittenClass(file, site, resolution, segments);
				return;
			}

			if (resolution.Kind != NameResolutionKind.GeneratedClass)
			{
				return;
			}

			int count = resolution.SegmentCount;
			int last = site.SegmentTokens[count - 1];
			int member = !site.IsUsingTarget && count < site.SegmentTokens.Count ? site.SegmentTokens[count] : -1;
			var written = new WrittenName(site.IsGlobal, segments.GetRange(0, count));
			if (member >= 0 && IsMoved(resolution.Class, file.Tokens[member].Text, out EntryMove move))
			{
				RewriteMovedEntry(file, site, count, member, written, move);
				return;
			}

			bool isClassPosition = site.IsUsingTarget
				? count == site.SegmentTokens.Count
				: member >= 0
					? _transition.BeforeClasses.TryLookup(resolution.Class, file.Tokens[member].Text, out _)
					: positions.IsTypePosition(site.FirstToken, last);
			if (isClassPosition && _classRenames.TryGetValue(resolution.Class.FullName, out ClassRename rename))
			{
				written = RewriteClass(file, site, count, written, rename);
				if (written == null)
				{
					return;
				}
			}

			if (member >= 0)
			{
				RewriteEntry(file, site, resolution.Class, member, written);
			}
		}

		private WrittenName RewriteClass(SourceFile file, NameSite site, int count, WrittenName written,
			ClassRename rename)
		{
			var qualified = new List<string>();
			if (rename.NewNamespace.Length > 0)
			{
				qualified.AddRange(rename.NewNamespace.Split('.'));
			}

			qualified.Add(rename.NewName);
			var options = new List<WrittenName>();
			if (!site.IsGlobal && count == 1)
			{
				options.Add(new WrittenName(false, new List<string> { rename.NewName }));
			}

			if (TryCreateAnchoredName(written, rename, out WrittenName anchored)
				&& !MayBindElsewhere(file, site, written, anchored))
			{
				options.Add(anchored);
			}

			options.Add(new WrittenName(site.IsGlobal, qualified));
			options.Add(new WrittenName(true, qualified));
			foreach (WrittenName option in options)
			{
				NameResolution resolution = _after.Resolve(site.Scope, site.IsUsingTarget, option.IsGlobal,
					option.Segments);
				if (resolution.IsClass(rename.NewFullName, option.Segments.Count))
				{
					ReplaceName(file, site, count, written, option);
					return option;
				}
			}

			int last = site.SegmentTokens[count - 1];
			var format = "{0} cannot be written so that it refers to {1}; the reference is left unchanged.";
			AddSkipped(file, site.FirstToken, last, format, file.TextOf(site.FirstToken, last), rename.NewFullName);
			return null;
		}

		private static bool TryCreateAnchoredName(WrittenName written, ClassRename rename, out WrittenName anchored)
		{
			anchored = null;
			int prefixCount = written.Segments.Count - 1;
			string prefix = string.Join(".", written.Segments.Take(prefixCount));
			string oldNamespace = rename.OldNamespace;
			string anchor;
			if (prefixCount == 0)
			{
				anchor = oldNamespace;
			}
			else if (string.Equals(oldNamespace, prefix, StringComparison.Ordinal))
			{
				anchor = string.Empty;
			}
			else if (oldNamespace.EndsWith("." + prefix, StringComparison.Ordinal))
			{
				anchor = oldNamespace.Substring(0, oldNamespace.Length - prefix.Length - 1);
			}
			else
			{
				return false;
			}

			if (anchor.Length == 0)
			{
				return false;
			}

			string newNamespace = rename.NewNamespace;
			var segments = new List<string>();
			if (newNamespace.StartsWith(anchor + ".", StringComparison.Ordinal))
			{
				segments.AddRange(newNamespace.Substring(anchor.Length + 1).Split('.'));
			}
			else if (!string.Equals(newNamespace, anchor, StringComparison.Ordinal))
			{
				return false;
			}

			segments.Add(rename.NewName);
			anchored = new WrittenName(written.IsGlobal, segments);
			return true;
		}

		private bool MayBindElsewhere(SourceFile file, NameSite site, WrittenName written, WrittenName anchored)
		{
			string leading = anchored.Segments[0];
			if (anchored.Segments.Count == 1 || string.Equals(leading, written.Segments[0], StringComparison.Ordinal))
			{
				return false;
			}

			if (GetFreeNames(file).Contains(leading))
			{
				return true;
			}

			TypeDeclaration type = FindEnclosingType(file, site.FirstToken);
			return type != null && (type.BaseTypes.Count > 0 || type.IsPartial
				|| IsInNestedType(file.Tokens, type, site.FirstToken)) && IsDeclaredInAnyType(leading);
		}

		private static bool IsInNestedType(IReadOnlyList<CSharpToken> tokens, TypeDeclaration type, int tokenIndex)
		{
			var nestedDepths = new Stack<int>();
			int depth = 0;
			bool isInHeader = false;
			for (int i = type.BodyOpenToken + 1; i < tokenIndex && i < tokens.Count; i++)
			{
				CSharpToken token = tokens[i];
				if (IsTypeDeclarationKeyword(token) && i + 1 < tokens.Count && tokens[i + 1].IsIdentifier())
				{
					isInHeader = true;
				}
				else if (token.IsPunctuation("{"))
				{
					depth++;
					if (isInHeader)
					{
						nestedDepths.Push(depth);
						isInHeader = false;
					}
				}
				else if (token.IsPunctuation("}"))
				{
					if (nestedDepths.Count > 0 && nestedDepths.Peek() == depth)
					{
						nestedDepths.Pop();
					}

					depth--;
				}
				else if (token.IsPunctuation(";"))
				{
					isInHeader = false;
				}
			}

			return nestedDepths.Count > 0;
		}

		private static bool IsTypeDeclarationKeyword(CSharpToken token)
		{
			return token.IsKeyword("class") || token.IsKeyword("struct") || token.IsKeyword("interface")
				|| token.IsIdentifier("record");
		}

		private static TypeDeclaration FindEnclosingType(SourceFile file, int tokenIndex)
		{
			foreach (TypeDeclaration type in file.Structure.Types)
			{
				if (type.BodyOpenToken >= 0 && type.BodyOpenToken < tokenIndex && tokenIndex < type.BodyCloseToken)
				{
					return type;
				}
			}

			return null;
		}

		private bool IsDeclaredInAnyType(string name)
		{
			if (_declaredInTypes.TryGetValue(name, out bool isDeclared))
			{
				return isDeclared;
			}

			isDeclared = _files.Any(f => IsDeclaredInTypes(f, name));
			_declaredInTypes.Add(name, isDeclared);
			return isDeclared;
		}

		private static bool IsDeclaredInTypes(SourceFile file, string name)
		{
			foreach (TypeDeclaration type in file.Structure.Types)
			{
				if (type.BodyOpenToken < 0)
				{
					continue;
				}

				int end = Math.Min(type.BodyCloseToken, file.Tokens.Count);
				for (int i = type.BodyOpenToken + 1; i < end; i++)
				{
					if (file.Tokens[i].IsIdentifier(name)
						&& SimpleNameContext.Classify(file.Tokens, file.Positions, i) == SimpleNameUse.Declaration)
					{
						return true;
					}
				}
			}

			return false;
		}

		private HashSet<string> GetFreeNames(SourceFile file)
		{
			if (_freeNames.TryGetValue(file, out HashSet<string> names))
			{
				return names;
			}

			names = new HashSet<string>(StringComparer.Ordinal);
			IReadOnlyList<bool> excluded = file.ExcludedTokens;
			IReadOnlyList<CSharpToken> tokens = file.Tokens;
			for (int i = 0; i < tokens.Count; i++)
			{
				if (excluded[i] || !tokens[i].IsIdentifier() || (i > 0 && IsMemberSeparator(tokens[i - 1]))
					|| IsNamespaceQualifier(file, i))
				{
					continue;
				}

				names.Add(tokens[i].Text);
			}

			_freeNames.Add(file, names);
			return names;
		}

		private bool IsNamespaceQualifier(SourceFile file, int tokenIndex)
		{
			return tokenIndex + 1 < file.Tokens.Count && file.Tokens[tokenIndex + 1].IsPunctuation(".")
				&& _before.IsNamespace(file.Structure.GetScope(tokenIndex), file.Tokens[tokenIndex].Text);
		}

		private static bool IsMemberSeparator(CSharpToken token)
		{
			return token.IsPunctuation(".") || token.IsPunctuation("::") || token.IsPunctuation("->");
		}

		private static void ReplaceName(SourceFile file, NameSite site, int count, WrittenName written,
			WrittenName option)
		{
			int last = site.SegmentTokens[count - 1];
			bool isSameShape = option.IsGlobal == written.IsGlobal && option.Segments.Count == count;
			for (int i = 0; isSameShape && i < count - 1; i++)
			{
				isSameShape = string.Equals(option.Segments[i], written.Segments[i], StringComparison.Ordinal);
			}

			if (isSameShape)
			{
				if (!string.Equals(option.Segments[count - 1], written.Segments[count - 1], StringComparison.Ordinal))
				{
					file.ReplaceIdentifier(last, option.Segments[count - 1]);
				}

				return;
			}

			string text = (option.IsGlobal ? GlobalPrefix : string.Empty) + string.Join(".", option.Segments);
			file.Replace(site.FirstToken, last, text);
		}

		private void RewriteEntry(SourceFile file, NameSite site, CodeClass codeClass, int member,
			WrittenName written)
		{
			string alias = file.Tokens[member].Text;
			if (!_transition.BeforeClasses.TryLookup(codeClass, alias, out ulong id)
				|| !_entryRenames.TryGetValue(id, out EntryRename rename)
				|| !string.Equals(alias, rename.OldAlias, StringComparison.Ordinal))
			{
				return;
			}

			NameResolution resolution = _after.Resolve(site.Scope, false, written.IsGlobal, written.Segments);
			if (resolution.Kind == NameResolutionKind.GeneratedClass
				&& resolution.SegmentCount == written.Segments.Count
				&& _transition.AfterClasses.TryLookup(resolution.Class, rename.NewAlias, out ulong newID)
				&& newID == id)
			{
				file.ReplaceIdentifier(member, rename.NewAlias);
				return;
			}

			var format = "{0} would not refer to the renamed entry as {1}; the reference is left unchanged.";
			AddSkipped(file, site.FirstToken, member, format, file.TextOf(site.FirstToken, member), rename.NewAlias);
		}

		private bool IsMoved(CodeClass codeClass, string alias, out EntryMove move)
		{
			move = null;
			if (_entryMoves.Count == 0 || !_transition.BeforeClasses.TryLookup(codeClass, alias, out ulong id)
				|| !_entryMoves.TryGetValue(id, out EntryMove found))
			{
				return false;
			}

			CodeClassTable after = _transition.AfterClasses;
			if (after.TryGet(codeClass.FullName, out CodeClass afterClass) && after.TryLookup(afterClass, alias,
				out ulong afterID) && afterID == id)
			{
				return false;
			}

			move = found;
			return true;
		}

		private void RewriteMovedEntry(SourceFile file, NameSite site, int count, int member, WrittenName written,
			EntryMove move)
		{
			string alias = file.Tokens[member].Text;
			foreach (WrittenName option in CreateMovedQualifiers(move, site.IsGlobal, count == 1))
			{
				if (RefersToMovedEntry(site.Scope, option, alias, move))
				{
					ReplaceName(file, site, count, written, option);
					return;
				}
			}

			var format = "{0} moved to {1}, but no qualifier refers to {1} here; the reference is left unchanged.";
			AddSkipped(file, site.FirstToken, member, format, file.TextOf(site.FirstToken, member), move.NewFullName);
		}

		private void RewriteMovedThroughWrittenClass(SourceFile file, NameSite site, NameResolution resolution,
			List<string> segments)
		{
			int count = resolution.SegmentCount;
			if (_entryMoves.Count == 0 || site.IsUsingTarget || count >= site.SegmentTokens.Count)
			{
				return;
			}

			WrittenClass writtenClass = FindWrittenClass(resolution.FullName, file.Source.AssemblyName);
			if (writtenClass == null || writtenClass.MemberClass == null)
			{
				return;
			}

			int member = site.SegmentTokens[count];
			string alias = file.Tokens[member].Text;
			if (!IsMoved(writtenClass.MemberClass, alias, out EntryMove move))
			{
				return;
			}

			if (writtenClass.Declared.Contains(alias))
			{
				var format = "{0} may refer to a member named {1} declared in {2} instead of the constant that moved "
					+ "to {3}; the reference is left unchanged.";
				AddSkipped(file, site.FirstToken, member, format, file.TextOf(site.FirstToken, member), alias,
					writtenClass.Name, move.NewFullName);
				return;
			}

			var written = new WrittenName(site.IsGlobal, segments.GetRange(0, count));
			RewriteMovedEntry(file, site, count, member, written, move);
		}

		private static List<WrittenName> CreateMovedQualifiers(EntryMove move, bool isGlobal, bool isSimple)
		{
			var qualified = new List<string>();
			if (move.NewNamespace.Length > 0)
			{
				qualified.AddRange(move.NewNamespace.Split('.'));
			}

			qualified.Add(move.NewClassName);
			var options = new List<WrittenName>();
			if (!isGlobal)
			{
				if (isSimple)
				{
					options.Add(new WrittenName(false, new List<string> { move.NewClassName }));
				}

				options.Add(new WrittenName(false, qualified));
			}

			options.Add(new WrittenName(true, qualified));
			return options;
		}

		private bool RefersToMovedEntry(NamespaceDeclaration scope, WrittenName option, string alias, EntryMove move)
		{
			NameResolution resolution = _after.Resolve(scope, false, option.IsGlobal, option.Segments);
			return resolution.IsClass(move.NewFullName, option.Segments.Count)
				&& _transition.AfterClasses.TryLookup(resolution.Class, alias, out ulong id) && id == move.EntryID;
		}

		private void ReportAmbiguity(SourceFile file, TypePositions positions, NameSite site,
			NameResolution resolution)
		{
			int first = site.SegmentTokens[0];
			int member = !site.IsUsingTarget && site.SegmentTokens.Count > 1 ? site.SegmentTokens[1] : -1;
			foreach (string candidate in resolution.Candidates)
			{
				if (!_transition.BeforeClasses.TryGet(candidate, out CodeClass codeClass)
					|| !IsAffected(file, positions, site, codeClass, member))
				{
					continue;
				}

				int last = member >= 0 ? member : first;
				var format = "{0} is ambiguous between {1}; the reference is left unchanged.";
				AddSkipped(file, site.FirstToken, last, format, file.TextOf(site.FirstToken, last),
					string.Join(", ", resolution.Candidates));
				return;
			}
		}

		private bool IsAffected(SourceFile file, TypePositions positions, NameSite site, CodeClass codeClass,
			int member)
		{
			bool isRenamed = _classRenames.ContainsKey(codeClass.FullName);
			if (member < 0)
			{
				return isRenamed && (site.IsUsingTarget
					? site.SegmentTokens.Count == 1
					: positions.IsTypePosition(site.FirstToken, site.SegmentTokens[0]));
			}

			string alias = file.Tokens[member].Text;
			if (!_transition.BeforeClasses.TryLookup(codeClass, alias, out ulong id))
			{
				return false;
			}

			return isRenamed || IsMoved(codeClass, alias, out _) || (_entryRenames.TryGetValue(id,
				out EntryRename rename) && string.Equals(alias, rename.OldAlias, StringComparison.Ordinal));
		}

		private void AddSkipped(SourceFile file, int firstToken, int lastToken, string format, params object[] args)
		{
			CSharpToken first = file.Tokens[firstToken];
			string reason = string.Format(CultureInfo.InvariantCulture, format, args);
			_skipped.Add(new SkippedReference(file.Source.Path, file.Lines.GetLine(first.Start),
				file.Lines.GetColumn(first.Start), file.TextOf(firstToken, lastToken), reason));
		}

		private void AddProblem(SourceFile file, int tokenIndex, string format, params object[] args)
		{
			CSharpToken token = file.Tokens[tokenIndex];
			string message = string.Format(CultureInfo.InvariantCulture, format, args);
			_problems.Add(new RewriteProblem(file.Source.Path, file.Lines.GetLine(token.Start),
				file.Lines.GetColumn(token.Start), message));
		}

		private CodeRewritePlan BuildPlan()
		{
			var files = new List<RewrittenFile>();
			var edits = new List<RewriteEdit>();
			foreach (SourceFile file in _files)
			{
				if (file.Edits.Count == 0)
				{
					continue;
				}

				files.Add(new RewrittenFile(file.Source.Path, file.Apply()));
				foreach (PendingEdit edit in file.Edits)
				{
					string oldText = file.Source.Text.Substring(edit.Start, edit.End - edit.Start);
					edits.Add(new RewriteEdit(file.Source.Path, file.Lines.GetLine(edit.Start),
						file.Lines.GetColumn(edit.Start), oldText, edit.Text));
				}
			}

			return new CodeRewritePlan(files, edits, _renamedPartials.OrderBy(p => p.Path, StringComparer.Ordinal)
					.ThenBy(p => p.Line).ThenBy(p => p.Column),
				_skipped.OrderBy(s => s.Path, StringComparer.Ordinal).ThenBy(s => s.Line).ThenBy(s => s.Column),
				_problems.OrderBy(p => p.Path, StringComparer.Ordinal).ThenBy(p => p.Line).ThenBy(p => p.Column));
		}

		private static bool IsOwnedGeneratedFile(RewriteSourceFile source)
		{
			return source.Path.EndsWith(GeneratedFileSuffix, StringComparison.OrdinalIgnoreCase)
				&& GeneratedFileHeader.Read(source.Text).IsAidFile;
		}

		private sealed class SourceFile
		{
			private readonly List<PendingEdit> _edits = new();
			private bool[] _excludedTokens;

			public RewriteSourceFile Source { get; }
			public IReadOnlyList<CSharpToken> Tokens { get; }
			public SourceStructure Structure { get; }
			public TypePositions Positions { get; }
			public LineMap Lines { get; }

			public IReadOnlyList<PendingEdit> Edits
			{
				get { return _edits; }
			}

			public IReadOnlyList<bool> ExcludedTokens
			{
				get { return _excludedTokens ??= FindExcludedTokens(this); }
			}

			public SourceFile(RewriteSourceFile source)
			{
				Source = source;
				Tokens = CSharpLexer.Tokenize(source.Text);
				Structure = SourceStructure.Parse(Tokens);
				Positions = new TypePositions(Tokens);
				Lines = new LineMap(source.Text);
			}

			public string TextOf(int firstToken, int lastToken)
			{
				int start = Tokens[firstToken].Start;
				return Source.Text.Substring(start, Tokens[lastToken].End - start);
			}

			public void ReplaceIdentifier(int tokenIndex, string name)
			{
				CSharpToken token = Tokens[tokenIndex];
				string text = Source.Text[token.Start] == '@' ? "@" + name : name;
				Add(token.Start, token.End, text);
			}

			public void Replace(int firstToken, int lastToken, string text)
			{
				Add(Tokens[firstToken].Start, Tokens[lastToken].End, text);
			}

			public string Apply()
			{
				var builder = new StringBuilder(Source.Text.Length);
				int position = 0;
				foreach (PendingEdit edit in _edits)
				{
					builder.Append(Source.Text, position, edit.Start - position);
					builder.Append(edit.Text);
					position = edit.End;
				}

				builder.Append(Source.Text, position, Source.Text.Length - position);
				return builder.ToString();
			}

			private void Add(int start, int end, string text)
			{
				if (end - start == text.Length && string.CompareOrdinal(Source.Text, start, text, 0, text.Length) == 0)
				{
					return;
				}

				int index = 0;
				while (index < _edits.Count && _edits[index].Start < start)
				{
					index++;
				}

				bool overlapsPrevious = index > 0 && _edits[index - 1].End > start;
				bool overlapsNext = index < _edits.Count && _edits[index].Start < end;
				if (!overlapsPrevious && !overlapsNext)
				{
					_edits.Insert(index, new PendingEdit(start, end, text));
				}
			}
		}

		private sealed class WrittenClass
		{
			private readonly List<WrittenPart> _parts = new();

			public string Key { get; }
			public string Name { get; }
			public string FullName { get; }
			public string AssemblyName { get; }
			public int Arity { get; }
			public HashSet<string> Declared { get; } = new(StringComparer.Ordinal);
			public HashSet<string> Types { get; } = new(StringComparer.Ordinal);
			public CodeClass MemberClass { get; set; }
			public bool IsResolving { get; set; }
			public bool IsResolved { get; set; }

			public IReadOnlyList<WrittenPart> Parts
			{
				get { return _parts; }
			}

			public WrittenClass(string key, string name, string fullName, string assemblyName, int arity)
			{
				Key = key;
				Name = name;
				FullName = fullName;
				AssemblyName = assemblyName;
				Arity = arity;
			}

			public static string CreateKey(string assemblyName, string fullName, int arity)
			{
				return assemblyName + "|" + fullName + "`" + arity.ToString(CultureInfo.InvariantCulture);
			}

			public void AddPart(WrittenPart part)
			{
				_parts.Add(part);
			}
		}

		private sealed class WrittenPart
		{
			private readonly List<KeyValuePair<int, SimpleNameUse>> _uses = new();

			public SourceFile File { get; }
			public TypeDeclaration Type { get; }

			public IReadOnlyList<KeyValuePair<int, SimpleNameUse>> Uses
			{
				get { return _uses; }
			}

			public WrittenPart(SourceFile file, TypeDeclaration type)
			{
				File = file;
				Type = type;
			}

			public void AddUse(int tokenIndex, SimpleNameUse use)
			{
				_uses.Add(new KeyValuePair<int, SimpleNameUse>(tokenIndex, use));
			}
		}

		private sealed class PendingEdit
		{
			public int Start { get; }
			public int End { get; }
			public string Text { get; }

			public PendingEdit(int start, int end, string text)
			{
				Start = start;
				End = end;
				Text = text;
			}
		}

		private sealed class NameSite
		{
			public NamespaceDeclaration Scope { get; }
			public bool IsUsingTarget { get; }
			public int FirstToken { get; }
			public bool IsGlobal { get; }
			public IReadOnlyList<int> SegmentTokens { get; }

			public NameSite(NamespaceDeclaration scope, bool isUsingTarget, int firstToken, bool isGlobal,
				IReadOnlyList<int> segmentTokens)
			{
				Scope = scope;
				IsUsingTarget = isUsingTarget;
				FirstToken = firstToken;
				IsGlobal = isGlobal;
				SegmentTokens = segmentTokens;
			}
		}

		private sealed class WrittenName
		{
			public bool IsGlobal { get; }
			public IReadOnlyList<string> Segments { get; }

			public WrittenName(bool isGlobal, IReadOnlyList<string> segments)
			{
				IsGlobal = isGlobal;
				Segments = segments;
			}
		}
	}
}
