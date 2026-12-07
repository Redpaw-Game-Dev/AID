using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidEditCommands
	{
		private const string ClassNameLabel = "Class name";
		private const string AliasLabel = "Alias";
		private const string GoneMessage = "This item no longer exists. Press Escape to close the edit.";
		private const string ChooseBaseMessage = "Choose the base category first.";
		private const string ChooseBaseText = "Choose…";

		private readonly AidOperations _operations;
		private readonly AidNameEditor _editor;
		private readonly Func<AidWindowData> _data;
		private readonly Action<string> _status;
		private readonly Action<WindowKey, WindowKey> _applied;
		private ExtensionTargets _targets;

		public AidEditCommands(AidOperations operations, AidNameEditor editor, Func<AidWindowData> data,
			Action<string> status, Action<WindowKey, WindowKey> applied)
		{
			_operations = operations ?? throw new ArgumentNullException(nameof(operations));
			_editor = editor ?? throw new ArgumentNullException(nameof(editor));
			_data = data ?? throw new ArgumentNullException(nameof(data));
			_status = status ?? throw new ArgumentNullException(nameof(status));
			_applied = applied ?? throw new ArgumentNullException(nameof(applied));
		}

		public void BeginAddCategory(RegistryTreeNode node)
		{
			if (!IsAllowed(WindowActions.AddCategory(node)))
			{
				return;
			}

			WindowRegistryInput registry = node.Registry;
			string path = registry.AssetPath;
			string guid = registry.AssetGuid;
			var edit = new AidNameEdit("Add a category to " + registry.FileName, ClassNameLabel, string.Empty,
				registry.Model.Settings.Namespace, WindowKey.Registry(guid), true,
				(namespaceName, className) => CheckClassName(path, 0, namespaceName, className),
				OperationTexts.QualifiedClass,
				(namespaceName, className, release, formChange) => _operations.AddCategory(path, className,
					namespaceName, release),
				(result, namespaceName, className, released) =>
				{
					string text = OperationTexts.AddedCategory(namespaceName, className, result.CreatedID);
					_status(WithReleased(text, released, OperationTexts.QualifiedClass(namespaceName, className),
						true));
					_applied(WindowKey.Contribution(guid, result.CreatedID), null);
				});
			_editor.Begin(edit);
		}

		public void BeginAddExtension(RegistryTreeNode node, RegistryWindowModel model, ulong baseCategoryID)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (!IsAllowed(WindowActions.AddExtension(node, model)))
			{
				return;
			}

			WindowRegistryInput registry = node.Registry;
			string path = registry.AssetPath;
			string guid = registry.AssetGuid;
			ulong baseID = baseCategoryID;
			_targets = CollectTargets();
			var edit = new AidNameEdit("Add an extension to " + registry.FileName, ClassNameLabel,
				DefaultClassName(path, baseID), null, WindowKey.Registry(guid), true,
				(namespaceName, className) => CheckExtension(path, baseID, className),
				(namespaceName, className) => QualifyExtension(baseID, className),
				(namespaceName, className, release, formChange) => _operations.AddExtension(path, baseID, className,
					release),
				(result, namespaceName, className, released) =>
				{
					_status(WithReleased(AddedExtensionText(path, baseID, className), released,
						QualifyExtension(baseID, className), true));
					_applied(WindowKey.Contribution(guid, baseID), null);
				});
			edit.WithExtension(() => ExtensionNamespaceText(baseID), className => DescribeForm(path, baseID, className))
				.WithBaseCategory(() => BaseCategoryText(baseID), rect => PickBaseCategory(rect, path, baseID, id =>
				{
					if (_editor.IsShowing(edit))
					{
						baseID = id;
						_editor.SetName(DefaultClassName(path, id));
					}
				}));
			_editor.Begin(edit);
			if (baseID == 0)
			{
				_editor.FocusBaseCategory();
			}
		}

		public void BeginRename(RegistryTreeNode node)
		{
			if (node != null && node.Contribution != null && node.Contribution.IsExtension)
			{
				BeginRenameExtension(node);
				return;
			}

			BeginRenameCategory(node);
		}

		public void BeginRenameExtension(RegistryTreeNode node)
		{
			if (!IsAllowed(WindowActions.RenameCategory(node)))
			{
				return;
			}

			string path = node.Registry.AssetPath;
			string guid = node.Registry.AssetGuid;
			ulong categoryID = node.CategoryID;
			string oldClassName = node.ClassName;
			string extensionNamespace = node.Namespace;
			_targets = CollectTargets();
			ExtensionFormChange formChange = null;
			var title = "Rename extension " + OperationTexts.QualifiedClass(extensionNamespace, oldClassName);
			var edit = new AidNameEdit(title, ClassNameLabel, oldClassName, null, node.Key, true,
				(namespaceName, className) => CheckExtension(path, categoryID, className),
				(namespaceName, className) => OperationTexts.QualifiedClass(extensionNamespace, className),
				(namespaceName, className, release, isFormChange) =>
				{
					formChange = isFormChange ? FindFormChange(path, categoryID, className) : null;
					return _operations.RenameExtension(path, categoryID, className, release, isFormChange);
				},
				(result, namespaceName, className, released) =>
				{
					bool keepsOldClass = HasObsoleteClass(result, path, categoryID, extensionNamespace, oldClassName);
					string text = formChange != null
						? OperationTexts.ChangedExtensionForm(formChange, keepsOldClass)
						: OperationTexts.RenamedExtension(extensionNamespace, oldClassName, className, keepsOldClass);
					_status(WithReleased(WithCodeRewrite(text, result), released,
						OperationTexts.QualifiedClass(extensionNamespace, className), true));
					_applied(WindowKey.Contribution(guid, categoryID), null);
				});
			edit.WithExtension(() => WindowTexts.ExtensionNamespace(extensionNamespace),
				className => DescribeForm(path, categoryID, className));
			edit.WithFormChange(className => FormChangeDialogMessage(path, categoryID, className));
			_editor.Begin(edit);
		}

		public void RefreshEnvironment()
		{
			if (_targets != null && _editor.IsEditing)
			{
				_targets = CollectTargets();
			}
		}

		public void BeginAddEntry(RegistryTreeNode node)
		{
			if (!IsAllowed(WindowActions.AddEntry(node)))
			{
				return;
			}

			string path = node.Registry.AssetPath;
			string guid = node.Registry.AssetGuid;
			ulong categoryID = node.CategoryID;
			string className = node.ClassName;
			var title = "Add an entry to " + className + " in " + node.Registry.FileName;
			var edit = new AidNameEdit(title, AliasLabel, string.Empty, null, node.Key, false,
				(namespaceName, alias) => CheckAlias(path, categoryID, 0, alias),
				(namespaceName, alias) => className + "." + alias,
				(namespaceName, alias, release, formChange) => _operations.AddEntry(path, categoryID, alias, release),
				(result, namespaceName, alias, released) =>
				{
					string text = OperationTexts.AddedEntry(className, alias, result.CreatedID);
					_status(WithReleased(text, released, className + "." + alias, false));
					_applied(WindowKey.Contribution(guid, categoryID),
						WindowKey.Entry(guid, categoryID, result.CreatedID));
				});
			_editor.Begin(edit);
		}

		public void BeginRenameCategory(RegistryTreeNode node)
		{
			if (!IsAllowed(WindowActions.RenameCategory(node)))
			{
				return;
			}

			string path = node.Registry.AssetPath;
			string guid = node.Registry.AssetGuid;
			ulong categoryID = node.CategoryID;
			string oldClassName = node.ClassName;
			string oldNamespace = node.Namespace;
			var title = "Rename category " + OperationTexts.QualifiedClass(oldNamespace, oldClassName);
			var edit = new AidNameEdit(title, ClassNameLabel, oldClassName, oldNamespace, node.Key, true,
				(namespaceName, className) => CheckClassName(path, categoryID, namespaceName, className),
				OperationTexts.QualifiedClass,
				(namespaceName, className, release, formChange) => _operations.RenameCategory(path, categoryID,
					className, namespaceName, release),
				(result, namespaceName, className, released) =>
				{
					bool keepsOldClass = HasObsoleteClass(result, path, categoryID, oldNamespace, oldClassName);
					int partialCount = CountPartialExtensions(result, path, categoryID, className);
					int movedCount = string.Equals(oldNamespace, namespaceName, StringComparison.Ordinal)
						? 0
						: CountMovedExtensions(result, path, categoryID, namespaceName);
					string text = OperationTexts.RenamedCategory(oldNamespace, oldClassName, namespaceName, className,
						keepsOldClass, partialCount, movedCount);
					_status(WithReleased(WithCodeRewrite(text, result), released,
						OperationTexts.QualifiedClass(namespaceName, className), true));
					_applied(WindowKey.Contribution(guid, categoryID), null);
				});
			_editor.Begin(edit);
		}

		public void BeginRenameEntry(RegistryTreeNode owner, EntryRow row)
		{
			if (!IsAllowed(WindowActions.RenameEntry(owner, row)))
			{
				return;
			}

			string path = owner.Registry.AssetPath;
			string guid = owner.Registry.AssetGuid;
			ulong categoryID = owner.CategoryID;
			ulong entryID = row.ID;
			string className = owner.ClassName;
			string oldAlias = row.Alias;
			var edit = new AidNameEdit("Rename entry " + className + "." + oldAlias, AliasLabel, oldAlias, null,
				row.Key, false, (namespaceName, alias) => CheckAlias(path, categoryID, entryID, alias),
				(namespaceName, alias) => className + "." + alias,
				(namespaceName, alias, release, formChange) => _operations.RenameEntry(path, entryID, alias, release),
				(result, namespaceName, alias, released) =>
				{
					bool keepsOldName = HasObsoleteAlias(result, path, entryID, oldAlias);
					string text = WithCodeRewrite(OperationTexts.RenamedEntry(className, oldAlias, alias, keepsOldName),
						result);
					_status(WithReleased(text, released, className + "." + alias, false));
					_applied(WindowKey.Contribution(guid, categoryID), WindowKey.Entry(guid, categoryID, entryID));
				});
			_editor.Begin(edit);
		}

		public void DeleteEntry(RegistryTreeNode owner, EntryRow row)
		{
			if (!IsAllowed(WindowActions.DeleteEntry(owner, row)))
			{
				return;
			}

			_editor.Cancel();
			string path = owner.Registry.AssetPath;
			string guid = owner.Registry.AssetGuid;
			ulong categoryID = owner.CategoryID;
			AidOperationResult result = _operations.DeleteEntry(path, row.ID);
			if (!result.IsAccepted)
			{
				_status("Could not delete " + owner.ClassName + "." + row.Alias + ": "
					+ AidNameEditor.FormatRefusal(result));
				return;
			}

			bool keepsConstant = HasObsoleteConstant(result, path, row.ID);
			_status(OperationTexts.DeletedEntry(owner.ClassName, row.Alias, keepsConstant));
			_applied(WindowKey.Contribution(guid, categoryID), WindowKey.EntryTombstone(guid, categoryID, row.ID));
		}

		public void DeleteCategory(RegistryTreeNode node, RegistryWindowModel model)
		{
			if (!IsAllowed(WindowActions.DeleteCategory(node, model)))
			{
				return;
			}

			_editor.Cancel();
			string path = node.Registry.AssetPath;
			string guid = node.Registry.AssetGuid;
			ulong categoryID = node.CategoryID;
			string qualifiedName = OperationTexts.QualifiedClass(node.Namespace, node.ClassName);
			AidOperationResult result = _operations.DeleteCategory(path, categoryID);
			if (!result.IsAccepted)
			{
				_status("Could not delete " + qualifiedName + ": " + AidNameEditor.FormatRefusal(result));
				return;
			}

			CategoryTombstoneModel tombstone = ChangedModel(result, path)?.CategoryTombstones
				.FirstOrDefault(t => t.ID == categoryID);
			bool keepsClass = tombstone != null && tombstone.HasObsoleteClass;
			_status(OperationTexts.DeletedCategory(node.Namespace, node.ClassName, node.Contribution.Entries.Count,
				keepsClass, model.IsShowingDeleted));
			_applied(model.IsShowingDeleted
				? WindowKey.CategoryTombstone(guid, categoryID)
				: WindowKey.Registry(guid), null);
		}

		public void DeleteExtension(RegistryTreeNode node, RegistryWindowModel model)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (!IsAllowed(WindowActions.DeleteExtension(node)))
			{
				return;
			}

			_editor.Cancel();
			string path = node.Registry.AssetPath;
			string guid = node.Registry.AssetGuid;
			ulong categoryID = node.CategoryID;
			string qualifiedName = OperationTexts.QualifiedClass(node.Namespace, node.ClassName);
			AidOperationResult result = _operations.DeleteExtension(path, categoryID);
			if (!result.IsAccepted)
			{
				_status("Could not delete extension " + qualifiedName + ": " + AidNameEditor.FormatRefusal(result));
				return;
			}

			RegistryModel changed = ChangedModel(result, path);
			bool isKept = changed != null && changed.Categories.Any(c => c.ID == categoryID && c.IsDeleted);
			bool isPartial = node.ContributionKind == ContributionKind.PartialExtension;
			_status(OperationTexts.DeletedExtension(node.Namespace, node.ClassName, isPartial,
				node.Contribution.Entries.Count, isKept, model.IsShowingDeleted));
			_applied(isKept && model.IsShowingDeleted
				? WindowKey.Contribution(guid, categoryID)
				: WindowKey.Registry(guid), null);
		}

		public void DeleteRegistry(RegistryTreeNode node, RegistryWindowModel model)
		{
			if (!IsAllowed(WindowActions.DeleteRegistry(node, model)))
			{
				return;
			}

			_editor.Cancel();
			string path = node.Registry.AssetPath;
			string fileName = node.Registry.FileName;
			AidOperationResult preview = _operations.PreviewDeleteRegistry(path);
			if (!preview.IsAccepted)
			{
				_status("Could not delete " + fileName + ": " + AidNameEditor.FormatRefusal(preview));
				return;
			}

			RegistryModel deleted = preview.Changes.Single(c => c.IsDeleted).Registry.Model;
			IEnumerable<RegistryModel> others = _data().Registries
				.Where(r => r.Model != null && !string.Equals(r.AssetPath, path, StringComparison.Ordinal))
				.Select(r => r.Model);
			string message = OperationTexts.DeleteRegistryConfirmation(fileName, deleted, others,
				preview.Plan.FilesToDelete);
			if (!AidDialogs.Current.Confirm(OperationTexts.DeleteRegistryDialogTitle, message,
				OperationTexts.DeleteRegistryDialogConfirm, OperationTexts.DeleteRegistryDialogCancel))
			{
				_status(OperationTexts.KeptRegistry(fileName));
				return;
			}

			AidOperationResult result = _operations.ApplyPreview(preview.Preview);
			if (!result.IsApplied)
			{
				_status("Could not delete " + fileName + ": " + AidNameEditor.FormatRefusal(result));
				return;
			}

			_status(OperationTexts.DeletedRegistry(fileName, result.Plan.FilesToDelete.Count));
			_applied(null, null);
		}

		public void GiveNewIdentity(string path)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			_editor.Cancel();
			AidWindowData data = _data();
			WindowRegistryInput registry = data.FindRegistry(path);
			if (registry == null || !AidNewIdentityMenu.CanGiveNewIdentity(data.Snapshot, path))
			{
				string reason = registry == null ? "Registry " + path + " is not in the project." : WhyLocked(registry);
				_status("Cannot give a new identity: " + reason);
				return;
			}

			AidOperationResult result = AidNewIdentityMenu.ConfirmAndApply(_operations, path);
			if (result == null)
			{
				_status("Kept the identity of " + registry.FileName + ".");
				return;
			}

			if (!result.IsApplied)
			{
				_status(result.Message);
				return;
			}

			_status(OperationTexts.GaveNewIdentity(registry.FileName));
			_applied(WindowKey.Registry(registry.AssetGuid), null);
		}

		public AidOperationResult ChangeSettings(string path, RegistrySettings settings)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			_editor.Cancel();
			WindowRegistryInput registry = _data().FindRegistry(path);
			RegistrySettings before = registry?.Model?.Settings;
			AidOperationResult result = _operations.ChangeSettings(path, settings);
			if (!result.IsAccepted || before == null)
			{
				return result;
			}

			string folderAssembly = AidAssemblyCollector.GetFolderAssembly(AidAssemblyCollector.GetFolder(path));
			_status(OperationTexts.ChangedSettings(registry.FileName, before, settings, folderAssembly));
			_applied(WindowKey.Registry(registry.AssetGuid), null);
			return result;
		}

		public static string WithCodeRewrite(string status, AidOperationResult result)
		{
			if (status == null)
			{
				throw new ArgumentNullException(nameof(status));
			}

			if (result == null)
			{
				throw new ArgumentNullException(nameof(result));
			}

			string rewrite = OperationTexts.CodeRewrite(result.Rewrite, result.SkippedFiles.Count,
				result.IsCodeRewritten, result.IsCodeRewriteStopped);
			return rewrite.Length == 0 ? status : status + " " + rewrite;
		}

		private static string WithReleased(string status, bool isReleased, string qualifiedName, bool isCategory)
		{
			return isReleased ? status + " " + OperationTexts.ReleasedReservedName(qualifiedName, isCategory) : status;
		}

		private bool IsAllowed(WindowAction action)
		{
			if (action.IsEnabled)
			{
				return true;
			}

			_status(action.Reason);
			return false;
		}

		private NameCheck CheckClassName(string path, ulong categoryID, string namespaceName, string className)
		{
			if (!TryGetModels(path, out IReadOnlyList<RegistryModel> models, out RegistryModel model,
				out IReadOnlyList<RegistryModel> readOnlyModels))
			{
				return NameCheck.Error(GoneMessage);
			}

			return NameChecks.CheckClassName(models, model, categoryID, namespaceName ?? string.Empty, className,
				readOnlyModels);
		}

		private NameCheck CheckExtension(string path, ulong categoryID, string className)
		{
			if (categoryID == 0)
			{
				return NameCheck.Error(ChooseBaseMessage);
			}

			if (!TryGetModels(path, out IReadOnlyList<RegistryModel> models, out RegistryModel model,
				out IReadOnlyList<RegistryModel> readOnlyModels))
			{
				return NameCheck.Error(GoneMessage);
			}

			return NameChecks.CheckExtensionClassName(models, model, categoryID, className, Targets(), readOnlyModels);
		}

		private string DefaultClassName(string path, ulong baseCategoryID)
		{
			if (baseCategoryID == 0 || !TryGetModels(path, out IReadOnlyList<RegistryModel> models,
				out RegistryModel model, out IReadOnlyList<RegistryModel> readOnlyModels))
			{
				return string.Empty;
			}

			string fileName = _data().FindRegistry(path).FileName;
			return NameChecks.DefaultExtensionClassName(models, model, fileName, baseCategoryID, Targets(),
				readOnlyModels);
		}

		private ExtensionFormChange FindFormChange(string path, ulong categoryID, string className)
		{
			if (!TryGetModels(path, out IReadOnlyList<RegistryModel> models, out RegistryModel model, out _))
			{
				return null;
			}

			return ExtensionFormChange.Find(models, model, categoryID, className,
				Targets().HasGeneratedCode(model, categoryID));
		}

		private string FormChangeDialogMessage(string path, ulong categoryID, string className)
		{
			ExtensionFormChange change = FindFormChange(path, categoryID, className);
			return change != null ? OperationTexts.FormChangeDialogMessage(change) : null;
		}

		private string DescribeForm(string path, ulong baseCategoryID, string className)
		{
			ExtensionBase extensionBase = FindBase(baseCategoryID);
			RegistryModel model = _data().FindRegistry(path)?.Model;
			if (extensionBase == null || model == null)
			{
				return string.Empty;
			}

			return WindowTexts.ExtensionForm(extensionBase, className, Targets().TargetAssemblyOf(model),
				model.Settings.IsCodeGenerationEnabled);
		}

		private string AddedExtensionText(string path, ulong baseCategoryID, string className)
		{
			ExtensionBase extensionBase = FindBase(baseCategoryID);
			RegistryModel model = _data().FindRegistry(path)?.Model;
			if (extensionBase == null || model == null)
			{
				return "Added extension " + className + ".";
			}

			return OperationTexts.AddedExtension(extensionBase, className, Targets().TargetAssemblyOf(model),
				model.Settings.IsCodeGenerationEnabled);
		}

		private string ExtensionNamespaceText(ulong baseCategoryID)
		{
			ExtensionBase extensionBase = FindBase(baseCategoryID);
			return WindowTexts.ExtensionNamespace(extensionBase != null ? extensionBase.Namespace : string.Empty);
		}

		private string BaseCategoryText(ulong baseCategoryID)
		{
			ExtensionBase extensionBase = FindBase(baseCategoryID);
			return extensionBase != null ? extensionBase.QualifiedName : ChooseBaseText;
		}

		private string QualifyExtension(ulong baseCategoryID, string className)
		{
			ExtensionBase extensionBase = FindBase(baseCategoryID);
			return extensionBase != null
				? OperationTexts.QualifiedClass(extensionBase.Namespace, className)
				: className;
		}

		private void PickBaseCategory(Rect screenRect, string path, ulong current, Action<ulong> picked)
		{
			AidPickerWindow.Show(screenRect, () => BuildBasePicker(path), current != 0, current, picked);
		}

		private PickerContent BuildBasePicker(string path)
		{
			AidWindowData data = _data();
			WindowRegistryInput registry = data.FindRegistry(path);
			if (registry == null)
			{
				return new PickerContent(Array.Empty<PickerItem>(), GoneMessage, string.Empty);
			}

			return ExtensionCandidates.BuildPicker(data.Registries, registry, data.Index);
		}

		private ExtensionBase FindBase(ulong baseCategoryID)
		{
			if (baseCategoryID == 0)
			{
				return null;
			}

			IEnumerable<RegistryModel> models = _data().Registries.Where(r => r.Model != null).Select(r => r.Model);
			return ExtensionBase.Find(models, baseCategoryID);
		}

		private ExtensionTargets CollectTargets()
		{
			return _operations.CollectExtensionTargets(_data().Snapshot);
		}

		private ExtensionTargets Targets()
		{
			return _targets ?? ExtensionTargets.None;
		}

		private NameCheck CheckAlias(string path, ulong categoryID, ulong entryID, string alias)
		{
			if (!TryGetModels(path, out IReadOnlyList<RegistryModel> models, out RegistryModel model,
				out IReadOnlyList<RegistryModel> readOnlyModels)
				|| !model.Categories.Any(c => c.ID == categoryID && !c.IsDeleted))
			{
				return NameCheck.Error(GoneMessage);
			}

			return NameChecks.CheckAlias(models, model, categoryID, entryID, alias, readOnlyModels);
		}

		private bool TryGetModels(string path, out IReadOnlyList<RegistryModel> models, out RegistryModel model,
			out IReadOnlyList<RegistryModel> readOnlyModels)
		{
			AidWindowData data = _data();
			models = data.Registries.Where(r => r.Model != null).Select(r => r.Model).ToList();
			readOnlyModels = data.Registries.Where(r => r.Model != null && r.IsReadOnly).Select(r => r.Model).ToList();
			model = data.FindRegistry(path)?.Model;
			return model != null;
		}

		private static string WhyLocked(WindowRegistryInput registry)
		{
			string reason = WindowActions.WhyLocked(registry);
			return reason.Length > 0 ? reason : "Registry " + registry.AssetPath + " cannot change.";
		}

		private static RegistryModel ChangedModel(AidOperationResult result, string path)
		{
			RegistryChange change = result.Changes.FirstOrDefault(c => string.Equals(c.Path, path,
				StringComparison.Ordinal));
			return change?.Model;
		}

		private static bool HasObsoleteClass(AidOperationResult result, string path, ulong categoryID,
			string namespaceName, string className)
		{
			CategoryModel category = ChangedModel(result, path)?.Categories.FirstOrDefault(c => c.ID == categoryID);
			return category != null && category.ObsoleteClasses.Any(o =>
				string.Equals(o.Namespace, namespaceName, StringComparison.Ordinal)
				&& string.Equals(o.ClassName, className, StringComparison.Ordinal));
		}

		private static int CountPartialExtensions(AidOperationResult result, string path, ulong categoryID,
			string className)
		{
			return result.Changes.Count(c => !string.Equals(c.Path, path, StringComparison.Ordinal)
				&& c.Model.Categories.Any(category => category.ID == categoryID && category.IsExtension
					&& string.Equals(category.ClassName, className, StringComparison.Ordinal)));
		}

		private static int CountMovedExtensions(AidOperationResult result, string path, ulong categoryID,
			string namespaceName)
		{
			return result.Changes.Count(c => !string.Equals(c.Path, path, StringComparison.Ordinal)
				&& c.Model.Categories.Any(category => category.ID == categoryID && category.IsExtension
					&& string.Equals(category.Namespace, namespaceName, StringComparison.Ordinal)));
		}

		private static bool HasObsoleteAlias(AidOperationResult result, string path, ulong entryID, string alias)
		{
			EntryModel entry = ChangedModel(result, path)?.Categories.SelectMany(c => c.Entries)
				.FirstOrDefault(e => e.ID == entryID);
			return entry != null && entry.ObsoleteAliases.Contains(alias, StringComparer.Ordinal);
		}

		private static bool HasObsoleteConstant(AidOperationResult result, string path, ulong entryID)
		{
			EntryTombstoneModel tombstone = ChangedModel(result, path)?.EntryTombstones
				.FirstOrDefault(t => t.ID == entryID);
			return tombstone != null && tombstone.HasObsoleteConstant;
		}
	}
}
