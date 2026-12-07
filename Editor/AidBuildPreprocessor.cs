using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidBuildPreprocessor : IPreprocessBuildWithReport
	{
		public int callbackOrder
		{
			get { return 0; }
		}

		public void OnPreprocessBuild(BuildReport report)
		{
			AidRegistryDatabase database = AidRegistryDatabase.Shared;
			database.Refresh();
			AidRegistrySnapshot snapshot = database.Snapshot;
			AidBuildListSyncResult sync = AidBuildListSync.Sync(snapshot, AidBuildRegistries.AssetPath);
			IReadOnlyList<string> problems = AidBuildCheck.FindProblems(snapshot, sync.Members);
			if (problems.Count > 0)
			{
				throw new BuildFailedException(AidBuildCheck.FormatFailure(problems));
			}
		}
	}
}
