using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class CleanupAcceptance
	{
		public static CleanupOutcome Accept(RegistryOperationContext context, GenerationEnvironment environment,
			CleanupScan scan, IEnumerable<CleanupKey> keys)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (environment == null)
			{
				throw new ArgumentNullException(nameof(environment));
			}

			if (scan == null)
			{
				throw new ArgumentNullException(nameof(scan));
			}

			if (keys == null)
			{
				throw new ArgumentNullException(nameof(keys));
			}

			List<CleanupKey> selected = keys.ToList();
			var excluded = new List<CleanupKeptItem>();
			var excludedKeys = new HashSet<CleanupKey>();
			while (true)
			{
				CleanupOperationResult result = RegistryOperations.CleanUp(context, scan,
					selected.Where(k => k == null || !excludedKeys.Contains(k)));
				List<CleanupKeptItem> kept = result.Kept.Concat(excluded).ToList();
				if (result.Result.IsRefused)
				{
					RegistryOperationOutcome refusal = RegistryOperationOutcome.Refused(result.Result.Refusal,
						result.Result.Message);
					return new CleanupOutcome(refusal, Array.Empty<CleanupItem>(), kept, result.Missing);
				}

				RegistryOperationOutcome outcome = OperationAcceptance.Accept(context, environment, result.Result,
					false);
				List<CleanupItem> stopped = result.Removed
					.Where(i => !IsCodeUpdated(i, context, environment, outcome.Plan))
					.ToList();
				if (stopped.Count > 0)
				{
					foreach (CleanupItem item in stopped)
					{
						Exclude(excluded, excludedKeys, CleanupKeptItem.Because(item, CleanupKeepReason.StoppedGroup,
							CleanupTexts.StoppedGroup));
					}

					continue;
				}

				if (outcome.NewErrors.Count > 0)
				{
					foreach (KeyValuePair<CleanupItem, List<OperationError>> blame in Blame(result.Removed,
						outcome.NewErrors))
					{
						Exclude(excluded, excludedKeys, CleanupKeptItem.Because(blame.Key, CleanupKeepReason.NewErrors,
							CleanupTexts.NewErrors(blame.Value)));
					}

					continue;
				}

				return new CleanupOutcome(outcome, result.Removed, kept, result.Missing);
			}
		}

		private static void Exclude(List<CleanupKeptItem> excluded, HashSet<CleanupKey> excludedKeys,
			CleanupKeptItem item)
		{
			excluded.Add(item);
			excludedKeys.Add(item.Item.Key);
		}

		private static bool IsCodeUpdated(CleanupItem item, RegistryOperationContext context,
			GenerationEnvironment environment, CodeGenerationPlan plan)
		{
			GenerationRegistry owner = context.Find(item.RegistryPath);
			IEnumerable<GenerationRegistry> registries = item.Kind == CleanupItemKind.ObsoleteClass
				? context.Registries.Where(r => r == owner || r.Model.Categories.Any(c => c.ID == item.CategoryID))
				: new[] { owner };
			foreach (GenerationRegistry registry in registries)
			{
				Guid guid = registry.Model.DataGuid;
				if (registry.IsReadOnly || plan.GeneratedCategories.Contains(guid, item.CategoryID))
				{
					continue;
				}

				foreach (ExistingGeneratedFile file in environment.ExistingFiles)
				{
					GeneratedFileHeader header = file.Header;
					bool isOwned = header.IsAidFile && header.IsOwnedBy(guid)
						&& header.CategoryIDs.Contains(item.CategoryID);
					if (isOwned && !plan.FilesToDelete.Contains(file.Path, StringComparer.Ordinal))
					{
						return false;
					}
				}
			}

			return true;
		}

		private static Dictionary<CleanupItem, List<OperationError>> Blame(IReadOnlyList<CleanupItem> removed,
			IReadOnlyList<OperationError> errors)
		{
			var blame = new Dictionary<CleanupItem, List<OperationError>>();
			foreach (OperationError error in errors)
			{
				List<CleanupItem> items = removed.Where(i => IsSamePath(i, error) && i.CategoryID == error.CategoryID)
					.ToList();
				if (items.Count == 0 && error.CategoryID != 0)
				{
					items = removed.Where(i => i.CategoryID == error.CategoryID).ToList();
				}

				if (items.Count == 0)
				{
					items = removed.Where(i => IsSamePath(i, error)).ToList();
				}

				if (items.Count == 0)
				{
					items = removed.ToList();
				}

				foreach (CleanupItem item in items)
				{
					if (!blame.TryGetValue(item, out List<OperationError> itemErrors))
					{
						itemErrors = new List<OperationError>();
						blame.Add(item, itemErrors);
					}

					itemErrors.Add(error);
				}
			}

			return blame;
		}

		private static bool IsSamePath(CleanupItem item, OperationError error)
		{
			return string.Equals(item.RegistryPath, error.Path, StringComparison.Ordinal);
		}
	}
}
