using System;
using System.Collections.Generic;
using System.Globalization;
using LazyRedpaw.AID.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistryTree
	{
		public const string LabelName = "aid-registry-tree__label";
		public const string LabelDeletedModifier = "aid-registry-tree__label--deleted";
		public const string StateName = "aid-registry-tree__state";
		public const string StateHiddenModifier = "aid-registry-tree__state--hidden";
		public const string StateIconName = "aid-registry-tree__state-icon";
		public const string BadgeName = "aid-registry-tree__badge";
		public const string BadgeHiddenModifier = "aid-registry-tree__badge--hidden";
		public const string BadgeIconName = "aid-registry-tree__badge-icon";
		public const string BadgeCountName = "aid-registry-tree__badge-count";

		private const string DeletedTooltip = "Deleted. Its ID stays reserved and is never issued again.";

		private readonly TreeView _treeView;
		private readonly VisualTreeAsset _itemTemplate;
		private readonly Action<RegistryTreeNode> _selected;
		private readonly Action<RegistryTreeNode, DropdownMenu> _populateMenu;
		private readonly Dictionary<WindowKey, int> _ids = new();
		private readonly Dictionary<string, Badge> _badges = new(StringComparer.Ordinal);
		private bool _isSelectingFromCode;
		private bool _isLaidOut;
		private bool _hasLaidOut;
		private bool _isSelectedBeforeLayout;
		private WindowKey _requestedKey;

		public AidRegistryTree(TreeView treeView, VisualTreeAsset itemTemplate, Action<RegistryTreeNode> selected,
			Action<RegistryTreeNode, DropdownMenu> populateMenu)
		{
			_treeView = treeView ?? throw new ArgumentNullException(nameof(treeView));
			_itemTemplate = itemTemplate ?? throw new ArgumentNullException(nameof(itemTemplate));
			_selected = selected ?? throw new ArgumentNullException(nameof(selected));
			_populateMenu = populateMenu ?? throw new ArgumentNullException(nameof(populateMenu));
			_treeView.makeItem = MakeItem;
			_treeView.bindItem = BindItem;
			_treeView.selectionChanged += OnSelectionChanged;
			_treeView.RegisterCallback<GeometryChangedEvent>(OnLayout);
			_treeView.RegisterCallback<DetachFromPanelEvent>(OnDetached);
			_treeView.RegisterCallback<PointerDownEvent>(OnInputBeforeLayout, TrickleDown.TrickleDown);
			_treeView.RegisterCallback<KeyDownEvent>(OnInputBeforeLayout, TrickleDown.TrickleDown);
		}

		public void SetModel(RegistryWindowModel model, IReadOnlyList<WindowDiagnostic> diagnostics)
		{
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (diagnostics == null)
			{
				throw new ArgumentNullException(nameof(diagnostics));
			}

			_ids.Clear();
			var usedIDs = new HashSet<int>();
			var roots = new List<TreeViewItemData<RegistryTreeNode>>(model.Roots.Count);
			foreach (RegistryTreeNode root in model.Roots)
			{
				roots.Add(CreateItem(root, usedIDs));
			}

			CreateBadges(model, diagnostics);
			_isSelectingFromCode = true;
			try
			{
				_treeView.SetSelectionByIdWithoutNotify(Array.Empty<int>());
				_treeView.SetRootItems(roots);
				_treeView.Rebuild();
			}
			finally
			{
				_isSelectingFromCode = false;
			}
		}

		public void Select(WindowKey key)
		{
			_requestedKey = key;
			_isSelectedBeforeLayout |= !_isLaidOut;
			_isSelectingFromCode = true;
			try
			{
				SelectItem(key);
			}
			finally
			{
				_isSelectingFromCode = false;
			}
		}

		private void SelectItem(WindowKey key)
		{
			if (key == null || !_ids.TryGetValue(key, out int id))
			{
				_treeView.SetSelectionByIdWithoutNotify(Array.Empty<int>());
				return;
			}

			if (key.Kind != WindowKeyKind.Registry
				&& _ids.TryGetValue(WindowKey.Registry(key.RegistryGuid), out int parentID))
			{
				_treeView.ExpandItem(parentID);
			}

			_treeView.SetSelectionByIdWithoutNotify(new[] { id });
			_treeView.ScrollToItemById(id);
		}

		private TreeViewItemData<RegistryTreeNode> CreateItem(RegistryTreeNode node, HashSet<int> usedIDs)
		{
			int id = node.Key.GetStableHash();
			while (!usedIDs.Add(id))
			{
				id++;
			}

			_ids.Add(node.Key, id);
			List<TreeViewItemData<RegistryTreeNode>> children = null;
			if (node.Children.Count > 0)
			{
				children = new List<TreeViewItemData<RegistryTreeNode>>(node.Children.Count);
				foreach (RegistryTreeNode child in node.Children)
				{
					children.Add(CreateItem(child, usedIDs));
				}
			}

			return new TreeViewItemData<RegistryTreeNode>(id, node, children);
		}

		private void CreateBadges(RegistryWindowModel model, IReadOnlyList<WindowDiagnostic> diagnostics)
		{
			_badges.Clear();
			foreach (RegistryTreeNode root in model.Roots)
			{
				string path = root.Registry.AssetPath;
				int errors = 0;
				int warnings = 0;
				foreach (WindowDiagnostic diagnostic in diagnostics)
				{
					if (!diagnostic.Concerns(path))
					{
						continue;
					}

					if (diagnostic.Severity == DiagnosticSeverity.Error)
					{
						errors++;
					}
					else
					{
						warnings++;
					}
				}

				if (errors + warnings > 0)
				{
					_badges[path] = new Badge(errors, warnings);
				}
			}
		}

		private VisualElement MakeItem()
		{
			var container = new VisualElement();
			_itemTemplate.CloneTree(container);
			VisualElement item = container[0];
			item.Q<Image>(StateIconName).image = AidIcons.Deleted;
			item.Q<VisualElement>(StateName).tooltip = DeletedTooltip;
			item.AddManipulator(new ContextualMenuManipulator(PopulateMenu));
			return item;
		}

		private void BindItem(VisualElement element, int index)
		{
			var node = _treeView.GetItemDataForIndex<RegistryTreeNode>(index);
			element.userData = node;
			var label = element.Q<Label>(LabelName);
			label.text = node.Label;
			label.tooltip = node.Key.Kind == WindowKeyKind.Registry ? node.Registry.AssetPath : node.Label;
			label.EnableInClassList(LabelDeletedModifier, node.IsDeleted);
			element.Q<VisualElement>(StateName).EnableInClassList(StateHiddenModifier, !node.IsDeleted);
			var badgeElement = element.Q<VisualElement>(BadgeName);
			Badge badge = null;
			bool hasBadge = node.Key.Kind == WindowKeyKind.Registry
				&& _badges.TryGetValue(node.Registry.AssetPath, out badge);
			badgeElement.EnableInClassList(BadgeHiddenModifier, !hasBadge);
			if (!hasBadge)
			{
				return;
			}

			badgeElement.Q<Image>(BadgeIconName).image = badge.Icon;
			badgeElement.Q<Label>(BadgeCountName).text = badge.CountText;
			badgeElement.tooltip = badge.Tooltip;
		}

		private void PopulateMenu(ContextualMenuPopulateEvent populateEvent)
		{
			if (((VisualElement)populateEvent.currentTarget).userData is RegistryTreeNode node)
			{
				_populateMenu(node, populateEvent.menu);
			}
		}

		private void OnDetached(DetachFromPanelEvent detachEvent)
		{
			if (!_isLaidOut)
			{
				return;
			}

			_isLaidOut = false;
			_treeView.RegisterCallback<GeometryChangedEvent>(OnLayout);
		}

		private void OnLayout(GeometryChangedEvent geometryEvent)
		{
			EndViewDataRestore();
		}

		private void OnInputBeforeLayout(EventBase inputEvent)
		{
			if (!_isLaidOut)
			{
				EndViewDataRestore();
			}
		}

		private void EndViewDataRestore()
		{
			_treeView.UnregisterCallback<GeometryChangedEvent>(OnLayout);
			_isLaidOut = true;
			bool isFirstLayout = !_hasLaidOut;
			_hasLaidOut = true;
			bool isSelectedBeforeLayout = _isSelectedBeforeLayout;
			_isSelectedBeforeLayout = false;
			if (isFirstLayout && _requestedKey == null)
			{
				ReportRestoredSelection();
				return;
			}

			if (isSelectedBeforeLayout || !IsRequestedKeySelected())
			{
				Select(_requestedKey);
			}
		}

		private void ReportRestoredSelection()
		{
			using (IEnumerator<int> selectedIDs = _treeView.selectedIds.GetEnumerator())
			{
				if (!selectedIDs.MoveNext() || !_ids.ContainsValue(selectedIDs.Current))
				{
					return;
				}

				var node = _treeView.GetItemDataForId<RegistryTreeNode>(selectedIDs.Current);
				if (node == null)
				{
					return;
				}

				_requestedKey = node.Key;
				_selected(node);
			}
		}

		private bool IsRequestedKeySelected()
		{
			int requestedID = 0;
			bool hasRequestedID = _requestedKey != null && _ids.TryGetValue(_requestedKey, out requestedID);
			var count = 0;
			var isRequestedIDSelected = false;
			foreach (int id in _treeView.selectedIds)
			{
				count++;
				isRequestedIDSelected |= id == requestedID;
			}

			return hasRequestedID ? count == 1 && isRequestedIDSelected : count == 0;
		}

		private void OnSelectionChanged(IEnumerable<object> items)
		{
			if (_isSelectingFromCode || !_isLaidOut)
			{
				return;
			}

			ReportSelection(items);
		}

		private void ReportSelection(IEnumerable<object> items)
		{
			foreach (object item in items)
			{
				if (item is RegistryTreeNode node)
				{
					_requestedKey = node.Key;
					_selected(node);
					return;
				}
			}
		}

		private sealed class Badge
		{
			public Texture Icon { get; }
			public string CountText { get; }
			public string Tooltip { get; }

			public Badge(int errors, int warnings)
			{
				Icon = errors > 0 ? AidIcons.Error : AidIcons.Warning;
				CountText = (errors > 0 ? errors : warnings).ToString(CultureInfo.InvariantCulture);
				Tooltip = WindowTexts.Count(errors, "error", "errors") + ", " + WindowTexts.Count(warnings, "warning",
					"warnings") + ". See the diagnostics panel.";
			}
		}
	}
}
