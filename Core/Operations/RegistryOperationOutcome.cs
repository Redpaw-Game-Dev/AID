using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryOperationOutcome
	{
		public OperationRefusal Refusal { get; }
		public string Message { get; }
		public IReadOnlyList<RegistryChange> Changes { get; }
		public ulong CreatedID { get; }
		public IReadOnlyList<GenerationRegistry> Registries { get; }
		public CodeGenerationPlan Plan { get; }
		public IReadOnlyList<OperationError> Errors { get; }
		public IReadOnlyList<OperationError> NewErrors { get; }

		public bool IsAccepted
		{
			get { return Refusal == OperationRefusal.None; }
		}

		private RegistryOperationOutcome(OperationRefusal refusal, string message, IEnumerable<RegistryChange> changes,
			ulong createdID, IEnumerable<GenerationRegistry> registries, CodeGenerationPlan plan,
			IEnumerable<OperationError> errors, IEnumerable<OperationError> newErrors)
		{
			Refusal = refusal;
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Changes = ModelCollections.Copy(changes, nameof(changes));
			CreatedID = createdID;
			Registries = ModelCollections.Copy(registries, nameof(registries));
			Plan = plan;
			Errors = ModelCollections.Copy(errors, nameof(errors));
			NewErrors = ModelCollections.Copy(newErrors, nameof(newErrors));
		}

		public static RegistryOperationOutcome Refused(OperationRefusal refusal, string message)
		{
			return Refused(refusal, message, Array.Empty<OperationError>());
		}

		public static RegistryOperationOutcome Refused(OperationRefusal refusal, string message,
			IEnumerable<OperationError> newErrors)
		{
			if (refusal == OperationRefusal.None)
			{
				throw new ArgumentException("A refusal needs a reason.", nameof(refusal));
			}

			return new RegistryOperationOutcome(refusal, message, Array.Empty<RegistryChange>(), 0,
				Array.Empty<GenerationRegistry>(), null, Array.Empty<OperationError>(), newErrors);
		}

		public static RegistryOperationOutcome Accepted(IEnumerable<RegistryChange> changes, ulong createdID,
			IEnumerable<GenerationRegistry> registries, OperationEvaluation evaluation,
			IEnumerable<OperationError> newErrors)
		{
			if (evaluation == null)
			{
				throw new ArgumentNullException(nameof(evaluation));
			}

			return new RegistryOperationOutcome(OperationRefusal.None, string.Empty, changes, createdID, registries,
				evaluation.Plan, evaluation.Errors, newErrors);
		}

		public IReadOnlyList<OperationError> ErrorsOf(string path)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			return Errors.Where(e => string.Equals(e.Path, path, StringComparison.Ordinal)).ToList();
		}
	}
}
