using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class ExtensionCandidates
	{
		public const string NoCandidatesText = "There is no category in other registries to extend.";

		public static IReadOnlyList<ExtensionCandidate> Find(IEnumerable<WindowRegistryInput> registries,
			WindowRegistryInput registry)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			RegistryModel model = registry.Model;
			if (model == null)
			{
				return Array.Empty<ExtensionCandidate>();
			}

			List<WindowRegistryInput> parsed = registries
				.Where(r => r != null && r.Model != null && r != registry)
				.OrderBy(r => r.AssetPath, StringComparer.Ordinal)
				.ToList();
			var excluded = new HashSet<ulong>(model.Categories.Select(c => c.ID));
			excluded.UnionWith(model.CategoryTombstones.Select(t => t.ID));
			foreach (WindowRegistryInput copy in parsed.Where(r => IsCopy(r.Model, model)))
			{
				excluded.UnionWith(copy.Model.Categories.Where(c => !c.IsExtension).Select(c => c.ID));
			}

			var candidates = new List<ExtensionCandidate>();
			foreach (WindowRegistryInput owner in parsed)
			{
				foreach (CategoryModel category in owner.Model.Categories)
				{
					if (!category.IsExtension && excluded.Add(category.ID))
					{
						candidates.Add(new ExtensionCandidate(owner, category));
					}
				}
			}

			return candidates;
		}

		public static PickerContent BuildPicker(IEnumerable<WindowRegistryInput> registries,
			WindowRegistryInput registry, IdentityIndex index)
		{
			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			var items = new List<PickerItem>();
			foreach (ExtensionCandidate candidate in Find(registries, registry))
			{
				CategoryModel category = candidate.Category;
				string label = index.TryGetLiveCategory(category.ID, out IdentityRecord record)
					? record.Label
					: category.ClassName;
				string text = "Category " + OperationTexts.QualifiedClass(category.Namespace, category.ClassName)
					+ " in " + WindowTexts.RegistryLabel(candidate.Registry) + ".";
				items.Add(new PickerItem(PickerItemKind.Category, category.ID, label, string.Empty,
					InspectorTexts.WithIDLine(text, category.ID)));
			}

			items.Sort((left, right) => PickerBuilder.CompareLabels(left.Label, left.ID, right.Label, right.ID));
			string note = index.UnparsedRegistryCount > 0
				? InspectorTexts.UnparsedRegistries(index.UnparsedRegistryCount)
				: string.Empty;
			return new PickerContent(items, items.Count == 0 ? NoCandidatesText : string.Empty, note);
		}

		public static bool IsCopy(RegistryModel registry, RegistryModel other)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (other == null)
			{
				throw new ArgumentNullException(nameof(other));
			}

			return registry != other && registry.DataGuid != Guid.Empty && registry.DataGuid == other.DataGuid;
		}
	}
}
