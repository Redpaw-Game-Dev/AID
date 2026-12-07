using System;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidNameEdit
	{
		public string Title { get; }
		public string NameLabel { get; }
		public string Name { get; }
		public string Namespace { get; }
		public WindowKey TargetKey { get; }
		public bool IsCategory { get; }
		public Func<string, string, NameCheck> CheckName { get; }
		public Func<string, string, string> QualifyName { get; }
		public Func<string, string, bool, bool, AidOperationResult> Apply { get; }
		public Action<AidOperationResult, string, string, bool> Applied { get; }
		public Func<string> NamespaceText { get; private set; }
		public Func<string, string> DescribeForm { get; private set; }
		public Func<string> BaseCategoryText { get; private set; }
		public Action<Rect> PickBaseCategory { get; private set; }
		public Func<string, string> DescribeFormChange { get; private set; }

		public bool HasNamespace
		{
			get { return Namespace != null; }
		}

		public bool HasBaseCategory
		{
			get { return BaseCategoryText != null; }
		}

		public AidNameEdit(string title, string nameLabel, string name, string namespaceName, WindowKey targetKey,
			bool isCategory, Func<string, string, NameCheck> checkName, Func<string, string, string> qualifyName,
			Func<string, string, bool, bool, AidOperationResult> apply,
			Action<AidOperationResult, string, string, bool> applied)
		{
			Title = title ?? throw new ArgumentNullException(nameof(title));
			NameLabel = nameLabel ?? throw new ArgumentNullException(nameof(nameLabel));
			Name = name ?? throw new ArgumentNullException(nameof(name));
			TargetKey = targetKey ?? throw new ArgumentNullException(nameof(targetKey));
			CheckName = checkName ?? throw new ArgumentNullException(nameof(checkName));
			QualifyName = qualifyName ?? throw new ArgumentNullException(nameof(qualifyName));
			Apply = apply ?? throw new ArgumentNullException(nameof(apply));
			Applied = applied ?? throw new ArgumentNullException(nameof(applied));
			Namespace = namespaceName;
			IsCategory = isCategory;
		}

		public AidNameEdit WithExtension(Func<string> namespaceText, Func<string, string> describeForm)
		{
			NamespaceText = namespaceText ?? throw new ArgumentNullException(nameof(namespaceText));
			DescribeForm = describeForm ?? throw new ArgumentNullException(nameof(describeForm));
			return this;
		}

		public AidNameEdit WithFormChange(Func<string, string> describeFormChange)
		{
			DescribeFormChange = describeFormChange ?? throw new ArgumentNullException(nameof(describeFormChange));
			return this;
		}

		public AidNameEdit WithBaseCategory(Func<string> baseCategoryText, Action<Rect> pickBaseCategory)
		{
			BaseCategoryText = baseCategoryText ?? throw new ArgumentNullException(nameof(baseCategoryText));
			PickBaseCategory = pickBaseCategory ?? throw new ArgumentNullException(nameof(pickBaseCategory));
			return this;
		}
	}
}
