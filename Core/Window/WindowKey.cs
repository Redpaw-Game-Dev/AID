using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class WindowKey : IEquatable<WindowKey>
	{
		private const uint FnvOffsetBasis = 2166136261;
		private const uint FnvPrime = 16777619;

		public string RegistryGuid { get; }
		public WindowKeyKind Kind { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }

		public bool IsRow
		{
			get { return Kind == WindowKeyKind.Entry || Kind == WindowKeyKind.EntryTombstone; }
		}

		public WindowKey(string registryGuid, WindowKeyKind kind, ulong categoryID, ulong entryID)
		{
			RegistryGuid = registryGuid ?? throw new ArgumentNullException(nameof(registryGuid));
			Kind = kind;
			CategoryID = categoryID;
			EntryID = entryID;
		}

		public static WindowKey Registry(string registryGuid)
		{
			return new WindowKey(registryGuid, WindowKeyKind.Registry, 0, 0);
		}

		public static WindowKey Contribution(string registryGuid, ulong categoryID)
		{
			return new WindowKey(registryGuid, WindowKeyKind.Contribution, categoryID, 0);
		}

		public static WindowKey CategoryTombstone(string registryGuid, ulong categoryID)
		{
			return new WindowKey(registryGuid, WindowKeyKind.CategoryTombstone, categoryID, 0);
		}

		public static WindowKey Entry(string registryGuid, ulong categoryID, ulong entryID)
		{
			return new WindowKey(registryGuid, WindowKeyKind.Entry, categoryID, entryID);
		}

		public static WindowKey EntryTombstone(string registryGuid, ulong categoryID, ulong entryID)
		{
			return new WindowKey(registryGuid, WindowKeyKind.EntryTombstone, categoryID, entryID);
		}

		public int GetStableHash()
		{
			uint hash = FnvOffsetBasis;
			foreach (char c in RegistryGuid)
			{
				hash = Mix(hash, c);
			}

			hash = Mix(hash, (uint)Kind);
			hash = Mix(hash, CategoryID);
			hash = Mix(hash, EntryID);
			return (int)hash;
		}

		public bool Equals(WindowKey other)
		{
			return other != null && Kind == other.Kind && CategoryID == other.CategoryID && EntryID == other.EntryID
				&& string.Equals(RegistryGuid, other.RegistryGuid, StringComparison.Ordinal);
		}

		public override bool Equals(object obj)
		{
			return Equals(obj as WindowKey);
		}

		public override int GetHashCode()
		{
			return GetStableHash();
		}

		private static uint Mix(uint hash, ulong value)
		{
			for (int i = 0; i < 8; i++)
			{
				hash = (hash ^ (uint)(value & 0xFF)) * FnvPrime;
				value >>= 8;
			}

			return hash;
		}
	}
}
