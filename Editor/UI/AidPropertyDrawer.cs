using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	[CustomPropertyDrawer(typeof(Aid<>))]
	[CustomPropertyDrawer(typeof(Aid))]
	[CustomPropertyDrawer(typeof(AidCategory))]
	[CustomPropertyDrawer(typeof(AidAttribute))]
	[CustomPropertyDrawer(typeof(AidCategoryFieldAttribute))]
	internal sealed class AidPropertyDrawer : PropertyDrawer
	{
		private const string MixedValueText = "—";
		private const float InvalidAlpha = 0.5f;

		private static readonly GUIContent MixedValueContent = new(MixedValueText,
			AidFieldPresentation.MixedValueTooltip);

		private readonly Dictionary<string, CachedDescription> _descriptions = new(StringComparer.Ordinal);
		private AidFieldScopeResolution _resolution;
		private IdentityIndex _descriptionIndex;

		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			SerializedProperty valueProperty = AidSerializedValue.Find(property);
			AidPropertyWriter writer = valueProperty != null ? new AidPropertyWriter(valueProperty) : null;
			var field = new AidIDField(preferredLabel, GetResolution(), writer);
			if (valueProperty != null)
			{
				field.BindProperty(valueProperty);
			}

			return field;
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			return EditorGUIUtility.singleLineHeight;
		}

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			SerializedProperty valueProperty = AidSerializedValue.Find(property);
			AidFieldScopeResolution resolution = GetResolution();
			label = EditorGUI.BeginProperty(position, label, property);
			Rect buttonRect = EditorGUI.PrefixLabel(position, label);
			bool isMixed = valueProperty != null && valueProperty.hasMultipleDifferentValues;
			GUIContent content = isMixed ? MixedValueContent : GetContent(property.propertyPath, valueProperty);
			bool wasMixed = EditorGUI.showMixedValue;
			EditorGUI.showMixedValue = isMixed;
			if (resolution.IsValid && valueProperty != null)
			{
				if (EditorGUI.DropdownButton(buttonRect, content, FocusType.Keyboard, EditorStyles.popup))
				{
					OpenPicker(buttonRect, resolution, valueProperty, isMixed);
				}
			}
			else
			{
				DrawInvalid(buttonRect, content);
			}

			EditorGUI.showMixedValue = wasMixed;
			EditorGUI.EndProperty();
		}

		private static void DrawInvalid(Rect buttonRect, GUIContent content)
		{
			Color color = GUI.color;
			GUI.color = new Color(color.r, color.g, color.b, color.a * InvalidAlpha);
			EditorGUI.DropdownButton(buttonRect, content, FocusType.Passive, EditorStyles.popup);
			GUI.color = color;
		}

		private static void OpenPicker(Rect buttonRect, AidFieldScopeResolution resolution,
			SerializedProperty valueProperty, bool isMixed)
		{
			if (!resolution.IsValid || valueProperty == null)
			{
				return;
			}

			var writer = new AidPropertyWriter(valueProperty);
			Rect screenRect = GUIUtility.GUIToScreenRect(buttonRect);
			AidPickerWindow.Show(screenRect, resolution.Scope, !isMixed, valueProperty.ulongValue,
				id => writer.Write(id));
		}

		private AidFieldScopeResolution GetResolution()
		{
			if (_resolution != null)
			{
				return _resolution;
			}

			if (fieldInfo == null)
			{
				var problem = "AID cannot find the field declaration of this property.";
				_resolution = AidFieldScopeResolution.Invalid(problem);
			}
			else
			{
				_resolution = AidFieldScopeResolver.Resolve(fieldInfo, attribute);
			}

			return _resolution;
		}

		private GUIContent GetContent(string propertyPath, SerializedProperty valueProperty)
		{
			IdentityIndex index = AidIdentityIndexCache.Current;
			if (_descriptionIndex != index)
			{
				_descriptions.Clear();
				_descriptionIndex = index;
			}

			bool hasValue = valueProperty != null;
			ulong value = hasValue ? valueProperty.ulongValue : 0;
			if (_descriptions.TryGetValue(propertyPath, out CachedDescription cached) && cached.Value == value)
			{
				return cached.Content;
			}

			ValueDescription description = AidFieldPresentation.Describe(GetResolution(), index, hasValue, value);
			var content = new GUIContent(description.Text, AidFieldPresentation.GetIcon(description),
				description.Tooltip);
			_descriptions[propertyPath] = new CachedDescription(value, content);
			return content;
		}

		private sealed class CachedDescription
		{
			public ulong Value { get; }
			public GUIContent Content { get; }

			public CachedDescription(ulong value, GUIContent content)
			{
				Value = value;
				Content = content;
			}
		}
	}
}
