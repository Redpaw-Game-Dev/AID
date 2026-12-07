using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataState
	{
		public IReadOnlyList<AidRegistry> EditorRegistries { get; }
		public IReadOnlyList<AidRegistry> RegisteredRegistries { get; }
		public IReadOnlyList<int> RegistrationCounts { get; }
		public IReadOnlyList<ulong> WarnedIDs { get; }
		public bool IsUnknownIDWarningEnabled { get; }
		public Func<IReadOnlyList<AidRegistry>> EditorRegistryProvider { get; }

		public AidMetadataState(IReadOnlyList<AidRegistry> editorRegistries,
			IReadOnlyList<AidRegistry> registeredRegistries, IReadOnlyList<int> registrationCounts,
			IReadOnlyList<ulong> warnedIDs, bool isUnknownIDWarningEnabled,
			Func<IReadOnlyList<AidRegistry>> editorRegistryProvider)
		{
			EditorRegistries = editorRegistries ?? throw new ArgumentNullException(nameof(editorRegistries));
			RegisteredRegistries = registeredRegistries
				?? throw new ArgumentNullException(nameof(registeredRegistries));
			RegistrationCounts = registrationCounts ?? throw new ArgumentNullException(nameof(registrationCounts));
			WarnedIDs = warnedIDs ?? throw new ArgumentNullException(nameof(warnedIDs));
			IsUnknownIDWarningEnabled = isUnknownIDWarningEnabled;
			EditorRegistryProvider = editorRegistryProvider;
		}
	}
}
