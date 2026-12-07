using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionBase
	{
		public RegistryModel Registry { get; }
		public ulong CategoryID { get; }
		public string ClassName { get; }
		public string Namespace { get; }
		public bool IsDeleted { get; }

		public string QualifiedName
		{
			get { return OperationTexts.QualifiedClass(Namespace, ClassName); }
		}

		private ExtensionBase(RegistryModel registry, ulong categoryID, string className, string namespaceName,
			bool isDeleted)
		{
			Registry = registry;
			CategoryID = categoryID;
			ClassName = className;
			Namespace = namespaceName;
			IsDeleted = isDeleted;
		}

		public static ExtensionBase Find(IEnumerable<RegistryModel> registries, ulong categoryID)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			ExtensionBase deleted = null;
			foreach (RegistryModel registry in registries)
			{
				foreach (CategoryModel category in registry.Categories)
				{
					if (!category.IsExtension && category.ID == categoryID)
					{
						return new ExtensionBase(registry, categoryID, category.ClassName, category.Namespace, false);
					}
				}

				foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
				{
					if (deleted == null && tombstone.ID == categoryID)
					{
						deleted = new ExtensionBase(registry, categoryID, tombstone.ClassName, tombstone.Namespace,
							true);
					}
				}
			}

			return deleted;
		}

		public bool IsPartial(string className)
		{
			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			return string.Equals(className, ClassName, StringComparison.Ordinal);
		}
	}
}
