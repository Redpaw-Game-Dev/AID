using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class TypePositions
	{
		private static readonly HashSet<string> TypeArgumentPunctuation = new(StringComparer.Ordinal)
		{
			".", "::", ",", "<", ">", "[", "]", "?", "*", "(", ")"
		};

		private static readonly HashSet<string> TypeArgumentFollowers = new(StringComparer.Ordinal)
		{
			"(", ")", "]", "}", ":", ";", ",", ".", "?", "==", "!=", "|", "^", "&&", "||", "&", "[", "{", "=", "=>",
			">"
		};

		private readonly IReadOnlyList<CSharpToken> _tokens;
		private readonly bool[] _inTypeArguments;
		private readonly HashSet<int> _typeArgumentOpens = new();
		private readonly HashSet<int> _typeArgumentCloses = new();
		private readonly Dictionary<int, int> _typeListElements = new();

		public TypePositions(IReadOnlyList<CSharpToken> tokens)
		{
			_tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
			_inTypeArguments = new bool[tokens.Count];
			FindTypeArgumentLists();
			FindTypeLists();
		}

		public bool IsTypeArgumentListStart(int index)
		{
			return _typeArgumentOpens.Contains(index);
		}

		public bool IsTypeArgumentListEnd(int index)
		{
			return _typeArgumentCloses.Contains(index);
		}

		public bool IsInTypeArguments(int index)
		{
			return index >= 0 && index < _inTypeArguments.Length && _inTypeArguments[index];
		}

		public bool IsTypePosition(int first, int last)
		{
			return IsTypeOfOrDefault(first, last) || IsTypeArgument(first, last) || IsTypeListElement(first, last);
		}

		private bool IsTypeOfOrDefault(int first, int last)
		{
			return first >= 2 && last + 1 < _tokens.Count && _tokens[first - 1].IsPunctuation("(")
				&& (_tokens[first - 2].IsKeyword("typeof") || _tokens[first - 2].IsKeyword("default"))
				&& _tokens[last + 1].IsPunctuation(")");
		}

		private bool IsTypeArgument(int first, int last)
		{
			if (first < 1 || last + 1 >= _tokens.Count || !_inTypeArguments[first])
			{
				return false;
			}

			CSharpToken previous = _tokens[first - 1];
			CSharpToken next = _tokens[last + 1];
			return (previous.IsPunctuation("<") || previous.IsPunctuation(","))
				&& (next.IsPunctuation(">") || next.IsPunctuation(","));
		}

		private bool IsTypeListElement(int first, int last)
		{
			return _typeListElements.TryGetValue(first, out int elementLast) && elementLast == last;
		}

		private void FindTypeArgumentLists()
		{
			for (int i = 1; i < _tokens.Count; i++)
			{
				if (!_tokens[i].IsPunctuation("<") || !_tokens[i - 1].IsIdentifier()
					|| !TryScanTypeArguments(i, out int close))
				{
					continue;
				}

				_typeArgumentOpens.Add(i);
				_typeArgumentCloses.Add(close);
				for (int j = i; j <= close; j++)
				{
					_inTypeArguments[j] = true;
				}
			}
		}

		private bool TryScanTypeArguments(int open, out int close)
		{
			int angleDepth = 0;
			int parenthesisDepth = 0;
			for (int j = open; j < _tokens.Count; j++)
			{
				CSharpToken token = _tokens[j];
				if (token.IsPunctuation("<"))
				{
					angleDepth++;
				}
				else if (token.IsPunctuation(">"))
				{
					angleDepth--;
					if (angleDepth == 0)
					{
						close = j;
						return parenthesisDepth == 0 && IsTypeArgumentFollower(j + 1);
					}
				}
				else if (token.IsPunctuation("("))
				{
					parenthesisDepth++;
				}
				else if (token.IsPunctuation(")"))
				{
					parenthesisDepth--;
					if (parenthesisDepth < 0)
					{
						break;
					}
				}
				else if (token.Kind == CSharpTokenKind.Literal
					|| (token.Kind == CSharpTokenKind.Punctuation && !TypeArgumentPunctuation.Contains(token.Text)))
				{
					break;
				}
			}

			close = -1;
			return false;
		}

		private bool IsTypeArgumentFollower(int index)
		{
			if (index >= _tokens.Count)
			{
				return true;
			}

			CSharpToken token = _tokens[index];
			return token.Kind == CSharpTokenKind.Identifier || token.Kind == CSharpTokenKind.Keyword
				|| (token.Kind == CSharpTokenKind.Punctuation && TypeArgumentFollowers.Contains(token.Text));
		}

		private void FindTypeLists()
		{
			for (int i = 0; i < _tokens.Count; i++)
			{
				if (TryGetDeclaredName(i, out int nameToken))
				{
					int k = SkipGroup(nameToken + 1, "<", ">");
					k = SkipGroup(k, "(", ")");
					if (k < _tokens.Count && _tokens[k].IsPunctuation(":"))
					{
						AddTypeList(k, true);
					}
				}
				else if (_tokens[i].IsIdentifier("where") && i + 2 < _tokens.Count && _tokens[i + 1].IsIdentifier()
					&& _tokens[i + 2].IsPunctuation(":"))
				{
					AddTypeList(i + 2, false);
				}
			}
		}

		private bool TryGetDeclaredName(int index, out int nameToken)
		{
			CSharpToken token = _tokens[index];
			nameToken = index + 1;
			if (token.IsIdentifier("record") && nameToken < _tokens.Count
				&& (_tokens[nameToken].IsKeyword("class") || _tokens[nameToken].IsKeyword("struct")))
			{
				nameToken++;
			}
			else if (!token.IsKeyword("class") && !token.IsKeyword("struct") && !token.IsKeyword("interface")
				&& !token.IsIdentifier("record"))
			{
				return false;
			}

			return nameToken < _tokens.Count && _tokens[nameToken].IsIdentifier();
		}

		private int SkipGroup(int index, string open, string close)
		{
			if (index >= _tokens.Count || !_tokens[index].IsPunctuation(open))
			{
				return index;
			}

			int depth = 0;
			for (int j = index; j < _tokens.Count; j++)
			{
				if (_tokens[j].IsPunctuation(open))
				{
					depth++;
				}
				else if (_tokens[j].IsPunctuation(close))
				{
					depth--;
					if (depth == 0)
					{
						return j + 1;
					}
				}
				else if (_tokens[j].IsPunctuation("{") || _tokens[j].IsPunctuation(";"))
				{
					return j;
				}
			}

			return _tokens.Count;
		}

		private void AddTypeList(int colon, bool isBaseList)
		{
			int j = colon + 1;
			while (j < _tokens.Count)
			{
				int last = ScanName(j);
				if (last >= 0 && IsElementEnd(last + 1, isBaseList))
				{
					_typeListElements[j] = last;
				}

				int depth = 0;
				for (; j < _tokens.Count; j++)
				{
					CSharpToken token = _tokens[j];
					if (token.IsPunctuation("<") || token.IsPunctuation("(") || token.IsPunctuation("["))
					{
						depth++;
					}
					else if (token.IsPunctuation(">") || token.IsPunctuation(")") || token.IsPunctuation("]"))
					{
						depth = Math.Max(0, depth - 1);
					}
					else if (depth == 0 && token.IsPunctuation(","))
					{
						break;
					}
					else if (depth == 0 && IsListEnd(token))
					{
						return;
					}
				}

				j++;
			}
		}

		private int ScanName(int start)
		{
			int k = start;
			if (k + 1 < _tokens.Count && _tokens[k].IsIdentifier("global") && _tokens[k + 1].IsPunctuation("::"))
			{
				k += 2;
			}

			if (k >= _tokens.Count || !_tokens[k].IsIdentifier())
			{
				return -1;
			}

			while (k + 2 < _tokens.Count && _tokens[k + 1].IsPunctuation(".") && _tokens[k + 2].IsIdentifier())
			{
				k += 2;
			}

			return k;
		}

		private bool IsElementEnd(int index, bool isBaseList)
		{
			if (index >= _tokens.Count)
			{
				return false;
			}

			CSharpToken token = _tokens[index];
			return token.IsPunctuation(",") || IsListEnd(token) || (isBaseList && token.IsPunctuation("("));
		}

		private static bool IsListEnd(CSharpToken token)
		{
			return token.IsPunctuation("{") || token.IsPunctuation(";") || token.IsPunctuation("=>")
				|| token.IsPunctuation("}") || token.IsIdentifier("where");
		}
	}
}
