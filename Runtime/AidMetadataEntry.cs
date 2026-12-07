using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataEntry
	{
		public ulong ID { get; }
		public string Alias { get; }
		public ulong CategoryID { get; }
		public string ClassName { get; }
		public IReadOnlyList<string> ObsoleteAliases { get; }
		public string DisplayName { get; }
		public AidRegistry Source { get; }

		public AidMetadataEntry(AidRegistryEntry entry, AidRegistry source)
		{
			ID = entry.ID;
			Alias = entry.Alias ?? string.Empty;
			CategoryID = entry.CategoryID;
			ClassName = entry.ClassName ?? string.Empty;
			ObsoleteAliases = CopyAliases(entry.ObsoleteAliases);
			DisplayName = ClassName + "." + Alias;
			Source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public bool HasSameData(AidRegistryEntry entry)
		{
			return string.Equals(Alias, entry.Alias, StringComparison.Ordinal) && CategoryID == entry.CategoryID
				&& string.Equals(ClassName, entry.ClassName, StringComparison.Ordinal);
		}

		private static IReadOnlyList<string> CopyAliases(IReadOnlyList<string> aliases)
		{
			if (aliases == null || aliases.Count == 0)
			{
				return Array.Empty<string>();
			}

			var copy = new List<string>(aliases.Count);
			foreach (string alias in aliases)
			{
				if (alias != null)
				{
					copy.Add(alias);
				}
			}

			return copy.AsReadOnly();
		}
	}
}
