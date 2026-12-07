using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCleanupMenu
	{
		private const string MenuPath = "Tools/AID/Clean Up Old Names…";
		private const string ProjectScopeText = "all writable registries";

		[MenuItem(MenuPath)]
		private static void CleanUpAll()
		{
			WindowAction action = WindowActions.CleanUpAll(AidWindowData.Capture().Registries);
			if (!action.IsEnabled)
			{
				AidWindow.ReportStatus(action.Reason);
				return;
			}

			AidCleanupWindow.Run(AidOperations.Shared, CleanupScope.Project, ProjectScopeText, AidWindow.ReportStatus,
				Completed);
		}

		[MenuItem(MenuPath, true)]
		private static bool CanCleanUpAll()
		{
			return WindowActions.CleanUpAll(AidWindowData.Capture().Registries).IsEnabled;
		}

		private static void Completed(AidCleanupResult result)
		{
			if (!result.HasOutcome && result.Operation.Refusal != OperationRefusal.Canceled)
			{
				Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, null, "AID: {0}: {1}",
					AidCleanupWindow.Title, result.Status);
			}

			AidWindow.ReportStatus(result.Status);
		}
	}
}
