using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class WindowLocation
	{
		public WindowKey NodeKey { get; }
		public WindowKey RowKey { get; }
		public bool RequiresShowDeleted { get; }

		public WindowLocation(WindowKey nodeKey, WindowKey rowKey, bool requiresShowDeleted)
		{
			NodeKey = nodeKey ?? throw new ArgumentNullException(nameof(nodeKey));
			if (nodeKey.IsRow)
			{
				throw new ArgumentException("A location needs a node key.", nameof(nodeKey));
			}

			if (rowKey != null && !rowKey.IsRow)
			{
				throw new ArgumentException("A row key needs an entry key.", nameof(rowKey));
			}

			RowKey = rowKey;
			RequiresShowDeleted = requiresShowDeleted;
		}
	}
}
