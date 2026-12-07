using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryTreeNode
	{
		public WindowKey Key { get; }
		public string Label { get; }
		public bool IsDeleted { get; }
		public WindowRegistryInput Registry { get; }
		public CategoryModel Contribution { get; }
		public CategoryTombstoneModel CategoryTombstone { get; }
		public ContributionKind ContributionKind { get; }
		public string BaseCategoryName { get; }
		public bool IsBaseCategoryDeleted { get; }
		public IReadOnlyList<RegistryTreeNode> Children { get; }
		public IReadOnlyList<EntryRow> Rows { get; }
		public IReadOnlyList<string> OldClassNames { get; }

		public ulong CategoryID
		{
			get { return Key.CategoryID; }
		}

		public string ClassName
		{
			get
			{
				if (Contribution != null)
				{
					return Contribution.ClassName;
				}

				return CategoryTombstone != null ? CategoryTombstone.ClassName : string.Empty;
			}
		}

		public string Namespace
		{
			get
			{
				if (Contribution != null)
				{
					return Contribution.Namespace;
				}

				return CategoryTombstone != null ? CategoryTombstone.Namespace : string.Empty;
			}
		}

		public RegistryTreeNode(WindowKey key, string label, bool isDeleted, WindowRegistryInput registry,
			CategoryModel contribution, CategoryTombstoneModel categoryTombstone, ContributionKind contributionKind,
			string baseCategoryName, bool isBaseCategoryDeleted, IEnumerable<RegistryTreeNode> children,
			IEnumerable<EntryRow> rows, IEnumerable<string> oldClassNames)
		{
			Key = key ?? throw new ArgumentNullException(nameof(key));
			if (key.IsRow)
			{
				throw new ArgumentException("A tree node needs a node key.", nameof(key));
			}

			Label = label ?? throw new ArgumentNullException(nameof(label));
			Registry = registry ?? throw new ArgumentNullException(nameof(registry));
			BaseCategoryName = baseCategoryName ?? throw new ArgumentNullException(nameof(baseCategoryName));
			IsDeleted = isDeleted;
			Contribution = contribution;
			CategoryTombstone = categoryTombstone;
			ContributionKind = contributionKind;
			IsBaseCategoryDeleted = isBaseCategoryDeleted;
			Children = ModelCollections.Copy(children, nameof(children));
			Rows = ModelCollections.Copy(rows, nameof(rows));
			OldClassNames = ModelCollections.Copy(oldClassNames, nameof(oldClassNames));
		}
	}
}
