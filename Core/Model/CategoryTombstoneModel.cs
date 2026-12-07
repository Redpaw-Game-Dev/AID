using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CategoryTombstoneModel
	{
		public ulong ID { get; }
		public string ClassName { get; }
		public string Namespace { get; }
		public bool IsClassNameReserved { get; }
		public bool HasObsoleteClass { get; }

		public CategoryTombstoneModel(ulong id, string className, string namespaceName, bool isClassNameReserved,
			bool hasObsoleteClass)
		{
			ID = id;
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			IsClassNameReserved = isClassNameReserved;
			HasObsoleteClass = hasObsoleteClass;
		}
	}
}
