using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class PickerContent
	{
		public IReadOnlyList<PickerItem> Items { get; }
		public string EmptyMessage { get; }
		public string Note { get; }

		public PickerContent(IEnumerable<PickerItem> items, string emptyMessage, string note)
		{
			Items = ModelCollections.Copy(items, nameof(items));
			EmptyMessage = emptyMessage ?? throw new ArgumentNullException(nameof(emptyMessage));
			Note = note ?? throw new ArgumentNullException(nameof(note));
		}
	}
}
