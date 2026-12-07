using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CSharpLexResult
	{
		public IReadOnlyList<CSharpToken> Tokens { get; }
		public IReadOnlyList<StringLiteralText> Strings { get; }

		public CSharpLexResult(IReadOnlyList<CSharpToken> tokens, IReadOnlyList<StringLiteralText> strings)
		{
			Tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
			Strings = strings ?? throw new ArgumentNullException(nameof(strings));
		}
	}
}
