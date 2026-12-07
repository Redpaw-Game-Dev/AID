namespace LazyRedpaw.AID.Core
{
	internal enum GenerationDiagnosticCode
	{
		InvalidSettingsFile,
		TargetAssemblyNotFound,
		NoTargetAssembly,
		EditorOnlyTargetAssembly,
		MissingRuntimeReference,
		MissingOutputFolder,
		OutputFolderInOtherAssembly,
		OutputFolderNotWritable,
		BaseCategoryNotGenerated,
		PartialExtensionInOtherAssembly,
		MissingBaseAssemblyReference,
		DuplicateFilePath,
		FileNotOwned,
		UnknownRegistryFile,
		OrphanedFile
	}
}
