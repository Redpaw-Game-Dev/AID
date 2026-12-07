using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class Diagnostic
	{
		public DiagnosticSeverity Severity { get; }
		public DiagnosticCode Code { get; }
		public string Message { get; }
		public RegistryModel Registry { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }

		public Diagnostic(DiagnosticSeverity severity, DiagnosticCode code, string message, RegistryModel registry,
			ulong categoryID, ulong entryID)
		{
			Severity = severity;
			Code = code;
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Registry = registry ?? throw new ArgumentNullException(nameof(registry));
			CategoryID = categoryID;
			EntryID = entryID;
		}

		public override string ToString()
		{
			return string.Format(CultureInfo.InvariantCulture, "{0} {1}: {2}", Severity, Code, Message);
		}
	}
}
