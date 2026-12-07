using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AidGenParseResult
	{
		public string OutputFolder { get; }
		public IReadOnlyList<AidFileDiagnostic> Diagnostics { get; }

		public bool IsValid
		{
			get { return OutputFolder != null; }
		}

		public AidGenParseResult(string outputFolder, IEnumerable<AidFileDiagnostic> diagnostics)
		{
			Diagnostics = ModelCollections.Copy(diagnostics, nameof(diagnostics));
			if ((outputFolder == null) == (Diagnostics.Count == 0))
			{
				var message = "A parse result holds either an output folder or diagnostics.";
				throw new ArgumentException(message, nameof(outputFolder));
			}

			OutputFolder = outputFolder;
		}
	}
}
