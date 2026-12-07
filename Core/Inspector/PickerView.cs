using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class PickerView
	{
		public IReadOnlyList<PickerItem> Items { get; }
		public string Message { get; }

		public PickerView(IEnumerable<PickerItem> items, string message)
		{
			Items = ModelCollections.Copy(items, nameof(items));
			Message = message ?? throw new ArgumentNullException(nameof(message));
		}

		public int IndexOf(ulong id)
		{
			for (int i = 0; i < Items.Count; i++)
			{
				if (Items[i].IsPickable && Items[i].ID == id)
				{
					return i;
				}
			}

			return -1;
		}

		public int FirstPickableIndex()
		{
			return NextPickableIndex(-1, 1);
		}

		public int NextPickableIndex(int index, int direction)
		{
			if (direction != 1 && direction != -1)
			{
				throw new ArgumentOutOfRangeException(nameof(direction));
			}

			int start = index < 0 && direction < 0 ? Items.Count : index;
			for (int i = start + direction; i >= 0 && i < Items.Count; i += direction)
			{
				if (Items[i].IsPickable)
				{
					return i;
				}
			}

			return index >= 0 && index < Items.Count && Items[index].IsPickable ? index : -1;
		}
	}
}
