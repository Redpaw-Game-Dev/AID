using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class EntryRow
	{
		public WindowKey Key { get; }
		public string Alias { get; }
		public string AliasText { get; }
		public string IDText { get; }
		public IReadOnlyList<string> OldNames { get; }
		public IReadOnlyList<string> ReservedNames { get; }
		public string OldNamesText { get; }
		public bool IsDeleted { get; }
		public string StateText { get; }
		public string Tooltip { get; }
		public string QualifiedName { get; }

		public ulong ID
		{
			get { return Key.EntryID; }
		}

		public EntryRow(WindowKey key, string alias, IEnumerable<string> oldNames, IEnumerable<string> reservedNames,
			bool isDeleted, string tooltip, string qualifiedName)
		{
			Key = key ?? throw new ArgumentNullException(nameof(key));
			if (!key.IsRow)
			{
				throw new ArgumentException("An entry row needs an entry key.", nameof(key));
			}

			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			OldNames = ModelCollections.Copy(oldNames, nameof(oldNames));
			ReservedNames = ModelCollections.Copy(reservedNames, nameof(reservedNames));
			Tooltip = tooltip ?? throw new ArgumentNullException(nameof(tooltip));
			QualifiedName = qualifiedName ?? throw new ArgumentNullException(nameof(qualifiedName));
			IsDeleted = isDeleted;
			AliasText = alias.Length > 0 ? alias : WindowTexts.NoAlias;
			IDText = InspectorTexts.FormatID(key.EntryID);
			OldNamesText = string.Join(", ", OldNames.Concat(ReservedNames.Select(WindowTexts.ReservedName)));
			StateText = isDeleted ? WindowTexts.Deleted : string.Empty;
		}
	}
}
