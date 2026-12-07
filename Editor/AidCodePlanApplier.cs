using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCodePlanApplier
	{
		private static readonly UTF8Encoding Utf8WithoutBom = new(false);

		public static AidPlanApplyResult Apply(CodeGenerationPlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (!plan.HasChanges)
			{
				return AidPlanApplyResult.Empty;
			}

			var movedPaths = new List<string>();
			var writtenPaths = new List<string>();
			var deletedPaths = new List<string>();
			AssetDatabase.StartAssetEditing();
			try
			{
				var writePaths = new HashSet<string>(plan.FilesToWrite.Select(f => f.Path), StringComparer.Ordinal);
				foreach (PlannedMove move in plan.FilesToMove)
				{
					if (Move(move, writePaths.Contains(move.ToPath)))
					{
						movedPaths.Add(move.ToPath);
					}
				}

				foreach (PlannedFile file in plan.FilesToWrite)
				{
					if (WriteIfChanged(file))
					{
						writtenPaths.Add(file.Path);
					}
				}

				foreach (string path in plan.FilesToDelete)
				{
					if (AssetDatabase.DeleteAsset(path))
					{
						deletedPaths.Add(path);
					}
				}
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}

			return new AidPlanApplyResult(movedPaths, writtenPaths, deletedPaths);
		}

		private static bool Move(PlannedMove move, bool isRewritten)
		{
			string fromFullPath = Path.GetFullPath(move.FromPath);
			if (!File.Exists(fromFullPath))
			{
				return false;
			}

			byte[] bytes = File.ReadAllBytes(fromFullPath);
			if (!AssetDatabase.DeleteAsset(move.FromPath))
			{
				var format = "AID could not rename {0} to {1}: the old file could not be deleted.";
				Debug.LogWarningFormat(format, move.FromPath, move.ToPath);
				return false;
			}

			if (!isRewritten)
			{
				File.WriteAllBytes(Path.GetFullPath(move.ToPath), bytes);
				AssetDatabase.ImportAsset(move.ToPath);
			}

			return true;
		}

		private static bool WriteIfChanged(PlannedFile file)
		{
			string fullPath = Path.GetFullPath(file.Path);
			string text = file.Text;
			if (File.Exists(fullPath))
			{
				string current = File.ReadAllText(fullPath, Encoding.UTF8);
				if (LineEndings.AreEquivalent(current, text))
				{
					return false;
				}

				text = LineEndings.Convert(text, LineEndings.Detect(current));
			}
			else
			{
				Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
			}

			File.WriteAllText(fullPath, text, Utf8WithoutBom);
			AssetDatabase.ImportAsset(file.Path);
			return true;
		}
	}
}
