using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidPickerWindow : EditorWindow
	{
		public const string SearchName = "aid-picker__search";
		public const string ListName = "aid-picker__list";
		public const string MessageName = "aid-picker__message";
		public const string NoteName = "aid-picker__note";
		public const string ItemClass = "aid-picker__item";
		public const string ItemHeaderModifier = "aid-picker__item--header";
		public const string ItemGroupedModifier = "aid-picker__item--grouped";
		public const string MessageHiddenModifier = "aid-picker__message--hidden";
		public const string NoteHiddenModifier = "aid-picker__note--hidden";

		private const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-picker.uxml";
		private const float MinWidth = 240f;
		private const float Height = 320f;
		private const double ReopenDelay = 0.2;

		private static AidPickerWindow _open;
		private static double _lastClosedTime;
		private static Rect _lastClosedRect;

		private readonly List<PickerItem> _rows = new();
		private Rect _activatorRect;
		private Func<PickerContent> _build;
		private bool _hasCurrent;
		private ulong _current;
		private Action<ulong> _pick;
		private PickerContent _content;
		private PickerView _view;
		private ToolbarSearchField _search;
		private ListView _list;
		private Label _message;
		private HelpBox _note;
		private int _selectedIndex = -1;

		public static void Show(Rect screenRect, FieldScope scope, bool hasCurrent, ulong current, Action<ulong> pick)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			Show(screenRect, () => PickerBuilder.Build(AidIdentityIndexCache.Current, scope), hasCurrent, current,
				pick);
		}

		public static void Show(Rect screenRect, Func<PickerContent> build, bool hasCurrent, ulong current,
			Action<ulong> pick)
		{
			if (build == null)
			{
				throw new ArgumentNullException(nameof(build));
			}

			if (pick == null)
			{
				throw new ArgumentNullException(nameof(pick));
			}

			if (_open != null)
			{
				bool isSameField = _open._activatorRect == screenRect;
				_open.Close();
				if (isSameField)
				{
					return;
				}
			}

			if (IsJustClosed(screenRect))
			{
				return;
			}

			var window = CreateInstance<AidPickerWindow>();
			window._activatorRect = screenRect;
			window._build = build;
			window._hasCurrent = hasCurrent;
			window._current = current;
			window._pick = pick;
			_open = window;
			var size = new Vector2(Mathf.Max(screenRect.width, MinWidth), Height);
			window.ShowAsDropDown(screenRect, size);
		}

		private void OnEnable()
		{
			AidIdentityIndexCache.Changed += OnIndexChanged;
			AssemblyReloadEvents.beforeAssemblyReload += Close;
		}

		private void OnDisable()
		{
			AidIdentityIndexCache.Changed -= OnIndexChanged;
			AssemblyReloadEvents.beforeAssemblyReload -= Close;
			if (_open == this)
			{
				_open = null;
			}

			_lastClosedTime = EditorApplication.timeSinceStartup;
			_lastClosedRect = _activatorRect;
		}

		private static bool IsJustClosed(Rect screenRect)
		{
			return EditorApplication.timeSinceStartup - _lastClosedTime < ReopenDelay && screenRect == _lastClosedRect;
		}

		private void CreateGUI()
		{
			if (_pick == null)
			{
				EditorApplication.delayCall += Close;
				return;
			}

			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(rootVisualElement);
			_search = rootVisualElement.Q<ToolbarSearchField>(SearchName);
			_list = rootVisualElement.Q<ListView>(ListName);
			_message = rootVisualElement.Q<Label>(MessageName);
			_note = rootVisualElement.Q<HelpBox>(NoteName);
			_list.focusable = false;
			_list.makeItem = MakeItem;
			_list.bindItem = BindItem;
			_list.itemsSource = _rows;
			_list.selectedIndicesChanged += OnSelectedIndicesChanged;
			_list.RegisterCallback<FocusInEvent>(OnListFocusIn);
			_search.RegisterValueChangedCallback(OnQueryChanged);
			rootVisualElement.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			rootVisualElement.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			rootVisualElement.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			rootVisualElement.RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
			rootVisualElement.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
			Rebuild(_hasCurrent ? _current : (ulong?)null);
			rootVisualElement.schedule.Execute(FocusSearch);
			rootVisualElement.schedule.Execute(ScrollToSelection);
		}

		private void Rebuild(ulong? selectedID)
		{
			_content = _build();
			_note.text = _content.Note;
			_note.EnableInClassList(NoteHiddenModifier, _content.Note.Length == 0);
			ApplyFilter(selectedID);
		}

		private void ApplyFilter(ulong? selectedID)
		{
			_view = PickerFilter.Apply(_content, _search.value ?? string.Empty);
			_rows.Clear();
			_rows.AddRange(_view.Items);
			_list.RefreshItems();
			_message.text = _view.Message;
			_message.EnableInClassList(MessageHiddenModifier, _view.Message.Length == 0);
			Select(selectedID.HasValue ? _view.IndexOf(selectedID.Value) : _view.FirstPickableIndex());
		}

		private void Select(int index)
		{
			_selectedIndex = index;
			if (index < 0)
			{
				_list.SetSelectionWithoutNotify(Array.Empty<int>());
				return;
			}

			_list.SetSelectionWithoutNotify(new[] { index });
			_list.ScrollToItem(index);
		}

		private void ScrollToSelection()
		{
			if (_selectedIndex >= 0)
			{
				_list.ScrollToItem(_selectedIndex);
			}
		}

		private VisualElement MakeItem()
		{
			var item = new Label();
			item.AddToClassList(ItemClass);
			item.RegisterCallback<ClickEvent>(OnItemClicked);
			return item;
		}

		private void BindItem(VisualElement element, int index)
		{
			PickerItem item = _rows[index];
			var label = (Label)element;
			label.text = item.Label;
			label.tooltip = item.Tooltip;
			label.userData = item;
			label.EnableInClassList(ItemHeaderModifier, !item.IsPickable);
			label.EnableInClassList(ItemGroupedModifier, item.IsPickable && item.GroupLabel.Length > 0);
		}

		private void OnItemClicked(ClickEvent clickEvent)
		{
			if (((VisualElement)clickEvent.currentTarget).userData is PickerItem item && item.IsPickable)
			{
				Pick(item);
			}
		}

		private void OnSelectedIndicesChanged(IEnumerable<int> indices)
		{
			foreach (int index in indices)
			{
				if (index >= 0 && index < _rows.Count && _rows[index].IsPickable)
				{
					_selectedIndex = index;
					return;
				}
			}

			Select(_selectedIndex);
		}

		private void OnQueryChanged(ChangeEvent<string> changeEvent)
		{
			ApplyFilter(null);
		}

		private void OnIndexChanged()
		{
			ulong? selectedID = _selectedIndex >= 0 && _selectedIndex < _rows.Count
				? _rows[_selectedIndex].ID
				: (ulong?)null;
			Rebuild(selectedID);
		}

		private void OnKeyDown(KeyDownEvent keyDownEvent)
		{
			switch (keyDownEvent.keyCode)
			{
				case KeyCode.UpArrow:
					Select(_view.NextPickableIndex(_selectedIndex, -1));
					break;
				case KeyCode.DownArrow:
					Select(_view.NextPickableIndex(_selectedIndex, 1));
					break;
				case KeyCode.Return:
				case KeyCode.KeypadEnter:
					PickSelected();
					break;
				case KeyCode.Escape:
					Close();
					break;
				default:
					return;
			}

			Consume(keyDownEvent);
		}

		private void OnNavigationMove(NavigationMoveEvent moveEvent)
		{
			if (moveEvent.direction == NavigationMoveEvent.Direction.Up
				|| moveEvent.direction == NavigationMoveEvent.Direction.Down)
			{
				Consume(moveEvent);
			}
		}

		private void OnNavigationSubmit(NavigationSubmitEvent submitEvent)
		{
			Consume(submitEvent);
		}

		private void OnNavigationCancel(NavigationCancelEvent cancelEvent)
		{
			Consume(cancelEvent);
		}

		private void OnPointerDown(PointerDownEvent pointerDownEvent)
		{
			if (pointerDownEvent.target is VisualElement target && (target == _search || _search.Contains(target)))
			{
				return;
			}

			rootVisualElement.focusController?.IgnoreEvent(pointerDownEvent);
		}

		private void OnListFocusIn(FocusInEvent focusInEvent)
		{
			rootVisualElement.schedule.Execute(FocusSearch);
		}

		private void Consume(EventBase uiEvent)
		{
			uiEvent.StopImmediatePropagation();
			rootVisualElement.focusController?.IgnoreEvent(uiEvent);
		}

		private void FocusSearch()
		{
			_search?.Focus();
		}

		private void PickSelected()
		{
			if (_selectedIndex >= 0 && _selectedIndex < _rows.Count && _rows[_selectedIndex].IsPickable)
			{
				Pick(_rows[_selectedIndex]);
			}
		}

		private void Pick(PickerItem item)
		{
			Action<ulong> pick = _pick;
			_pick = null;
			Close();
			pick?.Invoke(item.ID);
		}
	}
}
