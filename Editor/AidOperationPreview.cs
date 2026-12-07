using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOperationPreview
	{
		private readonly Dictionary<string, string> _contentHashes;

		public string Label { get; }
		public RegistryOperationResult Operation { get; }
		public bool IsAcceptanceRequired { get; }

		public AidOperationPreview(string label, RegistryOperationResult operation, bool isAcceptanceRequired,
			AidRegistrySnapshot snapshot)
		{
			Label = label ?? throw new ArgumentNullException(nameof(label));
			Operation = operation ?? throw new ArgumentNullException(nameof(operation));
			if (operation.IsRefused)
			{
				throw new ArgumentException("A preview needs an operation that was not refused.", nameof(operation));
			}

			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			IsAcceptanceRequired = isAcceptanceRequired;
			_contentHashes = snapshot.Records.ToDictionary(r => r.AssetPath, r => r.ContentHash, StringComparer.Ordinal);
		}

		public bool IsBuiltFrom(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			return snapshot.Records.Count == _contentHashes.Count && snapshot.Records.All(HasSameContent);
		}

		private bool HasSameContent(AidRegistryRecord record)
		{
			return _contentHashes.TryGetValue(record.AssetPath, out string hash)
				&& string.Equals(hash, record.ContentHash, StringComparison.Ordinal);
		}
	}
}
