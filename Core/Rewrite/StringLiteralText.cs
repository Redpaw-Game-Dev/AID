namespace LazyRedpaw.AID.Core
{
	internal sealed class StringLiteralText
	{
		public int LiteralStart { get; }
		public int Start { get; }
		public int End { get; }
		public bool IsVerbatim { get; }
		public bool IsInterpolated { get; }

		public StringLiteralText(int literalStart, int start, int end, bool isVerbatim, bool isInterpolated)
		{
			LiteralStart = literalStart;
			Start = start;
			End = end;
			IsVerbatim = isVerbatim;
			IsInterpolated = isInterpolated;
		}
	}
}
