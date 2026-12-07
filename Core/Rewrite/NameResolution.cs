using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NameResolution
	{
		public static readonly NameResolution NotFound = new(NameResolutionKind.NotFound, string.Empty, null, 0,
			Array.Empty<string>());

		public NameResolutionKind Kind { get; }
		public string FullName { get; }
		public CodeClass Class { get; }
		public int SegmentCount { get; }
		public IReadOnlyList<string> Candidates { get; }

		private NameResolution(NameResolutionKind kind, string fullName, CodeClass codeClass, int segmentCount,
			IReadOnlyList<string> candidates)
		{
			Kind = kind;
			FullName = fullName;
			Class = codeClass;
			SegmentCount = segmentCount;
			Candidates = candidates;
		}

		public static NameResolution ForNamespace(string fullName, int segmentCount)
		{
			return new NameResolution(NameResolutionKind.Namespace, fullName, null, segmentCount,
				Array.Empty<string>());
		}

		public static NameResolution ForOtherType(string fullName, int segmentCount)
		{
			return new NameResolution(NameResolutionKind.OtherType, fullName, null, segmentCount,
				Array.Empty<string>());
		}

		public static NameResolution ForClass(CodeClass codeClass, int segmentCount)
		{
			return new NameResolution(NameResolutionKind.GeneratedClass, codeClass.FullName, codeClass, segmentCount,
				Array.Empty<string>());
		}

		public static NameResolution ForAmbiguity(IReadOnlyList<string> candidates)
		{
			return new NameResolution(NameResolutionKind.Ambiguous, string.Empty, null, 1, candidates);
		}

		public bool IsClass(string fullName, int segmentCount)
		{
			return Kind == NameResolutionKind.GeneratedClass && SegmentCount == segmentCount
				&& string.Equals(FullName, fullName, StringComparison.Ordinal);
		}
	}
}
