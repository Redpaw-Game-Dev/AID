using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RuntimeEntryData
	{
		public ulong ID { get; }
		public string Alias { get; }
		public ulong CategoryID { get; }
		public string ClassName { get; }
		public IReadOnlyList<string> ObsoleteAliases { get; }

		public RuntimeEntryData(ulong id, string alias, ulong categoryID, string className,
			IEnumerable<string> obsoleteAliases)
		{
			ID = id;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			CategoryID = categoryID;
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			ObsoleteAliases = ModelCollections.Copy(obsoleteAliases, nameof(obsoleteAliases));
		}
	}
}
