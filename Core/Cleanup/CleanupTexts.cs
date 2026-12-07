using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class CleanupTexts
	{
		public const string DeletedPartialExtensionOutcome = "The extension is removed from the registry. A partial "
			+ "extension owns no class name, so nothing is reserved.";
		public const string StoppedGroup = "Its code is not regenerated because its group has errors, so the name "
			+ "would stay in code. Fix the errors first.";

		public static string ObsoleteAlias(string className, string obsoleteAlias, EntryModel entry)
		{
			var format = "Obsolete alias {0}.{1} of {0}.{2} (ID {3})";
			return Format(format, className, obsoleteAlias, entry.Alias, entry.ID);
		}

		public static string ObsoleteAliasOutcome(string className, EntryModel entry)
		{
			return Format("Becomes a reserved alias of {0}.{1}.", className, entry.Alias);
		}

		public static string ObsoleteClass(ObsoleteClassModel obsoleteClass, CategoryModel category)
		{
			return Format("Obsolete class {0} of {1}", Qualified(obsoleteClass.Namespace, obsoleteClass.ClassName),
				Qualified(category.Namespace, category.ClassName));
		}

		public static string ObsoleteClassOutcome(CategoryModel category)
		{
			return Format("Becomes a reserved class name of {0}.", Qualified(category.Namespace, category.ClassName));
		}

		public static string DeletedConstant(string className, EntryTombstoneModel tombstone)
		{
			string name = className.Length > 0 ? className + "." + tombstone.Alias : tombstone.Alias;
			var format = "Obsolete constant {0} of a deleted entry (ID {1})";
			return Format(format, name, tombstone.ID);
		}

		public static string DeletedConstantOutcome(bool isInDeletedPartial)
		{
			var text = "Is removed from generated code; the alias stays reserved.";
			return isInDeletedPartial
				? text + " The deleted extension is removed with its last obsolete constant."
				: text;
		}

		public static string DeletedCategoryClass(CategoryTombstoneModel tombstone)
		{
			var format = "Obsolete class {0} of a deleted category (ID {1})";
			return Format(format, Qualified(tombstone.Namespace, tombstone.ClassName), tombstone.ID);
		}

		public static string DeletedCategoryClassOutcome(int constantCount)
		{
			return "Is removed from generated code" + WithConstants(constantCount) + "; the class name stays reserved.";
		}

		public static string DeletedExtension(CategoryModel extension)
		{
			return Format("Deleted extension {0} of category {1}", Qualified(extension.Namespace, extension.ClassName),
				extension.ID);
		}

		public static string DeletedExtensionOutcome(int constantCount)
		{
			return "The extension is removed from the registry" + WithConstants(constantCount)
				+ "; its class name becomes reserved.";
		}

		public static string DeletedPartialExtension(CategoryModel extension)
		{
			var format = "Deleted partial extension {0} of category {1}";
			return Format(format, Qualified(extension.Namespace, extension.ClassName), extension.ID);
		}

		public static string References(IReadOnlyList<CleanupReference> references)
		{
			CleanupReference first = references[0];
			string places = WindowTexts.Count(references.Count, "place", "places");
			var format = "Code still uses it in {0}, first {1}: {2}.";
			return Format(format, places, first.Location, first.Text);
		}

		public static string UnreadableFiles(IReadOnlyList<string> paths)
		{
			string files = WindowTexts.Count(paths.Count, "file", "files");
			var format = "{0} could not be read and may use it, first {1}.";
			return Format(format, files, paths[0]);
		}

		public static string Dependency(string registryPath, string className)
		{
			var format = "Deleted or live extension {0} in {1} still derives from this class or is a part of it. "
				+ "Clean up that extension first.";
			return Format(format, className, registryPath);
		}

		public static string CarriedConstant(string className)
		{
			var format = "Is removed with class {0}, which is checked. Uncheck {0} to keep this constant or to "
				+ "remove it on its own.";
			return Format(format, className);
		}

		public static string CarriedConstantTooltip(string className)
		{
			return Format("Goes with class {0}. Uncheck {0} first to change this.", className);
		}

		public static string KeptConstant(CleanupItem constant)
		{
			var format = "Its obsolete constant {0}.{1} stays, and a constant cannot stay without its class.";
			return Format(format, constant.ClassName, constant.Name);
		}

		public static string NewErrors(IEnumerable<OperationError> errors)
		{
			return "Removing it would add errors: " + string.Join(" ", errors.Select(e => e.ToString()));
		}

		private static string WithConstants(int constantCount)
		{
			return constantCount > 0
				? " with its " + WindowTexts.Count(constantCount, "obsolete constant", "obsolete constants")
				: string.Empty;
		}

		private static string Qualified(string namespaceName, string className)
		{
			return OperationTexts.QualifiedClass(namespaceName, className);
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}
	}
}
