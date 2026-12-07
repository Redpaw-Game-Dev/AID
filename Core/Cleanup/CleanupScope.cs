using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupScope
	{
		public static readonly CleanupScope Project = new(CleanupScopeKind.Project, string.Empty, 0, 0);

		public CleanupScopeKind Kind { get; }
		public string RegistryPath { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }

		private CleanupScope(CleanupScopeKind kind, string registryPath, ulong categoryID, ulong entryID)
		{
			Kind = kind;
			RegistryPath = registryPath;
			CategoryID = categoryID;
			EntryID = entryID;
		}

		public static CleanupScope Registry(string registryPath)
		{
			return new CleanupScope(CleanupScopeKind.Registry, ValidatePath(registryPath), 0, 0);
		}

		public static CleanupScope Category(string registryPath, ulong categoryID)
		{
			return new CleanupScope(CleanupScopeKind.Category, ValidatePath(registryPath), categoryID, 0);
		}

		public static CleanupScope Entry(string registryPath, ulong entryID)
		{
			return new CleanupScope(CleanupScopeKind.Entry, ValidatePath(registryPath), 0, entryID);
		}

		public bool IncludesRegistry(string registryPath)
		{
			if (registryPath == null)
			{
				throw new ArgumentNullException(nameof(registryPath));
			}

			return Kind == CleanupScopeKind.Project
				|| string.Equals(RegistryPath, registryPath, StringComparison.Ordinal);
		}

		public bool Includes(CleanupItem item)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			if (!IncludesRegistry(item.RegistryPath))
			{
				return false;
			}

			switch (Kind)
			{
				case CleanupScopeKind.Category:
					return item.CategoryID == CategoryID;
				case CleanupScopeKind.Entry:
					return item.IsConstant && item.EntryID == EntryID;
				default:
					return true;
			}
		}

		private static string ValidatePath(string registryPath)
		{
			return registryPath ?? throw new ArgumentNullException(nameof(registryPath));
		}
	}
}
