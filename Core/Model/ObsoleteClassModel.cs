using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ObsoleteClassModel
	{
		public string Namespace { get; }
		public string ClassName { get; }

		public ObsoleteClassModel(string namespaceName, string className)
		{
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
		}
	}
}
