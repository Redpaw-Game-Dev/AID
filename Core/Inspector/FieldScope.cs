using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class FieldScope
	{
		public static readonly FieldScope Any = new(FieldScopeKind.Any, 0);
		public static readonly FieldScope Categories = new(FieldScopeKind.Categories, 0);

		public FieldScopeKind Kind { get; }
		public ulong CategoryID { get; }

		private FieldScope(FieldScopeKind kind, ulong categoryID)
		{
			Kind = kind;
			CategoryID = categoryID;
		}

		public static FieldScope EntriesOf(ulong categoryID)
		{
			if (categoryID == 0)
			{
				throw new ArgumentException("A category ID is never 0.", nameof(categoryID));
			}

			return new FieldScope(FieldScopeKind.Entries, categoryID);
		}
	}
}
