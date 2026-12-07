using System;
using Microsoft.CodeAnalysis;

namespace LazyRedpaw.AID.Analyzers
{
	internal sealed class AidSymbols
	{
		private const string AidName = "LazyRedpaw.AID.Aid";
		private const string TypedAidName = "LazyRedpaw.AID.Aid`1";
		private const string CategoryName = "LazyRedpaw.AID.AidCategory";
		private const string CategoryIDAttributeName = "LazyRedpaw.AID.AidCategoryIDAttribute";
		private const string ValuePropertyName = "Value";
		private const string ObsoleteAttributeName = "ObsoleteAttribute";
		private const string SystemNamespace = "System";

		private readonly INamedTypeSymbol _aid;
		private readonly INamedTypeSymbol _typedAid;
		private readonly INamedTypeSymbol _category;
		private readonly INamedTypeSymbol _categoryIDAttribute;

		private AidSymbols(INamedTypeSymbol aid, INamedTypeSymbol typedAid, INamedTypeSymbol category,
			INamedTypeSymbol categoryIDAttribute)
		{
			_aid = aid;
			_typedAid = typedAid;
			_category = category;
			_categoryIDAttribute = categoryIDAttribute;
		}

		public static AidSymbols TryCreate(Compilation compilation)
		{
			if (compilation == null)
			{
				throw new ArgumentNullException(nameof(compilation));
			}

			INamedTypeSymbol aid = compilation.GetTypeByMetadataName(AidName);
			INamedTypeSymbol typedAid = compilation.GetTypeByMetadataName(TypedAidName);
			INamedTypeSymbol category = compilation.GetTypeByMetadataName(CategoryName);
			INamedTypeSymbol categoryIDAttribute = compilation.GetTypeByMetadataName(CategoryIDAttributeName);
			if (aid == null || typedAid == null || category == null || categoryIDAttribute == null)
			{
				return null;
			}

			return new AidSymbols(aid, typedAid, category, categoryIDAttribute);
		}

		public AidValueTarget GetTarget(ITypeSymbol wrapper)
		{
			if (!(wrapper is INamedTypeSymbol named))
			{
				return null;
			}

			INamedTypeSymbol definition = named.OriginalDefinition;
			if (IsSame(definition, _aid))
			{
				return AidValueTarget.AnyValue;
			}

			if (IsSame(definition, _category))
			{
				return AidValueTarget.CategoryValue;
			}

			if (!IsSame(definition, _typedAid) || named.TypeArguments.Length != 1)
			{
				return null;
			}

			if (!TryGetCategory(named.TypeArguments[0], out INamedTypeSymbol category, out ulong categoryID))
			{
				return AidValueTarget.AnyValue;
			}

			return AidValueTarget.EntryOf(category, categoryID);
		}

		public AidValueTarget GetValuePropertyTarget(IPropertySymbol property)
		{
			if (property == null || !string.Equals(property.Name, ValuePropertyName, StringComparison.Ordinal))
			{
				return null;
			}

			return GetTarget(property.ContainingType);
		}

		public bool TryGetCategory(ITypeSymbol type, out INamedTypeSymbol category, out ulong categoryID)
		{
			for (INamedTypeSymbol current = type as INamedTypeSymbol; current != null; current = current.BaseType)
			{
				foreach (AttributeData attribute in current.GetAttributes())
				{
					if (IsSame(attribute.AttributeClass, _categoryIDAttribute)
						&& attribute.ConstructorArguments.Length == 1
						&& attribute.ConstructorArguments[0].Value is ulong value)
					{
						category = current;
						categoryID = value;
						return true;
					}
				}
			}

			category = null;
			categoryID = 0;
			return false;
		}

		public static bool IsObsoleteError(ISymbol symbol)
		{
			foreach (AttributeData attribute in symbol.GetAttributes())
			{
				if (IsObsoleteAttribute(attribute.AttributeClass) && attribute.ConstructorArguments.Length == 2
					&& attribute.ConstructorArguments[1].Value is true)
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsObsoleteAttribute(INamedTypeSymbol type)
		{
			return type != null && string.Equals(type.Name, ObsoleteAttributeName, StringComparison.Ordinal)
				&& type.ContainingNamespace != null
				&& string.Equals(type.ContainingNamespace.ToDisplayString(), SystemNamespace, StringComparison.Ordinal);
		}

		private static bool IsSame(ISymbol left, ISymbol right)
		{
			return SymbolEqualityComparer.Default.Equals(left, right);
		}
	}
}
