using System;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidSerializedValue
	{
		public const string WrapperFieldName = "_value";

		public static SerializedProperty Find(SerializedProperty property)
		{
			if (property == null)
			{
				throw new ArgumentNullException(nameof(property));
			}

			if (IsULong(property))
			{
				return property;
			}

			SerializedProperty value = property.FindPropertyRelative(WrapperFieldName);
			return value != null && IsULong(value) ? value : null;
		}

		public static bool IsULong(SerializedProperty property)
		{
			if (property == null)
			{
				throw new ArgumentNullException(nameof(property));
			}

			return property.propertyType == SerializedPropertyType.Integer
				&& property.numericType == SerializedPropertyNumericType.UInt64;
		}
	}
}
