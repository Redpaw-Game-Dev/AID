using System;
using System.Collections.Generic;
using System.IO;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidProjectSettingsProvider : SettingsProvider
	{
		public const string SettingsPath = "Project/AID";
		public const string RowsName = "aid-project-settings__rows";
		public const string EmptyName = "aid-project-settings__empty";
		public const string StatusName = "aid-project-settings__status";
		public const string EmptyHiddenModifier = "aid-project-settings__empty--hidden";

		private const string UIFolder = "Packages/com.lazyredpaw.aid/Editor/UI/";
		private const string PageUxmlPath = UIFolder + "aid-project-settings.uxml";
		private const string RowUxmlPath = UIFolder + "aid-output-folder-row.uxml";

		private static readonly string[] SearchKeywords = { "AID", "alias", "registry", "generated", "output folder" };

		private VisualTreeAsset _rowTemplate;
		private VisualElement _rows;
		private HelpBox _empty;
		private Label _status;

		private AidProjectSettingsProvider() : base(SettingsPath, SettingsScope.Project, SearchKeywords)
		{
		}

		[SettingsProvider]
		public static SettingsProvider Create()
		{
			return new AidProjectSettingsProvider();
		}

		public override void OnActivate(string searchContext, VisualElement rootElement)
		{
			var pageTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PageUxmlPath);
			_rowTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(RowUxmlPath);
			pageTemplate.CloneTree(rootElement);
			_rows = rootElement.Q<VisualElement>(RowsName);
			_empty = rootElement.Q<HelpBox>(EmptyName);
			_status = rootElement.Q<Label>(StatusName);
			Rebuild();
		}

		private void Rebuild()
		{
			_rows.Clear();
			AidRegistrySnapshot snapshot = AidRegistryDatabase.Shared.Snapshot;
			AidAssemblyCollection assemblies = AidAssemblyCollector.Collect();
			IReadOnlyList<AidOutputFolderEntry> entries = AidOutputFolderEntries.Collect(snapshot, assemblies,
				AidProjectSettingsFile.Path);
			foreach (AidOutputFolderEntry entry in entries)
			{
				_rows.Add(new AidOutputFolderRow(_rowTemplate, entry, Save).Root);
			}

			_empty.EnableInClassList(EmptyHiddenModifier, entries.Count > 0);
		}

		private void Save(AidOutputFolderEntry entry, string folder)
		{
			try
			{
				if (entry.IsPredefined)
				{
					AidOutputFolderSettings.WriteProjectSetting(AidProjectSettingsFile.Path, entry.AssemblyName,
						folder);
				}
				else
				{
					AidOutputFolderSettings.WriteAidGen(entry.AsmdefPath, folder);
				}
			}
			catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
				|| exception is InvalidOperationException)
			{
				_status.text = "Could not save " + entry.SettingsPath + ": " + exception.Message;
				return;
			}

			AidCodeGeneration.GenerateAndLogNew();
			Rebuild();
			_status.text = folder.Length > 0
				? "Saved " + entry.SettingsPath + " and generated code. The Console lists any problems."
				: "Removed the output folder of " + entry.AssemblyName + ". Generated files stay until you set "
					+ "a folder again.";
		}
	}
}
