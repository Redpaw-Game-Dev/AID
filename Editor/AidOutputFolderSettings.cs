using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidOutputFolderSettings
	{
		private static readonly UTF8Encoding Utf8WithoutBom = new(false);

		public static AidGenParseResult ReadAidGen(string aidGenPath)
		{
			string text = ReadText(aidGenPath);
			return text == null ? null : AidGenFile.Parse(text);
		}

		public static AidProjectSettingsParseResult ReadProjectSettings(string path)
		{
			string text = ReadText(path);
			return text == null ? null : AidProjectSettingsFile.Parse(text);
		}

		public static void WriteAidGen(string asmdefPath, string outputFolder)
		{
			if (asmdefPath == null)
			{
				throw new ArgumentNullException(nameof(asmdefPath));
			}

			if (outputFolder == null)
			{
				throw new ArgumentNullException(nameof(outputFolder));
			}

			string aidGenPath = AidGenFile.GetPath(asmdefPath);
			if (outputFolder.Length == 0)
			{
				AssetDatabase.DeleteAsset(aidGenPath);
				return;
			}

			File.WriteAllText(Path.GetFullPath(aidGenPath), AidGenFile.Write(outputFolder), Utf8WithoutBom);
			AssetDatabase.ImportAsset(aidGenPath, ImportAssetOptions.ForceSynchronousImport);
		}

		public static void WriteProjectSetting(string path, string assemblyName, string folder)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (assemblyName == null)
			{
				throw new ArgumentNullException(nameof(assemblyName));
			}

			if (folder == null)
			{
				throw new ArgumentNullException(nameof(folder));
			}

			var settings = new List<OutputFolderSetting>();
			AidProjectSettingsParseResult current = ReadProjectSettings(path);
			if (current != null && !current.IsValid)
			{
				var message = "The project settings file has errors. Fix it before changing output folders.";
				throw new InvalidOperationException(message);
			}

			if (current != null)
			{
				foreach (OutputFolderSetting setting in current.OutputFolders)
				{
					if (!string.Equals(setting.AssemblyName, assemblyName, StringComparison.Ordinal))
					{
						settings.Add(setting);
					}
				}
			}

			if (folder.Length > 0)
			{
				settings.Add(new OutputFolderSetting(assemblyName, folder));
			}

			string fullPath = Path.GetFullPath(path);
			Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
			File.WriteAllText(fullPath, AidProjectSettingsFile.Write(settings), Utf8WithoutBom);
		}

		private static string ReadText(string path)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			string fullPath = Path.GetFullPath(path);
			return File.Exists(fullPath) ? File.ReadAllText(fullPath, Encoding.UTF8) : null;
		}
	}
}
