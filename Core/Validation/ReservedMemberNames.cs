using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class ReservedMemberNames
	{
		public const string CategoryID = "CategoryID";

		private static readonly HashSet<string> ObjectMemberNames = new(StringComparer.Ordinal)
		{
			"Equals", "GetHashCode", "ToString", "GetType", "ReferenceEquals", "MemberwiseClone", "Finalize"
		};

		public static bool Contains(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return string.Equals(name, CategoryID, StringComparison.OrdinalIgnoreCase)
				|| ObjectMemberNames.Contains(name);
		}
	}
}
