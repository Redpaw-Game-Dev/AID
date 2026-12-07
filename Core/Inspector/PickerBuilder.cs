using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class PickerBuilder
	{
		private static readonly Comparison<IdentityRecord> ByLabel = CompareByLabel;

		public static PickerContent Build(IdentityIndex index, FieldScope scope)
		{
			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			var items = new List<PickerItem> { CreateNone() };
			string emptyMessage;
			switch (scope.Kind)
			{
				case FieldScopeKind.Entries:
					emptyMessage = AddEntriesOf(index, scope.CategoryID, items);
					break;
				case FieldScopeKind.Categories:
					emptyMessage = AddCategories(index, string.Empty, items);
					break;
				default:
					emptyMessage = AddEverything(index, items);
					break;
			}

			string note = index.UnparsedRegistryCount > 0
				? InspectorTexts.UnparsedRegistries(index.UnparsedRegistryCount)
				: string.Empty;
			return new PickerContent(items, emptyMessage, note);
		}

		public static int CompareLabels(string leftLabel, ulong leftID, string rightLabel, ulong rightID)
		{
			int result = string.Compare(leftLabel, rightLabel, StringComparison.OrdinalIgnoreCase);
			if (result != 0)
			{
				return result;
			}

			result = string.CompareOrdinal(leftLabel, rightLabel);
			return result != 0 ? result : leftID.CompareTo(rightID);
		}

		private static string AddEntriesOf(IdentityIndex index, ulong categoryID, List<PickerItem> items)
		{
			if (!index.TryGetLiveCategory(categoryID, out IdentityRecord category))
			{
				bool isDeleted = index.TryGet(categoryID, out IdentityRecord record)
					&& record.Kind == IdentityKind.DeletedCategory;
				return isDeleted
					? "The category of this field (" + index.GetCategoryName(categoryID) + ") was deleted, so only "
						+ "None can be picked."
					: "No parsed registry defines the category of this field (ID "
						+ InspectorTexts.FormatID(categoryID) + "), so only None can be picked.";
			}

			List<IdentityRecord> entries = Sorted(index.GetEntries(categoryID));
			if (entries.Count == 0)
			{
				return category.Label + " has no entries yet. Add entries to a registry that defines or "
					+ "extends it.";
			}

			foreach (IdentityRecord entry in entries)
			{
				items.Add(CreateEntry(entry, string.Empty));
			}

			return string.Empty;
		}

		private static string AddCategories(IdentityIndex index, string groupLabel, List<PickerItem> items)
		{
			if (index.Categories.Count == 0)
			{
				return "No categories in the project yet. Create a registry with Assets > Create > AID > Registry "
					+ "and add a category to it.";
			}

			foreach (IdentityRecord category in Sorted(index.Categories))
			{
				string tooltip = InspectorTexts.WithIDLine("Category " + category.FullName + ".", category.ID);
				items.Add(new PickerItem(PickerItemKind.Category, category.ID, category.Label, groupLabel, tooltip));
			}

			return string.Empty;
		}

		private static string AddEverything(IdentityIndex index, List<PickerItem> items)
		{
			if (index.Categories.Count > 0)
			{
				items.Add(CreateHeader(InspectorTexts.CategoriesGroupLabel));
			}

			string emptyMessage = AddCategories(index, InspectorTexts.CategoriesGroupLabel, items);
			foreach (IdentityRecord category in Sorted(index.Categories))
			{
				IReadOnlyList<IdentityRecord> entries = index.GetEntries(category.ID);
				if (entries.Count == 0)
				{
					continue;
				}

				items.Add(CreateHeader(category.Label));
				foreach (IdentityRecord entry in Sorted(entries))
				{
					items.Add(CreateEntry(entry, category.Label));
				}
			}

			return emptyMessage;
		}

		private static PickerItem CreateNone()
		{
			return new PickerItem(PickerItemKind.None, 0, InspectorTexts.NoneLabel, string.Empty,
				InspectorTexts.WithIDLine("No ID.", 0));
		}

		private static PickerItem CreateHeader(string label)
		{
			return new PickerItem(PickerItemKind.Header, 0, label, label, string.Empty);
		}

		private static PickerItem CreateEntry(IdentityRecord entry, string groupLabel)
		{
			string tooltip = InspectorTexts.WithIDLine("Entry " + entry.FullName + ".", entry.ID);
			return new PickerItem(PickerItemKind.Entry, entry.ID, entry.Label, groupLabel, tooltip);
		}

		private static List<IdentityRecord> Sorted(IReadOnlyList<IdentityRecord> records)
		{
			var sorted = new List<IdentityRecord>(records);
			sorted.Sort(ByLabel);
			return sorted;
		}

		private static int CompareByLabel(IdentityRecord left, IdentityRecord right)
		{
			return CompareLabels(left.Label, left.ID, right.Label, right.ID);
		}
	}
}
