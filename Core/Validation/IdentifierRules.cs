using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class IdentifierRules
	{
		private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
		{
			"abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
			"class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum",
			"event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
			"if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
			"new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
			"readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
			"struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
			"unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
		};

		public static bool HasIdentifierSyntax(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			if (name.Length == 0 || !IsIdentifierStart(name[0]))
			{
				return false;
			}

			for (int i = 1; i < name.Length; i++)
			{
				if (!IsIdentifierPart(name[i]))
				{
					return false;
				}
			}

			return true;
		}

		public static bool IsKeyword(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return Keywords.Contains(name);
		}

		public static bool IsValidNamespace(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			foreach (string part in name.Split('.'))
			{
				if (!HasIdentifierSyntax(part) || IsKeyword(part))
				{
					return false;
				}
			}

			return true;
		}

		private static bool IsIdentifierStart(char c)
		{
			return c == '_' || IsLetter(CharUnicodeInfo.GetUnicodeCategory(c));
		}

		private static bool IsIdentifierPart(char c)
		{
			UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
			return IsLetter(category)
				|| category == UnicodeCategory.DecimalDigitNumber
				|| category == UnicodeCategory.ConnectorPunctuation
				|| category == UnicodeCategory.NonSpacingMark
				|| category == UnicodeCategory.SpacingCombiningMark;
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
	}
}
