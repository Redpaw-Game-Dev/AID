using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class QualifiedName
	{
		public int FirstToken { get; }
		public bool IsGlobal { get; }
		public bool IsAliasQualified { get; }
		public bool IsGeneric { get; }
		public IReadOnlyList<int> SegmentTokens { get; }
		public IReadOnlyList<string> Segments { get; }

		public QualifiedName(int firstToken, bool isGlobal, bool isAliasQualified, bool isGeneric,
			IEnumerable<int> segmentTokens, IEnumerable<string> segments)
		{
			if (segmentTokens == null)
			{
				throw new ArgumentNullException(nameof(segmentTokens));
			}

			FirstToken = firstToken;
			IsGlobal = isGlobal;
			IsAliasQualified = isAliasQualified;
			IsGeneric = isGeneric;
			SegmentTokens = new List<int>(segmentTokens);
			Segments = ModelCollections.Copy(segments, nameof(segments));
		}
	}
}
