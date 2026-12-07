using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCleanupWindow : EditorWindow
	{
		public const string Title = "Clean up old names";
		public const string TitleName = "aid-cleanup-window__title";
		public const string RiskName = "aid-cleanup-window__risk";
		public const string RemovableHeadingName = "aid-cleanup-window__removable-heading";
		public const string RemovableName = "aid-cleanup-window__removable";
		public const string RemovableEmptyName = "aid-cleanup-window__removable-empty";
		public const string KeptHeadingName = "aid-cleanup-window__kept-heading";
		public const string KeptName = "aid-cleanup-window__kept";
		public const string KeptEmptyName = "aid-cleanup-window__kept-empty";
		public const string CancelName = "aid-cleanup-window__cancel";
		public const string ApplyName = "aid-cleanup-window__apply";
		public const string ListHiddenModifier = "aid-cleanup-window__list--hidden";
		public const string EmptyHiddenModifier = "aid-cleanup-window__empty--hidden";
		public const string ItemName = "aid-cleanup-item";
		public const string ItemCheckName = "aid-cleanup-item__check";
		public const string ItemCheckHiddenModifier = "aid-cleanup-item__check--hidden";
		public const string ItemDescriptionName = "aid-cleanup-item__description";
		public const string ItemDetailName = "aid-cleanup-item__detail";
		public const string ItemWarningName = "aid-cleanup-item__warning";
		public const string ItemWarningHiddenModifier = "aid-cleanup-item__warning--hidden";
		public const string ItemWarningIconName = "aid-cleanup-item__warning-icon";
		public const string ItemReferencesName = "aid-cleanup-item__references";
		public const string ItemReferenceClass = "aid-cleanup-item__reference";
		public const string ItemMoreName = "aid-cleanup-item__more";
		public const string ItemMoreHiddenModifier = "aid-cleanup-item__more--hidden";

		private const string UIFolder = "Packages/com.lazyredpaw.aid/Editor/UI/";
		private const string UxmlPath = UIFolder + "aid-cleanup-window.uxml";
		private const string ItemUxmlPath = UIFolder + "aid-cleanup-item.uxml";
		private const float MinWidth = 560f;
		private const float MinHeight = 440f;
		private const int FirstReferenceCount = 3;
		private const string KeptOldNamesStatus = "Kept the old names. Nothing changed.";
		private const string NothingRemovableText = "No old name here can be removed: each one below still stays.";
		private const string NothingFoundText = "There are no old names to clean up here.";
		private const string NothingKeptText = "Nothing stays: no code in the project uses these names.";
		private const string ApplyTooltip = "Remove the checked old names from generated code. They stay reserved. "
			+ "AID Undo restores them. (Enter)";
		private const string NothingCheckedTooltip = "Check at least one old name to remove.";
		private const string CheckTooltip = "Remove this old name. Uncheck it to keep it.";
		private const string ReferenceTooltip = "Double-click to open the file at this line.";
		private const string ShowFewerText = "Show fewer";

		private readonly List<Row> _removableRows = new();
		private readonly List<Row> _keptRows = new();
		private AidCleanupPreview _preview;
		private string _scopeText;
		private Action<IReadOnlyList<CleanupKey>> _apply;
		private Action<string> _status;
		private bool _isClosedByButton;
		private VisualTreeAsset _itemTree;
		private Button _applyButton;
		private ListView _removableList;
		private ListView _keptList;

		public static void Run(AidOperations operations, CleanupScope scope, string scopeText, Action<string> status,
			Action<AidCleanupResult> completed)
		{
			if (operations == null)
			{
				throw new ArgumentNullException(nameof(operations));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			if (scopeText == null)
			{
				throw new ArgumentNullException(nameof(scopeText));
			}

			if (status == null)
			{
				throw new ArgumentNullException(nameof(status));
			}

			if (completed == null)
			{
				throw new ArgumentNullException(nameof(completed));
			}

			AidCleanupPreview preview = operations.PreviewCleanup(scope);
			if (preview.IsCanceled)
			{
				status(OperationTexts.CleanupCanceled);
				return;
			}

			var window = CreateInstance<AidCleanupWindow>();
			window.titleContent = new GUIContent(Title);
			window.minSize = new Vector2(MinWidth, MinHeight);
			window._preview = preview;
			window._scopeText = scopeText;
			window._status = status;
			window._apply = keys => completed(operations.CleanUp(keys));
			AidDialogs.Current.ShowModalUtility(window);
		}

		private void OnDestroy()
		{
			if (!_isClosedByButton && _status != null)
			{
				_status(KeptOldNamesStatus);
			}
		}

		private void CreateGUI()
		{
			if (_preview == null)
			{
				EditorApplication.delayCall += Close;
				return;
			}

			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(rootVisualElement);
			_itemTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ItemUxmlPath);
			VisualElement root = rootVisualElement;
			root.Q<Label>(TitleName).text = Title + ": " + _scopeText;
			root.Q<HelpBox>(RiskName).text = OperationTexts.CleanupRisk;
			_removableRows.AddRange(_preview.Removable.Select(Row.Removable));
			LinkCarriedRows(_removableRows);
			_keptRows.AddRange(_preview.Kept.Select(Row.Kept));
			_removableList = SetUpList(root.Q<ListView>(RemovableName), _removableRows);
			_keptList = SetUpList(root.Q<ListView>(KeptName), _keptRows);
			root.Q<Label>(RemovableHeadingName).text = "Will be removed (" + _removableRows.Count + ")";
			root.Q<Label>(KeptHeadingName).text = "Will stay (" + _keptRows.Count + ")";
			string removableEmpty = _keptRows.Count > 0 ? NothingRemovableText : NothingFoundText;
			ShowEmpty(root.Q<Label>(RemovableEmptyName), _removableList, _removableRows.Count == 0, removableEmpty);
			ShowEmpty(root.Q<Label>(KeptEmptyName), _keptList, _keptRows.Count == 0, NothingKeptText);
			_applyButton = root.Q<Button>(ApplyName);
			_applyButton.clicked += Apply;
			root.Q<Button>(CancelName).clicked += Cancel;
			root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			root.RegisterCallback<NavigationSubmitEvent>(StopNavigation, TrickleDown.TrickleDown);
			root.RegisterCallback<NavigationCancelEvent>(StopNavigation, TrickleDown.TrickleDown);
			UpdateApplyButton();
			root.schedule.Execute(() => _applyButton.Focus());
		}

		private ListView SetUpList(ListView list, List<Row> rows)
		{
			list.makeItem = MakeItem;
			list.bindItem = (element, index) => BindItem(element, rows[index]);
			list.itemsSource = rows;
			return list;
		}

		private static void LinkCarriedRows(List<Row> rows)
		{
			foreach (Row row in rows)
			{
				Row carrier = rows.FirstOrDefault(r => r.Item.Carries(row.Item));
				if (carrier != null)
				{
					row.CarryWith(carrier);
				}
			}
		}

		private static void ShowEmpty(Label message, ListView list, bool isEmpty, string text)
		{
			message.text = text;
			message.EnableInClassList(EmptyHiddenModifier, !isEmpty);
			list.EnableInClassList(ListHiddenModifier, isEmpty);
		}

		private VisualElement MakeItem()
		{
			var container = new VisualElement();
			_itemTree.CloneTree(container);
			VisualElement item = container.Q<VisualElement>(ItemName);
			item.Q<Image>(ItemWarningIconName).image = AidIcons.Warning;
			var check = item.Q<Toggle>(ItemCheckName);
			check.RegisterValueChangedCallback(changeEvent =>
			{
				if (!(item.userData is Row row))
				{
					return;
				}

				if (row.IsLocked)
				{
					check.SetValueWithoutNotify(true);
					return;
				}

				row.IsChecked = changeEvent.newValue;
				if (row.IsCarrier)
				{
					_removableList.RefreshItems();
				}

				UpdateApplyButton();
			});
			var more = item.Q<Button>(ItemMoreName);
			more.clicked += () =>
			{
				if (item.userData is Row row)
				{
					row.IsExpanded = !row.IsExpanded;
					_removableList.RefreshItems();
					_keptList.RefreshItems();
				}
			};
			return container;
		}

		private void BindItem(VisualElement element, Row row)
		{
			VisualElement item = element.Q<VisualElement>(ItemName);
			item.userData = row;
			var check = item.Q<Toggle>(ItemCheckName);
			check.SetValueWithoutNotify(row.IsShownChecked);
			check.SetEnabled(!row.IsLocked);
			check.tooltip = row.IsLocked ? row.CarriedTooltip : CheckTooltip;
			check.EnableInClassList(ItemCheckHiddenModifier, !row.IsRemovable);
			item.Q<Label>(ItemDescriptionName).text = row.Description;
			item.Q<Label>(ItemDetailName).text = row.IsLocked ? row.CarriedDetail : row.Detail;
			item.Q<VisualElement>(ItemWarningName).EnableInClassList(ItemWarningHiddenModifier, !row.HasWarnings);
			int count = row.IsExpanded ? row.References.Count : Math.Min(row.References.Count, FirstReferenceCount);
			BindReferences(item.Q<VisualElement>(ItemReferencesName), row.References, count);
			var more = item.Q<Button>(ItemMoreName);
			more.text = row.IsExpanded ? ShowFewerText : row.ShowAllText;
			more.EnableInClassList(ItemMoreHiddenModifier, row.References.Count <= FirstReferenceCount);
		}

		private static void BindReferences(VisualElement container, IReadOnlyList<Reference> references, int count)
		{
			while (container.childCount > count)
			{
				container.RemoveAt(container.childCount - 1);
			}

			while (container.childCount < count)
			{
				var label = new Label { tooltip = ReferenceTooltip };
				label.AddToClassList(ItemReferenceClass);
				label.RegisterCallback<ClickEvent>(OnReferenceClicked);
				container.Add(label);
			}

			for (int i = 0; i < count; i++)
			{
				var label = (Label)container[i];
				label.text = references[i].Text;
				label.userData = references[i];
			}
		}

		private static void OnReferenceClicked(ClickEvent clickEvent)
		{
			var target = (VisualElement)clickEvent.currentTarget;
			if (clickEvent.clickCount < 2 || !(target.userData is Reference reference))
			{
				return;
			}

			AidFileOpener.Open(reference.Path, reference.Line, reference.Column);
		}

		private int CheckedCount()
		{
			return _removableRows.Count(r => r.IsShownChecked);
		}

		private void UpdateApplyButton()
		{
			int count = CheckedCount();
			_applyButton.text = "Remove " + WindowTexts.Count(count, "old name", "old names");
			_applyButton.SetEnabled(count > 0);
			_applyButton.tooltip = count > 0 ? ApplyTooltip : NothingCheckedTooltip;
		}

		private void OnKeyDown(KeyDownEvent keyEvent)
		{
			bool isEnter = keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter
				|| keyEvent.character == '\n' || keyEvent.character == '\r';
			bool isEscape = keyEvent.keyCode == KeyCode.Escape;
			if (!isEnter && !isEscape)
			{
				return;
			}

			keyEvent.StopPropagation();
			if (keyEvent.keyCode == KeyCode.None)
			{
				return;
			}

			if (isEscape)
			{
				Cancel();
			}
			else
			{
				Apply();
			}
		}

		private static void StopNavigation(EventBase navigationEvent)
		{
			navigationEvent.StopPropagation();
		}

		private void Apply()
		{
			List<CleanupKey> keys = _removableRows.Where(r => r.IsShownChecked).Select(r => r.Key).ToList();
			if (keys.Count == 0)
			{
				return;
			}

			Action<IReadOnlyList<CleanupKey>> apply = _apply;
			_isClosedByButton = true;
			Close();
			EditorApplication.delayCall += () => apply(keys);
		}

		private void Cancel()
		{
			Close();
		}

		private sealed class Row
		{
			public CleanupItem Item { get; }
			public CleanupKey Key { get; }
			public bool IsRemovable { get; }
			public string Description { get; }
			public string Detail { get; }
			public bool HasWarnings { get; }
			public IReadOnlyList<Reference> References { get; }
			public string ShowAllText { get; }
			public bool IsChecked { get; set; }
			public bool IsExpanded { get; set; }
			public Row Carrier { get; private set; }
			public bool IsCarrier { get; private set; }
			public string CarriedDetail { get; private set; }
			public string CarriedTooltip { get; private set; }

			public bool IsLocked
			{
				get { return Carrier != null && Carrier.IsChecked; }
			}

			public bool IsShownChecked
			{
				get { return IsChecked || IsLocked; }
			}

			private Row(CleanupItem item, bool isRemovable, string detail, bool hasWarnings,
				IReadOnlyList<Reference> references)
			{
				Item = item;
				Key = item.Key;
				IsRemovable = isRemovable;
				IsChecked = isRemovable;
				Description = item.Description;
				Detail = detail;
				HasWarnings = hasWarnings;
				References = references;
				ShowAllText = "Show all " + WindowTexts.Count(references.Count, "place", "places");
			}

			public void CarryWith(Row carrier)
			{
				Carrier = carrier;
				carrier.IsCarrier = true;
				CarriedDetail = CleanupTexts.CarriedConstant(carrier.Item.Name);
				CarriedTooltip = CleanupTexts.CarriedConstantTooltip(carrier.Item.Name);
			}

			public static Row Removable(CleanupRemovableItem item)
			{
				List<Reference> warnings = item.StringWarnings.Select(Reference.Of).ToList();
				return new Row(item.Item, true, item.Item.Outcome, warnings.Count > 0, warnings);
			}

			public static Row Kept(CleanupKeptItem item)
			{
				List<Reference> references = item.References.Select(Reference.Of)
					.Concat(item.Files.Select(Reference.Unreadable))
					.ToList();
				return new Row(item.Item, false, item.Message, false, references);
			}
		}

		private sealed class Reference
		{
			public string Text { get; }
			public string Path { get; }
			public int Line { get; }
			public int Column { get; }

			private Reference(string text, string path, int line, int column)
			{
				Text = text;
				Path = path;
				Line = line;
				Column = column;
			}

			public static Reference Of(CleanupReference reference)
			{
				string text = reference.Text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
				return new Reference(reference.Location + ": " + text, reference.Path, reference.Line,
					reference.Column);
			}

			public static Reference Unreadable(string path)
			{
				return new Reference(path + ": could not be read", path, 0, 0);
			}
		}
	}
}
