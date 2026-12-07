using System;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidFieldKinds
	{
		public static bool IsWrapper(Type type)
		{
			if (type == null)
			{
				return false;
			}

			return type == typeof(Aid) || type == typeof(AidCategory)
				|| (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Aid<>));
		}
	}
}
