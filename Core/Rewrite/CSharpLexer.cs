using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CSharpLexer
	{
		private const int MaxInterpolationDepth = 64;
		private const char NextLine = (char)0x0085;
		private const char LineSeparator = (char)0x2028;
		private const char ParagraphSeparator = (char)0x2029;

		private static readonly string[] MultiCharacterPunctuation =
		{
			"::", "=>", "==", "!=", "<=", "&&", "||", "??", "++", "--", "->"
		};

		private readonly string _text;
		private readonly List<CSharpToken> _tokens = new();
		private readonly List<StringLiteralText> _strings = new();
		private int _position;
		private bool _isLineStart = true;
		private int _interpolationDepth;

		private CSharpLexer(string text)
		{
			_text = text;
		}

		public static IReadOnlyList<CSharpToken> Tokenize(string text)
		{
			return Lex(text).Tokens;
		}

		public static CSharpLexResult Lex(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var lexer = new CSharpLexer(text);
			lexer.LexCode(false);
			return new CSharpLexResult(lexer._tokens, lexer._strings);
		}

		public static bool IsLineBreak(char c)
		{
			return c == '\n' || c == '\r' || c == NextLine || c == LineSeparator || c == ParagraphSeparator;
		}

		private void LexCode(bool isHole)
		{
			int depth = 0;
			while (_position < _text.Length)
			{
				char c = _text[_position];
				if (IsLineBreak(c))
				{
					_position++;
					_isLineStart = true;
					continue;
				}

				if (char.IsWhiteSpace(c))
				{
					_position++;
					continue;
				}

				if (c == '#' && _isLineStart && !isHole)
				{
					SkipToLineEnd();
					continue;
				}

				_isLineStart = false;
				if (isHole && depth == 0 && EndsHole(c))
				{
					return;
				}

				if (!LexLiteralOrTrivia(c))
				{
					LexToken(c, isHole, ref depth);
				}
			}
		}

		private bool EndsHole(char c)
		{
			if (c == '}')
			{
				AddPunctuation(1);
				return true;
			}

			if (c != ':' || Peek(1) == ':')
			{
				return false;
			}

			while (_position < _text.Length && _text[_position] != '}' && _text[_position] != '"')
			{
				_position++;
			}

			if (_position < _text.Length && _text[_position] == '}')
			{
				AddPunctuation(1);
			}

			return true;
		}

		private bool LexLiteralOrTrivia(char c)
		{
			char next = Peek(1);
			if (c == '/' && next == '/')
			{
				SkipToLineEnd();
			}
			else if (c == '/' && next == '*')
			{
				SkipBlockComment();
			}
			else if (c == '"')
			{
				LexQuoted('"');
			}
			else if (c == '\'')
			{
				LexQuoted('\'');
			}
			else if (c == '@' && next == '"')
			{
				LexVerbatimString();
			}
			else if (c == '$' && next == '"')
			{
				LexInterpolatedString(2, false);
			}
			else if (((c == '$' && next == '@') || (c == '@' && next == '$')) && Peek(2) == '"')
			{
				LexInterpolatedString(3, true);
			}
			else
			{
				return false;
			}

			return true;
		}

		private void LexToken(char c, bool isHole, ref int depth)
		{
			if (IsIdentifierStartAt(_position) || (c == '@' && IsIdentifierStartAt(_position + 1)))
			{
				LexIdentifier();
				return;
			}

			if (IsDigit(c) || (c == '.' && IsDigit(Peek(1))))
			{
				LexNumber();
				return;
			}

			if (isHole)
			{
				if (c == '(' || c == '[' || c == '{')
				{
					depth++;
				}
				else if (c == ')' || c == ']' || c == '}')
				{
					depth--;
				}
			}

			AddPunctuation(PunctuationLength());
		}

		private void LexIdentifier()
		{
			int start = _position;
			bool isVerbatim = _text[_position] == '@';
			if (isVerbatim)
			{
				_position++;
			}

			var name = new StringBuilder();
			bool hasEscape = false;
			bool isFirst = true;
			while (_position < _text.Length && TryReadIdentifierCharacter(_position, out string value, out int length,
				out UnicodeCategory category, out bool isEscape))
			{
				bool isAccepted = isFirst ? IsIdentifierStart(value, category) : IsIdentifierPart(category);
				if (!isAccepted)
				{
					break;
				}

				if (category != UnicodeCategory.Format)
				{
					name.Append(value);
				}

				hasEscape |= isEscape;
				isFirst = false;
				_position += length;
			}

			if (_position == start)
			{
				_position++;
			}

			string text = name.ToString();
			CSharpTokenKind kind = !isVerbatim && !hasEscape && IdentifierRules.IsKeyword(text)
				? CSharpTokenKind.Keyword
				: CSharpTokenKind.Identifier;
			_tokens.Add(new CSharpToken(kind, text, start, _position - start));
		}

		private void LexNumber()
		{
			int start = _position;
			_position++;
			while (_position < _text.Length)
			{
				char c = _text[_position];
				char previous = _text[_position - 1];
				bool isExponentSign = (c == '+' || c == '-') && (previous == 'e' || previous == 'E')
					&& IsDigit(Peek(1));
				if (char.IsLetterOrDigit(c) || c == '_' || (c == '.' && IsDigit(Peek(1))) || isExponentSign)
				{
					_position++;
					continue;
				}

				break;
			}

			AddLiteral(start);
		}

		private void LexQuoted(char quote)
		{
			int start = _position;
			_position++;
			int contentEnd = -1;
			while (_position < _text.Length)
			{
				char c = _text[_position];
				if (c == '\\')
				{
					_position = Math.Min(_position + 2, _text.Length);
					continue;
				}

				if (c == quote)
				{
					contentEnd = _position;
					_position++;
					break;
				}

				if (IsLineBreak(c))
				{
					break;
				}

				_position++;
			}

			AddString(start, start + 1, contentEnd >= 0 ? contentEnd : _position, false, false);
			AddLiteral(start);
		}

		private void LexVerbatimString()
		{
			int start = _position;
			_position += 2;
			bool isClosed = SkipVerbatimBody();
			AddString(start, start + 2, isClosed ? _position - 1 : _position, true, false);
			AddLiteral(start);
		}

		private bool SkipVerbatimBody()
		{
			while (_position < _text.Length)
			{
				if (_text[_position] == '"')
				{
					if (Peek(1) != '"')
					{
						_position++;
						return true;
					}

					_position++;
				}

				_position++;
			}

			return false;
		}

		private void LexInterpolatedString(int prefixLength, bool isVerbatim)
		{
			int start = _position;
			_position += prefixLength;
			AddLiteral(start);
			_interpolationDepth++;
			int partStart = _position;
			int partEnd = -1;
			while (_position < _text.Length)
			{
				char c = _text[_position];
				if (c == '"')
				{
					if (!isVerbatim || Peek(1) != '"')
					{
						partEnd = _position;
						_position++;
						break;
					}

					_position += 2;
					continue;
				}

				if (!isVerbatim && c == '\\')
				{
					_position = Math.Min(_position + 2, _text.Length);
					continue;
				}

				if (!isVerbatim && IsLineBreak(c))
				{
					break;
				}

				if ((c == '{' || c == '}') && Peek(1) == c)
				{
					_position += 2;
					continue;
				}

				if (c == '{' && _interpolationDepth <= MaxInterpolationDepth)
				{
					AddString(start, partStart, _position, isVerbatim, true);
					AddPunctuation(1);
					LexCode(true);
					partStart = _position;
					continue;
				}

				_position++;
			}

			AddString(start, partStart, partEnd >= 0 ? partEnd : _position, isVerbatim, true);
			_interpolationDepth--;
			_isLineStart = false;
		}

		private void SkipToLineEnd()
		{
			while (_position < _text.Length && !IsLineBreak(_text[_position]))
			{
				_position++;
			}
		}

		private void SkipBlockComment()
		{
			_position += 2;
			while (_position < _text.Length)
			{
				if (_text[_position] == '*' && Peek(1) == '/')
				{
					_position += 2;
					return;
				}

				_position++;
			}
		}

		private int PunctuationLength()
		{
			foreach (string punctuation in MultiCharacterPunctuation)
			{
				if (string.CompareOrdinal(_text, _position, punctuation, 0, punctuation.Length) == 0)
				{
					return punctuation.Length;
				}
			}

			return 1;
		}

		private void AddPunctuation(int length)
		{
			int start = _position;
			_position = Math.Min(_position + length, _text.Length);
			string text = _text.Substring(start, _position - start);
			_tokens.Add(new CSharpToken(CSharpTokenKind.Punctuation, text, start, _position - start));
		}

		private void AddString(int literalStart, int start, int end, bool isVerbatim, bool isInterpolated)
		{
			int clampedEnd = Math.Min(end, _text.Length);
			if (clampedEnd > start)
			{
				_strings.Add(new StringLiteralText(literalStart, start, clampedEnd, isVerbatim, isInterpolated));
			}
		}

		private void AddLiteral(int start)
		{
			_position = Math.Min(_position, _text.Length);
			_tokens.Add(new CSharpToken(CSharpTokenKind.Literal, string.Empty, start, _position - start));
		}

		private char Peek(int offset)
		{
			int index = _position + offset;
			return index < _text.Length ? _text[index] : '\0';
		}

		private bool IsIdentifierStartAt(int index)
		{
			return index < _text.Length
				&& TryReadIdentifierCharacter(index, out string value, out _, out UnicodeCategory category, out _)
				&& IsIdentifierStart(value, category);
		}

		private bool TryReadIdentifierCharacter(int index, out string value, out int length,
			out UnicodeCategory category, out bool isEscape)
		{
			char c = _text[index];
			isEscape = false;
			if (c == '\\')
			{
				isEscape = true;
				return TryReadEscape(index, out value, out length, out category);
			}

			if (char.IsHighSurrogate(c) && index + 1 < _text.Length && char.IsLowSurrogate(_text[index + 1]))
			{
				value = _text.Substring(index, 2);
				length = 2;
			}
			else
			{
				value = c.ToString();
				length = 1;
			}

			category = CharUnicodeInfo.GetUnicodeCategory(value, 0);
			return true;
		}

		private bool TryReadEscape(int index, out string value, out int length, out UnicodeCategory category)
		{
			value = string.Empty;
			category = UnicodeCategory.OtherNotAssigned;
			char marker = index + 1 < _text.Length ? _text[index + 1] : '\0';
			int digitCount = marker == 'u' ? 4 : marker == 'U' ? 8 : 0;
			length = digitCount + 2;
			if (digitCount == 0 || index + length > _text.Length)
			{
				return false;
			}

			string digits = _text.Substring(index + 2, digitCount);
			bool isParsed = int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture,
				out int codePoint);
			if (!isParsed || codePoint < 0 || codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))
			{
				return false;
			}

			value = char.ConvertFromUtf32(codePoint);
			category = CharUnicodeInfo.GetUnicodeCategory(value, 0);
			return true;
		}

		private static bool IsIdentifierStart(string value, UnicodeCategory category)
		{
			return value == "_" || IsLetter(category);
		}

		private static bool IsIdentifierPart(UnicodeCategory category)
		{
			return IsLetter(category)
				|| category == UnicodeCategory.DecimalDigitNumber
				|| category == UnicodeCategory.ConnectorPunctuation
				|| category == UnicodeCategory.NonSpacingMark
				|| category == UnicodeCategory.SpacingCombiningMark
				|| category == UnicodeCategory.Format;
		}

		private static bool IsLetter(UnicodeCategory category)
		{
			return category == UnicodeCategory.UppercaseLetter
				|| category == UnicodeCategory.LowercaseLetter
				|| category == UnicodeCategory.TitlecaseLetter
				|| category == UnicodeCategory.ModifierLetter
				|| category == UnicodeCategory.OtherLetter
				|| category == UnicodeCategory.LetterNumber;
		}

		private static bool IsDigit(char c)
		{
			return c >= '0' && c <= '9';
		}
	}
}
