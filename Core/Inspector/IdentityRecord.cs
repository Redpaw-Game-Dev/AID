using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class IdentityRecord
	{
		public ulong ID { get; }
		public IdentityKind Kind { get; }
		public string Name { get; }
		public string Namespace { get; }
		public ulong CategoryID { get; }
		public string ContributingClass { get; }
		public string Label { get; }
		public string GroupLabel { get; }

		public bool IsDeleted
		{
			get { return Kind == IdentityKind.DeletedCategory || Kind == IdentityKind.DeletedEntry; }
		}

		public string FullName
		{
			get
			{
				if (Kind == IdentityKind.Entry)
				{
					return ContributingClass + "." + Name;
				}

				return Namespace.Length > 0 ? Namespace + "." + Name : Name;
			}
		}

		public IdentityRecord(ulong id, IdentityKind kind, string name, string namespaceName, ulong categoryID,
			string contributingClass, string label, string groupLabel)
		{
			ID = id;
			Kind = kind;
			Name = name ?? throw new ArgumentNullException(nameof(name));
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			CategoryID = categoryID;
			ContributingClass = contributingClass ?? throw new ArgumentNullException(nameof(contributingClass));
			Label = label ?? throw new ArgumentNullException(nameof(label));
			GroupLabel = groupLabel ?? throw new ArgumentNullException(nameof(groupLabel));
		}
	}
}
