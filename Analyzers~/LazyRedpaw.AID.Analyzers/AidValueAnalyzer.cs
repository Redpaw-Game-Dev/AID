using System;
using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace LazyRedpaw.AID.Analyzers
{
	[DiagnosticAnalyzer(LanguageNames.CSharp)]
	public sealed class AidValueAnalyzer : DiagnosticAnalyzer
	{
		private const string PackageAssemblyName = "LazyRedpaw.AID";
		private const string PackageAssemblyPrefix = "LazyRedpaw.AID.";

		private static readonly ImmutableArray<DiagnosticDescriptor> Descriptors =
			ImmutableArray.Create(AidDiagnostics.ForeignConstant, AidDiagnostics.NumberLiteral);

		public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
		{
			get { return Descriptors; }
		}

		public override void Initialize(AnalysisContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
			context.EnableConcurrentExecution();
			context.RegisterCompilationStartAction(StartCompilation);
		}

		private static void StartCompilation(CompilationStartAnalysisContext context)
		{
			if (IsPackageAssembly(context.Compilation.AssemblyName))
			{
				return;
			}

			AidSymbols symbols = AidSymbols.TryCreate(context.Compilation);
			if (symbols == null)
			{
				return;
			}

			context.RegisterOperationAction(c => AnalyzeConversion(c, symbols), OperationKind.Conversion);
			context.RegisterOperationAction(c => AnalyzeBinary(c, symbols), OperationKind.Binary);
			context.RegisterOperationAction(c => AnalyzeCaseClause(c, symbols), OperationKind.CaseClause);
			context.RegisterOperationAction(c => AnalyzeConstantPattern(c, symbols), OperationKind.ConstantPattern);
		}

		private static bool IsPackageAssembly(string assemblyName)
		{
			return assemblyName != null
				&& (string.Equals(assemblyName, PackageAssemblyName, StringComparison.Ordinal)
					|| assemblyName.StartsWith(PackageAssemblyPrefix, StringComparison.Ordinal));
		}

		private static void AnalyzeConversion(OperationAnalysisContext context, AidSymbols symbols)
		{
			var conversion = (IConversionOperation)context.Operation;
			AidValueTarget target = AidValuePositions.FromConversion(conversion, symbols);
			if (target != null)
			{
				Check(context, symbols, target, conversion.Operand);
			}
		}

		private static void AnalyzeBinary(OperationAnalysisContext context, AidSymbols symbols)
		{
			var binary = (IBinaryOperation)context.Operation;
			AidValueTarget target = AidValuePositions.FromComparison(binary, symbols, out IOperation value);
			if (target != null)
			{
				Check(context, symbols, target, value);
			}
		}

		private static void AnalyzeCaseClause(OperationAnalysisContext context, AidSymbols symbols)
		{
			if (!(context.Operation is ISingleValueCaseClauseOperation clause))
			{
				return;
			}

			AidValueTarget target = AidValuePositions.FromCaseClause(clause, symbols);
			if (target != null)
			{
				Check(context, symbols, target, clause.Value);
			}
		}

		private static void AnalyzeConstantPattern(OperationAnalysisContext context, AidSymbols symbols)
		{
			var pattern = (IConstantPatternOperation)context.Operation;
			AidValueTarget target = AidValuePositions.FromConstantPattern(pattern, symbols);
			if (target != null)
			{
				Check(context, symbols, target, pattern.Value);
			}
		}

		private static void Check(OperationAnalysisContext context, AidSymbols symbols, AidValueTarget target,
			IOperation value)
		{
			IOperation operation = AidValuePositions.StripBuiltInConversions(value);
			if (operation is IConditionalOperation conditional && conditional.WhenFalse != null)
			{
				Check(context, symbols, target, conditional.WhenTrue);
				Check(context, symbols, target, conditional.WhenFalse);
			}
			else if (operation is ILiteralOperation literal)
			{
				CheckLiteral(context, literal);
			}
			else if (operation is IFieldReferenceOperation reference)
			{
				CheckConstant(context, symbols, target, reference);
			}
		}

		private static void CheckLiteral(OperationAnalysisContext context, ILiteralOperation literal)
		{
			Optional<object> constant = literal.ConstantValue;
			if (!literal.Syntax.IsKind(SyntaxKind.NumericLiteralExpression) || !constant.HasValue
				|| constant.Value == null || IsZero(constant.Value))
			{
				return;
			}

			SyntaxNode syntax = literal.Syntax;
			context.ReportDiagnostic(Diagnostic.Create(AidDiagnostics.NumberLiteral, syntax.GetLocation(),
				syntax.ToString()));
		}

		private static void CheckConstant(OperationAnalysisContext context, AidSymbols symbols, AidValueTarget target,
			IFieldReferenceOperation reference)
		{
			if (!target.IsCategory && target.EntryCategory == null)
			{
				return;
			}

			IFieldSymbol field = reference.Field;
			if (!field.IsConst || field.Type.SpecialType != SpecialType.System_UInt64
				|| !(field.ConstantValue is ulong id)
				|| !symbols.TryGetCategory(field.ContainingType, out INamedTypeSymbol category, out ulong categoryID))
			{
				return;
			}

			string message = Describe(target, field, id, category, categoryID);
			if (message != null && !AidSymbols.IsObsoleteError(field))
			{
				context.ReportDiagnostic(Diagnostic.Create(AidDiagnostics.ForeignConstant,
					reference.Syntax.GetLocation(), message));
			}
		}

		private static string Describe(AidValueTarget target, IFieldSymbol field, ulong id, INamedTypeSymbol category,
			ulong categoryID)
		{
			string constant = field.ContainingType.Name + "." + field.Name;
			bool isCategoryID = id == categoryID;
			if (target.IsCategory)
			{
				return isCategoryID ? null : AidDiagnostics.EntryInsteadOfCategoryID(constant, category.Name);
			}

			if (isCategoryID)
			{
				return AidDiagnostics.CategoryIDInsteadOfEntry(constant, category.Name);
			}

			if (categoryID == target.EntryCategoryID)
			{
				return null;
			}

			INamedTypeSymbol expected = target.EntryCategory;
			bool isSameName = string.Equals(category.Name, expected.Name, StringComparison.Ordinal);
			return AidDiagnostics.ForeignCategory(constant, isSameName ? category.ToDisplayString() : category.Name,
				isSameName ? expected.ToDisplayString() : expected.Name);
		}

		private static bool IsZero(object value)
		{
			return Convert.ToDouble(value, CultureInfo.InvariantCulture) == 0d;
		}
	}
}
