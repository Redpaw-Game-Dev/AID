using System.Globalization;
using Microsoft.CodeAnalysis;

namespace LazyRedpaw.AID.Analyzers
{
	internal static class AidDiagnostics
	{
		public const string ForeignConstantID = "AID001";
		public const string NumberLiteralID = "AID002";

		private const string Category = "AID";
		private const string ForeignConstantTitle = "AID constant does not fit the value";
		private const string NumberLiteralTitle = "ID written as a number literal";
		private const string NumberLiteralFormat = "The number `{0}` is used as an AID value. Use a generated constant "
			+ "such as `Items.Sword`; IDs are issued by AID.";

		public static readonly DiagnosticDescriptor ForeignConstant = new(ForeignConstantID, ForeignConstantTitle,
			"{0}", Category, DiagnosticSeverity.Warning, true);

		public static readonly DiagnosticDescriptor NumberLiteral = new(NumberLiteralID, NumberLiteralTitle,
			NumberLiteralFormat, Category, DiagnosticSeverity.Warning, true);

		public static string ForeignCategory(string constant, string category, string expectedCategory)
		{
			var format = "`{0}` belongs to category `{1}`, not `{2}`.";
			return Format(format, constant, category, expectedCategory);
		}

		public static string CategoryIDInsteadOfEntry(string constant, string category)
		{
			var format = "`{0}` is the ID of category `{1}`, not an entry.";
			return Format(format, constant, category);
		}

		public static string EntryInsteadOfCategoryID(string constant, string category)
		{
			var format = "`{0}` is an entry of `{1}`, not a category ID.";
			return Format(format, constant, category);
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}
	}
}
