using System;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataConflict
	{
		public ulong ID { get; }
		public bool IsError { get; }
		public AidRegistry ExistingSource { get; }
		public string ExistingData { get; }
		public AidRegistry NewSource { get; }
		public string NewData { get; }

		public AidMetadataConflict(ulong id, bool isError, AidRegistry existingSource, string existingData,
			AidRegistry newSource, string newData)
		{
			ID = id;
			IsError = isError;
			ExistingSource = existingSource ?? throw new ArgumentNullException(nameof(existingSource));
			ExistingData = existingData ?? throw new ArgumentNullException(nameof(existingData));
			NewSource = newSource ?? throw new ArgumentNullException(nameof(newSource));
			NewData = newData ?? throw new ArgumentNullException(nameof(newData));
		}
	}
}
