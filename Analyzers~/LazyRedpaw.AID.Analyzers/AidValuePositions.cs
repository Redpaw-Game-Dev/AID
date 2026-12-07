using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace LazyRedpaw.AID.Analyzers
{
	internal static class AidValuePositions
	{
		public static AidValueTarget FromConversion(IConversionOperation conversion, AidSymbols symbols)
		{
			IMethodSymbol method = conversion.OperatorMethod;
			if (method == null || method.Parameters.Length != 1
				|| method.Parameters[0].Type.SpecialType != SpecialType.System_UInt64
				|| !SymbolEqualityComparer.Default.Equals(method.ReturnType, method.ContainingType)
				|| !IsCandidate(conversion.Operand))
			{
				return null;
			}

			return symbols.GetTarget(method.ContainingType);
		}

		public static AidValueTarget FromComparison(IBinaryOperation binary, AidSymbols symbols, out IOperation value)
		{
			value = null;
			bool isEquality = binary.OperatorKind == BinaryOperatorKind.Equals
				|| binary.OperatorKind == BinaryOperatorKind.NotEquals;
			if (!isEquality || binary.OperatorMethod != null)
			{
				return null;
			}

			AidValueTarget target = FromValueComparison(binary.LeftOperand, binary.RightOperand, symbols);
			if (target != null)
			{
				value = binary.RightOperand;
				return target;
			}

			target = FromValueComparison(binary.RightOperand, binary.LeftOperand, symbols);
			if (target != null)
			{
				value = binary.LeftOperand;
			}

			return target;
		}

		public static AidValueTarget FromCaseClause(ISingleValueCaseClauseOperation clause, AidSymbols symbols)
		{
			if (clause.Parent is ISwitchCaseOperation switchCase
				&& switchCase.Parent is ISwitchOperation switchOperation)
			{
				return FromValueProperty(switchOperation.Value, symbols);
			}

			return null;
		}

		public static AidValueTarget FromConstantPattern(IConstantPatternOperation pattern, AidSymbols symbols)
		{
			IOperation parent = pattern.Parent;
			while (parent is IBinaryPatternOperation || parent is INegatedPatternOperation)
			{
				parent = parent.Parent;
			}

			IOperation input = null;
			if (parent is IIsPatternOperation isPattern)
			{
				input = isPattern.Value;
			}
			else if (parent is ISwitchExpressionArmOperation arm
				&& arm.Parent is ISwitchExpressionOperation switchExpression)
			{
				input = switchExpression.Value;
			}
			else if (parent is IPatternCaseClauseOperation clause && clause.Parent is ISwitchCaseOperation switchCase
				&& switchCase.Parent is ISwitchOperation switchOperation)
			{
				input = switchOperation.Value;
			}

			return input != null ? FromValueProperty(input, symbols) : null;
		}

		public static bool IsCandidate(IOperation value)
		{
			IOperation operation = StripBuiltInConversions(value);
			return operation is ILiteralOperation || operation is IFieldReferenceOperation
				|| operation is IConditionalOperation;
		}

		public static IOperation StripBuiltInConversions(IOperation operation)
		{
			while (operation is IConversionOperation conversion && conversion.OperatorMethod == null)
			{
				operation = conversion.Operand;
			}

			return operation;
		}

		private static AidValueTarget FromValueComparison(IOperation property, IOperation value, AidSymbols symbols)
		{
			return IsCandidate(value) ? FromValueProperty(property, symbols) : null;
		}

		private static AidValueTarget FromValueProperty(IOperation operation, AidSymbols symbols)
		{
			if (StripBuiltInConversions(operation) is IPropertyReferenceOperation reference)
			{
				return symbols.GetValuePropertyTarget(reference.Property);
			}

			return null;
		}
	}
}
