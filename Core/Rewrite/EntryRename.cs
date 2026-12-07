using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class EntryRename
	{
		public ulong EntryID { get; }
		public ulong CategoryID { get; }
		public string OldAlias { get; }
		public string NewAlias { get; }

		public EntryRename(ulong entryID, ulong categoryID, string oldAlias, string newAlias)
		{
			EntryID = entryID;
			CategoryID = categoryID;
			OldAlias = oldAlias ?? throw new ArgumentNullException(nameof(oldAlias));
			NewAlias = newAlias ?? throw new ArgumentNullException(nameof(newAlias));
		}
	}
}
