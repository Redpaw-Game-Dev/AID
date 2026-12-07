using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class EntryTombstoneModel
	{
		public ulong ID { get; }
		public ulong CategoryID { get; }
		public string Alias { get; }
		public bool IsAliasReserved { get; }
		public bool HasObsoleteConstant { get; }

		public EntryTombstoneModel(ulong id, ulong categoryID, string alias, bool isAliasReserved,
			bool hasObsoleteConstant)
		{
			ID = id;
			CategoryID = categoryID;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			IsAliasReserved = isAliasReserved;
			HasObsoleteConstant = hasObsoleteConstant;
		}
	}
}
