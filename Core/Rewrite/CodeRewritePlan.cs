using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeRewritePlan
	{
		public static readonly CodeRewritePlan Empty = new(Array.Empty<RewrittenFile>(), Array.Empty<RewriteEdit>(),
			Array.Empty<RenamedPartialPart>(), Array.Empty<SkippedReference>(), Array.Empty<RewriteProblem>());

		public IReadOnlyList<RewrittenFile> Files { get; }
		public IReadOnlyList<RewriteEdit> Edits { get; }
		public IReadOnlyList<RenamedPartialPart> RenamedPartials { get; }
		public IReadOnlyList<SkippedReference> Skipped { get; }
		public IReadOnlyList<RewriteProblem> Problems { get; }

		public bool HasProblems
		{
			get { return Problems.Count > 0; }
		}

		public CodeRewritePlan(IEnumerable<RewrittenFile> files, IEnumerable<RewriteEdit> edits,
			IEnumerable<RenamedPartialPart> renamedPartials, IEnumerable<SkippedReference> skipped,
			IEnumerable<RewriteProblem> problems)
		{
			Files = ModelCollections.Copy(files, nameof(files));
			Edits = ModelCollections.Copy(edits, nameof(edits));
			RenamedPartials = ModelCollections.Copy(renamedPartials, nameof(renamedPartials));
			Skipped = ModelCollections.Copy(skipped, nameof(skipped));
			Problems = ModelCollections.Copy(problems, nameof(problems));
		}
	}
}
