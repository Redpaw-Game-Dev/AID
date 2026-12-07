using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOrphanRemovalResult
	{
		public IReadOnlyList<string> DeletedPaths { get; }
		public IReadOnlyList<string> SkippedPaths { get; }

		public AidOrphanRemovalResult(IEnumerable<string> deletedPaths, IEnumerable<string> skippedPaths)
		{
			DeletedPaths = ModelCollections.Copy(deletedPaths, nameof(deletedPaths));
			SkippedPaths = ModelCollections.Copy(skippedPaths, nameof(skippedPaths));
		}
	}
}
