using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ReservedClassNameModel
	{
		public ulong CategoryID { get; }
		public string Namespace { get; }
		public string ClassName { get; }

		public ReservedClassNameModel(ulong categoryID, string namespaceName, string className)
		{
			CategoryID = categoryID;
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
		}
	}
}
