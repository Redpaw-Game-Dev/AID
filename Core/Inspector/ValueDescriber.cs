using System;

namespace LazyRedpaw.AID.Core
{
	internal static class ValueDescriber
	{
		private const string ReservedNote = " Its ID stays reserved and is never issued again.";

		public static ValueDescription Describe(IdentityIndex index, FieldScope scope, ulong value)
		{
			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			if (value == 0)
			{
				return new ValueDescription(ValueState.None, InspectorTexts.NoneLabel,
					InspectorTexts.WithIDLine("No ID is set.", 0));
			}

			if (!index.TryGet(value, out IdentityRecord record))
			{
				return DescribeUnknown(index, value);
			}

			switch (record.Kind)
			{
				case IdentityKind.DeletedEntry:
					return DescribeDeletedEntry(record);
				case IdentityKind.DeletedCategory:
					return DescribeDeletedCategory(record);
				case IdentityKind.Category:
					return DescribeCategory(index, scope, record);
				default:
					return DescribeEntry(index, scope, record);
			}
		}

		public static ValueDescription DescribeInvalidField(string problem, bool hasValue, ulong value)
		{
			if (problem == null)
			{
				throw new ArgumentNullException(nameof(problem));
			}

			string tooltip = hasValue ? InspectorTexts.WithIDLine(problem, value) : problem;
			return new ValueDescription(ValueState.InvalidField, "Invalid field", tooltip);
		}

		private static ValueDescription DescribeEntry(IdentityIndex index, FieldScope scope, IdentityRecord entry)
		{
			string path = entry.GroupLabel + "/" + entry.Label;
			string entryText = "entry " + entry.FullName + " of category " + entry.GroupLabel;
			if (scope.Kind == FieldScopeKind.Categories)
			{
				string cause = "This field accepts categories only, but this ID is " + entryText + ".";
				return Create(ValueState.NotACategory, path + " (not a category)", cause, entry.ID);
			}

			if (scope.Kind == FieldScopeKind.Any)
			{
				return Create(ValueState.Entry, path, "Entry " + entry.FullName + " of category " + entry.GroupLabel
					+ ".", entry.ID);
			}

			if (entry.CategoryID == scope.CategoryID)
			{
				return Create(ValueState.Entry, entry.Label, "Entry " + entry.FullName + ".", entry.ID);
			}

			string wrongCause = "This field accepts entries of " + index.GetCategoryName(scope.CategoryID)
				+ ", but this ID is " + entryText + ".";
			return Create(ValueState.WrongCategory, path + " (wrong category)", wrongCause, entry.ID);
		}

		private static ValueDescription DescribeCategory(IdentityIndex index, FieldScope scope,
			IdentityRecord category)
		{
			if (scope.Kind != FieldScopeKind.Entries)
			{
				return Create(ValueState.Category, category.Label, "Category " + category.FullName + ".",
					category.ID);
			}

			string cause = "This field accepts entries of " + index.GetCategoryName(scope.CategoryID)
				+ ", but this ID is the category " + category.FullName + ".";
			return Create(ValueState.NotAnEntry, "Category " + category.Label + " (not an entry)", cause,
				category.ID);
		}

		private static ValueDescription DescribeDeletedEntry(IdentityRecord entry)
		{
			if (entry.Name.Length == 0)
			{
				var unnamedCause = "This ID belonged to an entry that was deleted." + ReservedNote;
				return Create(ValueState.Deleted, DeletedWithoutName(entry.ID), unnamedCause, entry.ID);
			}

			bool hasClass = entry.GroupLabel.Length > 0;
			string name = hasClass ? entry.GroupLabel + "/" + entry.Name : entry.Name;
			string qualifiedName = hasClass ? entry.GroupLabel + "." + entry.Name : entry.Name;
			string cause = "The entry " + qualifiedName + " was deleted." + ReservedNote;
			return Create(ValueState.Deleted, "Deleted: " + name, cause, entry.ID);
		}

		private static ValueDescription DescribeDeletedCategory(IdentityRecord category)
		{
			if (category.Name.Length == 0)
			{
				var unnamedCause = "This ID belonged to a category that was deleted." + ReservedNote;
				return Create(ValueState.Deleted, DeletedWithoutName(category.ID), unnamedCause, category.ID);
			}

			string cause = "The category " + category.FullName + " was deleted." + ReservedNote;
			return Create(ValueState.Deleted, "Deleted: " + category.Name, cause, category.ID);
		}

		private static ValueDescription DescribeUnknown(IdentityIndex index, ulong value)
		{
			var cause = "No parsed registry in the project knows this ID.";
			if (index.UnparsedRegistryCount > 0)
			{
				cause += " " + InspectorTexts.UnparsedRegistries(index.UnparsedRegistryCount);
			}

			return Create(ValueState.Unknown, "Unknown (" + InspectorTexts.FormatID(value) + ")", cause, value);
		}

		private static ValueDescription Create(ValueState state, string text, string cause, ulong id)
		{
			return new ValueDescription(state, text, InspectorTexts.WithIDLine(cause, id));
		}

		private static string DeletedWithoutName(ulong id)
		{
			return "Deleted (" + InspectorTexts.FormatID(id) + ")";
		}
	}
}
