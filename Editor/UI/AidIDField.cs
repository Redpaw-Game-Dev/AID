using System;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidIDField : BaseField<ulong>
	{
		public const string BlockClass = "aid-id-field";
		public const string InputName = "aid-id-field__input";
		public const string IconName = "aid-id-field__icon";
		public const string TextName = "aid-id-field__text";
		public const string IconHiddenModifier = "aid-id-field__icon--hidden";
		public const string VariablesClass = "aid-variables";

		private const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-id-field.uxml";

		private readonly AidFieldScopeResolution _resolution;
		private readonly AidPropertyWriter _writer;
		private readonly VisualElement _input;
		private readonly Image _icon;
		private readonly Label _text;
		private IdentityIndex _describedIndex;
		private ulong _describedValue;
		private ValueDescription _description;

		public AidIDField(string label, AidFieldScopeResolution resolution, AidPropertyWriter writer)
			: base(label, CreateInput())
		{
			_resolution = resolution ?? throw new ArgumentNullException(nameof(resolution));
			_writer = writer;
			AddToClassList(BlockClass);
			AddToClassList(alignedFieldUssClassName);
			AddToClassList(BasePopupField<string, string>.ussClassName);
			_input = this.Q<VisualElement>(InputName);
			_icon = _input.Q<Image>(IconName);
			_text = _input.Q<Label>(TextName);
			SetEnabled(resolution.IsValid && writer != null);
			_input.RegisterCallback<PointerDownEvent>(OnPointerDown);
			RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit);
			RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
			RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
			Refresh();
		}

		public override void SetValueWithoutNotify(ulong newValue)
		{
			base.SetValueWithoutNotify(newValue);
			Refresh();
		}

		protected override void UpdateMixedValueContent()
		{
			Refresh();
		}

		private static VisualElement CreateInput()
		{
			var input = new VisualElement { name = InputName };
			input.AddToClassList(VariablesClass);
			input.AddToClassList(InputName);
			input.AddToClassList(BasePopupField<string, string>.inputUssClassName);
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(input);
			return input;
		}

		private void Refresh()
		{
			if (_text == null)
			{
				return;
			}

			if (showMixedValue)
			{
				_text.text = mixedValueString;
				_input.tooltip = AidFieldPresentation.MixedValueTooltip;
				ShowIcon(null);
				return;
			}

			IdentityIndex index = AidIdentityIndexCache.Current;
			if (_description == null || _describedIndex != index || _describedValue != value)
			{
				_description = AidFieldPresentation.Describe(_resolution, index, _writer != null, value);
				_describedIndex = index;
				_describedValue = value;
			}

			_text.text = _description.Text;
			_input.tooltip = _description.Tooltip;
			ShowIcon(AidFieldPresentation.GetIcon(_description));
		}

		private void ShowIcon(Texture icon)
		{
			_icon.image = icon;
			_icon.EnableInClassList(IconHiddenModifier, icon == null);
		}

		private void OnPointerDown(PointerDownEvent pointerDownEvent)
		{
			if (pointerDownEvent.button != 0)
			{
				return;
			}

			OpenPicker();
			pointerDownEvent.StopPropagation();
		}

		private void OnNavigationSubmit(NavigationSubmitEvent submitEvent)
		{
			OpenPicker();
			submitEvent.StopPropagation();
		}

		private void OpenPicker()
		{
			if (!enabledInHierarchy || !_resolution.IsValid || _writer == null)
			{
				return;
			}

			Rect screenRect = GUIUtility.GUIToScreenRect(_input.worldBound);
			AidPickerWindow.Show(screenRect, _resolution.Scope, !showMixedValue, value, Pick);
		}

		private void Pick(ulong id)
		{
			_writer.Write(id);
		}

		private void OnAttachToPanel(AttachToPanelEvent attachEvent)
		{
			AidIdentityIndexCache.Changed += OnIndexChanged;
			Refresh();
		}

		private void OnDetachFromPanel(DetachFromPanelEvent detachEvent)
		{
			AidIdentityIndexCache.Changed -= OnIndexChanged;
		}

		private void OnIndexChanged()
		{
			Refresh();
		}
	}
}
