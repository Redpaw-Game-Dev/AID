using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOutputFolderRow
	{
		public const string FolderName = "aid-output-folder-row__folder";
		public const string BrowseName = "aid-output-folder-row__browse";
		public const string ClearName = "aid-output-folder-row__clear";
		public const string MessageName = "aid-output-folder-row__message";
		public const string MessageHiddenModifier = "aid-output-folder-row__message--hidden";

		private readonly AidOutputFolderEntry _entry;
		private readonly Action<AidOutputFolderEntry, string> _save;
		private readonly TextField _folder;
		private readonly HelpBox _message;

		public VisualElement Root { get; }

		public AidOutputFolderRow(VisualTreeAsset template, AidOutputFolderEntry entry,
			Action<AidOutputFolderEntry, string> save)
		{
			if (template == null)
			{
				throw new ArgumentNullException(nameof(template));
			}

			_entry = entry ?? throw new ArgumentNullException(nameof(entry));
			_save = save ?? throw new ArgumentNullException(nameof(save));
			Root = template.Instantiate();
			_folder = Root.Q<TextField>(FolderName);
			_message = Root.Q<HelpBox>(MessageName);
			var browse = Root.Q<Button>(BrowseName);
			var clear = Root.Q<Button>(ClearName);
			_folder.label = entry.AssemblyName;
			_folder.tooltip = FolderTooltip(entry);
			_folder.SetValueWithoutNotify(entry.Folder);
			_folder.RegisterCallback<InputEvent>(OnInput);
			_folder.RegisterValueChangedCallback(OnFolderCommitted);
			_folder.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			browse.clicked += OnBrowse;
			clear.clicked += OnClear;
			_folder.SetEnabled(entry.IsEditable);
			browse.SetEnabled(entry.IsEditable);
			clear.SetEnabled(entry.IsEditable && entry.Folder.Length > 0);
			ShowNote();
		}

		private void OnInput(InputEvent inputEvent)
		{
			ShowValidation(inputEvent.newData);
		}

		private void OnFolderCommitted(ChangeEvent<string> changeEvent)
		{
			string folder = changeEvent.newValue.Trim();
			if (ShowValidation(folder) && !string.Equals(folder, _entry.Folder, StringComparison.Ordinal))
			{
				_save(_entry, folder);
			}
		}

		private void OnKeyDown(KeyDownEvent keyDownEvent)
		{
			if (keyDownEvent.keyCode != UnityEngine.KeyCode.Escape)
			{
				return;
			}

			_folder.SetValueWithoutNotify(_entry.Folder);
			ShowNote();
			keyDownEvent.StopPropagation();
		}

		private void OnBrowse()
		{
			var title = "Choose the output folder for " + _entry.AssemblyName;
			string fullPath = EditorUtility.OpenFolderPanel(title, _entry.BaseFolder, string.Empty);
			if (string.IsNullOrEmpty(fullPath))
			{
				return;
			}

			if (!_entry.TryConvertFromFullPath(fullPath, out string folder))
			{
				ShowMessage("Choose a folder inside " + _entry.BaseFolder + ".", HelpBoxMessageType.Error);
				return;
			}

			_folder.value = folder;
		}

		private void OnClear()
		{
			_folder.value = string.Empty;
		}

		private bool ShowValidation(string folder)
		{
			string error = _entry.Validate(folder.Trim());
			if (error.Length > 0)
			{
				ShowMessage(error, HelpBoxMessageType.Error);
				return false;
			}

			ShowNote();
			return true;
		}

		private void ShowNote()
		{
			if (_entry.Note.Length > 0)
			{
				ShowMessage(_entry.Note, HelpBoxMessageType.Warning);
				return;
			}

			_message.EnableInClassList(MessageHiddenModifier, true);
		}

		private void ShowMessage(string text, HelpBoxMessageType messageType)
		{
			_message.text = text;
			_message.messageType = messageType;
			_message.EnableInClassList(MessageHiddenModifier, false);
		}

		private static string FolderTooltip(AidOutputFolderEntry entry)
		{
			return entry.IsPredefined
				? "Output folder under Assets/ for generated code of " + entry.AssemblyName + ". Stored in "
					+ entry.SettingsPath + "."
				: "Output folder relative to " + entry.BaseFolder + " for generated code of " + entry.AssemblyName
					+ ". Stored in " + entry.SettingsPath + ".";
		}
	}
}
