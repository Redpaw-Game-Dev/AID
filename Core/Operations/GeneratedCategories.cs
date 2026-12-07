using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GeneratedCategories
	{
		public static readonly GeneratedCategories None = new(Array.Empty<GeneratedFileHeader>());

		private readonly Dictionary<Guid, HashSet<ulong>> _categoryIDs = new();

		public GeneratedCategories(IEnumerable<GeneratedFileHeader> headers)
		{
			if (headers == null)
			{
				throw new ArgumentNullException(nameof(headers));
			}

			foreach (GeneratedFileHeader header in headers)
			{
				if (header == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(headers));
				}

				if (!header.IsAidFile)
				{
					continue;
				}

				foreach (Guid registryGuid in header.RegistryGuids)
				{
					if (!_categoryIDs.TryGetValue(registryGuid, out HashSet<ulong> categoryIDs))
					{
						categoryIDs = new HashSet<ulong>();
						_categoryIDs.Add(registryGuid, categoryIDs);
					}

					categoryIDs.UnionWith(header.CategoryIDs);
				}
			}
		}

		public bool Contains(Guid registryGuid, ulong categoryID)
		{
			return _categoryIDs.TryGetValue(registryGuid, out HashSet<ulong> categoryIDs)
				&& categoryIDs.Contains(categoryID);
		}
	}
}
