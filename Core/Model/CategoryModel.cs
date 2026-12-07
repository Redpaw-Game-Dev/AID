using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CategoryModel
	{
		public ulong ID { get; }
		public string ClassName { get; }
		public string Namespace { get; }
		public bool IsExtension { get; }
		public bool IsDeleted { get; }
		public IReadOnlyList<ObsoleteClassModel> ObsoleteClasses { get; }
		public IReadOnlyList<EntryModel> Entries { get; }

		public CategoryModel(ulong id, string className, string namespaceName, bool isExtension, bool isDeleted,
			IEnumerable<ObsoleteClassModel> obsoleteClasses, IEnumerable<EntryModel> entries)
		{
			ID = id;
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			IsExtension = isExtension;
			IsDeleted = isDeleted;
			ObsoleteClasses = ModelCollections.Copy(obsoleteClasses, nameof(obsoleteClasses));
			Entries = ModelCollections.Copy(entries, nameof(entries));
		}
	}
}
