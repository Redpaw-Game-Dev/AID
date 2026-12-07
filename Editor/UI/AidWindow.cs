using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidWindow : EditorWindow
	{
		public const string MenuPath = "Window/AID";
		public const string Title = "AID";
		public const string UndoShortcutID = "AID/Undo";
		public const string RedoShortcutID = "AID/Redo";
		public const string RedoAlternativeShortcutID = "AID/Redo (Shift+Z)";
		public const string AddCategoryName = "aid-window__add-category";
		public const string AddExtensionName = "aid-window__add-extension";
		public const string AddEntryName = "aid-window__add-entry";
		public const string RenameName = "aid-window__rename";
		public const string DeleteName = "aid-window__delete";
		public const string UndoName = "aid-window__undo";
		public const string RedoName = "aid-window__redo";
		public const string ShowDeletedName = "aid-window__show-deleted";
		public const string TreeName = "aid-window__tree";
		public const string TreeHiddenModifier = "aid-window__tree--hidden";
		public const string TreeMessageName = "aid-window__tree-message";
		public const string TreeMessageHiddenModifier = "aid-window__tree-message--hidden";
		public const string DetailsName = "aid-window__details";
		public const string EditorName = "aid-window__editor";
		public const string DetailsMessageName = "aid-window__details-message";
		public const string DetailsMessageHiddenModifier = "aid-window__details-message--hidden";
		public const string DiagnosticsName = "aid-window__diagnostics";
		public const string StatusName = "aid-window__status";
		public const string StatusHiddenModifier = "aid-window__status--hidden";
		public const string StatusTextName = "aid-window__status-text";
		public const string DiscardStepName = "aid-window__discard-step";
		public const string DiscardStepHiddenModifier = "aid-window__discard-step--hidden";

		private const string UIFolder = "Packages/com.lazyredpaw.aid/Editor/UI/";
		private const string UxmlPath = UIFolder + "aid-window.uxml";
		private const string TreeItemUxmlPath = UIFolder + "aid-registry-tree.uxml";
		private const float MinWidth = 640f;
		private const float MinHeight = 400f;
		private const string LoadingText = "Loading registries…";
		private const string NoRegistriesText = "No registries yet. Create one with Assets > Create > AID > Registry.";
		private const string SelectText = "Select a registry or a category to see its details.";
		private const string KeptOrphansStatus = "Kept the orphaned files.";
		private const string OrphanDialogTitle = "Remove orphaned files";
		private const string OrphanDialogIntro = "Delete these generated files? They belong to no registry in the "
			+ "project.";
		private const string OrphanDialogWarning = "AID Undo does not cover generated files. They come back only from "
			+ "version control or by restoring their registry.";
		private const string AddCategoryText = "Add category";
		private const string AddEntryText = "Add entry";
		private const string RenameCategoryText = "Rename category";
		private const string RenameEntryText = "Rename entry";
		private const string AddExtensionText = "Add extension…";
		private const string RenameExtensionText = "Rename extension";
		private const string DeleteExtensionText = "Delete extension";
		private const string ExtendInText = "Extend in";
		private const char MenuPathSeparator = (char)0x2215;
		private const string DeleteEntryText = "Delete entry";
		private const string DeleteCategoryText = "Delete category";
		private const string DeleteRegistryText = "Delete registry…";
		private const string NewIdentityText = "New identity…";
		private const string CleanUpText = "Clean up old names…";
		private const string AddCategoryTooltip = "Add a base category to the selected registry. Its class name is "
			+ "checked while you type.";
		private const string AddEntryTooltip = "Add an entry with a new ID to the selected category.";
		private const string AddExtensionTooltip = "Add an extension of a category from another registry to the "
			+ "selected registry: choose the base category, then the class name.";
		private const string RenameTooltip = "Rename the selected entry, category or derived extension. The old name "
			+ "stays as an obsolete constant or class while generated code exists. (F2)";
		private const string DeleteEntryTooltipFormat = "Delete entry {0}. Its ID stays reserved; AID Undo restores "
			+ "it. (Delete)";
		private const string DeleteCategoryTooltipFormat = "Delete category {0} with its entries. Their IDs stay "
			+ "reserved; AID Undo restores them. (Delete)";
		private const string DeleteExtensionTooltipFormat = "Delete extension {0}. Its entries are tombstoned and "
			+ "their IDs stay reserved; AID Undo restores it. (Delete)";
		private const string DeleteRegistryTooltipFormat = "Delete registry {0} and its generated code after a "
			+ "confirmation. AID Undo restores it in this Editor session. (Delete)";
		private const string UndoText = "Undo";
		private const string RedoText = "Redo";
		private const string NothingToUndoTooltip = "Nothing to undo. AID Undo covers AID operations, not Unity "
			+ "changes.";
		private const string NothingToRedoTooltip = "Nothing to redo.";
		private const string HistoryTooltip = "Restores the registry files of this step and regenerates code. ";
		private const string DiscardHint = " Discard the step to undo older steps; the file keeps its content.";
		private const string DiscardDialogTitle = "Discard step";
		private const string HistoryChangedStatus = "The AID history changed. Run Undo or Redo again.";
		private const string EditGoneStatus = "The item being edited no longer exists. The edit was discarded.";

		[SerializeField] private AidWindowKeyState _selectedNode = new();
		[SerializeField] private AidWindowKeyState _selectedRow = new();
		[SerializeField] private AidWindowKeyState _pendingNode = new();
		[SerializeField] private AidWindowKeyState _pendingRow = new();
		[SerializeField] private bool _showDeleted;
		[SerializeField] private string _entryQuery = string.Empty;
		[SerializeField] private string _diagnosticQuery = string.Empty;
		[SerializeField] private bool _showErrors = true;
		[SerializeField] private bool _showWarnings = true;
		[SerializeField] private string _status = string.Empty;

		private AidWindowData _data;
		private RegistryWindowModel _model = RegistryWindowModel.Empty;
		private AidAssemblyCollection _assemblies;
		private AidRegistrySnapshot _pendingSince;
		private AidUndoRecord _discardRecord;
		private bool _isDiscardRedo;
		private bool _isGuiCreated;
		private bool _isRebuildPending;
		private bool _isRevealPending;
		private bool _isDatabaseChanged;
		private Button _addCategoryButton;
		private Button _addExtensionButton;
		private Button _addEntryButton;
		private Button _renameButton;
		private Button _deleteButton;
		private Button _undoButton;
		private Button _redoButton;
		private ToolbarToggle _showDeletedToggle;
		private TreeView _treeView;
		private Label _treeMessage;
		private Label _detailsMessage;
		private VisualElement _statusElement;
		private Label _statusText;
		private Button _discardButton;
		private AidRegistryTree _tree;
		private AidRegistryDetails _registryDetails;
		private AidCategoryDetails _categoryDetails;
		private AidDiagnosticsPanel _diagnostics;
		private AidNameEditor _nameEditor;
		private AidEditCommands _commands;

		private static AidOperations Operations
		{
			get { return AidOperations.Shared; }
		}

		public static AidWindow Open()
		{
			var window = GetWindow<AidWindow>();
			window.titleContent = new GUIContent(Title);
			window.minSize = new Vector2(MinWidth, MinHeight);
			window.Show();
			window.Focus();
			return window;
		}

		public static void ShowID(ulong id)
		{
			if (!Show(model => model.FindByID(id)))
			{
				GetWindow<AidWindow>().SetStatus("No registry in the project knows ID " + InspectorTexts.FormatID(id)
					+ ".");
			}
		}

		public static void ShowRegistry(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			Show(model => model.Locate(assetPath, 0, 0));
		}

		public static void ShowDiagnostic(WindowDiagnostic diagnostic)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			if (diagnostic.RegistryPath.Length == 0)
			{
				return;
			}

			Show(model => model.Locate(diagnostic.RegistryPath, diagnostic.CategoryID, diagnostic.EntryID));
		}

		public static void ReportStatus(string status)
		{
			if (status == null)
			{
				throw new ArgumentNullException(nameof(status));
			}

			if (HasOpenInstances<AidWindow>())
			{
				GetWindow<AidWindow>(false, Title, false).SetStatus(status);
			}
		}

		[MenuItem(MenuPath)]
		private static void OpenFromMenu()
		{
			Open();
		}

		[Shortcut(UndoShortcutID, typeof(AidWindow), KeyCode.Z, ShortcutModifiers.Action)]
		private static void UndoShortcut(ShortcutArguments arguments)
		{
			if (arguments.context is AidWindow window)
			{
				window.RunFromShortcut(false);
			}
		}

		[Shortcut(RedoShortcutID, typeof(AidWindow), KeyCode.Y, ShortcutModifiers.Action)]
		[Shortcut(RedoAlternativeShortcutID, typeof(AidWindow), KeyCode.Z,
			ShortcutModifiers.Action | ShortcutModifiers.Shift)]
		private static void RedoShortcut(ShortcutArguments arguments)
		{
			if (arguments.context is AidWindow window)
			{
				window.RunFromShortcut(true);
			}
		}

		private static bool Show(Func<RegistryWindowModel, WindowLocation> locate)
		{
			AidWindowData data = AidWindowData.Capture();
			WindowLocation location = locate(RegistryWindowModel.Build(data.Registries, data.Index, false));
			AidWindow window = Open();
			if (location == null)
			{
				return false;
			}

			window.Reveal(location);
			return true;
		}

		private void OnEnable()
		{
			AidRegistryDatabase.Shared.Changed += OnDatabaseChanged;
			AidCodeGeneration.ReportChanged += ScheduleRebuild;
		}

		private void OnDisable()
		{
			AidRegistryDatabase.Shared.Changed -= OnDatabaseChanged;
			AidCodeGeneration.ReportChanged -= ScheduleRebuild;
			_isGuiCreated = false;
		}

		private void CreateGUI()
		{
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(rootVisualElement);
			VisualElement root = rootVisualElement;
			_addCategoryButton = root.Q<Button>(AddCategoryName);
			_addExtensionButton = root.Q<Button>(AddExtensionName);
			_addEntryButton = root.Q<Button>(AddEntryName);
			_renameButton = root.Q<Button>(RenameName);
			_deleteButton = root.Q<Button>(DeleteName);
			_undoButton = root.Q<Button>(UndoName);
			_redoButton = root.Q<Button>(RedoName);
			_showDeletedToggle = root.Q<ToolbarToggle>(ShowDeletedName);
			_treeView = root.Q<TreeView>(TreeName);
			_treeMessage = root.Q<Label>(TreeMessageName);
			_detailsMessage = root.Q<Label>(DetailsMessageName);
			_statusElement = root.Q<VisualElement>(StatusName);
			_statusText = root.Q<Label>(StatusTextName);
			_discardButton = root.Q<Button>(DiscardStepName);
			var details = root.Q<VisualElement>(DetailsName);
			_nameEditor = new AidNameEditor(root.Q<VisualElement>(EditorName), OnEditClosed);
			_commands = new AidEditCommands(Operations, _nameEditor, () => _data, SetStatus, OnApplied);
			_tree = new AidRegistryTree(_treeView, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreeItemUxmlPath),
				OnTreeSelected, PopulateNodeMenu);
			_registryDetails = new AidRegistryDetails(details, SetStatus, SelectDiagnostic, OpenDiagnostic,
				GiveNewIdentity, ChangeSettings);
			_categoryDetails = new AidCategoryDetails(details, _entryQuery, OnRowSelected, Navigate,
				OnEntryQueryChanged, SetStatus, PopulateRowMenu);
			_diagnostics = new AidDiagnosticsPanel(root.Q<VisualElement>(DiagnosticsName), _showErrors, _showWarnings,
				_diagnosticQuery, SelectDiagnostic, OpenDiagnostic, RemoveOrphans, OnDiagnosticFilterChanged,
				GiveNewIdentity);
			_addCategoryButton.clicked += AddCategory;
			_addExtensionButton.clicked += AddExtension;
			_addEntryButton.clicked += AddEntry;
			_renameButton.clicked += Rename;
			_deleteButton.clicked += Delete;
			_undoButton.clicked += () => RunHistory(false);
			_redoButton.clicked += () => RunHistory(true);
			_discardButton.clicked += DiscardStep;
			_showDeletedToggle.SetValueWithoutNotify(_showDeleted);
			_showDeletedToggle.RegisterValueChangedCallback(OnShowDeletedChanged);
			root.RegisterCallback<KeyDownEvent>(OnKeyDown);
			SetStatus(_status);
			_isGuiCreated = true;
			Rebuild();
		}

		private void OnDatabaseChanged(AidRegistrySnapshot snapshot)
		{
			_isDatabaseChanged = true;
			ScheduleRebuild();
		}

		private void ScheduleRebuild()
		{
			if (_isRebuildPending)
			{
				return;
			}

			_isRebuildPending = true;
			EditorApplication.delayCall += Rebuild;
		}

		private void Rebuild()
		{
			_isRebuildPending = false;
			if (!_isGuiCreated)
			{
				return;
			}

			_data = AidWindowData.Capture();
			_assemblies = null;
			bool isRevealing = _isRevealPending && !_data.IsLoading;
			if (isRevealing)
			{
				_isRevealPending = false;
			}

			RebuildModel();
			ApplySelection(isRevealing);
			if (_isDatabaseChanged && !_data.IsLoading)
			{
				_isDatabaseChanged = false;
				_commands.RefreshEnvironment();
			}

			CheckEdit();
			UpdateHistoryButtons();
		}

		private void RebuildModel()
		{
			_showDeletedToggle.SetValueWithoutNotify(_showDeleted);
			_model = _data.IsLoading
				? RegistryWindowModel.Empty
				: RegistryWindowModel.Build(_data.Registries, _data.Index, _showDeleted);
			string treeMessage = string.Empty;
			if (_data.IsLoading)
			{
				treeMessage = LoadingText;
			}
			else if (_model.Roots.Count == 0)
			{
				treeMessage = NoRegistriesText;
			}

			_treeMessage.text = treeMessage;
			_treeMessage.EnableInClassList(TreeMessageHiddenModifier, treeMessage.Length == 0);
			_treeView.EnableInClassList(TreeHiddenModifier, treeMessage.Length > 0);
			_tree.SetModel(_model, _data.Diagnostics);
			_diagnostics.SetData(_data.IsLoading ? Array.Empty<WindowDiagnostic>() : _data.Diagnostics, _data.Report,
				_data.IsLoading);
		}

		private void ApplySelection(bool isRevealing)
		{
			if (_data.IsLoading)
			{
				ShowDetails(null, LoadingText);
				UpdateActions();
				return;
			}

			bool isWaiting = false;
			if (_pendingNode.Key != null)
			{
				if (_model.TryGetNode(_pendingNode.Key, out RegistryTreeNode _))
				{
					_selectedNode.Set(_pendingNode.Key);
					_selectedRow.Set(_pendingRow.Key);
					ClearPending();
					isRevealing = true;
				}
				else if (_pendingSince != null && _pendingSince == _data.Snapshot)
				{
					isWaiting = true;
				}
				else
				{
					ClearPending();
				}
			}

			WindowKey nodeKey = _selectedNode.Key;
			RegistryTreeNode node = nodeKey != null ? _model.FindNearestNode(nodeKey) : null;
			if (node == null)
			{
				if (!isWaiting)
				{
					_selectedNode.Set(null);
					_selectedRow.Set(null);
				}

				_tree.Select(null);
				ShowDetails(null, SelectText);
				UpdateActions();
				return;
			}

			if (!node.Key.Equals(nodeKey) && !isWaiting)
			{
				_selectedNode.Set(node.Key);
				_selectedRow.Set(null);
			}

			WindowKey rowKey = _selectedRow.Key;
			if (rowKey != null && !(_model.TryGetRow(rowKey, out EntryRow _, out RegistryTreeNode owner)
				&& owner == node))
			{
				if (!isWaiting)
				{
					_selectedRow.Set(null);
				}

				rowKey = null;
			}

			_tree.Select(node.Key);
			ShowDetails(node, string.Empty);
			UpdateActions();
			if (rowKey == null || node.Key.Kind == WindowKeyKind.Registry)
			{
				return;
			}

			if (isRevealing && !_categoryDetails.IsRowVisible(rowKey))
			{
				_categoryDetails.ClearQuery();
			}

			_categoryDetails.SelectRow(rowKey);
		}

		private void ShowDetails(RegistryTreeNode node, string message)
		{
			bool isRegistry = node != null && node.Key.Kind == WindowKeyKind.Registry;
			bool isCategory = node != null && !isRegistry;
			_registryDetails.SetVisible(isRegistry);
			_categoryDetails.SetVisible(isCategory);
			_detailsMessage.text = message;
			_detailsMessage.EnableInClassList(DetailsMessageHiddenModifier, node != null);
			if (isRegistry)
			{
				_registryDetails.Show(node, _data, GetAssemblies);
			}
			else if (isCategory)
			{
				_categoryDetails.Show(node, _model);
			}
		}

		private AidAssemblyCollection GetAssemblies()
		{
			return _assemblies ??= AidAssemblyCollector.Collect();
		}

		private void Reveal(WindowLocation location)
		{
			_nameEditor?.Cancel();
			ClearPending();
			bool isShowDeletedTurnedOn = location.RequiresShowDeleted && !_showDeleted;
			if (isShowDeletedTurnedOn)
			{
				_showDeleted = true;
			}

			_selectedNode.Set(location.NodeKey);
			_selectedRow.Set(location.RowKey);
			if (!_isGuiCreated || _data == null || _data.IsLoading)
			{
				_isRevealPending = true;
				return;
			}

			if (isShowDeletedTurnedOn)
			{
				RebuildModel();
			}

			ApplySelection(true);
		}

		private void Navigate(WindowKey nodeKey)
		{
			Reveal(new WindowLocation(nodeKey, null, false));
		}

		private void OnTreeSelected(RegistryTreeNode node)
		{
			if (node.Key.Equals(_selectedNode.Key))
			{
				return;
			}

			_nameEditor.Cancel();
			ClearPending();
			_selectedNode.Set(node.Key);
			_selectedRow.Set(null);
			ShowDetails(node, string.Empty);
			UpdateActions();
		}

		private void OnRowSelected(EntryRow row)
		{
			if (!row.Key.Equals(_selectedRow.Key))
			{
				_nameEditor.Cancel();
				ClearPending();
			}

			_selectedRow.Set(row.Key);
			UpdateActions();
		}

		private void OnEntryQueryChanged(string query)
		{
			_entryQuery = query;
			_categoryDetails.SelectRow(_selectedRow.Key);
		}

		private void OnShowDeletedChanged(ChangeEvent<bool> changeEvent)
		{
			_showDeleted = changeEvent.newValue;
			if (_data == null)
			{
				return;
			}

			RebuildModel();
			ApplySelection(false);
			CheckEdit();
		}

		private void OnDiagnosticFilterChanged()
		{
			_showErrors = _diagnostics.IsShowingErrors;
			_showWarnings = _diagnostics.IsShowingWarnings;
			_diagnosticQuery = _diagnostics.Query;
		}

		private void SelectDiagnostic(WindowDiagnostic diagnostic)
		{
			if (diagnostic.RegistryPath.Length == 0)
			{
				SetStatus(WindowTexts.DiagnosticWithoutRegistry);
				return;
			}

			WindowLocation location = _model.Locate(diagnostic.RegistryPath, diagnostic.CategoryID,
				diagnostic.EntryID);
			if (location != null)
			{
				Reveal(location);
			}
		}

		private void OpenDiagnostic(WindowDiagnostic diagnostic)
		{
			bool isOpened = AidFileOpener.Open(diagnostic.Path, diagnostic.Line, diagnostic.Column);
			SetStatus(isOpened ? "Opened " + diagnostic.LocationText + "." : "Could not open " + diagnostic.Path + ".");
		}

		private void RemoveOrphans()
		{
			AidGenerationReport report = AidCodeGeneration.LatestReport;
			if (report == null || !report.AreOrphansDetermined || report.Orphans.Count == 0)
			{
				return;
			}

			string message = OrphanDialogIntro + "\n\n" + string.Join("\n", report.Orphans) + "\n\n"
				+ OrphanDialogWarning;
			if (!AidDialogs.Current.Confirm(OrphanDialogTitle, message, "Delete", "Cancel"))
			{
				SetStatus(KeptOrphansStatus);
				return;
			}

			AidOrphanRemovalResult result = AidOrphanRemoval.RemoveConfirmed(report.Orphans);
			string status = "Deleted " + WindowTexts.Count(result.DeletedPaths.Count, "orphaned file",
				"orphaned files") + ".";
			if (result.SkippedPaths.Count > 0)
			{
				status += " Skipped " + WindowTexts.Count(result.SkippedPaths.Count, "file", "files")
					+ " that no longer " + (result.SkippedPaths.Count == 1 ? "is" : "are") + " orphaned: "
					+ string.Join(", ", result.SkippedPaths) + ".";
			}

			SetStatus(status);
		}

		private RegistryTreeNode SelectedNode()
		{
			WindowKey key = _selectedNode.Key;
			return key != null && _model.TryGetNode(key, out RegistryTreeNode node) ? node : null;
		}

		private EntryRow SelectedRow(out RegistryTreeNode owner)
		{
			owner = null;
			WindowKey key = _selectedRow.Key;
			return key != null && _model.TryGetRow(key, out EntryRow row, out owner) ? row : null;
		}

		private void UpdateActions()
		{
			RegistryTreeNode node = SelectedNode();
			EntryRow row = SelectedRow(out RegistryTreeNode owner);
			SetAction(_addCategoryButton, WindowActions.AddCategory(node), AddCategoryTooltip);
			SetAction(_addExtensionButton, WindowActions.AddExtension(node, _model), AddExtensionTooltip);
			SetAction(_addEntryButton, WindowActions.AddEntry(node), AddEntryTooltip);
			SetAction(_renameButton, WindowActions.Rename(node, owner, row), RenameTooltip);
			SetAction(_deleteButton, WindowActions.Delete(node, owner, row, _model), DeleteTooltip(node, owner, row));
		}

		private static string DeleteTooltip(RegistryTreeNode node, RegistryTreeNode owner, EntryRow row)
		{
			if (row != null)
			{
				string name = row.QualifiedName.Length > 0 ? row.QualifiedName : owner.ClassName + "." + row.AliasText;
				return string.Format(CultureInfo.InvariantCulture, DeleteEntryTooltipFormat, name);
			}

			if (node == null)
			{
				return WindowActions.NothingToDeleteReason;
			}

			if (node.Key.Kind == WindowKeyKind.Registry)
			{
				return string.Format(CultureInfo.InvariantCulture, DeleteRegistryTooltipFormat, node.Registry.FileName);
			}

			string format = IsExtension(node) ? DeleteExtensionTooltipFormat : DeleteCategoryTooltipFormat;
			return string.Format(CultureInfo.InvariantCulture, format,
				OperationTexts.QualifiedClass(node.Namespace, node.ClassName));
		}

		private static bool IsExtension(RegistryTreeNode node)
		{
			return node.Contribution != null && node.Contribution.IsExtension;
		}

		private static void SetAction(Button button, WindowAction action, string tooltip)
		{
			button.SetEnabled(action.IsEnabled);
			button.tooltip = action.IsEnabled ? tooltip : action.Reason;
		}

		private void UpdateHistoryButtons()
		{
			AidUndoHistory history = Operations.History;
			SetHistoryButton(_undoButton, UndoText, history.PeekUndo(), NothingToUndoTooltip, UndoShortcutID);
			SetHistoryButton(_redoButton, RedoText, history.PeekRedo(), NothingToRedoTooltip, RedoShortcutID);
			UpdateDiscardButton();
		}

		private static void SetHistoryButton(Button button, string verb, AidUndoRecord record, string emptyTooltip,
			string shortcutID)
		{
			button.SetEnabled(record != null);
			if (record == null)
			{
				button.text = verb;
				button.tooltip = emptyTooltip;
				return;
			}

			button.text = verb + " " + record.Label;
			button.tooltip = verb + " " + record.Label + ". " + HistoryTooltip + ShortcutText(shortcutID);
		}

		private static string ShortcutText(string shortcutID)
		{
			try
			{
				string binding = ShortcutManager.instance.GetShortcutBinding(shortcutID).ToString();
				return binding.Length > 0 ? "(" + binding + ")" : string.Empty;
			}
			catch (ArgumentException)
			{
				return string.Empty;
			}
		}

		private void AddCategory()
		{
			_commands.BeginAddCategory(SelectedNode());
		}

		private void AddExtension()
		{
			_commands.BeginAddExtension(SelectedNode(), _model, 0);
		}

		private void AddEntry()
		{
			_commands.BeginAddEntry(SelectedNode());
		}

		private void Rename()
		{
			EntryRow row = SelectedRow(out RegistryTreeNode owner);
			if (row != null)
			{
				_commands.BeginRenameEntry(owner, row);
				return;
			}

			_commands.BeginRename(SelectedNode());
		}

		private void Delete()
		{
			EntryRow row = SelectedRow(out RegistryTreeNode owner);
			if (row != null)
			{
				_commands.DeleteEntry(owner, row);
				return;
			}

			DeleteNode(SelectedNode());
		}

		private void DeleteRow()
		{
			EntryRow row = SelectedRow(out RegistryTreeNode owner);
			if (row == null)
			{
				SetStatus(WindowActions.NothingToDeleteReason);
				return;
			}

			_commands.DeleteEntry(owner, row);
		}

		private void DeleteNode(RegistryTreeNode node)
		{
			if (node == null)
			{
				SetStatus(WindowActions.NothingToDeleteReason);
				return;
			}

			if (node.Key.Kind == WindowKeyKind.Registry)
			{
				Navigate(node.Key);
				_commands.DeleteRegistry(node, _model);
				return;
			}

			if (IsExtension(node))
			{
				_commands.DeleteExtension(node, _model);
				return;
			}

			_commands.DeleteCategory(node, _model);
		}

		private void PopulateNodeMenu(RegistryTreeNode node, DropdownMenu menu)
		{
			if (node.Key.Kind == WindowKeyKind.Registry)
			{
				AppendAction(menu, AddCategoryText, WindowActions.AddCategory(node), () =>
					_commands.BeginAddCategory(node));
				AppendAction(menu, AddExtensionText, WindowActions.AddExtension(node, _model), () =>
					_commands.BeginAddExtension(node, _model, 0));
				string reason = WindowActions.WhyLocked(node.Registry);
				menu.AppendAction(NewIdentityText, action => GiveNewIdentity(node), reason.Length == 0
					? DropdownMenuAction.Status.Normal
					: DropdownMenuAction.Status.Disabled);
				AppendAction(menu, CleanUpText, WindowActions.CleanUp(node, null), () => CleanUp(node, null));
				menu.AppendSeparator();
				AppendAction(menu, DeleteRegistryText, WindowActions.DeleteRegistry(node, _model), () =>
					DeleteNode(node));
				return;
			}

			bool isExtension = IsExtension(node);
			AppendAction(menu, AddEntryText, WindowActions.AddEntry(node), () => _commands.BeginAddEntry(node));
			string renameText = isExtension ? RenameExtensionText : RenameCategoryText;
			AppendAction(menu, renameText, WindowActions.RenameCategory(node), () => _commands.BeginRename(node));
			AppendAction(menu, CleanUpText, WindowActions.CleanUp(node, null), () => CleanUp(node, null));
			if (isExtension)
			{
				AppendAction(menu, DeleteExtensionText, WindowActions.DeleteExtension(node), () => DeleteNode(node));
			}
			else
			{
				AppendAction(menu, DeleteCategoryText, WindowActions.DeleteCategory(node, _model), () =>
					DeleteNode(node));
			}

			AppendExtendIn(menu, node);
			menu.AppendSeparator();
			AppendAction(menu, AddCategoryText, WindowActions.AddCategory(node), () =>
				_commands.BeginAddCategory(node));
			AppendAction(menu, AddExtensionText, WindowActions.AddExtension(node, _model), () =>
				_commands.BeginAddExtension(node, _model, 0));
		}

		private void AppendExtendIn(DropdownMenu menu, RegistryTreeNode node)
		{
			if (!WindowActions.ExtendIn(node).IsEnabled)
			{
				return;
			}

			IReadOnlyList<ExtensionTarget> targets = WindowActions.ExtendInTargets(node, _model);
			if (targets.Count == 0)
			{
				menu.AppendAction(ExtendInText, action => { }, DropdownMenuAction.Status.Disabled);
				return;
			}

			ulong categoryID = node.CategoryID;
			foreach (ExtensionTarget target in targets)
			{
				WindowRegistryInput registry = target.Registry;
				bool isNameShared = targets.Any(t => t != target
					&& string.Equals(t.Registry.FileName, registry.FileName, StringComparison.Ordinal));
				string label = isNameShared ? registry.AssetPath.Replace('/', MenuPathSeparator) : registry.FileName;
				AppendAction(menu, ExtendInText + "/" + label, target.Action, () => ExtendIn(registry, categoryID));
			}
		}

		private void ExtendIn(WindowRegistryInput registry, ulong categoryID)
		{
			var key = WindowKey.Registry(registry.AssetGuid);
			if (!_model.TryGetNode(key, out RegistryTreeNode registryNode))
			{
				return;
			}

			_commands.BeginAddExtension(registryNode, _model, categoryID);
		}

		private void PopulateRowMenu(EntryRow row, DropdownMenu menu)
		{
			if (!_model.TryGetRow(row.Key, out EntryRow _, out RegistryTreeNode owner))
			{
				return;
			}

			AppendAction(menu, RenameEntryText, WindowActions.RenameEntry(owner, row), () =>
				_commands.BeginRenameEntry(owner, row));
			AppendAction(menu, DeleteEntryText, WindowActions.DeleteEntry(owner, row), () =>
				_commands.DeleteEntry(owner, row));
			AppendAction(menu, CleanUpText, WindowActions.CleanUp(owner, row), () => CleanUp(owner, row));
		}

		private void CleanUp(RegistryTreeNode node, EntryRow row)
		{
			WindowAction action = WindowActions.CleanUp(node, row);
			if (!action.IsEnabled)
			{
				SetStatus(action.Reason);
				return;
			}

			_nameEditor.Cancel();
			AidCleanupWindow.Run(Operations, WindowActions.CleanupScopeOf(node, row), CleanupScopeText(node, row),
				SetStatus, OnCleanedUp);
		}

		private static string CleanupScopeText(RegistryTreeNode node, EntryRow row)
		{
			if (row != null)
			{
				return row.QualifiedName.Length > 0 ? row.QualifiedName : row.AliasText;
			}

			return node.Key.Kind == WindowKeyKind.Registry
				? node.Registry.FileName
				: node.Label + " in " + node.Registry.FileName;
		}

		private void OnCleanedUp(AidCleanupResult result)
		{
			SetStatus(result.Status);
			if (result.IsApplied)
			{
				OnApplied(_selectedNode.Key, _selectedRow.Key);
			}
		}

		private void AppendAction(DropdownMenu menu, string text, WindowAction state, Action run)
		{
			DropdownMenuAction.Status status = state.IsEnabled
				? DropdownMenuAction.Status.Normal
				: DropdownMenuAction.Status.Disabled;
			menu.AppendAction(text, action => run(), status);
		}

		private void GiveNewIdentity(RegistryTreeNode node)
		{
			Navigate(node.Key);
			_commands.GiveNewIdentity(node.Registry.AssetPath);
		}

		private void GiveNewIdentity(WindowDiagnostic diagnostic)
		{
			_commands.GiveNewIdentity(diagnostic.RegistryPath);
		}

		private AidOperationResult ChangeSettings(string path, RegistrySettings settings)
		{
			return _commands.ChangeSettings(path, settings);
		}

		private void OnApplied(WindowKey nodeKey, WindowKey rowKey)
		{
			_pendingNode.Set(nodeKey);
			_pendingRow.Set(rowKey);
			_pendingSince = AidRegistryDatabase.Shared.Snapshot;
			_selectedNode.Set(nodeKey);
			_selectedRow.Set(rowKey);
			UpdateHistoryButtons();
			ScheduleRebuild();
		}

		private void ClearPending()
		{
			_pendingNode.Set(null);
			_pendingRow.Set(null);
			_pendingSince = null;
		}

		private void OnEditClosed()
		{
			WindowKey key = _selectedRow.Key;
			if (key != null && _categoryDetails.SelectRow(key))
			{
				_categoryDetails.Table.Focus();
				return;
			}

			_treeView.Focus();
		}

		private void CheckEdit()
		{
			if (!_nameEditor.IsEditing || _data == null || _data.IsLoading)
			{
				return;
			}

			WindowKey key = _nameEditor.TargetKey;
			bool exists = key.IsRow
				? _model.TryGetRow(key, out EntryRow _, out RegistryTreeNode _)
				: _model.TryGetNode(key, out RegistryTreeNode _);
			if (!exists)
			{
				_nameEditor.Cancel();
				SetStatus(EditGoneStatus);
				return;
			}

			_nameEditor.Recheck();
		}

		private void OnKeyDown(KeyDownEvent keyEvent)
		{
			if (_nameEditor.IsEditing || !(keyEvent.target is VisualElement target))
			{
				return;
			}

			bool isRename = keyEvent.keyCode == KeyCode.F2
				&& (keyEvent.modifiers & ~EventModifiers.FunctionKey) == EventModifiers.None;
			bool isDelete = keyEvent.keyCode == KeyCode.Delete
				|| (keyEvent.keyCode == KeyCode.Backspace && keyEvent.commandKey
					&& Application.platform == RuntimePlatform.OSXEditor);
			if (!isRename && !isDelete)
			{
				return;
			}

			bool isInTable = IsWithin(_categoryDetails.Table, target);
			if (!isInTable && !IsWithin(_treeView, target))
			{
				return;
			}

			keyEvent.StopPropagation();
			if (isRename)
			{
				if (isInTable)
				{
					Rename();
				}
				else
				{
					_commands.BeginRename(SelectedNode());
				}

				return;
			}

			if (isInTable)
			{
				DeleteRow();
			}
			else
			{
				DeleteNode(SelectedNode());
			}
		}

		private static bool IsWithin(VisualElement container, VisualElement target)
		{
			return target == container || container.Contains(target);
		}

		private void RunFromShortcut(bool isRedo)
		{
			if (!_isGuiCreated || IsEditingText())
			{
				return;
			}

			RunHistory(isRedo);
		}

		private bool IsEditingText()
		{
			if (_nameEditor.IsEditing || _registryDetails.IsEditingSetting)
			{
				return true;
			}

			return rootVisualElement.focusController?.focusedElement is VisualElement focused
				&& focused.GetFirstOfType<TextField>() != null;
		}

		private void RunHistory(bool isRedo)
		{
			_nameEditor.Cancel();
			AidUndoHistory history = Operations.History;
			AidUndoRecord record = isRedo ? history.PeekRedo() : history.PeekUndo();
			AidOperationResult result = isRedo ? Operations.Redo() : Operations.Undo();
			if (result.IsAccepted)
			{
				string status = isRedo
					? OperationTexts.Redid(result.Label, result.IsCodeRewritten)
					: OperationTexts.Undid(result.Label, result.IsCodeRewritten);
				string newGuid = OperationTexts.RestoredWithNewGuid(result.NewGuidPaths);
				status = AidEditCommands.WithCodeRewrite(status, result);
				SetStatus(newGuid.Length > 0 ? status + " " + newGuid : status);
			}
			else if (result.Refusal == OperationRefusal.HistoryFilesChanged && record != null)
			{
				SetStatus(result.Message + DiscardHint);
				_discardRecord = record;
				_isDiscardRedo = isRedo;
			}
			else
			{
				SetStatus(result.Message);
			}

			UpdateHistoryButtons();
		}

		private void DiscardStep()
		{
			AidUndoHistory history = Operations.History;
			AidUndoRecord record = _discardRecord;
			bool isRedo = _isDiscardRedo;
			if (record == null || record != (isRedo ? history.PeekRedo() : history.PeekUndo()))
			{
				SetStatus(HistoryChangedStatus);
				UpdateHistoryButtons();
				return;
			}

			var format = "Discard the step '{0}' from AID {1}?\n\nA discarded step cannot be restored. Registry files "
				+ "keep their current content, and older steps can be {2} again.";
			string message = string.Format(CultureInfo.InvariantCulture, format, record.Label,
				isRedo ? RedoText : UndoText, isRedo ? "redone" : "undone");
			if (!AidDialogs.Current.Confirm(DiscardDialogTitle, message, "Discard", "Cancel"))
			{
				return;
			}

			AidOperationResult result = isRedo ? Operations.DiscardRedo() : Operations.DiscardUndo();
			SetStatus(result.IsAccepted ? OperationTexts.Discarded(result.Label) : result.Message);
			UpdateHistoryButtons();
		}

		private void UpdateDiscardButton()
		{
			if (_discardButton == null)
			{
				return;
			}

			AidUndoHistory history = Operations.History;
			bool isOffered = _discardRecord != null
				&& _discardRecord == (_isDiscardRedo ? history.PeekRedo() : history.PeekUndo());
			_discardButton.EnableInClassList(DiscardStepHiddenModifier, !isOffered);
		}

		private void SetStatus(string status)
		{
			_status = status ?? string.Empty;
			_discardRecord = null;
			if (_statusText == null)
			{
				return;
			}

			_statusText.text = _status;
			_statusElement.EnableInClassList(StatusHiddenModifier, _status.Length == 0);
			UpdateDiscardButton();
		}
	}
}
