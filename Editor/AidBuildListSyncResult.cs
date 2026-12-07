using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidBuildListSyncResult
	{
		public IReadOnlyList<string> Members { get; }
		public bool IsWritten { get; }

		public AidBuildListSyncResult(IEnumerable<string> members, bool isWritten)
		{
			Members = ModelCollections.Copy(members, nameof(members));
			IsWritten = isWritten;
		}
	}
}
