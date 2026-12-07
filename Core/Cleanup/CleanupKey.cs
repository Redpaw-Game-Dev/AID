using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupKey : IEquatable<CleanupKey>
	{
		public CleanupItemKind Kind { get; }
		public string RegistryPath { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }
		public string Namespace { get; }
		public string Name { get; }

		public CleanupKey(CleanupItemKind kind, string registryPath, ulong categoryID, ulong entryID,
			string namespaceName, string name)
		{
			Kind = kind;
			RegistryPath = registryPath ?? throw new ArgumentNullException(nameof(registryPath));
			CategoryID = categoryID;
			EntryID = entryID;
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			Name = name ?? throw new ArgumentNullException(nameof(name));
		}

		public bool Equals(CleanupKey other)
		{
			return other != null && Kind == other.Kind && CategoryID == other.CategoryID && EntryID == other.EntryID
				&& string.Equals(RegistryPath, other.RegistryPath, StringComparison.Ordinal)
				&& string.Equals(Namespace, other.Namespace, StringComparison.Ordinal)
				&& string.Equals(Name, other.Name, StringComparison.Ordinal);
		}

		public override bool Equals(object obj)
		{
			return Equals(obj as CleanupKey);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				int hash = (int)Kind;
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(RegistryPath);
				hash = hash * 31 + CategoryID.GetHashCode();
				hash = hash * 31 + EntryID.GetHashCode();
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(Namespace);
				return hash * 31 + StringComparer.Ordinal.GetHashCode(Name);
			}
		}

		public override string ToString()
		{
			return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}", Kind, RegistryPath,
				CategoryID, EntryID, Namespace, Name);
		}
	}
}
