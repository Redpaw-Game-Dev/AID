using System;

namespace LazyRedpaw.AID
{
	internal sealed class AidMetadataCategory
	{
		public ulong ID { get; }
		public string ClassName { get; }
		public string Namespace { get; }
		public AidRegistry Source { get; }

		public AidMetadataCategory(AidRegistryCategory category, AidRegistry source)
		{
			ID = category.ID;
			ClassName = category.ClassName ?? string.Empty;
			Namespace = category.Namespace ?? string.Empty;
			Source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public bool HasSameData(AidRegistryCategory category)
		{
			return string.Equals(ClassName, category.ClassName, StringComparison.Ordinal)
				&& string.Equals(Namespace, category.Namespace, StringComparison.Ordinal);
		}
	}
}
