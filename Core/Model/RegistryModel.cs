using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryModel
	{
		public Guid DataGuid { get; }
		public RegistrySettings Settings { get; }
		public IReadOnlyList<CategoryModel> Categories { get; }
		public IReadOnlyList<EntryTombstoneModel> EntryTombstones { get; }
		public IReadOnlyList<CategoryTombstoneModel> CategoryTombstones { get; }
		public IReadOnlyList<ReservedAliasModel> ReservedAliases { get; }
		public IReadOnlyList<ReservedClassNameModel> ReservedClassNames { get; }

		public RegistryModel(Guid dataGuid, RegistrySettings settings, IEnumerable<CategoryModel> categories,
			IEnumerable<EntryTombstoneModel> entryTombstones, IEnumerable<CategoryTombstoneModel> categoryTombstones,
			IEnumerable<ReservedAliasModel> reservedAliases, IEnumerable<ReservedClassNameModel> reservedClassNames)
		{
			DataGuid = dataGuid;
			Settings = settings ?? throw new ArgumentNullException(nameof(settings));
			Categories = ModelCollections.Copy(categories, nameof(categories));
			EntryTombstones = ModelCollections.Copy(entryTombstones, nameof(entryTombstones));
			CategoryTombstones = ModelCollections.Copy(categoryTombstones, nameof(categoryTombstones));
			ReservedAliases = ModelCollections.Copy(reservedAliases, nameof(reservedAliases));
			ReservedClassNames = ModelCollections.Copy(reservedClassNames, nameof(reservedClassNames));
		}
	}
}
