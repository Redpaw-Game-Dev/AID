using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupItem
	{
		public CleanupKey Key { get; }
		public string ClassName { get; }
		public IReadOnlyList<ulong> CarriedEntryIDs { get; }
		public IReadOnlyList<string> CarriedConstants { get; }
		public string Description { get; }
		public string Outcome { get; }

		public CleanupItemKind Kind
		{
			get { return Key.Kind; }
		}

		public string RegistryPath
		{
			get { return Key.RegistryPath; }
		}

		public ulong CategoryID
		{
			get { return Key.CategoryID; }
		}

		public ulong EntryID
		{
			get { return Key.EntryID; }
		}

		public string Namespace
		{
			get { return Key.Namespace; }
		}

		public string Name
		{
			get { return Key.Name; }
		}

		public string FullName
		{
			get { return NamespaceDeclaration.Combine(Key.Namespace, Key.Name); }
		}

		public bool IsConstant
		{
			get { return Kind == CleanupItemKind.ObsoleteAlias || Kind == CleanupItemKind.DeletedConstant; }
		}

		public bool IsClass
		{
			get
			{
				return Kind == CleanupItemKind.ObsoleteClass || Kind == CleanupItemKind.DeletedCategoryClass
					|| Kind == CleanupItemKind.DeletedExtensionClass;
			}
		}

		public CleanupItem(CleanupKey key, string className, IEnumerable<ulong> carriedEntryIDs,
			IEnumerable<string> carriedConstants, string description, string outcome)
		{
			if (carriedEntryIDs == null)
			{
				throw new ArgumentNullException(nameof(carriedEntryIDs));
			}

			Key = key ?? throw new ArgumentNullException(nameof(key));
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			CarriedEntryIDs = new List<ulong>(carriedEntryIDs);
			CarriedConstants = ModelCollections.Copy(carriedConstants, nameof(carriedConstants));
			Description = description ?? throw new ArgumentNullException(nameof(description));
			Outcome = outcome ?? throw new ArgumentNullException(nameof(outcome));
		}

		public bool Carries(CleanupItem item)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			return IsClass && item.Kind == CleanupItemKind.DeletedConstant && item.CategoryID == CategoryID
				&& string.Equals(item.RegistryPath, RegistryPath, StringComparison.Ordinal)
				&& CarriedEntryIDs.Contains(item.EntryID);
		}
	}
}
