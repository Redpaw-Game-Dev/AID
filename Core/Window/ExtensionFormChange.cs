using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionFormChange
	{
		public string Namespace { get; }
		public string OldClassName { get; }
		public string NewClassName { get; }
		public string BaseClassName { get; }
		public string ExampleAlias { get; }
		public bool IsPartialBefore { get; }
		public bool HasGeneratedCode { get; }

		public bool KeepsObsoleteClass
		{
			get { return !IsPartialBefore && HasGeneratedCode; }
		}

		public string BaseQualifiedName
		{
			get { return OperationTexts.QualifiedClass(Namespace, BaseClassName); }
		}

		private ExtensionFormChange(string namespaceName, string oldClassName, string newClassName,
			string baseClassName, string exampleAlias, bool isPartialBefore, bool hasGeneratedCode)
		{
			Namespace = namespaceName;
			OldClassName = oldClassName;
			NewClassName = newClassName;
			BaseClassName = baseClassName;
			ExampleAlias = exampleAlias;
			IsPartialBefore = isPartialBefore;
			HasGeneratedCode = hasGeneratedCode;
		}

		public static ExtensionFormChange Find(IReadOnlyList<RegistryModel> registries, RegistryModel registry,
			ulong categoryID, string className, bool hasGeneratedCode)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			CategoryModel extension = registry.Categories.FirstOrDefault(c => c.ID == categoryID && c.IsExtension
				&& !c.IsDeleted);
			ExtensionBase extensionBase = ExtensionBase.Find(registries, categoryID);
			if (extension == null || extensionBase == null || className.Length == 0)
			{
				return null;
			}

			bool isPartialBefore = extensionBase.IsPartial(extension.ClassName);
			if (isPartialBefore == extensionBase.IsPartial(className))
			{
				return null;
			}

			string exampleAlias = extension.Entries.Count > 0 ? extension.Entries[0].Alias : string.Empty;
			return new ExtensionFormChange(extensionBase.Namespace, extension.ClassName, className,
				extensionBase.ClassName, exampleAlias, isPartialBefore, hasGeneratedCode);
		}

		public string Reference(string className)
		{
			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			return ExampleAlias.Length > 0 ? className + "." + ExampleAlias : className + ".X";
		}
	}
}
