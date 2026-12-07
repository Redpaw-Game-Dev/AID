using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeGenerationPlan
	{
		public IReadOnlyList<PlannedMove> FilesToMove { get; }
		public IReadOnlyList<PlannedFile> FilesToWrite { get; }
		public IReadOnlyList<string> FilesToDelete { get; }
		public IReadOnlyList<GenerationDiagnostic> Diagnostics { get; }
		public IReadOnlyList<string> Orphans { get; }
		public GeneratedCategories GeneratedCategories { get; }

		public bool HasChanges
		{
			get { return FilesToMove.Count > 0 || FilesToWrite.Count > 0 || FilesToDelete.Count > 0; }
		}

		public CodeGenerationPlan(IEnumerable<PlannedMove> filesToMove, IEnumerable<PlannedFile> filesToWrite,
			IEnumerable<string> filesToDelete, IEnumerable<GenerationDiagnostic> diagnostics,
			IEnumerable<string> orphans)
			: this(filesToMove, filesToWrite, filesToDelete, diagnostics, orphans, GeneratedCategories.None)
		{
		}

		public CodeGenerationPlan(IEnumerable<PlannedMove> filesToMove, IEnumerable<PlannedFile> filesToWrite,
			IEnumerable<string> filesToDelete, IEnumerable<GenerationDiagnostic> diagnostics,
			IEnumerable<string> orphans, GeneratedCategories generatedCategories)
		{
			FilesToMove = ModelCollections.Copy(filesToMove, nameof(filesToMove));
			FilesToWrite = ModelCollections.Copy(filesToWrite, nameof(filesToWrite));
			FilesToDelete = ModelCollections.Copy(filesToDelete, nameof(filesToDelete));
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
			Orphans = ModelCollections.Copy(orphans, nameof(orphans));
			GeneratedCategories = generatedCategories ?? throw new ArgumentNullException(nameof(generatedCategories));
		}
	}
}
