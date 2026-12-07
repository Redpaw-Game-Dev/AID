using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal interface IAidDialogs
	{
		bool Confirm(string title, string message, string ok, string cancel);
		void Inform(string title, string message, string ok);
		bool ShowCancelableProgress(string title, string info, float progress);
		void ClearProgress();
		void ShowModalUtility(EditorWindow window);
	}
}
