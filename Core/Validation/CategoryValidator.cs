using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class CategoryValidator
	{
		public static void Validate(ValidationContext context)
		{
			foreach (RegistryModel registry in context.Registries)
			{
				var contributionKinds = new Dictionary<ulong, bool>();
				foreach (CategoryModel category in registry.Categories)
				{
					ValidateNamespace(context, registry, category);
					ValidateClassNames(context, registry, category);
					if (category.IsDeleted)
					{
						ValidateDeleted(context, registry, category);
					}

					if (category.IsExtension)
					{
						ValidateExtension(context, registry, category);
					}

					ValidateSingleContribution(context, registry, category, contributionKinds);
				}
			}
		}

		private static void ValidateNamespace(ValidationContext context, RegistryModel registry, CategoryModel category)
		{
			if (category.Namespace.Length == 0)
			{
				var format = "Category {0} has no namespace. Set an explicit namespace instead of the global one.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.MissingNamespace, registry, category.ID, 0,
					format, category.ClassName);
				return;
			}

			ValidateNamespaceSyntax(context, registry, category, category.Namespace);
		}

		private static void ValidateNamespaceSyntax(ValidationContext context, RegistryModel registry,
			CategoryModel category, string namespaceName)
		{
			if (!IdentifierRules.IsValidNamespace(namespaceName))
			{
				var format = "Namespace '{0}' of category {1} is not a valid C# namespace.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidNamespace, registry, category.ID, 0,
					format, namespaceName, category.ClassName);
			}
		}

		private static void ValidateClassNames(ValidationContext context, RegistryModel registry,
			CategoryModel category)
		{
			if (!context.IsPartialExtension(category))
			{
				ValidateClassName(context, registry, category, category.ClassName);
			}

			foreach (ObsoleteClassModel obsoleteClass in category.ObsoleteClasses)
			{
				ValidateNamespaceSyntax(context, registry, category, obsoleteClass.Namespace);
				ValidateClassName(context, registry, category, obsoleteClass.ClassName);
			}
		}

		private static void ValidateClassName(ValidationContext context, RegistryModel registry, CategoryModel category,
			string className)
		{
			NameRuleViolation violation = NameRules.CheckClassName(className);
			if (violation != null)
			{
				context.Report(DiagnosticSeverity.Error, violation.Code, registry, category.ID, 0, "{0}",
					violation.Message);
			}
		}

		private static void ValidateDeleted(ValidationContext context, RegistryModel registry, CategoryModel category)
		{
			if (!category.IsExtension)
			{
				var format = "Category {0} is marked as deleted, but only extensions are deleted this way. A base "
					+ "category is deleted through a category tombstone.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.DeletedBaseCategory, registry, category.ID, 0,
					format, category.ClassName);
				return;
			}

			if (category.Entries.Count > 0 || category.ObsoleteClasses.Count > 0)
			{
				var format = "Deleted extension {0} still has {1} entries and {2} obsolete classes. A deleted "
					+ "contribution keeps neither.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.DeletedContributionNotEmpty, registry,
					category.ID, 0, format, category.ClassName, category.Entries.Count, category.ObsoleteClasses.Count);
			}
		}

		private static void ValidateExtension(ValidationContext context, RegistryModel registry, CategoryModel category)
		{
			if (context.TryGetBaseCategory(category.ID, out CategoryModel baseCategory))
			{
				ValidateExtensionNamespace(context, registry, category, baseCategory.Namespace, baseCategory.ClassName);
				return;
			}

			bool isBaseDeleted = context.TryGetDeletedCategory(category.ID, out CategoryTombstoneModel tombstone);
			if (category.IsDeleted && isBaseDeleted && tombstone.HasObsoleteClass)
			{
				ValidateExtensionNamespace(context, registry, category, tombstone.Namespace, tombstone.ClassName);
				return;
			}

			string format;
			if (category.IsDeleted)
			{
				format = isBaseDeleted
					? "Deleted extension {0} is still generated, but its base category {1} was deleted and no longer "
						+ "has an obsolete class to generate against. Clean up the extension."
					: "Deleted extension {0} is still generated, but no registry defines its base category {1}. Clean "
						+ "up the extension.";
			}
			else
			{
				format = isBaseDeleted
					? "Extension {0} extends category {1}, which was deleted."
					: "Extension {0} extends category {1}, which no registry defines.";
			}

			context.Report(DiagnosticSeverity.Error, DiagnosticCode.BaseCategoryNotFound, registry, category.ID, 0,
				format, category.ClassName, category.ID);
		}

		private static void ValidateExtensionNamespace(ValidationContext context, RegistryModel registry,
			CategoryModel category, string baseNamespace, string baseClassName)
		{
			if (!string.Equals(category.Namespace, baseNamespace, StringComparison.Ordinal))
			{
				var format = "Extension {0} must use namespace '{1}' of its base category {2}.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.ExtensionNamespaceMismatch, registry,
					category.ID, 0, format, category.ClassName, baseNamespace, baseClassName);
			}
		}

		private static void ValidateSingleContribution(ValidationContext context, RegistryModel registry,
			CategoryModel category, Dictionary<ulong, bool> contributionKinds)
		{
			if (!contributionKinds.TryGetValue(category.ID, out bool isFirstExtension))
			{
				contributionKinds.Add(category.ID, category.IsExtension);
				return;
			}

			if (category.IsExtension || isFirstExtension)
			{
				var format = "The registry contributes to category {0} more than once.";
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.DuplicateCategoryContribution, registry,
					category.ID, 0, format, category.ID);
			}
		}
	}
}
