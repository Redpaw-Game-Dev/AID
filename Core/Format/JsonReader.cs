using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal sealed class JsonReader
	{
		public const int MaxDepth = 64;
		private const char ByteOrderMark = (char)0xFEFF;

		private readonly string _text;
		private int _position;
		private int _line = 1;
		private int _lineStart;
		private JsonReadError _error;

		private int Column
		{
			get { return _position - _lineStart + 1; }
		}

		private bool IsAtEnd
		{
			get { return _position >= _text.Length; }
		}

		private JsonReader(string text)
		{
			_text = text;
		}

		public static bool TryRead(string text, out JsonValue value, out JsonReadError error)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var reader = new JsonReader(text);
			reader.SkipByteOrderMark();
			if (reader.TryReadDocument(out value))
			{
				error = null;
				return true;
			}

			value = null;
			error = reader._error;
			return false;
		}

		private void SkipByteOrderMark()
		{
			if (_text.Length > 0 && _text[0] == ByteOrderMark)
			{
				_position = 1;
				_lineStart = 1;
			}
		}

		private bool TryReadDocument(out JsonValue value)
		{
			if (!TryReadValue(0, out value))
			{
				return false;
			}

			SkipWhitespace();
			if (!IsAtEnd)
			{
				value = null;
				var message = "Unexpected content after the end of the document.";
				return Fail(message);
			}

			return true;
		}

		private bool TryReadValue(int depth, out JsonValue value)
		{
			value = null;
			SkipWhitespace();
			if (IsAtEnd)
			{
				return Fail("Unexpected end of the file.");
			}

			int line = _line;
			int column = Column;
			char c = _text[_position];
			switch (c)
			{
				case '{':
					return TryReadObject(depth + 1, line, column, out value);
				case '[':
					return TryReadArray(depth + 1, line, column, out value);
				case '"':
					return TryReadStringValue(line, column, out value);
				case 't':
					return TryReadLiteral("true", JsonValue.CreateBoolean(true, line, column), out value);
				case 'f':
					return TryReadLiteral("false", JsonValue.CreateBoolean(false, line, column), out value);
				case 'n':
					return TryReadLiteral("null", JsonValue.CreateNull(line, column), out value);
			}

			if (c == '-' || IsDigit(c))
			{
				return TryReadNumber(line, column, out value);
			}

			return FailUnexpectedCharacter();
		}

		private bool TryReadObject(int depth, int line, int column, out JsonValue value)
		{
			value = null;
			if (depth > MaxDepth)
			{
				return FailTooDeep();
			}

			_position++;
			var members = new List<JsonMember>();
			SkipWhitespace();
			if (TryConsume('}'))
			{
				value = JsonValue.CreateObject(members, line, column);
				return true;
			}

			while (true)
			{
				SkipWhitespace();
				if (IsAtEnd || _text[_position] != '"')
				{
					var message = "Expected a property name in double quotes.";
					return Fail(message);
				}

				int nameLine = _line;
				int nameColumn = Column;
				if (!TryReadString(out string name))
				{
					return false;
				}

				SkipWhitespace();
				if (!TryConsume(':'))
				{
					return Fail("Expected ':' after a property name.");
				}

				if (!TryReadValue(depth, out JsonValue memberValue))
				{
					return false;
				}

				members.Add(new JsonMember(name, nameLine, nameColumn, memberValue));
				SkipWhitespace();
				if (TryConsume('}'))
				{
					value = JsonValue.CreateObject(members, line, column);
					return true;
				}

				if (!TryConsume(','))
				{
					var message = "Expected ',' or '}' after a property value.";
					return Fail(message);
				}
			}
		}

		private bool TryReadArray(int depth, int line, int column, out JsonValue value)
		{
			value = null;
			if (depth > MaxDepth)
			{
				return FailTooDeep();
			}

			_position++;
			var items = new List<JsonValue>();
			SkipWhitespace();
			if (TryConsume(']'))
			{
				value = JsonValue.CreateArray(items, line, column);
				return true;
			}

			while (true)
			{
				if (!TryReadValue(depth, out JsonValue item))
				{
					return false;
				}

				items.Add(item);
				SkipWhitespace();
				if (TryConsume(']'))
				{
					value = JsonValue.CreateArray(items, line, column);
					return true;
				}

				if (!TryConsume(','))
				{
					var message = "Expected ',' or ']' after an array item.";
					return Fail(message);
				}
			}
		}

		private bool TryReadStringValue(int line, int column, out JsonValue value)
		{
			value = null;
			if (!TryReadString(out string text))
			{
				return false;
			}

			value = JsonValue.CreateString(text, line, column);
			return true;
		}

		private bool TryReadString(out string text)
		{
			text = null;
			_position++;
			var builder = new StringBuilder();
			while (!IsAtEnd)
			{
				char c = _text[_position];
				if (c == '"')
				{
					_position++;
					text = builder.ToString();
					return true;
				}

				if (c < ' ')
				{
					var message = "Control characters in strings must be escaped.";
					return Fail(message);
				}

				if (c != '\\')
				{
					builder.Append(c);
					_position++;
					continue;
				}

				_position++;
				if (!TryReadEscape(builder))
				{
					return false;
				}
			}

			return Fail("Unterminated string.");
		}

		private bool TryReadEscape(StringBuilder builder)
		{
			if (IsAtEnd)
			{
				return Fail("Unterminated string.");
			}

			char escape = _text[_position];
			switch (escape)
			{
				case '"':
				case '\\':
				case '/':
					builder.Append(escape);
					break;
				case 'b':
					builder.Append('\b');
					break;
				case 'f':
					builder.Append('\f');
					break;
				case 'n':
					builder.Append('\n');
					break;
				case 'r':
					builder.Append('\r');
					break;
				case 't':
					builder.Append('\t');
					break;
				case 'u':
					return TryReadUnicodeEscape(builder);
				default:
					var format = "Invalid escape sequence '\\{0}'.";
					return Fail(string.Format(CultureInfo.InvariantCulture, format, escape));
			}

			_position++;
			return true;
		}

		private bool TryReadUnicodeEscape(StringBuilder builder)
		{
			int code = 0;
			for (int i = 1; i <= 4; i++)
			{
				int index = _position + i;
				int digit = index < _text.Length ? HexDigitValue(_text[index]) : -1;
				if (digit < 0)
				{
					var message = "Expected four hexadecimal digits after '\\u'.";
					return Fail(message);
				}

				code = code * 16 + digit;
			}

			builder.Append((char)code);
			_position += 5;
			return true;
		}

		private bool TryReadNumber(int line, int column, out JsonValue value)
		{
			value = null;
			int start = _position;
			TryConsume('-');
			if (!TryConsume('0') && !TryConsumeDigits())
			{
				return Fail("Invalid number.");
			}

			if (TryConsume('.') && !TryConsumeDigits())
			{
				return Fail("Invalid number.");
			}

			if (TryConsume('e') || TryConsume('E'))
			{
				if (!TryConsume('+'))
				{
					TryConsume('-');
				}

				if (!TryConsumeDigits())
				{
					return Fail("Invalid number.");
				}
			}

			value = JsonValue.CreateNumber(_text.Substring(start, _position - start), line, column);
			return true;
		}

		private bool TryReadLiteral(string literal, JsonValue literalValue, out JsonValue value)
		{
			value = null;
			if (_position + literal.Length > _text.Length
				|| string.CompareOrdinal(_text, _position, literal, 0, literal.Length) != 0)
			{
				return FailUnexpectedCharacter();
			}

			_position += literal.Length;
			value = literalValue;
			return true;
		}

		private bool TryConsumeDigits()
		{
			int start = _position;
			while (!IsAtEnd && IsDigit(_text[_position]))
			{
				_position++;
			}

			return _position > start;
		}

		private bool TryConsume(char c)
		{
			if (IsAtEnd || _text[_position] != c)
			{
				return false;
			}

			_position++;
			return true;
		}

		private void SkipWhitespace()
		{
			while (!IsAtEnd)
			{
				char c = _text[_position];
				if (c == ' ' || c == '\t')
				{
					_position++;
				}
				else if (c == '\n')
				{
					_position++;
					StartLine();
				}
				else if (c == '\r')
				{
					_position++;
					TryConsume('\n');
					StartLine();
				}
				else
				{
					return;
				}
			}
		}

		private void StartLine()
		{
			_line++;
			_lineStart = _position;
		}

		private bool FailUnexpectedCharacter()
		{
			char c = _text[_position];
			string shown = c < ' ' || char.IsSurrogate(c)
				? string.Format(CultureInfo.InvariantCulture, "U+{0:X4}", (int)c)
				: string.Format(CultureInfo.InvariantCulture, "'{0}'", c);
			return Fail(string.Format(CultureInfo.InvariantCulture, "Unexpected character {0}.", shown));
		}

		private bool FailTooDeep()
		{
			var format = "The document is nested deeper than {0} levels.";
			return Fail(string.Format(CultureInfo.InvariantCulture, format, MaxDepth));
		}

		private bool Fail(string message)
		{
			_error = new JsonReadError(message, _line, Column);
			return false;
		}

		private static bool IsDigit(char c)
		{
			return c >= '0' && c <= '9';
		}

		private static int HexDigitValue(char c)
		{
			if (c >= '0' && c <= '9')
			{
				return c - '0';
			}

			if (c >= 'a' && c <= 'f')
			{
				return c - 'a' + 10;
			}

			if (c >= 'A' && c <= 'F')
			{
				return c - 'A' + 10;
			}

			return -1;
		}
	}
}
