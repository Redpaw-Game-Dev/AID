using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCategoryDetails
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-category-details.uxml";
		public const string BlockName = "aid-category-details";
		public const string HiddenModifier = "aid-category-details--hidden";
		public const string TitleName = "aid-category-details__title";
		public const string DeletedName = "aid-category-details__deleted";
		public const string DeletedHiddenModifier = "aid-category-details__deleted--hidden";
		public const string DeletedIconName = "aid-category-details__deleted-icon";
		public const string KindName = "aid-category-details__kind";
		public const string NamespaceName = "aid-category-details__namespace";
		public const string StateName = "aid-category-details__state";
		public const string OldNamesName = "aid-category-details__old-names";
		public const string RowHiddenModifier = "aid-category-details__row--hidden";
		public const string IDName = "aid-category-details__id";
		public const string RegistryName = "aid-category-details__registry";
		public const string LinksName = "aid-category-details__links";
		public const string LinksHeadingClass = "aid-category-details__links-heading";
		public const string LinkClass = "aid-category-details__link";
		public const string SearchName = "aid-category-details__search";
		public const string EntriesName = "aid-category-details__entries";
		public const string MessageName = "aid-category-details__message";
		public const string MessageHiddenModifier = "aid-category-details__message--hidden";

		private const string NoNamespace = "(none)";

		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly VisualElement _deleted;
		private readonly Label _kind;
		private readonly Label _namespace;
		private readonly Label _state;
		private readonly Label _oldNames;
		private readonly Label _id;
		private readonly Label _registry;
		private readonly VisualElement _links;
		private readonly ToolbarSearchField _search;
		private readonly AidEntryTable _table;
		private readonly Label _message;
		private readonly Action<WindowKey> _navigate;
		private readonly Action<string> _queryChanged;
		private RegistryTreeNode _node;

		public string Query
		{
			get { return _search.value ?? string.Empty; }
		}

		public VisualElement Table
		{
			get { return _table.Element; }
		}

		public AidCategoryDetails(VisualElement parent, string query, Action<EntryRow> rowSelected,
			Action<WindowKey> navigate, Action<string> queryChanged, Action<string> status,
			Action<EntryRow, DropdownMenu> populateRowMenu)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_navigate = navigate ?? throw new ArgumentNullException(nameof(navigate));
			_queryChanged = queryChanged ?? throw new ArgumentNullException(nameof(queryChanged));
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(parent);
			_root = parent.Q<VisualElement>(BlockName);
			_title = _root.Q<Label>(TitleName);
			_deleted = _root.Q<VisualElement>(DeletedName);
			_kind = _root.Q<Label>(KindName);
			_namespace = _root.Q<Label>(NamespaceName);
			_state = _root.Q<Label>(StateName);
			_oldNames = _root.Q<Label>(OldNamesName);
			_id = _root.Q<Label>(IDName);
			_registry = _root.Q<Label>(RegistryName);
			_links = _root.Q<VisualElement>(LinksName);
			_search = _root.Q<ToolbarSearchField>(SearchName);
			_message = _root.Q<Label>(MessageName);
			_table = new AidEntryTable(_root.Q<MultiColumnListView>(EntriesName), rowSelected, status,
				populateRowMenu);
			_root.Q<Image>(DeletedIconName).image = AidIcons.Deleted;
			_search.SetValueWithoutNotify(query ?? string.Empty);
			_search.RegisterValueChangedCallback(OnQueryChanged);
			SetVisible(false);
		}

		public void SetVisible(bool isVisible)
		{
			_root.EnableInClassList(HiddenModifier, !isVisible);
		}

		public void Show(RegistryTreeNode node, RegistryWindowModel model)
		{
			_node = node ?? throw new ArgumentNullException(nameof(node));
			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			_title.text = node.Label;
			_deleted.EnableInClassList(DeletedHiddenModifier, !node.IsDeleted);
			_kind.text = KindText(node);
			_namespace.text = node.Namespace.Length > 0 ? node.Namespace : NoNamespace;
			CategoryTombstoneModel tombstone = node.CategoryTombstone;
			_state.text = tombstone != null ? WindowTexts.CategoryTombstoneState(tombstone) : string.Empty;
			_state.parent.EnableInClassList(RowHiddenModifier, tombstone == null);
			_oldNames.text = string.Join(", ", node.OldClassNames);
			_oldNames.parent.EnableInClassList(RowHiddenModifier, node.OldClassNames.Count == 0);
			_id.text = InspectorTexts.FormatID(node.CategoryID);
			_registry.text = WindowTexts.RegistryLabel(node.Registry);
			_registry.tooltip = node.Registry.AssetPath;
			ShowLinks(node, model);
			ApplyFilter();
		}

		public bool IsRowVisible(WindowKey rowKey)
		{
			if (rowKey == null)
			{
				throw new ArgumentNullException(nameof(rowKey));
			}

			string query = Query.Trim();
			if (_node == null || query.Length == 0)
			{
				return true;
			}

			bool isID = EntryRowFilter.TryParseID(query, out ulong id);
			foreach (EntryRow row in _node.Rows)
			{
				if (row.Key.Equals(rowKey))
				{
					return EntryRowFilter.Matches(row, query, isID, id);
				}
			}

			return true;
		}

		public void ClearQuery()
		{
			_search.SetValueWithoutNotify(string.Empty);
			ApplyFilter();
			_queryChanged(string.Empty);
		}

		public bool SelectRow(WindowKey rowKey)
		{
			return _table.Select(rowKey);
		}

		private static string KindText(RegistryTreeNode node)
		{
			if (node.Key.Kind == WindowKeyKind.CategoryTombstone)
			{
				return WindowTexts.ContributionKindText(ContributionKind.None);
			}

			string text = WindowTexts.ContributionKindText(node.ContributionKind);
			if (node.BaseCategoryName.Length > 0)
			{
				text += " of " + node.BaseCategoryName;
			}

			return node.IsDeleted ? text + ", deleted" : text;
		}

		private void ShowLinks(RegistryTreeNode node, RegistryWindowModel model)
		{
			_links.Clear();
			RegistryTreeNode baseCategory = model.FindBaseCategory(node);
			if (baseCategory != null)
			{
				AddLink("Base category: " + baseCategory.Label + " in " + baseCategory.Registry.FileName,
					baseCategory.Key);
			}

			IReadOnlyList<RegistryTreeNode> extensions = model.GetExtensions(node);
			if (extensions.Count == 0)
			{
				return;
			}

			var heading = new Label("Extensions in other registries");
			heading.AddToClassList(LinksHeadingClass);
			_links.Add(heading);
			foreach (RegistryTreeNode extension in extensions)
			{
				string suffix = extension.IsDeleted ? " (deleted)" : string.Empty;
				AddLink(extension.ClassName + " in " + extension.Registry.FileName + suffix, extension.Key);
			}
		}

		private void AddLink(string text, WindowKey key)
		{
			var link = new Button(() => _navigate(key)) { text = text, tooltip = "Select it in the tree." };
			link.AddToClassList(LinkClass);
			_links.Add(link);
		}

		private void ApplyFilter()
		{
			if (_node == null)
			{
				return;
			}

			string query = Query.Trim();
			IReadOnlyList<EntryRow> rows = EntryRowFilter.Apply(_node.Rows, query);
			_table.SetRows(rows);
			string message = string.Empty;
			if (_node.Rows.Count == 0)
			{
				message = _node.IsDeleted
					? "No deleted entries in this category."
					: "No entries in this category yet. Use Add entry in the toolbar to add one.";
			}
			else if (rows.Count == 0)
			{
				message = "No entries match \"" + query + "\".";
			}

			_message.text = message;
			_message.EnableInClassList(MessageHiddenModifier, message.Length == 0);
			_table.Element.EnableInClassList(AidEntryTable.HiddenModifier, rows.Count == 0);
		}

		private void OnQueryChanged(ChangeEvent<string> changeEvent)
		{
			ApplyFilter();
			_queryChanged(Query);
		}
	}
}
