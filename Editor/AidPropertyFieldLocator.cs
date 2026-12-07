using System;
using System.Reflection;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidPropertyFieldLocator
	{
		private const string ArraySegment = "Array";
		private const string ArrayDataPrefix = "data[";
		private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public
			| BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

		public static FieldInfo FindDrawnField(SerializedProperty property, out string drawnPath)
		{
			if (property == null)
			{
				throw new ArgumentNullException(nameof(property));
			}

			string path = property.propertyPath;
			drawnPath = path;
			UnityEngine.Object targetObject = property.serializedObject.targetObject;
			if (targetObject == null)
			{
				return null;
			}

			string[] segments = path.Split('.');
			Type type = targetObject.GetType();
			FieldInfo field = null;
			FieldInfo previous = null;
			for (int i = 0; i < segments.Length; i++)
			{
				if (segments[i] == ArraySegment && i + 1 < segments.Length
					&& segments[i + 1].StartsWith(ArrayDataPrefix, StringComparison.Ordinal))
				{
					type = AidFieldScopeResolver.GetElementType(type);
					i++;
					continue;
				}

				FieldInfo next = FindField(type, segments[i]);
				if (next == null)
				{
					return null;
				}

				previous = field;
				field = next;
				type = next.FieldType;
			}

			bool isWrapperValue = previous != null && segments.Length > 1
				&& segments[segments.Length - 1] == AidSerializedValue.WrapperFieldName
				&& AidFieldKinds.IsWrapper(field.DeclaringType);
			if (!isWrapperValue)
			{
				return field;
			}

			drawnPath = path.Substring(0, path.LastIndexOf('.'));
			return previous;
		}

		private static FieldInfo FindField(Type type, string name)
		{
			for (Type current = type; current != null; current = current.BaseType)
			{
				FieldInfo field = current.GetField(name, InstanceFields);
				if (field != null)
				{
					return field;
				}
			}

			return null;
		}
	}
}
