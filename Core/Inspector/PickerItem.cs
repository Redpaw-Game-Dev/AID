using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class PickerItem
	{
		public PickerItemKind Kind { get; }
		public ulong ID { get; }
		public string Label { get; }
		public string GroupLabel { get; }
		public string Tooltip { get; }

		public bool IsPickable
		{
			get { return Kind != PickerItemKind.Header; }
		}

		public PickerItem(PickerItemKind kind, ulong id, string label, string groupLabel, string tooltip)
		{
			Kind = kind;
			ID = id;
			Label = label ?? throw new ArgumentNullException(nameof(label));
			GroupLabel = groupLabel ?? throw new ArgumentNullException(nameof(groupLabel));
			Tooltip = tooltip ?? throw new ArgumentNullException(nameof(tooltip));
		}
	}
}
