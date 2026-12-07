using System;
using LazyRedpaw.AID.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidInlineMessage
	{
		public const string BlockClass = "aid-inline-message";
		public const string HiddenModifier = "aid-inline-message--hidden";
		public const string IconClass = "aid-inline-message__icon";
		public const string TextClass = "aid-inline-message__text";
		public const string TextErrorModifier = "aid-inline-message__text--error";
		public const string TextReservedModifier = "aid-inline-message__text--reserved";
		public const string TextFormChangeModifier = "aid-inline-message__text--form-change";

		private readonly VisualElement _element;
		private readonly Image _icon;
		private readonly Label _text;

		public AidInlineMessage(VisualElement element)
		{
			_element = element ?? throw new ArgumentNullException(nameof(element));
			_element.AddToClassList(BlockClass);
			_icon = new Image();
			_icon.AddToClassList(IconClass);
			_text = new Label();
			_text.AddToClassList(TextClass);
			_element.Add(_icon);
			_element.Add(_text);
			Hide();
		}

		public void Show(NameCheck check)
		{
			if (check == null)
			{
				throw new ArgumentNullException(nameof(check));
			}

			switch (check.State)
			{
				case NameCheckState.Error:
					ShowError(check.Message);
					break;
				case NameCheckState.Warning:
					ShowWarning(check.Message);
					break;
				case NameCheckState.Reserved:
					Show(AidIcons.Reserved, check.Message, false, true, false);
					break;
				case NameCheckState.FormChange:
					Show(AidIcons.FormChange, check.Message, false, false, true);
					break;
				default:
					Hide();
					break;
			}
		}

		public void ShowError(string text)
		{
			Show(AidIcons.Error, text, true, false, false);
		}

		public void ShowWarning(string text)
		{
			Show(AidIcons.Warning, text, false, false, false);
		}

		public void Hide()
		{
			_text.text = string.Empty;
			_element.AddToClassList(HiddenModifier);
		}

		private void Show(Texture icon, string text, bool isError, bool isReserved, bool isFormChange)
		{
			_icon.image = icon;
			_text.text = text ?? string.Empty;
			_text.EnableInClassList(TextErrorModifier, isError);
			_text.EnableInClassList(TextReservedModifier, isReserved);
			_text.EnableInClassList(TextFormChangeModifier, isFormChange);
			_element.EnableInClassList(HiddenModifier, _text.text.Length == 0);
		}
	}
}
