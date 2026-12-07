using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class EntryRowFilter
	{
		public static IReadOnlyList<EntryRow> Apply(IReadOnlyList<EntryRow> rows, string query)
		{
			if (rows == null)
			{
				throw new ArgumentNullException(nameof(rows));
			}

			if (query == null)
			{
				throw new ArgumentNullException(nameof(query));
			}

			string trimmed = query.Trim();
			if (trimmed.Length == 0)
			{
				return rows;
			}

			bool isID = TryParseID(trimmed, out ulong id);
			var result = new List<EntryRow>();
			foreach (EntryRow row in rows)
			{
				if (Matches(row, trimmed, isID, id))
				{
					result.Add(row);
				}
			}

			return result;
		}

		public static bool Matches(EntryRow row, string query, bool isID, ulong id)
		{
			if (row == null)
			{
				throw new ArgumentNullException(nameof(row));
			}

			if (query == null)
			{
				throw new ArgumentNullException(nameof(query));
			}

			if ((isID && row.ID == id) || Contains(row.Alias, query))
			{
				return true;
			}

			foreach (string oldName in row.OldNames)
			{
				if (Contains(oldName, query))
				{
					return true;
				}
			}

			foreach (string reservedName in row.ReservedNames)
			{
				if (Contains(reservedName, query))
				{
					return true;
				}
			}

			return false;
		}

		public static bool TryParseID(string query, out ulong id)
		{
			if (query == null)
			{
				throw new ArgumentNullException(nameof(query));
			}

			id = 0;
			if (query.Length == 0)
			{
				return false;
			}

			foreach (char c in query)
			{
				if (c < '0' || c > '9')
				{
					return false;
				}
			}

			return ulong.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out id);
		}

		private static bool Contains(string text, string query)
		{
			return text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}
}
