using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NameRuleViolation
	{
		public DiagnosticCode Code { get; }
		public string Message { get; }

		public NameRuleViolation(DiagnosticCode code, string message)
		{
			Code = code;
			Message = message ?? throw new ArgumentNullException(nameof(message));
		}
	}
}
