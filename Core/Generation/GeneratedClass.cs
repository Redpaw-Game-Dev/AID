using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GeneratedClass
	{
		private const string FileSuffix = ".g.cs";

		private readonly HashSet<string> _baseConstantNames;

		public Guid RegistryGuid { get; }
		public ulong CategoryID { get; }
		public GeneratedClassKind Kind { get; }
		public string Namespace { get; }
		public string ClassName { get; }
		public string BaseClassName { get; }
		public IReadOnlyList<EntryModel> Entries { get; }
		public IReadOnlyList<EntryTombstoneModel> DeletedEntries { get; }
		public IReadOnlyList<ObsoleteClassModel> ObsoleteClasses { get; }
		public IReadOnlyList<ObsoleteClassModel> ObsoleteParts { get; }
		public IReadOnlyList<EntryTombstoneModel> DeletedPartialEntries { get; }

		public bool IsDerived
		{
			get
			{
				return Kind == GeneratedClassKind.DerivedExtension
					|| Kind == GeneratedClassKind.DeletedDerivedExtension;
			}
		}

		public GeneratedClass(Guid registryGuid, ulong categoryID, GeneratedClassKind kind, string namespaceName,
			string className, string baseClassName, IEnumerable<EntryModel> entries,
			IEnumerable<EntryTombstoneModel> deletedEntries, IEnumerable<ObsoleteClassModel> obsoleteClasses,
			IEnumerable<ObsoleteClassModel> obsoleteParts, IEnumerable<string> baseConstantNames,
			IEnumerable<EntryTombstoneModel> deletedPartialEntries)
		{
			RegistryGuid = registryGuid;
			CategoryID = categoryID;
			Kind = kind;
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			ClassName = className ?? throw new ArgumentNullException(nameof(className));
			BaseClassName = baseClassName ?? throw new ArgumentNullException(nameof(baseClassName));
			Entries = ModelCollections.Copy(entries, nameof(entries));
			DeletedEntries = ModelCollections.Copy(deletedEntries, nameof(deletedEntries));
			ObsoleteClasses = ModelCollections.Copy(obsoleteClasses, nameof(obsoleteClasses));
			ObsoleteParts = ModelCollections.Copy(obsoleteParts, nameof(obsoleteParts));
			DeletedPartialEntries = ModelCollections.Copy(deletedPartialEntries, nameof(deletedPartialEntries));
			IReadOnlyList<string> names = ModelCollections.Copy(baseConstantNames, nameof(baseConstantNames));
			_baseConstantNames = new HashSet<string>(names, StringComparer.Ordinal);
		}

		public bool HidesBaseConstant(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return _baseConstantNames.Contains(name);
		}

		public string GetFileName(string registryFileName)
		{
			if (registryFileName == null)
			{
				throw new ArgumentNullException(nameof(registryFileName));
			}

			return registryFileName + "." + ClassName + FileSuffix;
		}
	}
}
