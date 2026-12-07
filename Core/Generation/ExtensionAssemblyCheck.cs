using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionAssemblyCheck
	{
		public static readonly ExtensionAssemblyCheck Allowed = new(false, default, string.Empty);

		public bool HasProblem { get; }
		public GenerationDiagnosticCode Code { get; }
		public string Message { get; }

		public bool IsAllowed
		{
			get { return !HasProblem; }
		}

		private ExtensionAssemblyCheck(bool hasProblem, GenerationDiagnosticCode code, string message)
		{
			HasProblem = hasProblem;
			Code = code;
			Message = message;
		}

		public static ExtensionAssemblyCheck Problem(GenerationDiagnosticCode code, string format, params object[] args)
		{
			if (format == null)
			{
				throw new ArgumentNullException(nameof(format));
			}

			return new ExtensionAssemblyCheck(true, code, string.Format(CultureInfo.InvariantCulture, format, args));
		}
	}
}
