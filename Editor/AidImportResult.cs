using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidImportResult
	{
		public RuntimeRegistryData Data { get; }
		public IReadOnlyList<AidFileDiagnostic> Diagnostics { get; }

		public bool IsValid
		{
			get { return Data != null; }
		}

		public AidImportResult(RuntimeRegistryData data, IReadOnlyList<AidFileDiagnostic> diagnostics)
		{
			Data = data;
			Diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
		}
	}
}
