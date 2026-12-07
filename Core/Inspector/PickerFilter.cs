using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class PickerFilter
	{
		public static PickerView Apply(PickerContent content, string query)
		{
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}

			if (query == null)
			{
				throw new ArgumentNullException(nameof(query));
			}

			string trimmed = query.Trim();
			if (trimmed.Length == 0)
			{
				return new PickerView(content.Items, content.EmptyMessage);
			}

			bool isID = TryParseID(trimmed, out ulong id);
			var items = new List<PickerItem>();
			PickerItem pendingHeader = null;
			foreach (PickerItem item in content.Items)
			{
				if (!item.IsPickable)
				{
					pendingHeader = item;
					continue;
				}

				if (!Matches(item, trimmed, isID, id))
				{
					continue;
				}

				if (pendingHeader != null && string.Equals(pendingHeader.GroupLabel, item.GroupLabel,
					StringComparison.Ordinal))
				{
					items.Add(pendingHeader);
					pendingHeader = null;
				}

				items.Add(item);
			}

			string message = items.Count == 0 ? "No matches for \"" + trimmed + "\"." : content.EmptyMessage;
			return new PickerView(items, message);
		}

		private static bool Matches(PickerItem item, string query, bool isID, ulong id)
		{
			if ((isID && item.ID == id) || item.Label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}

			return item.Kind == PickerItemKind.Entry
				&& item.GroupLabel.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static bool TryParseID(string query, out ulong id)
		{
			foreach (char c in query)
			{
				if (c < '0' || c > '9')
				{
					id = 0;
					return false;
				}
			}

			return ulong.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out id);
		}
	}
}
