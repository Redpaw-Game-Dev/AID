using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class IDGenerator
	{
		public const int MaxAttempts = 64;

		private readonly IRandomByteSource _source;
		private readonly byte[] _buffer = new byte[sizeof(ulong)];

		public IDGenerator(IRandomByteSource source)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public static HashSet<ulong> CollectUsedIDs(IEnumerable<RegistryModel> registries)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			var usedIDs = new HashSet<ulong>();
			foreach (RegistryModel registry in registries)
			{
				if (registry == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(registries));
				}

				AddUsedIDs(registry, usedIDs);
			}

			return usedIDs;
		}

		public ulong Generate(IEnumerable<RegistryModel> registries)
		{
			return GenerateInto(CollectUsedIDs(registries));
		}

		public ulong GenerateInto(ISet<ulong> usedIDs)
		{
			if (usedIDs == null)
			{
				throw new ArgumentNullException(nameof(usedIDs));
			}

			for (int attempt = 0; attempt < MaxAttempts; attempt++)
			{
				ulong id = NextRandomValue();
				if (id != 0 && usedIDs.Add(id))
				{
					return id;
				}
			}

			var message = "The random byte source produced no unused non-zero ID.";
			throw new InvalidOperationException(message);
		}

		private static void AddUsedIDs(RegistryModel registry, HashSet<ulong> usedIDs)
		{
			foreach (CategoryModel category in registry.Categories)
			{
				usedIDs.Add(category.ID);
				foreach (EntryModel entry in category.Entries)
				{
					usedIDs.Add(entry.ID);
				}
			}

			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				usedIDs.Add(tombstone.ID);
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				usedIDs.Add(tombstone.ID);
			}
		}

		private ulong NextRandomValue()
		{
			_source.Fill(_buffer);
			ulong value = 0;
			for (int i = 0; i < _buffer.Length; i++)
			{
				value |= (ulong)_buffer[i] << (8 * i);
			}

			return value;
		}
	}
}
