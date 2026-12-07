using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ReservedAliasModel
	{
		public ulong CategoryID { get; }
		public ulong EntryID { get; }
		public string Alias { get; }

		public ReservedAliasModel(ulong categoryID, ulong entryID, string alias)
		{
			CategoryID = categoryID;
			EntryID = entryID;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
		}
	}
}
