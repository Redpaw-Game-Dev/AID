using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeRewriteInput
	{
		public CodeRewriteTransition Transition { get; }
		public IReadOnlyList<RewriteSourceFile> Files { get; }
		public IReadOnlyList<CompiledTypeName> CompiledTypes { get; }

		public CodeRewriteInput(CodeRewriteTransition transition, IEnumerable<RewriteSourceFile> files,
			IEnumerable<CompiledTypeName> compiledTypes)
		{
			Transition = transition ?? throw new ArgumentNullException(nameof(transition));
			Files = ModelCollections.Copy(files, nameof(files));
			CompiledTypes = ModelCollections.Copy(compiledTypes, nameof(compiledTypes));
			var paths = new HashSet<string>(StringComparer.Ordinal);
			foreach (RewriteSourceFile file in Files)
			{
				if (!paths.Add(file.Path))
				{
					throw new ArgumentException("The same source file is passed more than once.", nameof(files));
				}
			}
		}
	}
}
