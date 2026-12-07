using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupKeptItem
	{
		public CleanupItem Item { get; }
		public CleanupKeepReason Reason { get; }
		public string Message { get; }
		public IReadOnlyList<CleanupReference> References { get; }
		public IReadOnlyList<string> Files { get; }

		public CleanupKeptItem(CleanupItem item, CleanupKeepReason reason, string message,
			IEnumerable<CleanupReference> references, IEnumerable<string> files)
		{
			Item = item ?? throw new ArgumentNullException(nameof(item));
			Reason = reason;
			Message = message ?? throw new ArgumentNullException(nameof(message));
			References = ModelCollections.Copy(references, nameof(references));
			Files = ModelCollections.Copy(files, nameof(files));
		}

		public static CleanupKeptItem Because(CleanupItem item, CleanupKeepReason reason, string message)
		{
			return new CleanupKeptItem(item, reason, message, Array.Empty<CleanupReference>(), Array.Empty<string>());
		}
	}
}
