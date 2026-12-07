using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupScanInput
	{
		public IReadOnlyList<GenerationRegistry> Registries { get; }
		public GeneratedCategories GeneratedCategories { get; }
		public IReadOnlyList<CleanupItem> Items { get; }
		public IReadOnlyList<CleanupSourceFile> Files { get; }
		public IReadOnlyList<CompiledTypeName> CompiledTypes { get; }

		public CleanupScanInput(IEnumerable<GenerationRegistry> registries, GeneratedCategories generatedCategories,
			IEnumerable<CleanupItem> items, IEnumerable<CleanupSourceFile> files,
			IEnumerable<CompiledTypeName> compiledTypes)
		{
			Registries = ModelCollections.Copy(registries, nameof(registries));
			GeneratedCategories = generatedCategories ?? throw new ArgumentNullException(nameof(generatedCategories));
			Items = ModelCollections.Copy(items, nameof(items));
			Files = ModelCollections.Copy(files, nameof(files));
			CompiledTypes = ModelCollections.Copy(compiledTypes, nameof(compiledTypes));
			var paths = new HashSet<string>(StringComparer.Ordinal);
			foreach (CleanupSourceFile file in Files)
			{
				if (!paths.Add(file.Path))
				{
					throw new ArgumentException("The same source file is passed more than once.", nameof(files));
				}
			}
		}
	}
}
