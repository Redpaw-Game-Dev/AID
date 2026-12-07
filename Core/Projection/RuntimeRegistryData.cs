using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RuntimeRegistryData
	{
		public Guid DataGuid { get; }
		public IReadOnlyList<RuntimeEntryData> Entries { get; }
		public IReadOnlyList<RuntimeCategoryData> Categories { get; }

		public RuntimeRegistryData(Guid dataGuid, IEnumerable<RuntimeEntryData> entries,
			IEnumerable<RuntimeCategoryData> categories)
		{
			DataGuid = dataGuid;
			Entries = ModelCollections.Copy(entries, nameof(entries));
			Categories = ModelCollections.Copy(categories, nameof(categories));
		}
	}
}
