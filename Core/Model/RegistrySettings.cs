using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistrySettings
	{
		public string Namespace { get; }
		public string TargetAssembly { get; }
		public bool IsCodeGenerationEnabled { get; }
		public bool IsIncludedInBuild { get; }

		public RegistrySettings(string namespaceName, string targetAssembly, bool isCodeGenerationEnabled,
			bool isIncludedInBuild)
		{
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			TargetAssembly = targetAssembly ?? throw new ArgumentNullException(nameof(targetAssembly));
			IsCodeGenerationEnabled = isCodeGenerationEnabled;
			IsIncludedInBuild = isIncludedInBuild;
		}
	}
}
