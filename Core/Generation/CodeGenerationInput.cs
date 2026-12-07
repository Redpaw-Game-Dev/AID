using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeGenerationInput
	{
		public IReadOnlyList<GenerationAssembly> Assemblies { get; }
		public IReadOnlyList<GenerationRegistry> Registries { get; }
		public IReadOnlyList<ExistingGeneratedFile> ExistingFiles { get; }
		public IReadOnlyList<Diagnostic> ValidatorDiagnostics { get; }
		public IReadOnlyList<SettingsFileDiagnostic> SettingsDiagnostics { get; }
		public bool HasUnparsedRegistries { get; }
		public IReadOnlyCollection<Guid> RemovedRegistryGuids { get; }

		public CodeGenerationInput(IEnumerable<GenerationAssembly> assemblies,
			IEnumerable<GenerationRegistry> registries, IEnumerable<ExistingGeneratedFile> existingFiles,
			IEnumerable<Diagnostic> validatorDiagnostics, IEnumerable<SettingsFileDiagnostic> settingsDiagnostics,
			bool hasUnparsedRegistries)
			: this(assemblies, registries, existingFiles, validatorDiagnostics, settingsDiagnostics,
				hasUnparsedRegistries, Array.Empty<Guid>())
		{
		}

		public CodeGenerationInput(IEnumerable<GenerationAssembly> assemblies,
			IEnumerable<GenerationRegistry> registries, IEnumerable<ExistingGeneratedFile> existingFiles,
			IEnumerable<Diagnostic> validatorDiagnostics, IEnumerable<SettingsFileDiagnostic> settingsDiagnostics,
			bool hasUnparsedRegistries, IEnumerable<Guid> removedRegistryGuids)
		{
			Assemblies = ModelCollections.Copy(assemblies, nameof(assemblies));
			Registries = ModelCollections.Copy(registries, nameof(registries));
			ExistingFiles = ModelCollections.Copy(existingFiles, nameof(existingFiles));
			ValidatorDiagnostics = ModelCollections.Copy(validatorDiagnostics, nameof(validatorDiagnostics));
			SettingsDiagnostics = ModelCollections.Copy(settingsDiagnostics, nameof(settingsDiagnostics));
			HasUnparsedRegistries = hasUnparsedRegistries;
			if (removedRegistryGuids == null)
			{
				throw new ArgumentNullException(nameof(removedRegistryGuids));
			}

			RemovedRegistryGuids = new HashSet<Guid>(removedRegistryGuids);
		}
	}
}
