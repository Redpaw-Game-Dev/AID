using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class OperationEvaluation
	{
		public IReadOnlyList<Diagnostic> ValidatorDiagnostics { get; }
		public CodeGenerationPlan Plan { get; }
		public IReadOnlyList<OperationError> Errors { get; }

		public OperationEvaluation(IEnumerable<Diagnostic> validatorDiagnostics, CodeGenerationPlan plan,
			IEnumerable<OperationError> errors)
		{
			ValidatorDiagnostics = ModelCollections.Copy(validatorDiagnostics, nameof(validatorDiagnostics));
			Plan = plan ?? throw new ArgumentNullException(nameof(plan));
			Errors = ModelCollections.Copy(errors, nameof(errors));
		}
	}
}
