using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class WindowActions
	{
		public const string ReadOnlyReason = "This registry is in a read-only package. AID never changes it.";
		public const string UnparsedReason = "This registry failed to parse. Fix the errors in the file first.";
		public const string NoRegistryReason = "Select a registry or one of its categories to add a category to.";
		public const string NoCategoryReason = "Select a category to add an entry to.";
		public const string DeletedCategoryReason = "Deleted categories do not change.";
		public const string NothingToRenameReason = "Select a category or an entry to rename.";
		public const string ExtensionWithoutBaseRenameReason = "No parsed registry defines the base category of this "
			+ "extension, so its form is unknown. Fix the base category first.";
		public const string DeletedEntryRenameReason = "Deleted entries cannot be renamed.";
		public const string DeletedEntryDeleteReason = "This entry is already deleted.";
		public const string NothingToDeleteReason = "Select an entry, a category or a registry to delete.";
		public const string NoRegistryToDeleteReason = "Select a registry to delete.";
		public const string DeletedCategoryDeleteReason = "This category is already deleted.";
		public const string ExtensionNotCategoryReason = "This is an extension. Delete it with Delete extension.";
		public const string NoExtensionReason = "Select an extension to delete.";
		public const string DeletedExtensionDeleteReason = "This extension is already deleted.";
		public const string NoExtensionRegistryReason = "Select a registry or one of its categories to add an "
			+ "extension to.";
		public const string NotExtendableReason = "Only live base categories can be extended.";
		public const string AlreadyExtendsFormat = "This registry already extends the category with {0}.";
		public const string DeletedExtensionFormat = "This registry still has the deleted extension {0}. Clean it up "
			+ "first.";
		public const string DefinesCategoryReason = "This registry defines the category itself.";
		public const string UnparsedCategoryFormat = "{0} failed to parse and may extend this category. Fix it "
			+ "first.";
		public const string UnparsedRegistryFormat = "{0} failed to parse and may extend the categories of this "
			+ "registry. Fix it first.";
		public const string ExtendedCategoryFormat = "Other registries extend this category: {0}. Delete those "
			+ "extensions first.";
		public const string ExtendedRegistryFormat = "Other registries extend categories of this registry: {0}. "
			+ "Delete those extensions first, and clean up the deleted ones.";
		public const string NoCleanupScopeReason = "Select a registry, a category or an entry to clean up its old "
			+ "names.";
		public const string NothingToCleanUpReason = "There are no old names in generated code here: no obsolete "
			+ "aliases, obsolete classes or obsolete constants of deleted entries.";
		public const string NoWritableRegistryReason = "There is no writable registry that parses. Old names of "
			+ "read-only registries stay.";

		public static string WhyLocked(WindowRegistryInput registry)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (registry.IsReadOnly)
			{
				return ReadOnlyReason;
			}

			return registry.Model == null ? UnparsedReason : string.Empty;
		}

		public static WindowAction AddCategory(RegistryTreeNode node)
		{
			return node == null ? WindowAction.Disabled(NoRegistryReason) : Unlocked(node.Registry);
		}

		public static WindowAction AddEntry(RegistryTreeNode node)
		{
			if (node == null || node.Key.Kind == WindowKeyKind.Registry)
			{
				return WindowAction.Disabled(NoCategoryReason);
			}

			if (node.IsDeleted || node.Contribution == null)
			{
				return WindowAction.Disabled(DeletedCategoryReason);
			}

			return Unlocked(node.Registry);
		}

		public static WindowAction RenameCategory(RegistryTreeNode node)
		{
			if (node == null || node.Key.Kind == WindowKeyKind.Registry)
			{
				return WindowAction.Disabled(NothingToRenameReason);
			}

			if (node.IsDeleted || node.Contribution == null)
			{
				return WindowAction.Disabled(DeletedCategoryReason);
			}

			return node.ContributionKind == ContributionKind.ExtensionWithoutBase
				? WindowAction.Disabled(ExtensionWithoutBaseRenameReason)
				: Unlocked(node.Registry);
		}

		public static WindowAction RenameEntry(RegistryTreeNode owner, EntryRow row)
		{
			ValidateRow(owner, row);
			return row.IsDeleted ? WindowAction.Disabled(DeletedEntryRenameReason) : Unlocked(owner.Registry);
		}

		public static WindowAction DeleteEntry(RegistryTreeNode owner, EntryRow row)
		{
			ValidateRow(owner, row);
			return row.IsDeleted ? WindowAction.Disabled(DeletedEntryDeleteReason) : Unlocked(owner.Registry);
		}

		public static WindowAction Rename(RegistryTreeNode node, RegistryTreeNode rowOwner, EntryRow row)
		{
			return row != null ? RenameEntry(rowOwner, row) : RenameCategory(node);
		}

		public static WindowAction DeleteCategory(RegistryTreeNode node, RegistryWindowModel model)
		{
			ValidateModel(model);
			if (node == null || node.Key.Kind == WindowKeyKind.Registry)
			{
				return WindowAction.Disabled(NothingToDeleteReason);
			}

			string reason = WhyLocked(node.Registry);
			if (reason.Length > 0)
			{
				return WindowAction.Disabled(reason);
			}

			if (node.IsDeleted || node.Contribution == null)
			{
				return WindowAction.Disabled(DeletedCategoryDeleteReason);
			}

			if (node.Contribution.IsExtension)
			{
				return WindowAction.Disabled(ExtensionNotCategoryReason);
			}

			string unparsed = UnparsedOthers(node.Registry, model);
			if (unparsed.Length > 0)
			{
				return WindowAction.Disabled(Format(UnparsedCategoryFormat, unparsed));
			}

			IReadOnlyList<RegistryModel> extending = DeletionLinks.FindLiveExtensions(ParsedModels(model),
				node.Registry.Model, node.CategoryID);
			if (extending.Count > 0)
			{
				return WindowAction.Disabled(Format(ExtendedCategoryFormat,
					ExtensionNames(model, extending, node.CategoryID)));
			}

			return WindowAction.Enabled;
		}

		public static WindowAction DeleteRegistry(RegistryTreeNode node, RegistryWindowModel model)
		{
			ValidateModel(model);
			if (node == null || node.Key.Kind != WindowKeyKind.Registry)
			{
				return WindowAction.Disabled(NoRegistryToDeleteReason);
			}

			string reason = WhyLocked(node.Registry);
			if (reason.Length > 0)
			{
				return WindowAction.Disabled(reason);
			}

			string unparsed = UnparsedOthers(node.Registry, model);
			if (unparsed.Length > 0)
			{
				return WindowAction.Disabled(Format(UnparsedRegistryFormat, unparsed));
			}

			RegistryModel deleted = node.Registry.Model;
			IReadOnlyList<RegistryModel> extending = DeletionLinks.FindRegistryExtensions(ParsedModels(model), deleted);
			if (extending.Count > 0)
			{
				return WindowAction.Disabled(Format(ExtendedRegistryFormat,
					RegistryExtensionNames(model, extending, deleted)));
			}

			return WindowAction.Enabled;
		}

		public static WindowAction Delete(RegistryTreeNode node, RegistryTreeNode rowOwner, EntryRow row,
			RegistryWindowModel model)
		{
			if (row != null)
			{
				return DeleteEntry(rowOwner, row);
			}

			if (node == null)
			{
				return WindowAction.Disabled(NothingToDeleteReason);
			}

			if (node.Key.Kind == WindowKeyKind.Registry)
			{
				return DeleteRegistry(node, model);
			}

			return node.Contribution != null && node.Contribution.IsExtension
				? DeleteExtension(node)
				: DeleteCategory(node, model);
		}

		public static WindowAction AddExtension(RegistryTreeNode node, RegistryWindowModel model)
		{
			ValidateModel(model);
			if (node == null)
			{
				return WindowAction.Disabled(NoExtensionRegistryReason);
			}

			string reason = WhyLocked(node.Registry);
			if (reason.Length > 0)
			{
				return WindowAction.Disabled(reason);
			}

			return ExtensionCandidates.Find(model.Registries, node.Registry).Count > 0
				? WindowAction.Enabled
				: WindowAction.Disabled(ExtensionCandidates.NoCandidatesText);
		}

		public static WindowAction ExtendIn(RegistryTreeNode node)
		{
			return IsExtendable(node) ? WindowAction.Enabled : WindowAction.Disabled(NotExtendableReason);
		}

		public static IReadOnlyList<ExtensionTarget> ExtendInTargets(RegistryTreeNode node, RegistryWindowModel model)
		{
			ValidateModel(model);
			if (!IsExtendable(node))
			{
				return Array.Empty<ExtensionTarget>();
			}

			RegistryModel owner = node.Registry.Model;
			var targets = new List<ExtensionTarget>();
			foreach (WindowRegistryInput registry in model.Registries)
			{
				RegistryModel target = registry.Model;
				if (registry == node.Registry || registry.IsReadOnly || target == null
					|| ExtensionCandidates.IsCopy(target, owner))
				{
					continue;
				}

				targets.Add(new ExtensionTarget(registry, ExtendInAction(target, node.CategoryID)));
			}

			return targets;
		}

		public static WindowAction DeleteExtension(RegistryTreeNode node)
		{
			if (node == null || node.Contribution == null || !node.Contribution.IsExtension)
			{
				return WindowAction.Disabled(NoExtensionReason);
			}

			string reason = WhyLocked(node.Registry);
			if (reason.Length > 0)
			{
				return WindowAction.Disabled(reason);
			}

			return node.IsDeleted ? WindowAction.Disabled(DeletedExtensionDeleteReason) : WindowAction.Enabled;
		}

		public static WindowAction CleanUp(RegistryTreeNode node, EntryRow row)
		{
			if (node == null)
			{
				return WindowAction.Disabled(NoCleanupScopeReason);
			}

			string reason = WhyLocked(node.Registry);
			if (reason.Length > 0)
			{
				return WindowAction.Disabled(reason);
			}

			CleanupScope scope = CleanupScopeOf(node, row);
			return CleanupItems.HasItems(node.Registry.AssetPath, node.Registry.Model, scope)
				? WindowAction.Enabled
				: WindowAction.Disabled(NothingToCleanUpReason);
		}

		public static WindowAction CleanUpAll(IEnumerable<WindowRegistryInput> registries)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			bool hasWritable = false;
			foreach (WindowRegistryInput registry in registries)
			{
				if (registry == null || WhyLocked(registry).Length > 0)
				{
					continue;
				}

				hasWritable = true;
				if (CleanupItems.HasItems(registry.AssetPath, registry.Model, CleanupScope.Project))
				{
					return WindowAction.Enabled;
				}
			}

			return WindowAction.Disabled(hasWritable ? NothingToCleanUpReason : NoWritableRegistryReason);
		}

		public static CleanupScope CleanupScopeOf(RegistryTreeNode node, EntryRow row)
		{
			if (node == null)
			{
				throw new ArgumentNullException(nameof(node));
			}

			string path = node.Registry.AssetPath;
			if (row != null)
			{
				return CleanupScope.Entry(path, row.ID);
			}

			return node.Key.Kind == WindowKeyKind.Registry
				? CleanupScope.Registry(path)
				: CleanupScope.Category(path, node.CategoryID);
		}

		private static bool IsExtendable(RegistryTreeNode node)
		{
			return node != null && !node.IsDeleted && node.ContributionKind == ContributionKind.BaseCategory
				&& node.Registry.Model != null;
		}

		private static WindowAction ExtendInAction(RegistryModel target, ulong categoryID)
		{
			CategoryModel contribution = target.Categories.FirstOrDefault(c => c.ID == categoryID);
			if (contribution == null)
			{
				return target.CategoryTombstones.Any(t => t.ID == categoryID)
					? WindowAction.Disabled(DefinesCategoryReason)
					: WindowAction.Enabled;
			}

			if (!contribution.IsExtension)
			{
				return WindowAction.Disabled(DefinesCategoryReason);
			}

			string format = contribution.IsDeleted ? DeletedExtensionFormat : AlreadyExtendsFormat;
			return WindowAction.Disabled(Format(format, contribution.ClassName));
		}

		private static WindowAction Unlocked(WindowRegistryInput registry)
		{
			string reason = WhyLocked(registry);
			return reason.Length == 0 ? WindowAction.Enabled : WindowAction.Disabled(reason);
		}

		private static string UnparsedOthers(WindowRegistryInput registry, RegistryWindowModel model)
		{
			IEnumerable<string> names = model.Registries
				.Where(r => r != registry && r.Model == null)
				.Select(r => r.FileName);
			return string.Join(", ", names);
		}

		private static List<RegistryModel> ParsedModels(RegistryWindowModel model)
		{
			return model.Registries.Where(r => r.Model != null).Select(r => r.Model).ToList();
		}

		private static string ExtensionNames(RegistryWindowModel model, IReadOnlyList<RegistryModel> extending,
			ulong categoryID)
		{
			return string.Join(", ", model.Registries
				.Where(r => r.Model != null && extending.Contains(r.Model))
				.SelectMany(r => r.Model.Categories
					.Where(c => c.IsExtension && c.ID == categoryID)
					.Select(c => ExtensionName(r, c))));
		}

		private static string RegistryExtensionNames(RegistryWindowModel model, IReadOnlyList<RegistryModel> extending,
			RegistryModel deleted)
		{
			var categoryIDs = new HashSet<ulong>(deleted.Categories.Where(c => !c.IsExtension).Select(c => c.ID)
				.Concat(deleted.CategoryTombstones.Select(t => t.ID)));
			return string.Join(", ", model.Registries
				.Where(r => r.Model != null && extending.Contains(r.Model))
				.SelectMany(r => r.Model.Categories
					.Where(c => c.IsExtension && categoryIDs.Contains(c.ID))
					.Select(c => ExtensionName(r, c))));
		}

		private static string ExtensionName(WindowRegistryInput registry, CategoryModel extension)
		{
			string suffix = extension.IsDeleted ? ", deleted" : string.Empty;
			return extension.ClassName + " in " + registry.FileName + suffix;
		}

		private static string Format(string format, string argument)
		{
			return string.Format(CultureInfo.InvariantCulture, format, argument);
		}

		private static void ValidateModel(RegistryWindowModel model)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}
		}

		private static void ValidateRow(RegistryTreeNode owner, EntryRow row)
		{
			if (owner == null)
			{
				throw new ArgumentNullException(nameof(owner));
			}

			if (row == null)
			{
				throw new ArgumentNullException(nameof(row));
			}
		}
	}
}
