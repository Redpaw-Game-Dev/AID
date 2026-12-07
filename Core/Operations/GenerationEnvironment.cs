using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GenerationEnvironment
	{
		public IReadOnlyList<GenerationAssembly> Assemblies { get; }
		public IReadOnlyList<ExistingGeneratedFile> ExistingFiles { get; }
		public IReadOnlyList<SettingsFileDiagnostic> SettingsDiagnostics { get; }

		public GenerationEnvironment(IEnumerable<GenerationAssembly> assemblies,
			IEnumerable<ExistingGeneratedFile> existingFiles, IEnumerable<SettingsFileDiagnostic> settingsDiagnostics)
		{
			Assemblies = ModelCollections.Copy(assemblies, nameof(assemblies));
			ExistingFiles = ModelCollections.Copy(existingFiles, nameof(existingFiles));
			SettingsDiagnostics = ModelCollections.Copy(settingsDiagnostics, nameof(settingsDiagnostics));
		}

		public CodeGenerationInput CreateInput(IEnumerable<GenerationRegistry> registries,
			IEnumerable<Diagnostic> validatorDiagnostics, bool hasUnparsedRegistries)
		{
			return CreateInput(registries, validatorDiagnostics, hasUnparsedRegistries, Array.Empty<Guid>());
		}

		public CodeGenerationInput CreateInput(IEnumerable<GenerationRegistry> registries,
			IEnumerable<Diagnostic> validatorDiagnostics, bool hasUnparsedRegistries,
			IEnumerable<Guid> removedRegistryGuids)
		{
			return new CodeGenerationInput(Assemblies, registries, ExistingFiles, validatorDiagnostics,
				SettingsDiagnostics, hasUnparsedRegistries, removedRegistryGuids);
		}
	}
}
