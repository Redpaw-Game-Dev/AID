using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidAssemblyCollection
	{
		public static readonly AidAssemblyCollection Empty = new(Array.Empty<GenerationAssembly>(),
			Array.Empty<SettingsFileDiagnostic>());

		public IReadOnlyList<GenerationAssembly> Assemblies { get; }
		public IReadOnlyList<SettingsFileDiagnostic> SettingsDiagnostics { get; }

		public AidAssemblyCollection(IEnumerable<GenerationAssembly> assemblies,
			IEnumerable<SettingsFileDiagnostic> settingsDiagnostics)
		{
			Assemblies = ModelCollections.Copy(assemblies, nameof(assemblies));
			SettingsDiagnostics = ModelCollections.Copy(settingsDiagnostics, nameof(settingsDiagnostics));
		}

		public GenerationAssembly Find(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			foreach (GenerationAssembly assembly in Assemblies)
			{
				if (string.Equals(assembly.Name, name, StringComparison.Ordinal))
				{
					return assembly;
				}
			}

			return null;
		}
	}
}
