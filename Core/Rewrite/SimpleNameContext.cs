using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class SimpleNameContext
	{
		private static readonly HashSet<string> DeclaringKeywords = new(StringComparer.Ordinal)
		{
			"bool", "byte", "char", "decimal", "double", "float", "int", "long", "object", "sbyte", "short", "string",
			"uint", "ulong", "ushort", "void", "class", "struct", "interface", "enum", "delegate", "event", "out",
			"ref", "params", "goto", "operator", "namespace", "using"
		};

		private static readonly HashSet<string> PrecedingWords = new(StringComparer.Ordinal)
		{
			"not", "and", "or", "when", "await", "select", "where", "orderby", "group", "by", "on", "equals"
		};

		private static readonly HashSet<string> FollowingWords = new(StringComparer.Ordinal)
		{
			"and", "or", "when", "select", "where", "orderby", "group", "by", "on", "equals", "ascending",
			"descending", "with", "into", "let", "from", "join"
		};

		private static readonly HashSet<string> PatternWords = new(StringComparer.Ordinal)
		{
			"not", "and", "or"
		};

		private static readonly HashSet<string> TypeKeywords = new(StringComparer.Ordinal)
		{
			"new", "as", "typeof", "sizeof", "default", "stackalloc"
		};

		private static readonly HashSet<string> TypeOperandKeywords = new(StringComparer.Ordinal)
		{
			"catch", "sizeof"
		};

		private static readonly HashSet<string> OperatorKeywords = new(StringComparer.Ordinal)
		{
			"is", "as", "switch"
		};

		private static readonly HashSet<string> CompoundOperators = new(StringComparer.Ordinal)
		{
			"+", "-", "*", "/", "%", "&", "|", "^", "??"
		};

		private static readonly HashSet<string> DeclarationFollowers = new(StringComparer.Ordinal)
		{
			"=", ";", ",", ")", "{", "=>"
		};

		private static readonly HashSet<string> NameOnlyStarts = new(StringComparer.Ordinal)
		{
			"(", ",", "{", ";", "}", ":"
		};

		private static readonly HashSet<string> MemberStarts = new(StringComparer.Ordinal)
		{
			"{", ";", "}", "]", "(", ","
		};

		private static readonly HashSet<string> PointerDeclarationStarts = new(StringComparer.Ordinal)
		{
			";", "{", "}", "(", ",", "]"
		};

		private static readonly HashSet<string> CallClosers = new(StringComparer.Ordinal)
		{
			")", "]", ">"
		};

		private static readonly HashSet<string> ValueFollowers = new(StringComparer.Ordinal)
		{
			";", ",", ")", "]", "}", ":", "?", "==", "!=", "<=", "<", ">", "+", "-", "/", "%", "&", "|", "^", "&&",
			"||", "??", "=>", "!"
		};

		public static bool IsSimpleName(IReadOnlyList<CSharpToken> tokens, int index)
		{
			if (tokens == null)
			{
				throw new ArgumentNullException(nameof(tokens));
			}

			if (index < 0 || index >= tokens.Count || !tokens[index].IsIdentifier())
			{
				return false;
			}

			CSharpToken previous = Previous(tokens, index);
			CSharpToken next = Next(tokens, index);
			bool isMemberAccess = previous != null && (previous.IsPunctuation(".") || previous.IsPunctuation("::")
				|| previous.IsPunctuation("->"));
			return !isMemberAccess && (next == null || !next.IsPunctuation("::"));
		}

		public static SimpleNameUse Classify(IReadOnlyList<CSharpToken> tokens, TypePositions positions, int index)
		{
			if (tokens == null)
			{
				throw new ArgumentNullException(nameof(tokens));
			}

			if (positions == null)
			{
				throw new ArgumentNullException(nameof(positions));
			}

			if (index < 0 || index >= tokens.Count)
			{
				throw new ArgumentOutOfRangeException(nameof(index));
			}

			if (!IsSimpleName(tokens, index))
			{
				return SimpleNameUse.NotReference;
			}

			CSharpToken previous = Previous(tokens, index);
			CSharpToken next = Next(tokens, index);
			int open = FindEnclosingOpen(tokens, index);
			if (open >= 0 && tokens[open].IsPunctuation("[") && !IsIndexInitializer(tokens, open)
				&& IsAttributeSection(tokens, open))
			{
				return SimpleNameUse.NotReference;
			}

			if (open >= 0 && tokens[open].IsPunctuation("{") && IsEnumBody(tokens, open) && previous != null
				&& (previous.IsPunctuation("{") || previous.IsPunctuation(",") || previous.IsPunctuation("]")))
			{
				return SimpleNameUse.Declaration;
			}

			if (IsNameOnly(previous, next))
			{
				return SimpleNameUse.NotReference;
			}

			if (positions.IsInTypeArguments(index))
			{
				return SimpleNameUse.Type;
			}

			if (IsDeclarationOrWrite(tokens, positions, index, previous, next))
			{
				return SimpleNameUse.Declaration;
			}

			if (IsTypeUse(tokens, positions, index, previous, next))
			{
				return SimpleNameUse.Type;
			}

			if (open >= 0 && tokens[open].IsPunctuation("(") && IsTupleTypeBeforeName(tokens, open))
			{
				return SimpleNameUse.Unsure;
			}

			if (!IsValueFollower(tokens, index, next))
			{
				return SimpleNameUse.Unsure;
			}

			return IsValueOrTypePosition(previous, next) ? SimpleNameUse.ValueOrType : SimpleNameUse.Value;
		}

		private static bool IsNameOnly(CSharpToken previous, CSharpToken next)
		{
			return next != null && next.IsPunctuation(":")
				&& (previous == null || (previous.Kind == CSharpTokenKind.Punctuation
					&& NameOnlyStarts.Contains(previous.Text)));
		}

		private static bool IsDeclarationOrWrite(IReadOnlyList<CSharpToken> tokens, TypePositions positions, int index,
			CSharpToken previous, CSharpToken next)
		{
			if (previous != null && IsDeclaringPrevious(tokens, positions, index, previous, next))
			{
				return true;
			}

			if (next == null)
			{
				return false;
			}

			if (next.IsPunctuation("=") || next.IsPunctuation("++") || next.IsPunctuation("--")
				|| next.IsPunctuation("(") || IsCompoundAssignment(tokens, index + 1)
				|| (positions.IsTypeArgumentListStart(index + 1) && IsFollowedByCall(tokens, index + 1)))
			{
				return true;
			}

			if (next.IsPunctuation("=>"))
			{
				return !IsSwitchArm(tokens, index);
			}

			if (previous == null || !(previous.IsPunctuation("(") || previous.IsPunctuation(",")))
			{
				return false;
			}

			if (previous.IsPunctuation(",") && next.IsPunctuation(";"))
			{
				return true;
			}

			return (next.IsPunctuation(",") || next.IsPunctuation(")"))
				&& (IsInParameterOrDeconstructionList(tokens, index) || IsInVarDesignation(tokens, index));
		}

		private static bool IsDeclaringPrevious(IReadOnlyList<CSharpToken> tokens, TypePositions positions, int index,
			CSharpToken previous, CSharpToken next)
		{
			switch (previous.Kind)
			{
				case CSharpTokenKind.Keyword:
					return DeclaringKeywords.Contains(previous.Text);
				case CSharpTokenKind.Identifier:
					return !PrecedingWords.Contains(previous.Text);
			}

			if (previous.IsPunctuation("]"))
			{
				return next == null || !next.IsIdentifier() || FollowingWords.Contains(next.Text);
			}

			if (previous.IsPunctuation("}") || previous.IsPunctuation("++") || previous.IsPunctuation("--"))
			{
				return true;
			}

			if (previous.IsPunctuation(">"))
			{
				return positions.IsTypeArgumentListEnd(index - 1);
			}

			if (previous.IsPunctuation(")"))
			{
				return IsTupleTypeEnd(tokens, index - 1);
			}

			if (previous.IsPunctuation("*"))
			{
				return IsPointerDeclaration(tokens, index - 1);
			}

			return previous.IsPunctuation("?") && next != null && (next.IsKeyword("in")
				|| (next.Kind == CSharpTokenKind.Punctuation && DeclarationFollowers.Contains(next.Text)));
		}

		private static bool IsTypeUse(IReadOnlyList<CSharpToken> tokens, TypePositions positions, int index,
			CSharpToken previous, CSharpToken next)
		{
			if (positions.IsTypePosition(index, index) || positions.IsTypeArgumentListStart(index + 1))
			{
				return true;
			}

			if (previous != null && previous.Kind == CSharpTokenKind.Keyword && TypeKeywords.Contains(previous.Text))
			{
				return true;
			}

			CSharpToken beforeOpen = Previous(tokens, index - 1);
			if (previous != null && previous.IsPunctuation("(") && beforeOpen != null
				&& beforeOpen.Kind == CSharpTokenKind.Keyword && TypeOperandKeywords.Contains(beforeOpen.Text))
			{
				return true;
			}

			if (next == null)
			{
				return false;
			}

			if ((next.IsIdentifier() && !FollowingWords.Contains(next.Text)) || next.IsKeyword("this")
				|| next.IsKeyword("operator"))
			{
				return true;
			}

			CSharpToken second = Next(tokens, index + 1);
			CSharpToken third = Next(tokens, index + 2);
			if (next.IsPunctuation("?") && second != null && second.IsIdentifier() && third != null
				&& (third.IsKeyword("in") || (third.Kind == CSharpTokenKind.Punctuation
					&& DeclarationFollowers.Contains(third.Text))))
			{
				return true;
			}

			if (next.IsPunctuation("[") && second != null && (second.IsPunctuation("]") || second.IsPunctuation(",")))
			{
				return true;
			}

			return IsCastType(tokens, index, previous, next);
		}

		private static bool IsCastType(IReadOnlyList<CSharpToken> tokens, int index, CSharpToken previous,
			CSharpToken next)
		{
			if (previous == null || !previous.IsPunctuation("(") || !next.IsPunctuation(")"))
			{
				return false;
			}

			CSharpToken beforeOpen = Previous(tokens, index - 1);
			if (beforeOpen != null && (beforeOpen.IsIdentifier() || (beforeOpen.Kind == CSharpTokenKind.Punctuation
				&& CallClosers.Contains(beforeOpen.Text))))
			{
				return false;
			}

			CSharpToken operand = Next(tokens, index + 1);
			if (operand == null)
			{
				return false;
			}

			switch (operand.Kind)
			{
				case CSharpTokenKind.Identifier:
					return !FollowingWords.Contains(operand.Text);
				case CSharpTokenKind.Literal:
					return true;
				case CSharpTokenKind.Keyword:
					return !OperatorKeywords.Contains(operand.Text);
				default:
					return operand.IsPunctuation("(");
			}
		}

		private static bool IsValueFollower(IReadOnlyList<CSharpToken> tokens, int index, CSharpToken next)
		{
			if (next == null)
			{
				return true;
			}

			switch (next.Kind)
			{
				case CSharpTokenKind.Identifier:
					return FollowingWords.Contains(next.Text);
				case CSharpTokenKind.Keyword:
					return OperatorKeywords.Contains(next.Text);
				case CSharpTokenKind.Punctuation:
					if (next.IsPunctuation("*"))
					{
						CSharpToken operand = Next(tokens, index + 1);
						return operand == null || !operand.IsIdentifier();
					}

					return next.IsPunctuation(".") || ValueFollowers.Contains(next.Text);
				default:
					return false;
			}
		}

		private static bool IsValueOrTypePosition(CSharpToken previous, CSharpToken next)
		{
			if (next != null && next.IsPunctuation("."))
			{
				return true;
			}

			if (previous == null)
			{
				return false;
			}

			return previous.IsKeyword("is") || previous.IsKeyword("case")
				|| (previous.IsIdentifier() && PatternWords.Contains(previous.Text));
		}

		private static bool IsCompoundAssignment(IReadOnlyList<CSharpToken> tokens, int operatorIndex)
		{
			if (operatorIndex + 1 >= tokens.Count)
			{
				return false;
			}

			CSharpToken operatorToken = tokens[operatorIndex];
			CSharpToken equals = tokens[operatorIndex + 1];
			return operatorToken.Kind == CSharpTokenKind.Punctuation && CompoundOperators.Contains(operatorToken.Text)
				&& equals.IsPunctuation("=") && equals.Start == operatorToken.End;
		}

		private static bool IsFollowedByCall(IReadOnlyList<CSharpToken> tokens, int openAngle)
		{
			int depth = 0;
			for (int j = openAngle; j < tokens.Count; j++)
			{
				if (tokens[j].IsPunctuation("<"))
				{
					depth++;
				}
				else if (tokens[j].IsPunctuation(">"))
				{
					depth--;
					if (depth == 0)
					{
						CSharpToken after = Next(tokens, j);
						return after != null && after.IsPunctuation("(");
					}
				}
			}

			return false;
		}

		private static bool IsTupleTypeEnd(IReadOnlyList<CSharpToken> tokens, int close)
		{
			int depth = 0;
			for (int j = close; j >= 0; j--)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation("}"))
				{
					depth++;
				}
				else if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("{"))
				{
					depth--;
					if (depth == 0)
					{
						return false;
					}
				}
				else if (depth == 1 && token.IsPunctuation(","))
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsTupleTypeBeforeName(IReadOnlyList<CSharpToken> tokens, int open)
		{
			int depth = 0;
			bool hasComma = false;
			for (int j = open; j < tokens.Count; j++)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("{"))
				{
					depth++;
				}
				else if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation("}"))
				{
					depth--;
					if (depth == 0)
					{
						CSharpToken after = Next(tokens, j);
						return hasComma && token.IsPunctuation(")") && after != null && after.IsIdentifier()
							&& !FollowingWords.Contains(after.Text);
					}
				}
				else if (depth == 1 && token.IsPunctuation(","))
				{
					hasComma = true;
				}
				else if (depth == 1 && token.IsPunctuation(";"))
				{
					return false;
				}
			}

			return false;
		}

		private static bool IsPointerDeclaration(IReadOnlyList<CSharpToken> tokens, int star)
		{
			CSharpToken type = Previous(tokens, star);
			if (type == null)
			{
				return false;
			}

			if (type.Kind == CSharpTokenKind.Keyword)
			{
				return DeclaringKeywords.Contains(type.Text);
			}

			if (!type.IsIdentifier())
			{
				return false;
			}

			CSharpToken start = Previous(tokens, star - 1);
			return start == null || (start.Kind == CSharpTokenKind.Punctuation
				&& PointerDeclarationStarts.Contains(start.Text));
		}

		private static bool IsSwitchArm(IReadOnlyList<CSharpToken> tokens, int index)
		{
			int open = FindEnclosingOpen(tokens, index);
			return open > 0 && tokens[open].IsPunctuation("{") && tokens[open - 1].IsKeyword("switch");
		}

		private static bool IsInVarDesignation(IReadOnlyList<CSharpToken> tokens, int index)
		{
			int open = FindEnclosingOpen(tokens, index);
			return open > 0 && tokens[open].IsPunctuation("(") && tokens[open - 1].IsIdentifier("var");
		}

		private static bool IsInParameterOrDeconstructionList(IReadOnlyList<CSharpToken> tokens, int index)
		{
			int depth = 0;
			for (int j = index + 1; j < tokens.Count; j++)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("{"))
				{
					depth++;
				}
				else if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation("}"))
				{
					if (depth > 0)
					{
						depth--;
						continue;
					}

					CSharpToken after = Next(tokens, j);
					return token.IsPunctuation(")") && after != null
						&& (after.IsPunctuation("=>") || after.IsPunctuation("=") || after.IsKeyword("in"));
				}
				else if (depth == 0 && token.IsPunctuation(";"))
				{
					return false;
				}
			}

			return false;
		}

		private static bool IsIndexInitializer(IReadOnlyList<CSharpToken> tokens, int open)
		{
			int depth = 0;
			for (int j = open; j < tokens.Count; j++)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation("[") || token.IsPunctuation("(") || token.IsPunctuation("{"))
				{
					depth++;
				}
				else if (token.IsPunctuation("]") || token.IsPunctuation(")") || token.IsPunctuation("}"))
				{
					depth--;
					if (depth == 0)
					{
						CSharpToken after = Next(tokens, j);
						return token.IsPunctuation("]") && after != null && after.IsPunctuation("=");
					}
				}
			}

			return false;
		}

		private static bool IsAttributeSection(IReadOnlyList<CSharpToken> tokens, int open)
		{
			int first = open;
			while (first > 0 && tokens[first - 1].IsPunctuation("]"))
			{
				int previousOpen = FindMatchingOpen(tokens, first - 1);
				if (previousOpen < 0)
				{
					return false;
				}

				first = previousOpen;
			}

			CSharpToken before = Previous(tokens, first);
			return before == null || (before.Kind == CSharpTokenKind.Punctuation && MemberStarts.Contains(before.Text));
		}

		private static int FindMatchingOpen(IReadOnlyList<CSharpToken> tokens, int close)
		{
			int depth = 0;
			for (int j = close; j >= 0; j--)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation("}"))
				{
					depth++;
				}
				else if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("{"))
				{
					depth--;
					if (depth == 0)
					{
						return token.IsPunctuation("[") ? j : -1;
					}
				}
			}

			return -1;
		}

		private static bool IsEnumBody(IReadOnlyList<CSharpToken> tokens, int open)
		{
			for (int j = open - 1; j >= 0; j--)
			{
				CSharpToken token = tokens[j];
				if (token.IsKeyword("enum"))
				{
					return true;
				}

				if (token.IsPunctuation(";") || token.IsPunctuation("{") || token.IsPunctuation("}"))
				{
					return false;
				}
			}

			return false;
		}

		private static int FindEnclosingOpen(IReadOnlyList<CSharpToken> tokens, int index)
		{
			int depth = 0;
			for (int j = index - 1; j >= 0; j--)
			{
				CSharpToken token = tokens[j];
				if (token.IsPunctuation(")") || token.IsPunctuation("]") || token.IsPunctuation("}"))
				{
					depth++;
				}
				else if (token.IsPunctuation("(") || token.IsPunctuation("[") || token.IsPunctuation("{"))
				{
					if (depth == 0)
					{
						return j;
					}

					depth--;
				}
			}

			return -1;
		}

		private static CSharpToken Previous(IReadOnlyList<CSharpToken> tokens, int index)
		{
			return index > 0 && index - 1 < tokens.Count ? tokens[index - 1] : null;
		}

		private static CSharpToken Next(IReadOnlyList<CSharpToken> tokens, int index)
		{
			return index >= 0 && index + 1 < tokens.Count ? tokens[index + 1] : null;
		}
	}
}
