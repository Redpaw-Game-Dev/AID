using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCodeRewriter
	{
		private const string FindingInfo = "Finding C# files…";
		private const string PlanningInfo = "Planning the code rewrite…";
		private const string NotDecodedReason = "The file is neither valid UTF-8 nor UTF-16 with a byte order mark, "
			+ "so its references are not rewritten.";

		public static AidCodeRewrite Prepare(IAidSourceFiles files, string label, CodeRewriteTransition transition)
		{
			if (files == null)
			{
				throw new ArgumentNullException(nameof(files));
			}

			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			if (transition == null)
			{
				throw new ArgumentNullException(nameof(transition));
			}

			if (!transition.HasRenames)
			{
				return AidCodeRewrite.NotNeeded(transition.HasStoppedRenames);
			}

			try
			{
				return Plan(files, "AID: " + label, transition);
			}
			finally
			{
				files.ClearProgress();
			}
		}

		private static AidCodeRewrite Plan(IAidSourceFiles files, string title, CodeRewriteTransition transition)
		{
			if (files.ShowProgress(title, FindingInfo, 0f))
			{
				return AidCodeRewrite.Canceled;
			}

			IReadOnlyList<string> paths = files.FindPaths();
			var sources = new Dictionary<string, AidSourceText>(StringComparer.Ordinal);
			var candidates = new List<RewriteSourceFile>();
			var skippedFiles = new List<SkippedFile>();
			for (int i = 0; i < paths.Count; i++)
			{
				string path = paths[i];
				if (files.ShowProgress(title, "Reading " + path, (float)i / paths.Count))
				{
					return AidCodeRewrite.Canceled;
				}

				byte[] bytes = files.ReadBytes(path);
				if (!AidSourceText.TryDecode(bytes, out AidSourceText source))
				{
					if (AidSourceText.MayContainAny(bytes, transition.SearchNames))
					{
						skippedFiles.Add(new SkippedFile(path, NotDecodedReason));
					}

					continue;
				}

				if (ContainsAny(source.Text, transition.SearchNames))
				{
					string assemblyName = AidAssemblyCollector.GetScriptAssembly(path);
					sources.Add(path, source);
					candidates.Add(new RewriteSourceFile(path, source.Text, assemblyName, true));
				}
			}

			if (files.ShowProgress(title, PlanningInfo, 1f))
			{
				return AidCodeRewrite.Canceled;
			}

			IReadOnlyList<CompiledTypeName> compiledTypes = AidCompiledTypes.Find(transition.SearchNames,
				transition.QualifierNames);
			var input = new CodeRewriteInput(transition, candidates, compiledTypes);
			return AidCodeRewrite.Planned(CodeRewritePlanner.Plan(input), skippedFiles, sources,
				transition.HasStoppedRenames);
		}

		private static bool ContainsAny(string text, IReadOnlyList<string> names)
		{
			foreach (string name in names)
			{
				if (text.IndexOf(name, StringComparison.Ordinal) >= 0)
				{
					return true;
				}
			}

			return false;
		}
	}
}
