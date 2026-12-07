using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class RegistryValidator
	{
		public static IReadOnlyList<Diagnostic> Validate(IReadOnlyList<RegistryModel> registries)
		{
			var context = new ValidationContext(registries);
			ValidateIdentities(context);
			ValidateSettings(context);
			IDValidator.Validate(context);
			CategoryValidator.Validate(context);
			TombstoneValidator.Validate(context);
			ClassNameValidator.Validate(context);
			AliasValidator.Validate(context);
			return context.Diagnostics;
		}

		private static void ValidateIdentities(ValidationContext context)
		{
			IReadOnlyList<RegistryModel> registries = context.Registries;
			for (int i = 0; i < registries.Count; i++)
			{
				RegistryModel registry = registries[i];
				if (registry.DataGuid == Guid.Empty)
				{
					context.Report(DiagnosticSeverity.Error, DiagnosticCode.EmptyRegistryGuid, registry, 0, 0,
						"The registry has no identity GUID.");
					continue;
				}

				for (int j = 0; j < registries.Count; j++)
				{
					if (j != i && registries[j].DataGuid == registry.DataGuid)
					{
						var format = "Another registry has the same identity GUID {0}. One of them is a copy and "
							+ "needs a new identity.";
						context.Report(DiagnosticSeverity.Error, DiagnosticCode.DuplicateRegistryGuid, registry, 0, 0,
							format, registry.DataGuid);
						break;
					}
				}
			}
		}

		private static void ValidateSettings(ValidationContext context)
		{
			foreach (RegistryModel registry in context.Registries)
			{
				string namespaceName = registry.Settings.Namespace;
				if (namespaceName.Length > 0 && !IdentifierRules.IsValidNamespace(namespaceName))
				{
					var format = "The registry namespace '{0}' is not a valid C# namespace.";
					context.Report(DiagnosticSeverity.Error, DiagnosticCode.InvalidNamespace, registry, 0, 0, format,
						namespaceName);
				}
			}
		}
	}
}
