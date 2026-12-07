using System;
using System.Collections.Generic;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidNameEditor
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-name-editor.uxml";
		public const string BlockName = "aid-name-editor";
		public const string HiddenModifier = "aid-name-editor--hidden";
		public const string TitleName = "aid-name-editor__title";
		public const string NamespaceName = "aid-name-editor__namespace";
		public const string NamespaceMessageName = "aid-name-editor__namespace-message";
		public const string NameName = "aid-name-editor__name";
		public const string NameMessageName = "aid-name-editor__name-message";
		public const string RefusalName = "aid-name-editor__refusal";
		public const string CancelName = "aid-name-editor__cancel";
		public const string ApplyName = "aid-name-editor__apply";
		public const string FieldHiddenModifier = "aid-name-editor__field--hidden";
		public const string BaseRowName = "aid-name-editor__base-row";
		public const string BaseRowHiddenModifier = "aid-name-editor__base-row--hidden";
		public const string BaseName = "aid-name-editor__base";
		public const string NamespaceTextName = "aid-name-editor__namespace-text";
		public const string NamespaceTextHiddenModifier = "aid-name-editor__namespace-text--hidden";
		public const string FormName = "aid-name-editor__form";
		public const string FormHiddenModifier = "aid-name-editor__form--hidden";

		private const string ApplyTooltip = "Apply the change. AID Undo can restore it. (Enter)";
		private const string UnchangedTooltip = "The name is unchanged. Enter closes the edit.";
		private const string BlockedTooltip = "Fix the problem shown above first.";
		private const string ReuseTooltip = "Apply the change. AID asks first, because another owner reserved the "
			+ "name. (Enter)";
		private const string FormChangeTooltip = "Apply the change. AID asks first, because the extension changes its "
			+ "form. (Enter)";
		private const string ReuseAndFormChangeTooltip = "Apply the change. AID asks first, because another owner "
			+ "reserved the name and the extension changes its form. (Enter)";

		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly TextField _namespace;
		private readonly TextField _name;
		private readonly VisualElement _baseRow;
		private readonly Button _base;
		private readonly Label _namespaceText;
		private readonly Label _form;
		private readonly AidInlineMessage _namespaceMessage;
		private readonly AidInlineMessage _nameMessage;
		private readonly AidInlineMessage _refusal;
		private readonly Button _apply;
		private readonly Action _closed;
		private AidNameEdit _edit;

		public bool IsEditing
		{
			get { return _edit != null; }
		}

		public WindowKey TargetKey
		{
			get { return _edit?.TargetKey; }
		}

		public AidNameEditor(VisualElement parent, Action closed)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_closed = closed ?? throw new ArgumentNullException(nameof(closed));
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(parent);
			_root = parent.Q<VisualElement>(BlockName);
			_title = _root.Q<Label>(TitleName);
			_namespace = _root.Q<TextField>(NamespaceName);
			_name = _root.Q<TextField>(NameName);
			_baseRow = _root.Q<VisualElement>(BaseRowName);
			_base = _root.Q<Button>(BaseName);
			_namespaceText = _root.Q<Label>(NamespaceTextName);
			_form = _root.Q<Label>(FormName);
			_namespaceMessage = new AidInlineMessage(_root.Q<VisualElement>(NamespaceMessageName));
			_nameMessage = new AidInlineMessage(_root.Q<VisualElement>(NameMessageName));
			_refusal = new AidInlineMessage(_root.Q<VisualElement>(RefusalName));
			_apply = _root.Q<Button>(ApplyName);
			_apply.clicked += Apply;
			_root.Q<Button>(CancelName).clicked += Close;
			_base.clicked += PickBaseCategory;
			_base.RegisterCallback<KeyDownEvent>(OnBaseKeyDown, TrickleDown.TrickleDown);
			RegisterField(_namespace);
			RegisterField(_name);
		}

		public void Begin(AidNameEdit edit)
		{
			_edit = edit ?? throw new ArgumentNullException(nameof(edit));
			_title.text = edit.Title;
			_name.label = edit.NameLabel;
			_name.SetValueWithoutNotify(edit.Name);
			_namespace.SetValueWithoutNotify(edit.Namespace ?? string.Empty);
			_namespace.EnableInClassList(FieldHiddenModifier, !edit.HasNamespace);
			_baseRow.EnableInClassList(BaseRowHiddenModifier, !edit.HasBaseCategory);
			_refusal.Hide();
			_root.RemoveFromClassList(HiddenModifier);
			UpdateChecks();
			_name.schedule.Execute(FocusName);
		}

		public bool IsShowing(AidNameEdit edit)
		{
			return edit != null && _edit == edit;
		}

		public void SetName(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			if (_edit == null)
			{
				return;
			}

			_name.SetValueWithoutNotify(name);
			_refusal.Hide();
			UpdateChecks();
			_name.schedule.Execute(FocusName);
		}

		public void FocusBaseCategory()
		{
			if (_edit != null && _edit.HasBaseCategory)
			{
				_base.schedule.Execute(() => _base.Focus());
			}
		}

		public void Cancel()
		{
			if (_edit == null)
			{
				return;
			}

			_edit = null;
			_name.Blur();
			_namespace.Blur();
			_base.Blur();
			_root.AddToClassList(HiddenModifier);
			_namespaceMessage.Hide();
			_nameMessage.Hide();
			_refusal.Hide();
			_namespaceText.AddToClassList(NamespaceTextHiddenModifier);
			_form.AddToClassList(FormHiddenModifier);
			_baseRow.AddToClassList(BaseRowHiddenModifier);
		}

		public void Recheck()
		{
			if (_edit != null)
			{
				UpdateChecks();
			}
		}

		public static string FormatRefusal(AidOperationResult result)
		{
			if (result == null)
			{
				throw new ArgumentNullException(nameof(result));
			}

			var builder = new StringBuilder(result.Message);
			IReadOnlyList<OperationError> errors = result.NewErrors;
			foreach (OperationError error in errors)
			{
				if (result.Message.IndexOf(error.Message, StringComparison.Ordinal) >= 0)
				{
					continue;
				}

				builder.Append("\n- ").Append(error.ToString());
			}

			return builder.ToString();
		}

		private void RegisterField(TextField field)
		{
			field.RegisterValueChangedCallback(OnValueChanged);
			field.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			field.RegisterCallback<NavigationSubmitEvent>(StopNavigation, TrickleDown.TrickleDown);
			field.RegisterCallback<NavigationCancelEvent>(StopNavigation, TrickleDown.TrickleDown);
		}

		private void FocusName()
		{
			if (_edit == null)
			{
				return;
			}

			_name.Focus();
			_name.SelectAll();
		}

		private void OnValueChanged(ChangeEvent<string> changeEvent)
		{
			if (_edit == null)
			{
				return;
			}

			_refusal.Hide();
			UpdateChecks();
		}

		private void OnKeyDown(KeyDownEvent keyEvent)
		{
			if (_edit == null)
			{
				return;
			}

			bool isEnter = keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter
				|| keyEvent.character == '\n' || keyEvent.character == '\r';
			bool isEscape = keyEvent.keyCode == KeyCode.Escape;
			if (!isEnter && !isEscape)
			{
				return;
			}

			keyEvent.StopPropagation();
			if (keyEvent.keyCode == KeyCode.None)
			{
				return;
			}

			if (isEscape)
			{
				Close();
			}
			else
			{
				Apply();
			}
		}

		private static void StopNavigation(EventBase navigationEvent)
		{
			navigationEvent.StopPropagation();
		}

		private void OnBaseKeyDown(KeyDownEvent keyEvent)
		{
			if (_edit == null || keyEvent.keyCode != KeyCode.Escape)
			{
				return;
			}

			keyEvent.StopPropagation();
			Close();
		}

		private void PickBaseCategory()
		{
			if (_edit != null && _edit.HasBaseCategory)
			{
				_edit.PickBaseCategory(GUIUtility.GUIToScreenRect(_base.worldBound));
			}
		}

		private void UpdateExtensionTexts()
		{
			string namespaceText = _edit.NamespaceText?.Invoke() ?? string.Empty;
			_namespaceText.text = namespaceText;
			_namespaceText.EnableInClassList(NamespaceTextHiddenModifier, namespaceText.Length == 0);
			string form = _edit.DescribeForm?.Invoke(_name.value ?? string.Empty) ?? string.Empty;
			_form.text = form;
			_form.EnableInClassList(FormHiddenModifier, form.Length == 0);
			if (_edit.HasBaseCategory)
			{
				_base.text = _edit.BaseCategoryText();
			}
		}

		private void UpdateChecks()
		{
			UpdateExtensionTexts();
			NameCheck namespaceCheck = _edit.HasNamespace
				? NameChecks.CheckNamespace(_namespace.value, true)
				: NameCheck.Valid;
			NameCheck nameCheck = _edit.CheckName(NamespaceValue(), _name.value);
			_namespaceMessage.Show(namespaceCheck);
			bool repeatsNamespaceError = namespaceCheck.State == NameCheckState.Error
				&& string.Equals(nameCheck.Message, namespaceCheck.Message, StringComparison.Ordinal);
			if (repeatsNamespaceError)
			{
				_nameMessage.Hide();
			}
			else
			{
				_nameMessage.Show(nameCheck);
			}

			bool canApply = namespaceCheck.State != NameCheckState.Error
				&& (nameCheck.CanApply || nameCheck.NeedsConfirmation);
			_apply.SetEnabled(canApply);
			if (nameCheck.State == NameCheckState.Unchanged)
			{
				_apply.tooltip = UnchangedTooltip;
			}
			else if (!canApply)
			{
				_apply.tooltip = BlockedTooltip;
			}
			else
			{
				_apply.tooltip = ApplyTooltipOf(nameCheck);
			}
		}

		private static string ApplyTooltipOf(NameCheck nameCheck)
		{
			bool isReserved = nameCheck.State == NameCheckState.Reserved;
			if (isReserved && nameCheck.IsFormChange)
			{
				return ReuseAndFormChangeTooltip;
			}

			if (isReserved)
			{
				return ReuseTooltip;
			}

			return nameCheck.IsFormChange ? FormChangeTooltip : ApplyTooltip;
		}

		private void Apply()
		{
			if (_edit == null)
			{
				return;
			}

			string namespaceName = NamespaceValue();
			string name = _name.value;
			NameCheck namespaceCheck = _edit.HasNamespace
				? NameChecks.CheckNamespace(namespaceName, true)
				: NameCheck.Valid;
			NameCheck nameCheck = _edit.CheckName(namespaceName, name);
			if (nameCheck.State == NameCheckState.Unchanged)
			{
				Close();
				return;
			}

			bool isReserved = nameCheck.State == NameCheckState.Reserved;
			bool isFormChange = nameCheck.IsFormChange;
			if (namespaceCheck.State == NameCheckState.Error || !(nameCheck.CanApply || nameCheck.NeedsConfirmation))
			{
				UpdateChecks();
				return;
			}

			AidNameEdit edit = _edit;
			if ((isReserved && !ConfirmReuse(edit, namespaceName, name))
				|| (isFormChange && !ConfirmFormChange(edit, name)))
			{
				_name.schedule.Execute(FocusName);
				return;
			}

			AidOperationResult result = edit.Apply(namespaceName, name, isReserved, isFormChange);
			if (!result.IsAccepted)
			{
				_refusal.ShowError(FormatRefusal(result));
				_name.schedule.Execute(FocusName);
				return;
			}

			Close();
			edit.Applied(result, namespaceName, name, isReserved);
		}

		private static bool ConfirmReuse(AidNameEdit edit, string namespaceName, string name)
		{
			string message = OperationTexts.ReuseDialogMessage(edit.QualifyName(namespaceName, name),
				edit.IsCategory);
			return AidDialogs.Current.Confirm(OperationTexts.ReuseDialogTitle, message,
				OperationTexts.ReuseDialogConfirm, OperationTexts.ReuseDialogCancel);
		}

		private static bool ConfirmFormChange(AidNameEdit edit, string name)
		{
			string message = edit.DescribeFormChange?.Invoke(name);
			if (string.IsNullOrEmpty(message))
			{
				return false;
			}

			return AidDialogs.Current.Confirm(OperationTexts.FormChangeDialogTitle, message,
				OperationTexts.FormChangeDialogConfirm, OperationTexts.FormChangeDialogCancel);
		}

		private void Close()
		{
			Cancel();
			_closed();
		}

		private string NamespaceValue()
		{
			return _edit.HasNamespace ? _namespace.value ?? string.Empty : null;
		}
	}
}
