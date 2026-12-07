using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class NameRules
	{
		public static NameRuleViolation CheckMemberName(string alias, ICollection<string> classNames)
		{
			if (alias == null)
			{
				throw new ArgumentNullException(nameof(alias));
			}

			if (classNames == null)
			{
				throw new ArgumentNullException(nameof(classNames));
			}

			if (!IdentifierRules.HasIdentifierSyntax(alias))
			{
				return Violation(DiagnosticCode.InvalidIdentifier, "Alias '{0}' is not a valid C# identifier.", alias);
			}

			if (IdentifierRules.IsKeyword(alias))
			{
				return Violation(DiagnosticCode.KeywordIdentifier, "Alias '{0}' is a C# keyword.", alias);
			}

			if (ReservedMemberNames.Contains(alias))
			{
				var format = "Alias '{0}' is reserved for a generated or inherited member.";
				return Violation(DiagnosticCode.ReservedMemberName, format, alias);
			}

			if (classNames.Contains(alias))
			{
				var format = "Alias '{0}' equals the name of a class it is generated into.";
				return Violation(DiagnosticCode.MemberNameEqualsClassName, format, alias);
			}

			return null;
		}

		public static NameRuleViolation CheckClassName(string className)
		{
			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (!IdentifierRules.HasIdentifierSyntax(className))
			{
				var format = "Class name '{0}' is not a valid C# identifier.";
				return Violation(DiagnosticCode.InvalidIdentifier, format, className);
			}

			if (IdentifierRules.IsKeyword(className))
			{
				return Violation(DiagnosticCode.KeywordIdentifier, "Class name '{0}' is a C# keyword.", className);
			}

			if (string.Equals(className, ReservedMemberNames.CategoryID, StringComparison.Ordinal))
			{
				var format = "Class name '{0}' equals the generated member {1}.";
				return Violation(DiagnosticCode.ReservedMemberName, format, className, ReservedMemberNames.CategoryID);
			}

			return null;
		}

		private static NameRuleViolation Violation(DiagnosticCode code, string format, params object[] args)
		{
			return new NameRuleViolation(code, string.Format(CultureInfo.InvariantCulture, format, args));
		}
	}
}
