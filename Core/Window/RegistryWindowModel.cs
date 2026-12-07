using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryWindowModel
	{
		public static readonly RegistryWindowModel Empty = Build(Array.Empty<WindowRegistryInput>(),
			IdentityIndex.Empty, false);

		private readonly IReadOnlyList<WindowRegistryInput> _registries;
		private readonly Dictionary<WindowKey, RegistryTreeNode> _nodes = new();
		private readonly Dictionary<WindowKey, RegistryTreeNode> _rowOwners = new();
		private readonly Dictionary<WindowKey, EntryRow> _rows = new();
		private readonly Dictionary<ulong, List<RegistryTreeNode>> _contributionsByCategory = new();

		public IReadOnlyList<RegistryTreeNode> Roots { get; }
		public bool IsShowingDeleted { get; }

		public IReadOnlyList<WindowRegistryInput> Registries
		{
			get { return _registries; }
		}

		private RegistryWindowModel(IReadOnlyList<WindowRegistryInput> registries,
			IReadOnlyList<RegistryTreeNode> roots, bool isShowingDeleted)
		{
			_registries = registries;
			Roots = roots;
			IsShowingDeleted = isShowingDeleted;
			foreach (RegistryTreeNode root in roots)
			{
				Index(root);
			}
		}

		public static RegistryWindowModel Build(IEnumerable<WindowRegistryInput> registries, IdentityIndex index,
			bool showDeleted)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			List<WindowRegistryInput> sorted = ModelCollections.Copy(registries, nameof(registries))
				.OrderBy(r => r.AssetPath, StringComparer.Ordinal)
				.ToList();
			var roots = new List<RegistryTreeNode>(sorted.Count);
			var context = new ValidationContext(sorted.Where(r => r.Model != null).Select(r => r.Model).ToList());
			foreach (WindowRegistryInput registry in sorted)
			{
				roots.Add(CreateRegistryNode(registry, index, context, showDeleted));
			}

			return new RegistryWindowModel(sorted, roots, showDeleted);
		}

		public bool TryGetNode(WindowKey key, out RegistryTreeNode node)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}

			return _nodes.TryGetValue(key, out node);
		}

		public bool TryGetRow(WindowKey key, out EntryRow row, out RegistryTreeNode owner)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}

			if (_rows.TryGetValue(key, out row))
			{
				owner = _rowOwners[key];
				return true;
			}

			owner = null;
			return false;
		}

		public RegistryTreeNode FindNearestNode(WindowKey key)
		{
			if (key == null)
			{
				throw new ArgumentNullException(nameof(key));
			}

			if (_nodes.TryGetValue(key, out RegistryTreeNode node) || _rowOwners.TryGetValue(key, out node))
			{
				return node;
			}

			if (key.IsRow)
			{
				if (_nodes.TryGetValue(WindowKey.Contribution(key.RegistryGuid, key.CategoryID), out node)
					|| _nodes.TryGetValue(WindowKey.CategoryTombstone(key.RegistryGuid, key.CategoryID), out node))
				{
					return node;
				}
			}

			return _nodes.TryGetValue(WindowKey.Registry(key.RegistryGuid), out node) ? node : null;
		}

		public WindowLocation FindByID(ulong id)
		{
			if (id == 0)
			{
				return null;
			}

			foreach (WindowRegistryInput registry in _registries)
			{
				WindowLocation location = FindInRegistry(registry, id);
				if (location != null)
				{
					return location;
				}
			}

			return null;
		}

		public WindowLocation Locate(string assetPath, ulong categoryID, ulong entryID)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			WindowRegistryInput registry = _registries.FirstOrDefault(r =>
				string.Equals(r.AssetPath, assetPath, StringComparison.Ordinal));
			if (registry == null)
			{
				return null;
			}

			RegistryModel model = registry.Model;
			if (model != null)
			{
				WindowLocation location = (entryID != 0 ? LocateEntry(registry, entryID) : null)
					?? (categoryID != 0 ? LocateCategory(registry, categoryID) : null);
				if (location != null)
				{
					return location;
				}
			}

			return new WindowLocation(WindowKey.Registry(registry.AssetGuid), null, false);
		}

		public IReadOnlyList<RegistryTreeNode> GetExtensions(RegistryTreeNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException(nameof(node));
			}

			bool isBase = node.ContributionKind == ContributionKind.BaseCategory
				|| node.Key.Kind == WindowKeyKind.CategoryTombstone;
			if (!isBase || !_contributionsByCategory.TryGetValue(node.CategoryID, out List<RegistryTreeNode> nodes))
			{
				return Array.Empty<RegistryTreeNode>();
			}

			return nodes.Where(n => n.Contribution.IsExtension && n != node).ToList();
		}

		public RegistryTreeNode FindBaseCategory(RegistryTreeNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException(nameof(node));
			}

			if (node.Contribution == null || !node.Contribution.IsExtension
				|| !_contributionsByCategory.TryGetValue(node.CategoryID, out List<RegistryTreeNode> nodes))
			{
				return null;
			}

			return nodes.FirstOrDefault(n => !n.Contribution.IsExtension);
		}

		private void Index(RegistryTreeNode node)
		{
			if (!_nodes.TryAdd(node.Key, node))
			{
				return;
			}

			if (node.Contribution != null)
			{
				if (!_contributionsByCategory.TryGetValue(node.CategoryID, out List<RegistryTreeNode> nodes))
				{
					nodes = new List<RegistryTreeNode>();
					_contributionsByCategory.Add(node.CategoryID, nodes);
				}

				nodes.Add(node);
			}

			foreach (EntryRow row in node.Rows)
			{
				if (_rows.TryAdd(row.Key, row))
				{
					_rowOwners.Add(row.Key, node);
				}
			}

			foreach (RegistryTreeNode child in node.Children)
			{
				Index(child);
			}
		}

		private static RegistryTreeNode CreateRegistryNode(WindowRegistryInput registry, IdentityIndex index,
			ValidationContext context, bool showDeleted)
		{
			var key = WindowKey.Registry(registry.AssetGuid);
			string label = WindowTexts.RegistryLabel(registry);
			RegistryModel model = registry.Model;
			if (model == null)
			{
				return new RegistryTreeNode(key, label, false, registry, null, null, ContributionKind.None,
					string.Empty, false, Array.Empty<RegistryTreeNode>(), Array.Empty<EntryRow>(),
					Array.Empty<string>());
			}

			var live = new List<RegistryTreeNode>();
			var deleted = new List<RegistryTreeNode>();
			var ownerIDs = new HashSet<ulong>();
			foreach (CategoryModel category in model.Categories)
			{
				ownerIDs.Add(category.ID);
				if (category.IsDeleted && !showDeleted)
				{
					continue;
				}

				RegistryTreeNode node = CreateContributionNode(registry, category, index, context, showDeleted);
				(category.IsDeleted ? deleted : live).Add(node);
			}

			foreach (CategoryTombstoneModel tombstone in model.CategoryTombstones)
			{
				ownerIDs.Add(tombstone.ID);
				if (showDeleted)
				{
					deleted.Add(CreateCategoryTombstoneNode(registry, tombstone));
				}
			}

			IEnumerable<EntryRow> rows = showDeleted
				? CreateTombstoneRows(registry, model.EntryTombstones.Where(t => !ownerIDs.Contains(t.CategoryID)),
					string.Empty, InheritedNameShields.None)
				: Array.Empty<EntryRow>();
			IEnumerable<RegistryTreeNode> children = SortByLabel(live).Concat(SortByLabel(deleted));
			return new RegistryTreeNode(key, label, false, registry, null, null, ContributionKind.None, string.Empty,
				false, children, rows, Array.Empty<string>());
		}

		private static RegistryTreeNode CreateContributionNode(WindowRegistryInput registry, CategoryModel category,
			IdentityIndex index, ValidationContext context, bool showDeleted)
		{
			ContributionKind kind = ContributionKind.BaseCategory;
			string baseName = string.Empty;
			bool isBaseDeleted = false;
			if (category.IsExtension)
			{
				kind = ResolveExtension(category, index, out baseName, out isBaseDeleted);
			}

			string label = WindowTexts.ContributionLabel(category.ClassName, kind, baseName, isBaseDeleted);
			var rows = new List<EntryRow>();
			var liveRows = new List<EntryRow>();
			foreach (EntryModel entry in category.Entries)
			{
				string qualifiedName = category.ClassName + "." + entry.Alias;
				liveRows.Add(new EntryRow(WindowKey.Entry(registry.AssetGuid, category.ID, entry.ID), entry.Alias,
					entry.ObsoleteAliases, ReservedAliasesOf(registry.Model, category.ID, entry.ID), false,
					WindowTexts.EntryTooltip(qualifiedName, entry.ID), qualifiedName));
			}

			rows.AddRange(SortRows(liveRows));
			if (showDeleted)
			{
				rows.AddRange(CreateTombstoneRows(registry,
					registry.Model.EntryTombstones.Where(t => t.CategoryID == category.ID), category.ClassName,
					InheritedNameShields.For(context, registry.Model, category)));
			}

			IEnumerable<string> oldClassNames = category.ObsoleteClasses
				.Select(o => OperationTexts.QualifiedClass(o.Namespace, o.ClassName))
				.Concat(ReservedClassNamesOf(registry.Model, category.ID));
			return new RegistryTreeNode(WindowKey.Contribution(registry.AssetGuid, category.ID), label,
				category.IsDeleted, registry, category, null, kind, baseName, isBaseDeleted,
				Array.Empty<RegistryTreeNode>(), rows, oldClassNames);
		}

		private static RegistryTreeNode CreateCategoryTombstoneNode(WindowRegistryInput registry,
			CategoryTombstoneModel tombstone)
		{
			IEnumerable<EntryRow> rows = CreateTombstoneRows(registry,
				registry.Model.EntryTombstones.Where(t => t.CategoryID == tombstone.ID), tombstone.ClassName,
				InheritedNameShields.None);
			return new RegistryTreeNode(WindowKey.CategoryTombstone(registry.AssetGuid, tombstone.ID),
				WindowTexts.CategoryTombstoneLabel(tombstone), true, registry, null, tombstone, ContributionKind.None,
				string.Empty, false, Array.Empty<RegistryTreeNode>(), rows,
				ReservedClassNamesOf(registry.Model, tombstone.ID));
		}

		private static ContributionKind ResolveExtension(CategoryModel extension, IdentityIndex index,
			out string baseName, out bool isBaseDeleted)
		{
			baseName = string.Empty;
			isBaseDeleted = false;
			if (!index.TryGet(extension.ID, out IdentityRecord record) || record.Name.Length == 0
				|| (record.Kind != IdentityKind.Category && record.Kind != IdentityKind.DeletedCategory))
			{
				return ContributionKind.ExtensionWithoutBase;
			}

			baseName = record.FullName;
			isBaseDeleted = record.Kind == IdentityKind.DeletedCategory;
			return string.Equals(extension.ClassName, record.Name, StringComparison.Ordinal)
				? ContributionKind.PartialExtension
				: ContributionKind.DerivedExtension;
		}

		private static IEnumerable<EntryRow> CreateTombstoneRows(WindowRegistryInput registry,
			IEnumerable<EntryTombstoneModel> tombstones, string className, InheritedNameShields shields)
		{
			var rows = new List<EntryRow>();
			foreach (EntryTombstoneModel tombstone in tombstones)
			{
				string qualifiedName = className.Length > 0 && tombstone.Alias.Length > 0
					? className + "." + tombstone.Alias
					: string.Empty;
				rows.Add(new EntryRow(WindowKey.EntryTombstone(registry.AssetGuid, tombstone.CategoryID, tombstone.ID),
					tombstone.Alias, Array.Empty<string>(),
					ReservedAliasesOf(registry.Model, tombstone.CategoryID, tombstone.ID), true,
					WindowTexts.EntryTombstoneTooltip(tombstone, ShieldNamesOf(shields, tombstone.ID),
						registry.IsReadOnly),
					qualifiedName));
			}

			return SortRows(rows);
		}

		private static IReadOnlyList<string> ShieldNamesOf(InheritedNameShields shields, ulong entryID)
		{
			return shields.DeletedEntries
				.Where(t => t.ID == entryID)
				.Select(t => t.Alias)
				.ToList();
		}

		private static IEnumerable<string> ReservedAliasesOf(RegistryModel model, ulong categoryID, ulong entryID)
		{
			return model.ReservedAliases
				.Where(r => r.CategoryID == categoryID && r.EntryID == entryID)
				.Select(r => r.Alias)
				.OrderBy(a => a, StringComparer.Ordinal)
				.ToList();
		}

		private static IEnumerable<string> ReservedClassNamesOf(RegistryModel model, ulong categoryID)
		{
			return model.ReservedClassNames
				.Where(r => r.CategoryID == categoryID)
				.Select(r => WindowTexts.ReservedName(OperationTexts.QualifiedClass(r.Namespace, r.ClassName)))
				.OrderBy(n => n, StringComparer.Ordinal)
				.ToList();
		}

		private static WindowLocation FindInRegistry(WindowRegistryInput registry, ulong id)
		{
			RegistryModel model = registry.Model;
			if (model == null)
			{
				return null;
			}

			foreach (CategoryModel category in model.Categories)
			{
				if (category.IsDeleted)
				{
					continue;
				}

				var nodeKey = WindowKey.Contribution(registry.AssetGuid, category.ID);
				if (!category.IsExtension && category.ID == id)
				{
					return new WindowLocation(nodeKey, null, false);
				}

				if (category.Entries.Any(e => e.ID == id))
				{
					return new WindowLocation(nodeKey, WindowKey.Entry(registry.AssetGuid, category.ID, id), false);
				}
			}

			return LocateTombstone(registry, id) ?? LocateCategoryTombstone(registry, id);
		}

		private static WindowLocation LocateEntry(WindowRegistryInput registry, ulong entryID)
		{
			foreach (CategoryModel category in registry.Model.Categories)
			{
				if (category.Entries.Any(e => e.ID == entryID))
				{
					return new WindowLocation(WindowKey.Contribution(registry.AssetGuid, category.ID),
						WindowKey.Entry(registry.AssetGuid, category.ID, entryID), category.IsDeleted);
				}
			}

			return LocateTombstone(registry, entryID);
		}

		private static WindowLocation LocateCategory(WindowRegistryInput registry, ulong categoryID)
		{
			CategoryModel category = registry.Model.Categories.FirstOrDefault(c => c.ID == categoryID);
			if (category != null)
			{
				return new WindowLocation(WindowKey.Contribution(registry.AssetGuid, categoryID), null,
					category.IsDeleted);
			}

			return LocateCategoryTombstone(registry, categoryID);
		}

		private static WindowLocation LocateTombstone(WindowRegistryInput registry, ulong entryID)
		{
			EntryTombstoneModel tombstone = registry.Model.EntryTombstones.FirstOrDefault(t => t.ID == entryID);
			if (tombstone == null)
			{
				return null;
			}

			return new WindowLocation(TombstoneOwnerKey(registry, tombstone.CategoryID),
				WindowKey.EntryTombstone(registry.AssetGuid, tombstone.CategoryID, entryID), true);
		}

		private static WindowLocation LocateCategoryTombstone(WindowRegistryInput registry, ulong categoryID)
		{
			return registry.Model.CategoryTombstones.Any(t => t.ID == categoryID)
				? new WindowLocation(WindowKey.CategoryTombstone(registry.AssetGuid, categoryID), null, true)
				: null;
		}

		private static WindowKey TombstoneOwnerKey(WindowRegistryInput registry, ulong categoryID)
		{
			RegistryModel model = registry.Model;
			if (model.Categories.Any(c => c.ID == categoryID))
			{
				return WindowKey.Contribution(registry.AssetGuid, categoryID);
			}

			return model.CategoryTombstones.Any(t => t.ID == categoryID)
				? WindowKey.CategoryTombstone(registry.AssetGuid, categoryID)
				: WindowKey.Registry(registry.AssetGuid);
		}

		private static IEnumerable<RegistryTreeNode> SortByLabel(List<RegistryTreeNode> nodes)
		{
			nodes.Sort((left, right) => PickerBuilder.CompareLabels(left.Label, left.CategoryID, right.Label,
				right.CategoryID));
			return nodes;
		}

		private static List<EntryRow> SortRows(List<EntryRow> rows)
		{
			rows.Sort((left, right) => PickerBuilder.CompareLabels(left.AliasText, left.ID, right.AliasText,
				right.ID));
			return rows;
		}
	}
}
