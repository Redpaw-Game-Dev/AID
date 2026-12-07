using System;
using System.Reflection;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[InitializeOnLoad]
	internal static class AidShowInWindowMenu
	{
		public const string ItemText = "Show in AID window";

		private static readonly GUIContent ItemContent = new(ItemText);

		static AidShowInWindowMenu()
		{
			EditorApplication.contextualPropertyMenu += OnContextualPropertyMenu;
		}

		public static bool TryResolve(SerializedProperty property, IdentityIndex index, out ulong id,
			out bool canShow)
		{
			if (property == null)
			{
				throw new ArgumentNullException(nameof(property));
			}

			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			id = 0;
			canShow = false;
			FieldInfo field = AidPropertyFieldLocator.FindDrawnField(property, out string drawnPath);
			if (field == null)
			{
				return false;
			}

			PropertyAttribute attribute = (PropertyAttribute)field.GetCustomAttribute<AidAttribute>()
				?? field.GetCustomAttribute<AidCategoryFieldAttribute>();
			if (attribute == null && !AidFieldKinds.IsWrapper(AidFieldScopeResolver.GetElementType(field.FieldType)))
			{
				return false;
			}

			SerializedProperty drawn = property.serializedObject.FindProperty(drawnPath);
			if (drawn == null || drawn.isArray)
			{
				return false;
			}

			SerializedProperty value = AidSerializedValue.Find(drawn);
			AidFieldScopeResolution resolution = AidFieldScopeResolver.Resolve(field, attribute);
			if (!resolution.IsValid || value == null || value.hasMultipleDifferentValues)
			{
				return true;
			}

			id = value.ulongValue;
			canShow = id != 0 && index.TryGet(id, out IdentityRecord _);
			return true;
		}

		private static void OnContextualPropertyMenu(GenericMenu menu, SerializedProperty property)
		{
			if (!TryResolve(property, AidIdentityIndexCache.Current, out ulong id, out bool canShow))
			{
				return;
			}

			if (canShow)
			{
				menu.AddItem(ItemContent, false, () => AidWindow.ShowID(id));
			}
			else
			{
				menu.AddDisabledItem(ItemContent);
			}
		}
	}
}
