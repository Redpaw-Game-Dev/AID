using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CSharpToken
	{
		public CSharpTokenKind Kind { get; }
		public string Text { get; }
		public int Start { get; }
		public int Length { get; }

		public int End
		{
			get { return Start + Length; }
		}

		public CSharpToken(CSharpTokenKind kind, string text, int start, int length)
		{
			Kind = kind;
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Start = start;
			Length = length;
		}

		public bool IsIdentifier()
		{
			return Kind == CSharpTokenKind.Identifier;
		}

		public bool IsIdentifier(string text)
		{
			return Kind == CSharpTokenKind.Identifier && string.Equals(Text, text, StringComparison.Ordinal);
		}

		public bool IsKeyword(string text)
		{
			return Kind == CSharpTokenKind.Keyword && string.Equals(Text, text, StringComparison.Ordinal);
		}

		public bool IsPunctuation(string text)
		{
			return Kind == CSharpTokenKind.Punctuation && string.Equals(Text, text, StringComparison.Ordinal);
		}
	}
}
