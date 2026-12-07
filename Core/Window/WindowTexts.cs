using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class WindowTexts
	{
		public const string Deleted = "Deleted";
		public const string NoAlias = "(no alias)";
		public const string ReadOnlySuffix = " (read-only)";
		public const string ReservedSuffix = " (reserved)";
		public const string DiagnosticWithoutRegistry = "This diagnostic belongs to no registry.";

		private const string ReservedNote = " Its ID stays reserved and is never issued again.";

		public static string Count(int count, string singular, string plural)
		{
			return count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? singular : plural);
		}

		public static string ReservedName(string name)
		{
			return name + ReservedSuffix;
		}

		public static string RegistryLabel(WindowRegistryInput registry)
		{
			return registry.IsReadOnly ? registry.FileName + ReadOnlySuffix : registry.FileName;
		}

		public static string ContributionLabel(string className, ContributionKind kind, string baseCategoryName,
			bool isBaseCategoryDeleted)
		{
			string baseText = isBaseCategoryDeleted ? "deleted " + baseCategoryName : baseCategoryName;
			switch (kind)
			{
				case ContributionKind.PartialExtension:
					return className + " (extends " + baseText + ", partial)";
				case ContributionKind.DerivedExtension:
					return className + " (extends " + baseText + ")";
				case ContributionKind.ExtensionWithoutBase:
					return className + " (base category not found)";
				default:
					return className;
			}
		}

		public static string ExtensionForm(ExtensionBase extensionBase, string className, string targetAssembly,
			bool isCodeGenerated)
		{
			if (extensionBase == null)
			{
				throw new ArgumentNullException(nameof(extensionBase));
			}

			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (targetAssembly == null)
			{
				throw new ArgumentNullException(nameof(targetAssembly));
			}

			if (className.Length == 0)
			{
				return string.Empty;
			}

			string form = extensionBase.IsPartial(className)
				? "Partial part of " + extensionBase.QualifiedName
				: "Derived class " + OperationTexts.QualifiedClass(extensionBase.Namespace, className) + " : "
					+ extensionBase.QualifiedName;
			if (!isCodeGenerated)
			{
				return form + ". No code is generated: code generation is off in this registry.";
			}

			return targetAssembly.Length > 0 ? form + " in " + targetAssembly : form;
		}

		public static string ExtensionNamespace(string namespaceName)
		{
			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			return namespaceName.Length > 0
				? "Namespace: " + namespaceName + ", the namespace of the base category."
				: "Namespace: the namespace of the base category.";
		}

		public static string CategoryTombstoneLabel(CategoryTombstoneModel tombstone)
		{
			return tombstone.ClassName.Length > 0
				? tombstone.ClassName
				: "Category " + InspectorTexts.FormatID(tombstone.ID);
		}

		public static string CategoryTombstoneState(CategoryTombstoneModel tombstone)
		{
			string text = tombstone.HasObsoleteClass
				? "Its obsolete class stays in generated code until cleanup."
				: "No obsolete class remains in generated code.";
			return tombstone.IsClassNameReserved
				? text + " The class name stays reserved."
				: text + " The class name is not reserved.";
		}

		public static string ContributionKindText(ContributionKind kind)
		{
			switch (kind)
			{
				case ContributionKind.BaseCategory:
					return "Base category";
				case ContributionKind.PartialExtension:
					return "Partial extension";
				case ContributionKind.DerivedExtension:
					return "Derived extension";
				case ContributionKind.ExtensionWithoutBase:
					return "Extension, base category not found";
				default:
					return "Deleted category";
			}
		}

		public static string EntryTooltip(string qualifiedName, ulong id)
		{
			return InspectorTexts.WithIDLine("Entry " + qualifiedName + ".", id);
		}

		public static string EntryTombstoneTooltip(EntryTombstoneModel tombstone,
			IReadOnlyCollection<string> shieldNames, bool isRegistryReadOnly)
		{
			if (shieldNames == null)
			{
				throw new ArgumentNullException(nameof(shieldNames));
			}

			string text = "Deleted entry." + ReservedNote;
			if (tombstone.IsAliasReserved)
			{
				text += " Its alias stays reserved.";
			}

			if (tombstone.HasObsoleteConstant)
			{
				text += " An obsolete constant remains in generated code.";
			}
			else if (shieldNames.Count == 0)
			{
				text += " No obsolete constant remains in generated code.";
			}

			if (shieldNames.Count > 0)
			{
				text += ShieldNote(string.Join(", ", shieldNames), isRegistryReadOnly);
			}

			return InspectorTexts.WithIDLine(text, tombstone.ID);
		}

		private static string ShieldNote(string names, bool isRegistryReadOnly)
		{
			return isRegistryReadOnly
				? " The registry is read-only and is not regenerated, so its generated code may lack the obsolete "
					+ "constant for " + names + " that keeps old code from reaching a constant of the base class."
				: " Generated code keeps an obsolete constant for " + names
					+ ", so that old code does not reach a constant of the base class.";
		}
	}
}
