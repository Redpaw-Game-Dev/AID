using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOperationResult
	{
		public OperationRefusal Refusal { get; }
		public string Message { get; }
		public string Label { get; }
		public bool IsApplied { get; }
		public ulong CreatedID { get; }
		public IReadOnlyList<string> WrittenPaths { get; }
		public IReadOnlyList<string> DeletedPaths { get; }
		public CodeGenerationPlan Plan { get; }
		public IReadOnlyList<OperationError> Errors { get; }
		public IReadOnlyList<OperationError> NewErrors { get; }
		public AidOperationPreview Preview { get; }
		public IReadOnlyList<RegistryChange> Changes { get; }
		public CodeRewritePlan Rewrite { get; }
		public IReadOnlyList<SkippedFile> SkippedFiles { get; }
		public bool IsCodeRewritten { get; }
		public bool IsCodeRewriteStopped { get; }
		public IReadOnlyList<string> NewGuidPaths { get; }

		public bool IsAccepted
		{
			get { return Refusal == OperationRefusal.None; }
		}

		private AidOperationResult(OperationRefusal refusal, string message, string label, bool isApplied,
			ulong createdID, IEnumerable<string> writtenPaths, IEnumerable<string> deletedPaths,
			CodeGenerationPlan plan, IEnumerable<OperationError> errors, IEnumerable<OperationError> newErrors,
			AidOperationPreview preview, IEnumerable<RegistryChange> changes, AidCodeRewrite codeRewrite,
			IEnumerable<string> newGuidPaths)
		{
			Refusal = refusal;
			Message = message ?? throw new ArgumentNullException(nameof(message));
			Label = label ?? throw new ArgumentNullException(nameof(label));
			IsApplied = isApplied;
			CreatedID = createdID;
			WrittenPaths = ModelCollections.Copy(writtenPaths, nameof(writtenPaths));
			DeletedPaths = ModelCollections.Copy(deletedPaths, nameof(deletedPaths));
			Plan = plan;
			Errors = ModelCollections.Copy(errors, nameof(errors));
			NewErrors = ModelCollections.Copy(newErrors, nameof(newErrors));
			Preview = preview;
			Changes = ModelCollections.Copy(changes, nameof(changes));
			Rewrite = codeRewrite.Plan;
			SkippedFiles = codeRewrite.SkippedFiles;
			IsCodeRewritten = codeRewrite.IsCodeRewritten;
			IsCodeRewriteStopped = codeRewrite.IsCodeRewriteStopped;
			NewGuidPaths = ModelCollections.Copy(newGuidPaths, nameof(newGuidPaths));
		}

		public static AidOperationResult Refused(OperationRefusal refusal, string message)
		{
			return Refused(refusal, message, Array.Empty<OperationError>());
		}

		public static AidOperationResult Refused(OperationRefusal refusal, string message,
			IEnumerable<OperationError> newErrors)
		{
			if (refusal == OperationRefusal.None)
			{
				throw new ArgumentException("A refusal needs a reason.", nameof(refusal));
			}

			return new AidOperationResult(refusal, message, string.Empty, false, 0, Array.Empty<string>(),
				Array.Empty<string>(), null, Array.Empty<OperationError>(), newErrors, null,
				Array.Empty<RegistryChange>(), AidCodeRewrite.None, Array.Empty<string>());
		}

		public static AidOperationResult Accepted(bool isApplied, ulong createdID, IEnumerable<string> writtenPaths,
			IEnumerable<string> deletedPaths, CodeGenerationPlan plan, IEnumerable<OperationError> errors,
			IEnumerable<OperationError> newErrors)
		{
			return Accepted(string.Empty, isApplied, createdID, writtenPaths, deletedPaths, plan, errors, newErrors,
				Array.Empty<RegistryChange>(), AidCodeRewrite.None);
		}

		public static AidOperationResult Accepted(string label, bool isApplied, ulong createdID,
			IEnumerable<string> writtenPaths, IEnumerable<string> deletedPaths, CodeGenerationPlan plan,
			IEnumerable<OperationError> errors, IEnumerable<OperationError> newErrors,
			IEnumerable<RegistryChange> changes, AidCodeRewrite codeRewrite)
		{
			return Accepted(label, isApplied, createdID, writtenPaths, deletedPaths, plan, errors, newErrors, changes,
				codeRewrite, Array.Empty<string>());
		}

		public static AidOperationResult Accepted(string label, bool isApplied, ulong createdID,
			IEnumerable<string> writtenPaths, IEnumerable<string> deletedPaths, CodeGenerationPlan plan,
			IEnumerable<OperationError> errors, IEnumerable<OperationError> newErrors,
			IEnumerable<RegistryChange> changes, AidCodeRewrite codeRewrite, IEnumerable<string> newGuidPaths)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (codeRewrite == null)
			{
				throw new ArgumentNullException(nameof(codeRewrite));
			}

			return new AidOperationResult(OperationRefusal.None, string.Empty, label, isApplied, createdID,
				writtenPaths, deletedPaths, plan, errors, newErrors, null, changes, codeRewrite, newGuidPaths);
		}

		public static AidOperationResult Discarded(string label)
		{
			return new AidOperationResult(OperationRefusal.None, string.Empty, label, false, 0, Array.Empty<string>(),
				Array.Empty<string>(), null, Array.Empty<OperationError>(), Array.Empty<OperationError>(), null,
				Array.Empty<RegistryChange>(), AidCodeRewrite.None, Array.Empty<string>());
		}

		public static AidOperationResult Previewed(AidOperationPreview preview, IEnumerable<string> writtenPaths,
			CodeGenerationPlan plan, IEnumerable<OperationError> errors, IEnumerable<OperationError> newErrors)
		{
			if (preview == null)
			{
				throw new ArgumentNullException(nameof(preview));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			return new AidOperationResult(OperationRefusal.None, string.Empty, preview.Label, false,
				preview.Operation.CreatedID, writtenPaths, Array.Empty<string>(), plan, errors, newErrors, preview,
				preview.Operation.Changes, AidCodeRewrite.None, Array.Empty<string>());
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
