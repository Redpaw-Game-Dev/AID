using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	[CustomEditor(typeof(AidImporter))]
	[CanEditMultipleObjects]
	internal sealed class AidImporterInspector : ScriptedImporterEditor
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-importer-inspector.uxml";
		public const string NoteName = "aid-importer-inspector__note";
		public const string NoteHiddenModifier = "aid-importer-inspector__note--hidden";
		public const string ContentName = "aid-importer-inspector__content";
		public const string ContentHiddenModifier = "aid-importer-inspector__content--hidden";
		public const string OpenName = "aid-importer-inspector__open";
		public const string ParseErrorName = "aid-importer-inspector__parse-error";
		public const string ReadOnlyName = "aid-importer-inspector__read-only";
		public const string NoticeHiddenModifier = "aid-importer-inspector__notice--hidden";
		public const string ParsedName = "aid-importer-inspector__parsed";
		public const string ParsedHiddenModifier = "aid-importer-inspector__parsed--hidden";
		public const string DataGuidName = "aid-importer-inspector__data-guid";
		public const string NamespaceName = "aid-importer-inspector__namespace";
		public const string TargetName = "aid-importer-inspector__target";
		public const string CodeGenerationName = "aid-importer-inspector__code-generation";
		public const string IncludeInBuildName = "aid-importer-inspector__include-in-build";
		public const string CategoriesName = "aid-importer-inspector__categories";
		public const string ExtensionsName = "aid-importer-inspector__extensions";
		public const string EntriesName = "aid-importer-inspector__entries";
		public const string DeletedName = "aid-importer-inspector__deleted";
		public const string DiagnosticsNoteName = "aid-importer-inspector__diagnostics-note";
		public const string NoteTextHiddenModifier = "aid-importer-inspector__note-text--hidden";
		public const string DiagnosticsName = "aid-importer-inspector__diagnostics";
		public const string StatusName = "aid-importer-inspector__status";
		public const string StatusHiddenModifier = "aid-importer-inspector__status--hidden";

		private const string MultipleText = "Several registries are selected. Select one to see its details, or "
			+ "open the AID window to see all of them.";
		private const string LoadingText = "Loading registries… The details appear after the next refresh.";
		private const string NotInDatabaseText = "AID has not read this registry yet. The details appear after the "
			+ "next refresh.";
		private const string NoProblems = "No problems in this registry.";
		private const string NoReport = "Generation results appear after the next refresh.";

		private VisualElement _root;
		private bool _isRefreshPending;

		public override bool showImportedObject
		{
			get { return false; }
		}

		protected override bool needsApplyRevert
		{
			get { return false; }
		}

		public override VisualElement CreateInspectorGUI()
		{
			var container = new VisualElement();
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(container);
			_root = container;
			_root.Q<Button>(OpenName).clicked += OpenInWindow;
			container.RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
			container.RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
			Refresh();
			return container;
		}

		private void OnAttachToPanel(AttachToPanelEvent attachEvent)
		{
			AidRegistryDatabase.Shared.Changed += OnDatabaseChanged;
			AidCodeGeneration.ReportChanged += ScheduleRefresh;
		}

		private void OnDetachFromPanel(DetachFromPanelEvent detachEvent)
		{
			AidRegistryDatabase.Shared.Changed -= OnDatabaseChanged;
			AidCodeGeneration.ReportChanged -= ScheduleRefresh;
		}

		private void OnDatabaseChanged(AidRegistrySnapshot snapshot)
		{
			ScheduleRefresh();
		}

		private void ScheduleRefresh()
		{
			if (_isRefreshPending)
			{
				return;
			}

			_isRefreshPending = true;
			EditorApplication.delayCall += Refresh;
		}

		private void Refresh()
		{
			_isRefreshPending = false;
			if (_root == null || target == null)
			{
				return;
			}

			if (targets.Length > 1)
			{
				ShowNote(MultipleText, false);
				return;
			}

			AidRegistrySnapshot snapshot = AidRegistryDatabase.Shared.Snapshot;
			if (snapshot == AidRegistrySnapshot.Empty)
			{
				ShowNote(LoadingText, false);
				return;
			}

			string assetPath = ((AssetImporter)target).assetPath;
			AidRegistryRecord record = FindRecord(snapshot, assetPath);
			if (record == null)
			{
				ShowNote(NotInDatabaseText, false);
				return;
			}

			ShowNote(string.Empty, true);
			SetStatus(string.Empty);
			ShowRecord(record);
			ShowDiagnostics(snapshot, assetPath);
		}

		private void ShowNote(string note, bool isContentVisible)
		{
			var noteBox = _root.Q<HelpBox>(NoteName);
			noteBox.text = note;
			noteBox.EnableInClassList(NoteHiddenModifier, note.Length == 0);
			_root.Q<VisualElement>(ContentName).EnableInClassList(ContentHiddenModifier, !isContentVisible);
		}

		private void ShowRecord(AidRegistryRecord record)
		{
			RegistryModel model = record.ParseResult.Registry;
			_root.Q<VisualElement>(ParseErrorName).EnableInClassList(NoticeHiddenModifier, model != null);
			_root.Q<VisualElement>(ReadOnlyName).EnableInClassList(NoticeHiddenModifier, !record.IsReadOnly);
			_root.Q<VisualElement>(ParsedName).EnableInClassList(ParsedHiddenModifier, model == null);
			if (model == null)
			{
				return;
			}

			RegistrySettings settings = model.Settings;
			string folder = AidAssemblyCollector.GetFolder(record.AssetPath);
			string folderAssembly = AidAssemblyCollector.GetFolderAssembly(folder);
			SetText(DataGuidName, model.DataGuid.ToString("D"));
			SetText(NamespaceName, settings.Namespace.Length > 0 ? settings.Namespace : "—");
			SetText(TargetName, AidRegistryDetails.TargetSettingText(settings, folderAssembly));
			SetText(CodeGenerationName, AidRegistryDetails.OnOff(settings.IsCodeGenerationEnabled));
			SetText(IncludeInBuildName, AidRegistryDetails.OnOff(settings.IsIncludedInBuild));
			RegistrySummary summary = RegistrySummary.Create(model, AidIdentityIndexCache.Current);
			SetText(CategoriesName, AidRegistryDetails.Format(summary.BaseCategoryCount));
			SetText(ExtensionsName, AidRegistryDetails.ExtensionsText(summary));
			SetText(EntriesName, AidRegistryDetails.Format(summary.EntryCount));
			SetText(DeletedName, AidRegistryDetails.DeletedText(summary));
		}

		private void ShowDiagnostics(AidRegistrySnapshot snapshot, string assetPath)
		{
			AidGenerationReport report = AidCodeGeneration.LatestReport;
			IReadOnlyList<WindowDiagnostic> all = WindowDiagnostics.Sort(AidWindowData.CollectDiagnostics(snapshot,
				report));
			IReadOnlyList<WindowDiagnostic> diagnostics = WindowDiagnostics.For(all, assetPath);
			var container = _root.Q<VisualElement>(DiagnosticsName);
			container.Clear();
			foreach (WindowDiagnostic diagnostic in diagnostics)
			{
				container.Add(AidDiagnosticRow.Create(diagnostic, SelectDiagnostic, OpenDiagnostic));
			}

			string note = diagnostics.Count == 0 ? NoProblems : string.Empty;
			if (report == null)
			{
				note = (note + " " + NoReport).Trim();
			}

			var noteLabel = _root.Q<Label>(DiagnosticsNoteName);
			noteLabel.text = note;
			noteLabel.EnableInClassList(NoteTextHiddenModifier, note.Length == 0);
		}

		private void SetText(string name, string text)
		{
			_root.Q<Label>(name).text = text;
		}

		private void SetStatus(string status)
		{
			var label = _root.Q<Label>(StatusName);
			label.text = status;
			label.EnableInClassList(StatusHiddenModifier, status.Length == 0);
		}

		private void SelectDiagnostic(WindowDiagnostic diagnostic)
		{
			if (diagnostic.RegistryPath.Length == 0)
			{
				SetStatus(WindowTexts.DiagnosticWithoutRegistry);
				return;
			}

			SetStatus(string.Empty);
			AidWindow.ShowDiagnostic(diagnostic);
		}

		private static AidRegistryRecord FindRecord(AidRegistrySnapshot snapshot, string assetPath)
		{
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (string.Equals(record.AssetPath, assetPath, StringComparison.Ordinal))
				{
					return record;
				}
			}

			return null;
		}

		private void OpenInWindow()
		{
			if (target != null)
			{
				AidWindow.ShowRegistry(((AssetImporter)target).assetPath);
			}
		}

		private static void OpenDiagnostic(WindowDiagnostic diagnostic)
		{
			AidFileOpener.Open(diagnostic.Path, diagnostic.Line, diagnostic.Column);
		}
	}
}
