using System;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class EditorAidDialogs : IAidDialogs
	{
		public static EditorAidDialogs Instance { get; } = new();

		private EditorAidDialogs()
		{
		}

		public bool Confirm(string title, string message, string ok, string cancel)
		{
			return EditorUtility.DisplayDialog(title, message, ok, cancel);
		}

		public void Inform(string title, string message, string ok)
		{
			EditorUtility.DisplayDialog(title, message, ok);
		}

		public bool ShowCancelableProgress(string title, string info, float progress)
		{
			return EditorUtility.DisplayCancelableProgressBar(title, info, progress);
		}

		public void ClearProgress()
		{
			EditorUtility.ClearProgressBar();
		}

		public void ShowModalUtility(EditorWindow window)
		{
			if (window == null)
			{
				throw new ArgumentNullException(nameof(window));
			}

			window.ShowModalUtility();
		}
	}
}
