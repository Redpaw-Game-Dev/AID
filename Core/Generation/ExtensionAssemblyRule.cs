using System;

namespace LazyRedpaw.AID.Core
{
	internal static class ExtensionAssemblyRule
	{
		public static ExtensionAssemblyCheck Check(string className, string baseClassName, bool isPartial,
			GenerationRegistry registry, GenerationAssembly target, GenerationRegistry baseRegistry,
			GenerationAssembly baseTarget)
		{
			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (baseClassName == null)
			{
				throw new ArgumentNullException(nameof(baseClassName));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (baseRegistry == null)
			{
				throw new ArgumentNullException(nameof(baseRegistry));
			}

			if (!registry.Model.Settings.IsCodeGenerationEnabled)
			{
				return ExtensionAssemblyCheck.Allowed;
			}

			if (!baseRegistry.Model.Settings.IsCodeGenerationEnabled)
			{
				var format = "Extension {0} extends {1} of registry {2}, which has code generation turned off, so {1} "
					+ "is never generated. Turn code generation on in that registry or off in this one.";
				return ExtensionAssemblyCheck.Problem(GenerationDiagnosticCode.BaseCategoryNotGenerated, format,
					className, baseClassName, baseRegistry.Path);
			}

			if (target == null || baseTarget == null
				|| string.Equals(baseTarget.Name, target.Name, StringComparison.Ordinal))
			{
				return ExtensionAssemblyCheck.Allowed;
			}

			if (isPartial)
			{
				var format = "Extension {0} is a partial part of its base category, so it must be generated into the "
					+ "base category's assembly '{1}', not '{2}'. Give the extension its own class name to generate a "
					+ "derived class instead.";
				return ExtensionAssemblyCheck.Problem(GenerationDiagnosticCode.PartialExtensionInOtherAssembly, format,
					className, baseTarget.Name, target.Name);
			}

			if (target.HasReference(baseTarget.Name))
			{
				return ExtensionAssemblyCheck.Allowed;
			}

			string referenceFormat = "Extension {0} derives from {1} in assembly '{2}', but target assembly '{3}' does "
				+ "not reference it directly. Add the reference to the assembly definition of '{3}'.";
			if (baseTarget.IsPredefined && !target.IsPredefined)
			{
				referenceFormat += " An assembly definition cannot reference the predefined assembly '{2}': move the "
					+ "registry of {1} into an assembly definition, or generate this registry into '{2}'.";
			}

			return ExtensionAssemblyCheck.Problem(GenerationDiagnosticCode.MissingBaseAssemblyReference,
				referenceFormat, className, baseClassName, baseTarget.Name, target.Name);
		}
	}
}
