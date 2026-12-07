using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidEntryTable
	{
		public const string BlockClass = "aid-entry-table";
		public const string HiddenModifier = "aid-entry-table--hidden";
		public const string CellClass = "aid-entry-table__cell";
		public const string CellDeletedModifier = "aid-entry-table__cell--deleted";
		public const string StateClass = "aid-entry-table__state";
		public const string StateHiddenModifier = "aid-entry-table__state--hidden";
		public const string StateIconClass = "aid-entry-table__state-icon";
		public const string StateTextClass = "aid-entry-table__state-text";

		private const string AliasColumn = "alias";
		private const string IDColumn = "id";
		private const string OldNamesColumn = "old-names";
		private const string StateColumn = "state";
		private const string CopyIDText = "Copy ID";
		private const string CopyQualifiedNameText = "Copy qualified name";

		private readonly List<EntryRow> _rows = new();
		private readonly MultiColumnListView _list;
		private readonly Action<EntryRow> _selected;
		private readonly Action<string> _status;
		private readonly Action<EntryRow, DropdownMenu> _populateMenu;

		public VisualElement Element
		{
			get { return _list; }
		}

		public AidEntryTable(MultiColumnListView list, Action<EntryRow> selected, Action<string> status,
			Action<EntryRow, DropdownMenu> populateMenu)
		{
			_list = list ?? throw new ArgumentNullException(nameof(list));
			_selected = selected ?? throw new ArgumentNullException(nameof(selected));
			_status = status ?? throw new ArgumentNullException(nameof(status));
			_populateMenu = populateMenu ?? throw new ArgumentNullException(nameof(populateMenu));
			Columns columns = _list.columns;
			columns[AliasColumn].makeCell = MakeTextCell;
			columns[AliasColumn].bindCell = BindAlias;
			columns[IDColumn].makeCell = MakeTextCell;
			columns[IDColumn].bindCell = (element, index) => BindText(element, _rows[index], _rows[index].IDText);
			columns[OldNamesColumn].makeCell = MakeTextCell;
			columns[OldNamesColumn].bindCell = (element, index) => BindText(element, _rows[index],
				_rows[index].OldNamesText);
			columns[StateColumn].makeCell = MakeStateCell;
			columns[StateColumn].bindCell = BindState;
			_list.itemsSource = _rows;
			_list.selectionChanged += OnSelectionChanged;
		}

		public void SetRows(IReadOnlyList<EntryRow> rows)
		{
			if (rows == null)
			{
				throw new ArgumentNullException(nameof(rows));
			}

			_rows.Clear();
			_rows.AddRange(rows);
			_list.SetSelectionWithoutNotify(Array.Empty<int>());
			_list.RefreshItems();
		}

		public bool Select(WindowKey rowKey)
		{
			int index = rowKey == null ? -1 : _rows.FindIndex(r => r.Key.Equals(rowKey));
			if (index < 0)
			{
				_list.SetSelectionWithoutNotify(Array.Empty<int>());
				return false;
			}

			_list.SetSelectionWithoutNotify(new[] { index });
			_list.ScrollToItem(index);
			return true;
		}

		private VisualElement MakeTextCell()
		{
			var label = new Label();
			label.AddToClassList(CellClass);
			label.AddManipulator(new ContextualMenuManipulator(PopulateMenu));
			return label;
		}

		private VisualElement MakeStateCell()
		{
			var cell = new VisualElement();
			cell.AddToClassList(StateClass);
			var icon = new Image { image = AidIcons.Deleted };
			icon.AddToClassList(StateIconClass);
			var text = new Label(WindowTexts.Deleted);
			text.AddToClassList(StateTextClass);
			cell.Add(icon);
			cell.Add(text);
			var container = new VisualElement();
			container.AddToClassList(CellClass);
			container.Add(cell);
			container.AddManipulator(new ContextualMenuManipulator(PopulateMenu));
			return container;
		}

		private void BindAlias(VisualElement element, int index)
		{
			EntryRow row = _rows[index];
			BindText(element, row, row.AliasText);
			element.tooltip = row.Tooltip;
		}

		private static void BindText(VisualElement element, EntryRow row, string text)
		{
			var label = (Label)element;
			label.text = text;
			label.tooltip = text;
			label.userData = row;
			label.EnableInClassList(CellDeletedModifier, row.IsDeleted);
		}

		private void BindState(VisualElement element, int index)
		{
			EntryRow row = _rows[index];
			element.userData = row;
			element.tooltip = row.IsDeleted ? row.Tooltip : string.Empty;
			element[0].EnableInClassList(StateHiddenModifier, !row.IsDeleted);
		}

		private void PopulateMenu(ContextualMenuPopulateEvent populateEvent)
		{
			if (!(((VisualElement)populateEvent.currentTarget).userData is EntryRow row))
			{
				return;
			}

			populateEvent.menu.AppendAction(CopyIDText, action => Copy(row.IDText, "Copied ID " + row.IDText + "."));
			populateEvent.menu.AppendAction(CopyQualifiedNameText,
				action => Copy(row.QualifiedName, "Copied " + row.QualifiedName + "."),
				row.QualifiedName.Length > 0 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
			populateEvent.menu.AppendSeparator();
			_populateMenu(row, populateEvent.menu);
		}

		private void Copy(string text, string status)
		{
			EditorGUIUtility.systemCopyBuffer = text;
			_status(status);
		}

		private void OnSelectionChanged(IEnumerable<object> items)
		{
			foreach (object item in items)
			{
				if (item is EntryRow row)
				{
					_selected(row);
					return;
				}
			}
		}
	}
}
