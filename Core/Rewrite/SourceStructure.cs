using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class SourceStructure
	{
		private static readonly HashSet<string> TypeModifiers = new(StringComparer.Ordinal)
		{
			"public", "private", "protected", "internal", "static", "abstract", "sealed", "unsafe", "new", "readonly",
			"ref", "extern"
		};

		private readonly IReadOnlyList<CSharpToken> _tokens;
		private readonly int[] _matchingBraces;
		private readonly List<NamespaceDeclaration> _namespaces = new();
		private readonly List<UsingDirective> _usings = new();
		private readonly List<TypeDeclaration> _types = new();
		private readonly NamespaceDeclaration[] _scopes;

		public IReadOnlyList<CSharpToken> Tokens
		{
			get { return _tokens; }
		}

		public NamespaceDeclaration CompilationUnit { get; }

		public IReadOnlyList<NamespaceDeclaration> Namespaces
		{
			get { return _namespaces; }
		}

		public IReadOnlyList<UsingDirective> Usings
		{
			get { return _usings; }
		}

		public IReadOnlyList<TypeDeclaration> Types
		{
			get { return _types; }
		}

		private SourceStructure(IReadOnlyList<CSharpToken> tokens)
		{
			_tokens = tokens;
			_matchingBraces = MatchBraces(tokens);
			CompilationUnit = new NamespaceDeclaration(null, string.Empty, -1, -1, 0, tokens.Count, false);
			_namespaces.Add(CompilationUnit);
			ParseMembers(CompilationUnit, 0, tokens.Count);
			_scopes = BuildScopes();
		}

		public static SourceStructure Parse(IReadOnlyList<CSharpToken> tokens)
		{
			if (tokens == null)
			{
				throw new ArgumentNullException(nameof(tokens));
			}

			return new SourceStructure(tokens);
		}

		public NamespaceDeclaration GetScope(int tokenIndex)
		{
			return tokenIndex >= 0 && tokenIndex < _scopes.Length ? _scopes[tokenIndex] : CompilationUnit;
		}

		private void ParseMembers(NamespaceDeclaration declaration, int start, int end)
		{
			int i = start;
			while (i < end)
			{
				CSharpToken token = _tokens[i];
				if (token.IsKeyword("using"))
				{
					i = ParseUsing(declaration, i, i, end);
				}
				else if (token.IsIdentifier("global") && i + 1 < end && _tokens[i + 1].IsKeyword("using"))
				{
					i = ParseUsing(declaration, i, i + 1, end);
				}
				else if (token.IsKeyword("namespace"))
				{
					i = ParseNamespace(declaration, i, end);
				}
				else if (token.IsPunctuation("["))
				{
					i = SkipBrackets(i, end);
				}
				else if (token.IsPunctuation("{"))
				{
					i = CloseOf(i, end) + 1;
				}
				else
				{
					i = ParseType(declaration, i, end);
				}
			}
		}

		private int ParseNamespace(NamespaceDeclaration parent, int start, int end)
		{
			int k = start + 1;
			var parts = new List<string>();
			int lastNameToken = -1;
			while (k < end && _tokens[k].IsIdentifier())
			{
				parts.Add(_tokens[k].Text);
				lastNameToken = k;
				k++;
				if (k < end && _tokens[k].IsPunctuation("."))
				{
					k++;
					continue;
				}

				break;
			}

			if (parts.Count == 0 || k >= end)
			{
				return start + 1;
			}

			string name = string.Join(".", parts);
			if (_tokens[k].IsPunctuation("{"))
			{
				int close = CloseOf(k, end);
				var block = new NamespaceDeclaration(parent, name, start + 1, lastNameToken, k + 1, close, false);
				_namespaces.Add(block);
				ParseMembers(block, k + 1, close);
				return close + 1;
			}

			if (_tokens[k].IsPunctuation(";"))
			{
				var fileScoped = new NamespaceDeclaration(parent, name, start + 1, lastNameToken, k + 1, end, true);
				_namespaces.Add(fileScoped);
				ParseMembers(fileScoped, k + 1, end);
				return end;
			}

			return k;
		}

		private int ParseUsing(NamespaceDeclaration declaration, int firstToken, int usingToken, int end)
		{
			int k = usingToken + 1;
			if (k >= end || _tokens[k].IsPunctuation("("))
			{
				return usingToken + 1;
			}

			UsingDirectiveKind kind = UsingDirectiveKind.Namespace;
			string alias = string.Empty;
			if (_tokens[k].IsKeyword("static"))
			{
				kind = UsingDirectiveKind.Static;
				k++;
			}
			else if (_tokens[k].IsIdentifier() && k + 1 < end && _tokens[k + 1].IsPunctuation("="))
			{
				kind = UsingDirectiveKind.Alias;
				alias = _tokens[k].Text;
				k += 2;
			}

			QualifiedName target = ParseQualifiedName(k, end, out int after);
			if (target == null || after >= end || !_tokens[after].IsPunctuation(";"))
			{
				return usingToken + 1;
			}

			var directive = new UsingDirective(declaration, kind, alias, target, firstToken, after);
			declaration.AddUsing(directive);
			_usings.Add(directive);
			return after + 1;
		}

		private QualifiedName ParseQualifiedName(int start, int end, out int after)
		{
			int k = start;
			bool isGlobal = false;
			bool isAliasQualified = false;
			bool isGeneric = false;
			if (k + 1 < end && _tokens[k].IsIdentifier() && _tokens[k + 1].IsPunctuation("::"))
			{
				isGlobal = _tokens[k].IsIdentifier("global");
				isAliasQualified = !isGlobal;
				k += 2;
			}

			var segmentTokens = new List<int>();
			var segments = new List<string>();
			while (k < end && _tokens[k].IsIdentifier())
			{
				segmentTokens.Add(k);
				segments.Add(_tokens[k].Text);
				k++;
				if (k < end && _tokens[k].IsPunctuation("<"))
				{
					isGeneric = true;
					k = SkipAngles(k, end);
				}

				if (k < end && _tokens[k].IsPunctuation("."))
				{
					k++;
					continue;
				}

				break;
			}

			after = k;
			return segments.Count == 0
				? null
				: new QualifiedName(start, isGlobal, isAliasQualified, isGeneric, segmentTokens, segments);
		}

		private int ParseType(NamespaceDeclaration declaration, int start, int end)
		{
			int j = start;
			bool isPartial = false;
			while (j < end)
			{
				CSharpToken modifier = _tokens[j];
				if (modifier.Kind == CSharpTokenKind.Keyword && TypeModifiers.Contains(modifier.Text))
				{
					j++;
				}
				else if (modifier.IsIdentifier("partial") || modifier.IsIdentifier("file"))
				{
					isPartial |= modifier.IsIdentifier("partial");
					j++;
				}
				else
				{
					break;
				}
			}

			if (j >= end)
			{
				return start + 1;
			}

			if (_tokens[j].IsKeyword("delegate"))
			{
				return ParseDelegate(declaration, start, j, end);
			}

			if (!TryGetTypeKind(j, end, out TypeDeclarationKind kind, out int nameToken))
			{
				return start + 1;
			}

			int k = nameToken + 1;
			int arity = 0;
			if (k < end && _tokens[k].IsPunctuation("<"))
			{
				arity = CountTypeParameters(k, end);
				k = SkipAngles(k, end);
			}

			List<QualifiedName> baseTypes = ParseBaseList(k, end);
			int bodyOpen = FindBodyOpen(ref k, end);
			int bodyClose = bodyOpen >= 0 ? CloseOf(bodyOpen, end) : -1;
			string name = _tokens[nameToken].Text;
			List<int> constructors = kind == TypeDeclarationKind.Enum || kind == TypeDeclarationKind.Interface
				? new List<int>()
				: FindConstructors(name, bodyOpen, bodyClose);
			var type = new TypeDeclaration(declaration, kind, name, nameToken, isPartial, arity, bodyOpen, bodyClose,
				constructors, baseTypes);
			declaration.AddType(type);
			_types.Add(type);
			if (bodyOpen >= 0)
			{
				return bodyClose + 1;
			}

			return k < end && _tokens[k].IsPunctuation(";") ? k + 1 : k;
		}

		private bool TryGetTypeKind(int keywordToken, int end, out TypeDeclarationKind kind, out int nameToken)
		{
			CSharpToken keyword = _tokens[keywordToken];
			nameToken = keywordToken + 1;
			kind = TypeDeclarationKind.Class;
			if (keyword.IsKeyword("class"))
			{
				kind = TypeDeclarationKind.Class;
			}
			else if (keyword.IsKeyword("struct"))
			{
				kind = TypeDeclarationKind.Struct;
			}
			else if (keyword.IsKeyword("interface"))
			{
				kind = TypeDeclarationKind.Interface;
			}
			else if (keyword.IsKeyword("enum"))
			{
				kind = TypeDeclarationKind.Enum;
			}
			else if (keyword.IsIdentifier("record"))
			{
				kind = TypeDeclarationKind.Record;
				CSharpToken next = nameToken < end ? _tokens[nameToken] : null;
				if (next != null && (next.IsKeyword("class") || next.IsKeyword("struct")))
				{
					nameToken++;
				}
			}
			else
			{
				return false;
			}

			return nameToken < end && _tokens[nameToken].IsIdentifier();
		}

		private List<QualifiedName> ParseBaseList(int start, int end)
		{
			var baseTypes = new List<QualifiedName>();
			int k = start;
			if (k < end && _tokens[k].IsPunctuation("("))
			{
				k = SkipParentheses(k, end);
			}

			if (k >= end || !_tokens[k].IsPunctuation(":"))
			{
				return baseTypes;
			}

			k++;
			while (k < end)
			{
				QualifiedName baseType = ParseQualifiedName(k, end, out int after);
				if (baseType != null)
				{
					baseTypes.Add(baseType);
					k = after;
				}

				k = SkipToListSeparator(k, end);
				if (k >= end || !_tokens[k].IsPunctuation(","))
				{
					break;
				}

				k++;
			}

			return baseTypes;
		}

		private int SkipParentheses(int openToken, int end)
		{
			int depth = 0;
			for (int j = openToken; j < end; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("("))
				{
					depth++;
				}
				else if (token.IsPunctuation(")"))
				{
					depth--;
					if (depth == 0)
					{
						return j + 1;
					}
				}
				else if (token.IsPunctuation("{") || token.IsPunctuation("}") || token.IsPunctuation(";"))
				{
					return j;
				}
			}

			return end;
		}

		private int SkipToListSeparator(int start, int end)
		{
			int depth = 0;
			for (int j = start; j < end; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("<"))
				{
					depth++;
				}
				else if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation(">"))
				{
					depth = Math.Max(0, depth - 1);
				}
				else if (token.IsPunctuation("{") || token.IsPunctuation("}") || token.IsPunctuation(";")
					|| token.IsPunctuation("=>") || (depth == 0 && token.IsIdentifier("where"))
					|| (depth == 0 && token.IsPunctuation(",")))
				{
					return j;
				}
			}

			return end;
		}

		private int FindBodyOpen(ref int k, int end)
		{
			int depth = 0;
			for (; k < end; k++)
			{
				CSharpToken token = _tokens[k];
				if (token.IsPunctuation("(") || token.IsPunctuation("["))
				{
					depth++;
				}
				else if (token.IsPunctuation(")") || token.IsPunctuation("]"))
				{
					depth = Math.Max(0, depth - 1);
				}
				else if (depth == 0 && token.IsPunctuation("{"))
				{
					return k;
				}
				else if (depth == 0 && (token.IsPunctuation(";") || token.IsPunctuation("}")))
				{
					return -1;
				}
			}

			return -1;
		}

		private int ParseDelegate(NamespaceDeclaration declaration, int start, int keywordToken, int end)
		{
			int open = -1;
			int angleDepth = 0;
			int k = keywordToken + 1;
			for (; k < end; k++)
			{
				CSharpToken token = _tokens[k];
				if (token.IsPunctuation("<"))
				{
					angleDepth++;
				}
				else if (token.IsPunctuation(">"))
				{
					angleDepth--;
				}
				else if (angleDepth <= 0 && token.IsPunctuation("("))
				{
					open = k;
					break;
				}
				else if (token.IsPunctuation(";") || token.IsPunctuation("{") || token.IsPunctuation("}"))
				{
					break;
				}
			}

			if (open < 0)
			{
				return Math.Max(k, start + 1);
			}

			int nameToken = open - 1;
			int arity = 0;
			if (nameToken > keywordToken && _tokens[nameToken].IsPunctuation(">"))
			{
				int typeParameters = FindOpeningAngle(nameToken, keywordToken);
				arity = CountTypeParameters(typeParameters, open);
				nameToken = typeParameters - 1;
			}

			if (nameToken <= keywordToken || !_tokens[nameToken].IsIdentifier())
			{
				return open + 1;
			}

			var type = new TypeDeclaration(declaration, TypeDeclarationKind.Delegate, _tokens[nameToken].Text,
				nameToken, false, arity, -1, -1, Array.Empty<int>(), Array.Empty<QualifiedName>());
			declaration.AddType(type);
			_types.Add(type);
			for (k = open; k < end; k++)
			{
				if (_tokens[k].IsPunctuation(";"))
				{
					return k + 1;
				}
			}

			return end;
		}

		private int FindOpeningAngle(int closeToken, int lowerBound)
		{
			int depth = 0;
			for (int p = closeToken; p > lowerBound; p--)
			{
				if (_tokens[p].IsPunctuation(">"))
				{
					depth++;
				}
				else if (_tokens[p].IsPunctuation("<"))
				{
					depth--;
					if (depth == 0)
					{
						return p;
					}
				}
			}

			return lowerBound + 1;
		}

		private List<int> FindConstructors(string name, int bodyOpen, int bodyClose)
		{
			var result = new List<int>();
			if (bodyOpen < 0)
			{
				return result;
			}

			int braceDepth = 0;
			int parenthesisDepth = 0;
			for (int j = bodyOpen + 1; j < bodyClose && j < _tokens.Count; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("{"))
				{
					braceDepth++;
				}
				else if (token.IsPunctuation("}"))
				{
					braceDepth--;
				}
				else if (token.IsPunctuation("("))
				{
					parenthesisDepth++;
				}
				else if (token.IsPunctuation(")"))
				{
					parenthesisDepth--;
				}
				else if (braceDepth == 0 && parenthesisDepth == 0 && IsConstructorName(j, name, bodyClose))
				{
					result.Add(j);
				}
			}

			return result;
		}

		private bool IsConstructorName(int index, string name, int bodyClose)
		{
			if (!_tokens[index].IsIdentifier(name) || index + 1 >= bodyClose || index + 1 >= _tokens.Count
				|| !_tokens[index + 1].IsPunctuation("("))
			{
				return false;
			}

			CSharpToken previous = _tokens[index - 1];
			return !previous.IsPunctuation(".") && !previous.IsPunctuation("::") && !previous.IsKeyword("new");
		}

		private int CountTypeParameters(int openToken, int end)
		{
			int depth = 0;
			int count = 1;
			for (int j = openToken; j < end; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("<"))
				{
					depth++;
				}
				else if (token.IsPunctuation(">"))
				{
					depth--;
					if (depth == 0)
					{
						return count;
					}
				}
				else if (depth == 1 && token.IsPunctuation(","))
				{
					count++;
				}
				else if (token.IsPunctuation(";") || token.IsPunctuation("{"))
				{
					return count;
				}
			}

			return count;
		}

		private int SkipAngles(int openToken, int end)
		{
			int depth = 0;
			for (int j = openToken; j < end; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("<"))
				{
					depth++;
				}
				else if (token.IsPunctuation(">"))
				{
					depth--;
					if (depth == 0)
					{
						return j + 1;
					}
				}
				else if (token.IsPunctuation(";") || token.IsPunctuation("{") || token.IsPunctuation("}"))
				{
					return j;
				}
			}

			return end;
		}

		private int SkipBrackets(int openToken, int end)
		{
			int depth = 0;
			for (int j = openToken; j < end; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("["))
				{
					depth++;
				}
				else if (token.IsPunctuation("]"))
				{
					depth--;
					if (depth == 0)
					{
						return j + 1;
					}
				}
				else if (token.IsPunctuation("{") || token.IsPunctuation("}") || token.IsPunctuation(";"))
				{
					return j;
				}
			}

			return end;
		}

		private int CloseOf(int openToken, int end)
		{
			int close = _matchingBraces[openToken];
			return close < 0 || close > end ? end : close;
		}

		private NamespaceDeclaration[] BuildScopes()
		{
			var scopes = new NamespaceDeclaration[_tokens.Count];
			foreach (NamespaceDeclaration declaration in _namespaces)
			{
				int end = Math.Min(declaration.BodyEndToken, scopes.Length);
				for (int i = Math.Max(0, declaration.BodyStartToken); i < end; i++)
				{
					scopes[i] = declaration;
				}
			}

			return scopes;
		}

		private static int[] MatchBraces(IReadOnlyList<CSharpToken> tokens)
		{
			var matches = new int[tokens.Count];
			var open = new Stack<int>();
			for (int i = 0; i < tokens.Count; i++)
			{
				matches[i] = -1;
				if (tokens[i].IsPunctuation("{"))
				{
					open.Push(i);
				}
				else if (tokens[i].IsPunctuation("}") && open.Count > 0)
				{
					int openIndex = open.Pop();
					matches[openIndex] = i;
					matches[i] = openIndex;
				}
			}

			while (open.Count > 0)
			{
				matches[open.Pop()] = tokens.Count;
			}

			return matches;
		}
	}
}
