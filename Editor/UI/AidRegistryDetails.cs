using System;
using System.Collections.Generic;
using System.Globalization;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistryDetails
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-registry-details.uxml";
		public const string BlockName = "aid-registry-details";
		public const string HiddenModifier = "aid-registry-details--hidden";
		public const string TitleName = "aid-registry-details__title";
		public const string SelectName = "aid-registry-details__select";
		public const string OpenName = "aid-registry-details__open";
		public const string RegenerateName = "aid-registry-details__regenerate";
		public const string ParseErrorName = "aid-registry-details__parse-error";
		public const string ReadOnlyName = "aid-registry-details__read-only";
		public const string NoticeHiddenModifier = "aid-registry-details__notice--hidden";
		public const string PathName = "aid-registry-details__path";
		public const string ParsedName = "aid-registry-details__parsed";
		public const string ParsedHiddenModifier = "aid-registry-details__parsed--hidden";
		public const string DataGuidName = "aid-registry-details__data-guid";
		public const string SettingsNoteName = "aid-registry-details__settings-note";
		public const string NamespaceName = "aid-registry-details__namespace";
		public const string NamespaceFieldName = "aid-registry-details__namespace-field";
		public const string NamespaceMessageName = "aid-registry-details__namespace-message";
		public const string TargetSettingName = "aid-registry-details__target-setting";
		public const string TargetFieldName = "aid-registry-details__target-field";
		public const string TargetMessageName = "aid-registry-details__target-message";
		public const string CodeGenerationName = "aid-registry-details__code-generation";
		public const string CodeGenerationFieldName = "aid-registry-details__code-generation-field";
		public const string CodeGenerationMessageName = "aid-registry-details__code-generation-message";
		public const string IncludeInBuildName = "aid-registry-details__include-in-build";
		public const string IncludeInBuildFieldName = "aid-registry-details__include-in-build-field";
		public const string IncludeInBuildMessageName = "aid-registry-details__include-in-build-message";
		public const string RowValueHiddenModifier = "aid-registry-details__row-value--hidden";
		public const string SettingFieldHiddenModifier = "aid-registry-details__setting-field--hidden";
		public const string TargetName = "aid-registry-details__target";
		public const string OutputFolderName = "aid-registry-details__output-folder";
		public const string ProjectSettingsName = "aid-registry-details__project-settings";
		public const string CategoriesName = "aid-registry-details__categories";
		public const string ExtensionsName = "aid-registry-details__extensions";
		public const string EntriesName = "aid-registry-details__entries";
		public const string DeletedName = "aid-registry-details__deleted";
		public const string EmptyName = "aid-registry-details__empty";
		public const string NoteHiddenModifier = "aid-registry-details__note--hidden";
		public const string ReservedAliasesName = "aid-registry-details__reserved-aliases";
		public const string ReservedClassNamesName = "aid-registry-details__reserved-class-names";
		public const string OrphanTombstonesName = "aid-registry-details__orphan-tombstones";
		public const string FoldoutHiddenModifier = "aid-registry-details__foldout--hidden";
		public const string ListItemClass = "aid-registry-details__list-item";
		public const string DiagnosticsNoteName = "aid-registry-details__diagnostics-note";
		public const string DiagnosticsName = "aid-registry-details__diagnostics";

		private const string On = "On";
		private const string Off = "Off";
		private const string NoValue = "—";
		private const string CodeGenerationOff = "None: code generation is off.";
		private const string NoFolderAssembly = "None: the registry folder belongs to no assembly.";
		private const string NoOutputFolder = "Not set. Set it in Project Settings > AID.";
		private const string OrphanTombstonesTitle = "Deleted entries of categories this registry no longer has";
		private const string RegeneratedStatus = "Regenerated code for all registries. The Console lists any problems.";
		private const string NoProblems = "No problems in this registry.";
		private const string NoReport = "Generation results appear after the next refresh.";
		private const string ReadOnlySettings = "Settings of a read-only registry cannot change.";
		private const string EmptyNamespaceWarning = "Without a namespace, every new category needs an explicit one.";
		private const string NotAppliedPrefix = "Not applied: ";
		private const string MissingTargetSuffix = " (not found)";

		private readonly VisualElement _root;
		private readonly Action<string> _status;
		private readonly Action<WindowDiagnostic> _selectDiagnostic;
		private readonly Action<WindowDiagnostic> _openDiagnostic;
		private readonly Action<WindowDiagnostic> _newIdentity;
		private readonly Func<string, RegistrySettings, AidOperationResult> _changeSettings;
		private readonly TextField _namespaceField;
		private readonly DropdownField _targetField;
		private readonly Toggle _codeGenerationField;
		private readonly Toggle _includeInBuildField;
		private readonly AidInlineMessage _namespaceMessage;
		private readonly AidInlineMessage _targetMessage;
		private readonly AidInlineMessage _codeGenerationMessage;
		private readonly AidInlineMessage _includeInBuildMessage;
		private readonly List<string> _targetValues = new();
		private string _assetPath = string.Empty;
		private RegistrySettings _settings;
		private bool _isNamespaceFocused;

		public bool IsEditingSetting
		{
			get { return _isNamespaceFocused; }
		}

		public AidRegistryDetails(VisualElement parent, Action<string> status,
			Action<WindowDiagnostic> selectDiagnostic, Action<WindowDiagnostic> openDiagnostic,
			Action<WindowDiagnostic> newIdentity, Func<string, RegistrySettings, AidOperationResult> changeSettings)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_status = status ?? throw new ArgumentNullException(nameof(status));
			_selectDiagnostic = selectDiagnostic ?? throw new ArgumentNullException(nameof(selectDiagnostic));
			_openDiagnostic = openDiagnostic ?? throw new ArgumentNullException(nameof(openDiagnostic));
			_newIdentity = newIdentity ?? throw new ArgumentNullException(nameof(newIdentity));
			_changeSettings = changeSettings ?? throw new ArgumentNullException(nameof(changeSettings));
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(parent);
			_root = parent.Q<VisualElement>(BlockName);
			_root.Q<Button>(SelectName).clicked += SelectFile;
			_root.Q<Button>(OpenName).clicked += OpenFile;
			_root.Q<Button>(RegenerateName).clicked += Regenerate;
			_root.Q<Button>(ProjectSettingsName).clicked += OpenProjectSettings;
			_namespaceField = _root.Q<TextField>(NamespaceFieldName);
			_targetField = _root.Q<DropdownField>(TargetFieldName);
			_codeGenerationField = _root.Q<Toggle>(CodeGenerationFieldName);
			_includeInBuildField = _root.Q<Toggle>(IncludeInBuildFieldName);
			_namespaceMessage = new AidInlineMessage(_root.Q<VisualElement>(NamespaceMessageName));
			_targetMessage = new AidInlineMessage(_root.Q<VisualElement>(TargetMessageName));
			_codeGenerationMessage = new AidInlineMessage(_root.Q<VisualElement>(CodeGenerationMessageName));
			_includeInBuildMessage = new AidInlineMessage(_root.Q<VisualElement>(IncludeInBuildMessageName));
			RegisterSettingCallbacks();
			SetVisible(false);
		}

		public void SetVisible(bool isVisible)
		{
			_root.EnableInClassList(HiddenModifier, !isVisible);
		}

		public void Show(RegistryTreeNode node, AidWindowData data, Func<AidAssemblyCollection> assemblies)
		{
			if (node == null)
			{
				throw new ArgumentNullException(nameof(node));
			}

			if (data == null)
			{
				throw new ArgumentNullException(nameof(data));
			}

			if (assemblies == null)
			{
				throw new ArgumentNullException(nameof(assemblies));
			}

			WindowRegistryInput registry = node.Registry;
			RegistryModel model = registry.Model;
			if (!string.Equals(_assetPath, registry.AssetPath, StringComparison.Ordinal))
			{
				HideSettingMessages();
				_isNamespaceFocused = false;
			}

			_assetPath = registry.AssetPath;
			_settings = model?.Settings;
			SetText(TitleName, WindowTexts.RegistryLabel(registry));
			SetText(PathName, registry.AssetPath);
			_root.Q<VisualElement>(ParseErrorName).EnableInClassList(NoticeHiddenModifier, model != null);
			_root.Q<VisualElement>(ReadOnlyName).EnableInClassList(NoticeHiddenModifier, !registry.IsReadOnly);
			_root.Q<VisualElement>(ParsedName).EnableInClassList(ParsedHiddenModifier, model == null);
			if (model != null)
			{
				ShowModel(node, model, registry.IsReadOnly, data.Index, assemblies());
			}

			ShowDiagnostics(data);
		}

		public static string TargetSettingText(RegistrySettings settings, string folderAssembly)
		{
			if (settings == null)
			{
				throw new ArgumentNullException(nameof(settings));
			}

			return OperationTexts.TargetAssemblyText(settings.TargetAssembly, folderAssembly);
		}

		public static string OnOff(bool isOn)
		{
			return isOn ? On : Off;
		}

		public static string Format(int count)
		{
			return count.ToString(CultureInfo.InvariantCulture);
		}

		public static string ExtensionsText(RegistrySummary summary)
		{
			if (summary == null)
			{
				throw new ArgumentNullException(nameof(summary));
			}

			return summary.DeletedExtensionCount > 0
				? Format(summary.ExtensionCount) + ", " + Format(summary.DeletedExtensionCount) + " deleted"
				: Format(summary.ExtensionCount);
		}

		public static string DeletedText(RegistrySummary summary)
		{
			if (summary == null)
			{
				throw new ArgumentNullException(nameof(summary));
			}

			return WindowTexts.Count(summary.EntryTombstoneCount, "entry", "entries") + ", "
				+ WindowTexts.Count(summary.CategoryTombstoneCount, "category", "categories");
		}

		public static IReadOnlyList<GenerationAssembly> TargetCandidates(AidAssemblyCollection assemblies)
		{
			if (assemblies == null)
			{
				throw new ArgumentNullException(nameof(assemblies));
			}

			var candidates = new List<GenerationAssembly>();
			foreach (GenerationAssembly assembly in assemblies.Assemblies)
			{
				if (!assembly.IsEditorOnly && assembly.HasReference(CodeGenerationPlanner.RuntimeAssemblyName))
				{
					candidates.Add(assembly);
				}
			}

			candidates.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
			return candidates;
		}

		private void ShowModel(RegistryTreeNode node, RegistryModel model, bool isReadOnly, IdentityIndex index,
			AidAssemblyCollection assemblies)
		{
			RegistrySettings settings = model.Settings;
			SetText(DataGuidName, model.DataGuid.ToString("D"));
			SetText(NamespaceName, settings.Namespace.Length > 0 ? settings.Namespace : NoValue);
			string folderAssembly = AidAssemblyCollector.GetFolderAssembly(AidAssemblyCollector.GetFolder(_assetPath));
			SetText(TargetSettingName, TargetSettingText(settings, folderAssembly));
			SetText(CodeGenerationName, OnOff(settings.IsCodeGenerationEnabled));
			SetText(IncludeInBuildName, OnOff(settings.IsIncludedInBuild));
			ShowSettingControls(settings, !isReadOnly, folderAssembly, assemblies);
			ShowOutput(settings, folderAssembly, assemblies);
			RegistrySummary summary = RegistrySummary.Create(model, index);
			SetText(CategoriesName, Format(summary.BaseCategoryCount));
			SetText(ExtensionsName, ExtensionsText(summary));
			SetText(EntriesName, Format(summary.EntryCount));
			SetText(DeletedName, DeletedText(summary));
			_root.Q<Label>(EmptyName).EnableInClassList(NoteHiddenModifier, model.Categories.Count > 0);
			ShowList(ReservedAliasesName, "Reserved aliases", summary.ReservedAliases);
			ShowList(ReservedClassNamesName, "Reserved class names", summary.ReservedClassNames);
			var orphans = new List<string>(node.Rows.Count);
			foreach (EntryRow row in node.Rows)
			{
				orphans.Add(row.AliasText + " (" + row.IDText + ")");
			}

			ShowList(OrphanTombstonesName, OrphanTombstonesTitle, orphans);
		}

		private void ShowOutput(RegistrySettings settings, string folderAssembly, AidAssemblyCollection assemblies)
		{
			string target = settings.TargetAssembly.Length > 0 ? settings.TargetAssembly : folderAssembly;
			if (!settings.IsCodeGenerationEnabled)
			{
				SetText(TargetName, CodeGenerationOff);
				SetText(OutputFolderName, NoValue);
				return;
			}

			if (target.Length == 0)
			{
				SetText(TargetName, NoFolderAssembly);
				SetText(OutputFolderName, NoValue);
				return;
			}

			GenerationAssembly assembly = assemblies.Find(target);
			if (assembly == null)
			{
				SetText(TargetName, target + " (not found)");
				SetText(OutputFolderName, NoValue);
				return;
			}

			SetText(TargetName, target);
			SetText(OutputFolderName, assembly.OutputFolder.Length > 0
				? assembly.OutputFolder
				: NoOutputFolder);
		}

		private void ShowSettingControls(RegistrySettings settings, bool isEditable, string folderAssembly,
			AidAssemblyCollection assemblies)
		{
			SetEditable(NamespaceName, _namespaceField, isEditable);
			SetEditable(TargetSettingName, _targetField, isEditable);
			SetEditable(CodeGenerationName, _codeGenerationField, isEditable);
			SetEditable(IncludeInBuildName, _includeInBuildField, isEditable);
			var note = _root.Q<Label>(SettingsNoteName);
			note.text = isEditable ? string.Empty : ReadOnlySettings;
			note.EnableInClassList(NoteHiddenModifier, isEditable);
			if (!isEditable)
			{
				return;
			}

			if (!_isNamespaceFocused)
			{
				_namespaceField.SetValueWithoutNotify(settings.Namespace);
			}

			ShowTargetChoices(settings, folderAssembly, assemblies);
			_codeGenerationField.SetValueWithoutNotify(settings.IsCodeGenerationEnabled);
			_includeInBuildField.SetValueWithoutNotify(settings.IsIncludedInBuild);
		}

		private void SetEditable(string valueName, VisualElement field, bool isEditable)
		{
			_root.Q<Label>(valueName).EnableInClassList(RowValueHiddenModifier, isEditable);
			field.EnableInClassList(SettingFieldHiddenModifier, !isEditable);
		}

		private void ShowTargetChoices(RegistrySettings settings, string folderAssembly,
			AidAssemblyCollection assemblies)
		{
			_targetValues.Clear();
			var choices = new List<string> { OperationTexts.TargetAssemblyText(string.Empty, folderAssembly) };
			_targetValues.Add(string.Empty);
			foreach (GenerationAssembly assembly in TargetCandidates(assemblies))
			{
				choices.Add(assembly.Name);
				_targetValues.Add(assembly.Name);
			}

			int index = _targetValues.IndexOf(settings.TargetAssembly);
			if (index < 0)
			{
				choices.Add(settings.TargetAssembly + MissingTargetSuffix);
				_targetValues.Add(settings.TargetAssembly);
				index = _targetValues.Count - 1;
			}

			_targetField.choices = choices;
			_targetField.SetValueWithoutNotify(choices[index]);
		}

		private void ShowList(string foldoutName, string title, IReadOnlyList<string> items)
		{
			var foldout = _root.Q<Foldout>(foldoutName);
			foldout.EnableInClassList(FoldoutHiddenModifier, items.Count == 0);
			foldout.text = title + " (" + Format(items.Count) + ")";
			foldout.Clear();
			foreach (string item in items)
			{
				var label = new Label(item);
				label.AddToClassList(ListItemClass);
				foldout.Add(label);
			}
		}

		private void ShowDiagnostics(AidWindowData data)
		{
			var container = _root.Q<VisualElement>(DiagnosticsName);
			container.Clear();
			IReadOnlyList<WindowDiagnostic> diagnostics = WindowDiagnostics.For(data.Diagnostics, _assetPath);
			foreach (WindowDiagnostic diagnostic in diagnostics)
			{
				container.Add(AidDiagnosticRow.Create(diagnostic, _selectDiagnostic, _openDiagnostic, _newIdentity));
			}

			string note = diagnostics.Count == 0 ? NoProblems : string.Empty;
			if (data.Report == null)
			{
				note = (note + " " + NoReport).Trim();
			}

			var noteLabel = _root.Q<Label>(DiagnosticsNoteName);
			noteLabel.text = note;
			noteLabel.EnableInClassList(NoteHiddenModifier, note.Length == 0);
		}

		private void RegisterSettingCallbacks()
		{
			_namespaceField.RegisterValueChangedCallback(OnNamespaceChanged);
			_namespaceField.RegisterCallback<KeyDownEvent>(OnNamespaceKeyDown, TrickleDown.TrickleDown);
			_namespaceField.RegisterCallback<NavigationSubmitEvent>(StopEvent, TrickleDown.TrickleDown);
			_namespaceField.RegisterCallback<NavigationCancelEvent>(StopEvent, TrickleDown.TrickleDown);
			_namespaceField.RegisterCallback<FocusInEvent>(OnNamespaceFocusIn);
			_namespaceField.RegisterCallback<FocusOutEvent>(OnNamespaceFocusOut);
			_targetField.RegisterValueChangedCallback(OnTargetChanged);
			_codeGenerationField.RegisterValueChangedCallback(OnCodeGenerationChanged);
			_includeInBuildField.RegisterValueChangedCallback(OnIncludeInBuildChanged);
		}

		private void OnNamespaceChanged(ChangeEvent<string> changeEvent)
		{
			string namespaceName = changeEvent.newValue ?? string.Empty;
			NameCheck check = NameChecks.CheckNamespace(namespaceName, false);
			if (check.State == NameCheckState.Valid && namespaceName.Length == 0)
			{
				_namespaceMessage.ShowWarning(EmptyNamespaceWarning);
				return;
			}

			_namespaceMessage.Show(check);
		}

		private void OnNamespaceKeyDown(KeyDownEvent keyEvent)
		{
			bool isEnter = keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter
				|| keyEvent.character == '\n' || keyEvent.character == '\r';
			bool isEscape = keyEvent.keyCode == KeyCode.Escape;
			if (!isEnter && !isEscape)
			{
				return;
			}

			keyEvent.StopPropagation();
			if (keyEvent.keyCode == KeyCode.None || _settings == null)
			{
				return;
			}

			if (isEscape)
			{
				_namespaceField.SetValueWithoutNotify(_settings.Namespace);
				_namespaceMessage.Hide();
				return;
			}

			CommitNamespace(false);
		}

		private static void StopEvent(EventBase stoppedEvent)
		{
			stoppedEvent.StopPropagation();
		}

		private void OnNamespaceFocusIn(FocusInEvent focusEvent)
		{
			_isNamespaceFocused = true;
		}

		private void OnNamespaceFocusOut(FocusOutEvent focusEvent)
		{
			if (focusEvent.relatedTarget is VisualElement related && _namespaceField.Contains(related))
			{
				return;
			}

			_isNamespaceFocused = false;
			CommitNamespace(true);
		}

		private void CommitNamespace(bool isLeaving)
		{
			if (_settings == null)
			{
				return;
			}

			string namespaceName = _namespaceField.value ?? string.Empty;
			if (string.Equals(namespaceName, _settings.Namespace, StringComparison.Ordinal))
			{
				return;
			}

			NameCheck check = NameChecks.CheckNamespace(namespaceName, false);
			if (check.State == NameCheckState.Error)
			{
				if (isLeaving)
				{
					_namespaceField.SetValueWithoutNotify(_settings.Namespace);
					_namespaceMessage.ShowError(NotAppliedPrefix + check.Message);
				}

				return;
			}

			var settings = new RegistrySettings(namespaceName, _settings.TargetAssembly,
				_settings.IsCodeGenerationEnabled, _settings.IsIncludedInBuild);
			if (!Apply(settings, _namespaceMessage))
			{
				_namespaceField.SetValueWithoutNotify(_settings.Namespace);
			}
		}

		private void OnTargetChanged(ChangeEvent<string> changeEvent)
		{
			int index = _targetField.index;
			if (_settings == null || index < 0 || index >= _targetValues.Count)
			{
				return;
			}

			var settings = new RegistrySettings(_settings.Namespace, _targetValues[index],
				_settings.IsCodeGenerationEnabled, _settings.IsIncludedInBuild);
			if (!Apply(settings, _targetMessage))
			{
				_targetField.SetValueWithoutNotify(changeEvent.previousValue);
			}
		}

		private void OnCodeGenerationChanged(ChangeEvent<bool> changeEvent)
		{
			if (_settings == null)
			{
				return;
			}

			var settings = new RegistrySettings(_settings.Namespace, _settings.TargetAssembly, changeEvent.newValue,
				_settings.IsIncludedInBuild);
			if (!Apply(settings, _codeGenerationMessage))
			{
				_codeGenerationField.SetValueWithoutNotify(_settings.IsCodeGenerationEnabled);
			}
		}

		private void OnIncludeInBuildChanged(ChangeEvent<bool> changeEvent)
		{
			if (_settings == null)
			{
				return;
			}

			var settings = new RegistrySettings(_settings.Namespace, _settings.TargetAssembly,
				_settings.IsCodeGenerationEnabled, changeEvent.newValue);
			if (!Apply(settings, _includeInBuildMessage))
			{
				_includeInBuildField.SetValueWithoutNotify(_settings.IsIncludedInBuild);
			}
		}

		private bool Apply(RegistrySettings settings, AidInlineMessage message)
		{
			HideSettingMessages();
			AidOperationResult result = _changeSettings(_assetPath, settings);
			if (!result.IsAccepted)
			{
				message.ShowError(NotAppliedPrefix + AidNameEditor.FormatRefusal(result));
				return false;
			}

			_settings = settings;
			return true;
		}

		private void HideSettingMessages()
		{
			_namespaceMessage.Hide();
			_targetMessage.Hide();
			_codeGenerationMessage.Hide();
			_includeInBuildMessage.Hide();
		}

		private void SetText(string name, string text)
		{
			_root.Q<Label>(name).text = text;
		}

		private void SelectFile()
		{
			UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(_assetPath);
			if (asset == null)
			{
				_status("Could not find " + _assetPath + ".");
				return;
			}

			Selection.activeObject = asset;
			EditorGUIUtility.PingObject(asset);
			_status("Selected " + _assetPath + " in the Project window.");
		}

		private void OpenFile()
		{
			_status(AidFileOpener.Open(_assetPath, 0, 0) ? "Opened " + _assetPath + "." : "Could not open "
				+ _assetPath + ".");
		}

		private void Regenerate()
		{
			AidCodeGeneration.RegenerateAll();
			_status(RegeneratedStatus);
		}

		private static void OpenProjectSettings()
		{
			SettingsService.OpenProjectSettings(AidProjectSettingsProvider.SettingsPath);
		}
	}
}
