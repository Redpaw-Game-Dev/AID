using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class SettingsFileDiagnostic
	{
		public string FilePath { get; }
		public AidFileDiagnostic Diagnostic { get; }

		public SettingsFileDiagnostic(string filePath, AidFileDiagnostic diagnostic)
		{
			FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
			Diagnostic = diagnostic ?? throw new ArgumentNullException(nameof(diagnostic));
		}
	}
}
