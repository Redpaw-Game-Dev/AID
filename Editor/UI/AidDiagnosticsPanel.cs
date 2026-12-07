using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidDiagnosticsPanel
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-diagnostics.uxml";
		public const string ErrorsName = "aid-diagnostics__errors";
		public const string WarningsName = "aid-diagnostics__warnings";
		public const string SearchName = "aid-diagnostics__search";
		public const string RemoveOrphansName = "aid-diagnostics__remove-orphans";
		public const string NoteName = "aid-diagnostics__note";
		public const string NoteHiddenModifier = "aid-diagnostics__note--hidden";
		public const string ListName = "aid-diagnostics__list";
		public const string ListHiddenModifier = "aid-diagnostics__list--hidden";
		public const string MessageName = "aid-diagnostics__message";
		public const string MessageHiddenModifier = "aid-diagnostics__message--hidden";
		public const string CellClass = "aid-diagnostics__cell";
		public const string IconClass = "aid-diagnostics__icon";

		private const string SeverityColumn = "severity";
		private const string SourceColumn = "source";
		private const string LocationColumn = "location";
		private const string CodeColumn = "code";
		private const string MessageColumn = "message";
		private const string NoReportText = "Generation results appear after the next refresh.";
		private const string OpenFileText = "Open file at line";

		private readonly List<WindowDiagnostic> _rows = new();
		private readonly ToolbarToggle _errors;
		private readonly ToolbarToggle _warnings;
		private readonly ToolbarSearchField _search;
		private readonly ToolbarButton _removeOrphans;
		private readonly Label _note;
		private readonly MultiColumnListView _list;
		private readonly Label _message;
		private readonly Action<WindowDiagnostic> _select;
		private readonly Action<WindowDiagnostic> _open;
		private readonly Action<WindowDiagnostic> _newIdentity;
		private readonly Action _filterChanged;
		private IReadOnlyList<WindowDiagnostic> _diagnostics = Array.Empty<WindowDiagnostic>();

		public bool IsShowingErrors
		{
			get { return _errors.value; }
		}

		public bool IsShowingWarnings
		{
			get { return _warnings.value; }
		}

		public string Query
		{
			get { return _search.value ?? string.Empty; }
		}

		public AidDiagnosticsPanel(VisualElement parent, bool showErrors, bool showWarnings, string query,
			Action<WindowDiagnostic> select, Action<WindowDiagnostic> open, Action removeOrphans, Action filterChanged,
			Action<WindowDiagnostic> newIdentity)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			if (removeOrphans == null)
			{
				throw new ArgumentNullException(nameof(removeOrphans));
			}

			_select = select ?? throw new ArgumentNullException(nameof(select));
			_open = open ?? throw new ArgumentNullException(nameof(open));
			_filterChanged = filterChanged ?? throw new ArgumentNullException(nameof(filterChanged));
			_newIdentity = newIdentity ?? throw new ArgumentNullException(nameof(newIdentity));
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(parent);
			_errors = parent.Q<ToolbarToggle>(ErrorsName);
			_warnings = parent.Q<ToolbarToggle>(WarningsName);
			_search = parent.Q<ToolbarSearchField>(SearchName);
			_removeOrphans = parent.Q<ToolbarButton>(RemoveOrphansName);
			_note = parent.Q<Label>(NoteName);
			_list = parent.Q<MultiColumnListView>(ListName);
			_message = parent.Q<Label>(MessageName);
			_errors.SetValueWithoutNotify(showErrors);
			_warnings.SetValueWithoutNotify(showWarnings);
			_search.SetValueWithoutNotify(query ?? string.Empty);
			_errors.RegisterValueChangedCallback(OnFilterChanged);
			_warnings.RegisterValueChangedCallback(OnFilterChanged);
			_search.RegisterValueChangedCallback(OnQueryChanged);
			_removeOrphans.clicked += removeOrphans;
			SetUpColumns();
			_list.itemsSource = _rows;
			_list.selectionChanged += OnSelectionChanged;
			_list.itemsChosen += OnItemsChosen;
		}

		public void SetData(IReadOnlyList<WindowDiagnostic> diagnostics, AidGenerationReport report, bool isLoading)
		{
			_diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
			_note.EnableInClassList(NoteHiddenModifier, report != null && !isLoading);
			int errorCount = WindowDiagnostics.Count(diagnostics, DiagnosticSeverity.Error);
			int warningCount = WindowDiagnostics.Count(diagnostics, DiagnosticSeverity.Warning);
			_errors.text = WindowTexts.Count(errorCount, "error", "errors");
			_warnings.text = WindowTexts.Count(warningCount, "warning", "warnings");
			UpdateRemoveOrphans(report, isLoading);
			ApplyFilter();
		}

		private void SetUpColumns()
		{
			Columns columns = _list.columns;
			columns[SeverityColumn].makeCell = MakeIconCell;
			columns[SeverityColumn].bindCell = BindSeverity;
			columns[SourceColumn].makeCell = MakeTextCell;
			columns[SourceColumn].bindCell = (element, index) => BindText(element, _rows[index],
				_rows[index].SourceText);
			columns[LocationColumn].makeCell = MakeTextCell;
			columns[LocationColumn].bindCell = (element, index) => BindText(element, _rows[index],
				_rows[index].LocationText);
			columns[CodeColumn].makeCell = MakeTextCell;
			columns[CodeColumn].bindCell = (element, index) => BindText(element, _rows[index], _rows[index].Code);
			columns[MessageColumn].makeCell = MakeTextCell;
			columns[MessageColumn].bindCell = (element, index) => BindText(element, _rows[index],
				_rows[index].Message);
		}

		private void UpdateRemoveOrphans(AidGenerationReport report, bool isLoading)
		{
			string reason;
			if (isLoading || report == null)
			{
				reason = NoReportText;
			}
			else if (!report.AreOrphansDetermined)
			{
				reason = "Orphaned files are not determined while a registry fails to parse. Fix the registry first.";
			}
			else if (report.Orphans.Count == 0)
			{
				reason = "There are no orphaned generated files.";
			}
			else
			{
				reason = string.Empty;
			}

			_removeOrphans.SetEnabled(reason.Length == 0);
			_removeOrphans.tooltip = reason.Length == 0
				? "Delete generated files that belong to no registry. Lists the files and asks first."
				: reason;
		}

		private void ApplyFilter()
		{
			IReadOnlyList<WindowDiagnostic> filtered = WindowDiagnostics.Filter(_diagnostics, _errors.value,
				_warnings.value, Query);
			_rows.Clear();
			_rows.AddRange(filtered);
			_list.ClearSelection();
			_list.RefreshItems();
			string message = string.Empty;
			if (_diagnostics.Count == 0)
			{
				message = "No problems found.";
			}
			else if (_rows.Count == 0)
			{
				message = "No diagnostics match the filters.";
			}

			_message.text = message;
			_message.EnableInClassList(MessageHiddenModifier, message.Length == 0);
			_list.EnableInClassList(ListHiddenModifier, _rows.Count == 0);
		}

		private VisualElement MakeIconCell()
		{
			var image = new Image();
			image.AddToClassList(IconClass);
			image.AddManipulator(new ContextualMenuManipulator(PopulateMenu));
			return image;
		}

		private VisualElement MakeTextCell()
		{
			var label = new Label();
			label.AddToClassList(CellClass);
			label.AddManipulator(new ContextualMenuManipulator(PopulateMenu));
			return label;
		}

		private void BindSeverity(VisualElement element, int index)
		{
			WindowDiagnostic diagnostic = _rows[index];
			var image = (Image)element;
			image.userData = diagnostic;
			image.image = AidIcons.For(diagnostic.Severity);
			image.tooltip = diagnostic.SeverityText;
		}

		private static void BindText(VisualElement element, WindowDiagnostic diagnostic, string text)
		{
			var label = (Label)element;
			label.userData = diagnostic;
			label.text = text;
			label.tooltip = text;
		}

		private void PopulateMenu(ContextualMenuPopulateEvent populateEvent)
		{
			if (!(((VisualElement)populateEvent.currentTarget).userData is WindowDiagnostic diagnostic))
			{
				return;
			}

			populateEvent.menu.AppendAction(OpenFileText, action => _open(diagnostic));
			if (AidDiagnosticRow.IsDuplicateIdentity(diagnostic))
			{
				populateEvent.menu.AppendAction(AidDiagnosticRow.NewIdentityText, action => _newIdentity(diagnostic));
			}
		}

		private void OnFilterChanged(ChangeEvent<bool> changeEvent)
		{
			ApplyFilter();
			_filterChanged();
		}

		private void OnQueryChanged(ChangeEvent<string> changeEvent)
		{
			ApplyFilter();
			_filterChanged();
		}

		private void OnSelectionChanged(IEnumerable<object> items)
		{
			foreach (object item in items)
			{
				if (item is WindowDiagnostic diagnostic)
				{
					_select(diagnostic);
					return;
				}
			}
		}

		private void OnItemsChosen(IEnumerable<object> items)
		{
			foreach (object item in items)
			{
				if (item is WindowDiagnostic diagnostic)
				{
					_open(diagnostic);
					return;
				}
			}
		}
	}
}
