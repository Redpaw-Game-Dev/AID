using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class OperationAcceptance
	{
		public const string NewErrorsPrefix = "The operation would add errors:\n";

		public static RegistryOperationOutcome Accept(RegistryOperationContext context,
			GenerationEnvironment environment, RegistryOperationResult result, bool isAcceptanceRequired)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (environment == null)
			{
				throw new ArgumentNullException(nameof(environment));
			}

			if (result == null)
			{
				throw new ArgumentNullException(nameof(result));
			}

			if (result.IsRefused)
			{
				return RegistryOperationOutcome.Refused(result.Refusal, result.Message);
			}

			IReadOnlyList<GenerationRegistry> registries = ApplyChanges(context.Registries, result.Changes);
			IEnumerable<Guid> removedGuids = result.Changes
				.Where(c => c.IsDeleted)
				.Select(c => c.Registry.Model.DataGuid);
			OperationEvaluation before = Evaluate(environment, context.Registries, context.HasUnparsedRegistries);
			OperationEvaluation after = Evaluate(environment, registries, context.HasUnparsedRegistries,
				removedGuids);
			IReadOnlyList<OperationError> newErrors = FindNewErrors(before.Errors, after.Errors)
				.Concat(FindGivenAliasErrors(context.Registries, registries, result.Changes))
				.ToList();
			if (isAcceptanceRequired && newErrors.Count > 0)
			{
				string message = NewErrorsPrefix + string.Join("\n", newErrors.Select(e => e.ToString()));
				return RegistryOperationOutcome.Refused(OperationRefusal.NewErrors, message, newErrors);
			}

			return RegistryOperationOutcome.Accepted(result.Changes, result.CreatedID, registries, after, newErrors);
		}

		public static OperationEvaluation Evaluate(GenerationEnvironment environment,
			IReadOnlyList<GenerationRegistry> registries, bool hasUnparsedRegistries)
		{
			return Evaluate(environment, registries, hasUnparsedRegistries, Array.Empty<Guid>());
		}

		public static OperationEvaluation Evaluate(GenerationEnvironment environment,
			IReadOnlyList<GenerationRegistry> registries, bool hasUnparsedRegistries,
			IEnumerable<Guid> removedRegistryGuids)
		{
			if (environment == null)
			{
				throw new ArgumentNullException(nameof(environment));
			}

			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			var models = new List<RegistryModel>(registries.Count);
			var paths = new Dictionary<RegistryModel, string>();
			foreach (GenerationRegistry registry in registries)
			{
				models.Add(registry.Model);
				paths.Add(registry.Model, registry.Path);
			}

			IReadOnlyList<Diagnostic> validatorDiagnostics = RegistryValidator.Validate(models);
			CodeGenerationPlan plan = CodeGenerationPlanner.Plan(environment.CreateInput(registries,
				validatorDiagnostics, hasUnparsedRegistries, removedRegistryGuids));
			var errors = new List<OperationError>();
			foreach (Diagnostic diagnostic in validatorDiagnostics)
			{
				if (diagnostic.Severity == DiagnosticSeverity.Error)
				{
					errors.Add(OperationError.FromValidator(diagnostic, paths[diagnostic.Registry]));
				}
			}

			foreach (GenerationDiagnostic diagnostic in plan.Diagnostics)
			{
				if (diagnostic.Severity == DiagnosticSeverity.Error)
				{
					string path = diagnostic.Registry != null ? paths[diagnostic.Registry] : diagnostic.FilePath;
					errors.Add(OperationError.FromGenerator(diagnostic, path));
				}
			}

			return new OperationEvaluation(validatorDiagnostics, plan, errors);
		}

		public static IReadOnlyList<OperationError> FindNewErrors(IReadOnlyList<OperationError> before,
			IReadOnlyList<OperationError> after)
		{
			if (before == null)
			{
				throw new ArgumentNullException(nameof(before));
			}

			if (after == null)
			{
				throw new ArgumentNullException(nameof(after));
			}

			Dictionary<string, List<OperationError>> beforeByKey = GroupByKey(before);
			Dictionary<string, List<OperationError>> afterByKey = GroupByKey(after);
			var newErrors = new List<OperationError>();
			foreach (OperationError error in after)
			{
				List<OperationError> afterGroup = afterByKey[error.Key];
				if (afterGroup[0] != error)
				{
					continue;
				}

				List<OperationError> beforeGroup = beforeByKey.TryGetValue(error.Key, out List<OperationError> group)
					? group
					: new List<OperationError>();
				int addedCount = afterGroup.Count - beforeGroup.Count;
				if (addedCount > 0)
				{
					newErrors.AddRange(PickAdded(beforeGroup, afterGroup, addedCount));
				}
			}

			return newErrors;
		}

		public static IReadOnlyList<GenerationRegistry> ApplyChanges(IReadOnlyList<GenerationRegistry> registries,
			IEnumerable<RegistryChange> changes)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (changes == null)
			{
				throw new ArgumentNullException(nameof(changes));
			}

			var result = new List<GenerationRegistry>(registries);
			foreach (RegistryChange change in changes)
			{
				int index = result.FindIndex(r => string.Equals(r.Path, change.Path, StringComparison.Ordinal));
				if (change.IsDeleted)
				{
					if (index >= 0)
					{
						result.RemoveAt(index);
					}
				}
				else if (index >= 0)
				{
					result[index] = change.Registry;
				}
				else
				{
					result.Add(change.Registry);
				}
			}

			return result;
		}

		private static IReadOnlyList<OperationError> FindGivenAliasErrors(IReadOnlyList<GenerationRegistry> before,
			IReadOnlyList<GenerationRegistry> after, IEnumerable<RegistryChange> changes)
		{
			var given = new Dictionary<RegistryModel, HashSet<ulong>>();
			var newConstants = new Dictionary<RegistryModel, HashSet<ulong>>();
			foreach (RegistryChange change in changes)
			{
				if (change.IsDeleted)
				{
					continue;
				}

				GenerationRegistry previous = before.FirstOrDefault(r => string.Equals(r.Path, change.Path,
					StringComparison.Ordinal));
				AddEntries(given, change.Model, FindGivenEntries(previous?.Model, change.Model, true));
				AddEntries(newConstants, change.Model, FindGivenEntries(previous?.Model, change.Model, false));
			}

			if (given.Count == 0 && newConstants.Count == 0)
			{
				return Array.Empty<OperationError>();
			}

			var models = new List<RegistryModel>(after.Count);
			var paths = new Dictionary<RegistryModel, string>();
			foreach (GenerationRegistry registry in after)
			{
				models.Add(registry.Model);
				paths.Add(registry.Model, registry.Path);
			}

			var readOnly = new HashSet<RegistryModel>(after.Where(r => r.IsReadOnly).Select(r => r.Model));
			var validation = new ValidationContext(models);
			AliasValidator.ValidateGivenAliases(validation, (registry, entryID) => Contains(given, registry, entryID),
				(registry, entryID) => Contains(newConstants, registry, entryID), readOnly.Contains);
			return validation.Diagnostics
				.Where(d => d.Severity == DiagnosticSeverity.Error)
				.Select(d => OperationError.FromValidator(d, paths[d.Registry]))
				.ToList();
		}

		private static void AddEntries(Dictionary<RegistryModel, HashSet<ulong>> entries, RegistryModel model,
			HashSet<ulong> entryIDs)
		{
			if (entryIDs.Count > 0)
			{
				entries[model] = entryIDs;
			}
		}

		private static bool Contains(Dictionary<RegistryModel, HashSet<ulong>> entries, RegistryModel model,
			ulong entryID)
		{
			return entries.TryGetValue(model, out HashSet<ulong> ids) && ids.Contains(entryID);
		}

		private static HashSet<ulong> FindGivenEntries(RegistryModel before, RegistryModel after,
			bool isOwnReservationAName)
		{
			var previousNames = new Dictionary<ulong, HashSet<string>>();
			if (before != null)
			{
				foreach (EntryModel entry in before.Categories.SelectMany(c => c.Entries))
				{
					var names = new HashSet<string>(entry.ObsoleteAliases, StringComparer.Ordinal) { entry.Alias };
					previousNames[entry.ID] = names;
				}

				foreach (ReservedAliasModel reserved in before.ReservedAliases)
				{
					if (isOwnReservationAName && previousNames.TryGetValue(reserved.EntryID, out HashSet<string> names))
					{
						names.Add(reserved.Alias);
					}
				}
			}

			var given = new HashSet<ulong>();
			foreach (CategoryModel category in after.Categories.Where(c => !c.IsDeleted))
			{
				foreach (EntryModel entry in category.Entries)
				{
					if (!previousNames.TryGetValue(entry.ID, out HashSet<string> names) || !names.Contains(entry.Alias))
					{
						given.Add(entry.ID);
					}
				}
			}

			return given;
		}

		private static IEnumerable<OperationError> PickAdded(List<OperationError> beforeGroup,
			List<OperationError> afterGroup, int addedCount)
		{
			var unmatchedMessages = beforeGroup.Select(e => e.Message).ToList();
			var candidates = new List<OperationError>();
			foreach (OperationError error in afterGroup)
			{
				if (!unmatchedMessages.Remove(error.Message))
				{
					candidates.Add(error);
				}
			}

			return candidates.Take(addedCount);
		}

		private static Dictionary<string, List<OperationError>> GroupByKey(IEnumerable<OperationError> errors)
		{
			var groups = new Dictionary<string, List<OperationError>>(StringComparer.Ordinal);
			foreach (OperationError error in errors)
			{
				if (!groups.TryGetValue(error.Key, out List<OperationError> group))
				{
					group = new List<OperationError>();
					groups.Add(error.Key, group);
				}

				group.Add(error);
			}

			return groups;
		}
	}
}
