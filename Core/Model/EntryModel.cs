using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class EntryModel
	{
		public ulong ID { get; }
		public string Alias { get; }
		public IReadOnlyList<string> ObsoleteAliases { get; }

		public EntryModel(ulong id, string alias, IEnumerable<string> obsoleteAliases)
		{
			ID = id;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			ObsoleteAliases = ModelCollections.Copy(obsoleteAliases, nameof(obsoleteAliases));
		}
	}
}
