using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AidProjectSettingsParseResult
	{
		public IReadOnlyList<OutputFolderSetting> OutputFolders { get; }
		public IReadOnlyList<AidFileDiagnostic> Diagnostics { get; }

		public bool IsValid
		{
			get { return OutputFolders != null; }
		}

		public AidProjectSettingsParseResult(IEnumerable<OutputFolderSetting> outputFolders,
			IEnumerable<AidFileDiagnostic> diagnostics)
		{
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
			if ((outputFolders == null) == (Diagnostics.Count == 0))
			{
				var message = "A parse result holds either output folders or diagnostics.";
				throw new ArgumentException(message, nameof(outputFolders));
			}

			OutputFolders = outputFolders == null ? null : ModelCollections.Copy(outputFolders, nameof(outputFolders));
		}
	}
}
