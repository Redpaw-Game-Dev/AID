using System;

namespace LazyRedpaw.AID
{
	[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
	public sealed class AidCategoryIDAttribute : Attribute
	{
		public ulong ID { get; }

		public AidCategoryIDAttribute(ulong id)
		{
			ID = id;
		}
	}
}
