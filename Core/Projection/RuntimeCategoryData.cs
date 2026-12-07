using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RuntimeCategoryData
	{
		public ulong ID { get; }
		public string ClassName { get; }
		public string Namespace { get; }

		public RuntimeCategoryData(ulong id, string className, string namespaceName)
		{
			ID = id;
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
		}
	}
}
