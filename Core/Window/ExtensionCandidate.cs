using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionCandidate
	{
		public WindowRegistryInput Registry { get; }
		public CategoryModel Category { get; }

		public ExtensionCandidate(WindowRegistryInput registry, CategoryModel category)
		{
			Registry = registry ?? throw new ArgumentNullException(nameof(registry));
			Category = category ?? throw new ArgumentNullException(nameof(category));
		}
	}
}
