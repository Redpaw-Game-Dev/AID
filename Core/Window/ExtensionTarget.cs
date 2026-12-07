using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionTarget
	{
		public WindowRegistryInput Registry { get; }
		public WindowAction Action { get; }

		public ExtensionTarget(WindowRegistryInput registry, WindowAction action)
		{
			Registry = registry ?? throw new ArgumentNullException(nameof(registry));
			Action = action ?? throw new ArgumentNullException(nameof(action));
		}
	}
}
