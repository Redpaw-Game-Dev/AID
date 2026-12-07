using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCodeRewrite
	{
		public static readonly AidCodeRewrite None = NotNeeded(false);
		public static readonly AidCodeRewrite Canceled = new(true, false, false, CodeRewritePlan.Empty,
			Array.Empty<SkippedFile>(), new Dictionary<string, AidSourceText>());

		private readonly IReadOnlyDictionary<string, AidSourceText> _sources;

		public bool IsCanceled { get; }
		public bool IsCodeRewritten { get; }
		public bool IsCodeRewriteStopped { get; }
		public CodeRewritePlan Plan { get; }
		public IReadOnlyList<SkippedFile> SkippedFiles { get; }

		private AidCodeRewrite(bool isCanceled, bool isCodeRewritten, bool isCodeRewriteStopped, CodeRewritePlan plan,
			IEnumerable<SkippedFile> skippedFiles, IReadOnlyDictionary<string, AidSourceText> sources)
		{
			IsCanceled = isCanceled;
			IsCodeRewritten = isCodeRewritten;
			IsCodeRewriteStopped = isCodeRewriteStopped;
			Plan = plan ?? throw new ArgumentNullException(nameof(plan));
			SkippedFiles = ModelCollections.Copy(skippedFiles, nameof(skippedFiles));
			_sources = sources ?? throw new ArgumentNullException(nameof(sources));
		}

		public static AidCodeRewrite NotNeeded(bool isCodeRewriteStopped)
		{
			return new AidCodeRewrite(false, false, isCodeRewriteStopped, CodeRewritePlan.Empty,
				Array.Empty<SkippedFile>(), new Dictionary<string, AidSourceText>());
		}

		public static AidCodeRewrite Planned(CodeRewritePlan plan, IEnumerable<SkippedFile> skippedFiles,
			IReadOnlyDictionary<string, AidSourceText> sources, bool isCodeRewriteStopped)
		{
			return new AidCodeRewrite(false, true, isCodeRewriteStopped, plan, skippedFiles, sources);
		}

		public void Write(IAidSourceFiles files)
		{
			if (files == null)
			{
				throw new ArgumentNullException(nameof(files));
			}

			foreach (RewrittenFile file in Plan.Files)
			{
				if (!_sources.TryGetValue(file.Path, out AidSourceText source))
				{
					throw new InvalidOperationException("A rewritten file was not read before the rewrite.");
				}

				if (!string.Equals(source.Text, file.Text, StringComparison.Ordinal))
				{
					files.Write(file.Path, source.Encode(file.Text));
				}
			}
		}
	}
}
