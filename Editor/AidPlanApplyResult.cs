using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidPlanApplyResult
	{
		public static readonly AidPlanApplyResult Empty = new(Array.Empty<string>(), Array.Empty<string>(),
			Array.Empty<string>());

		public IReadOnlyList<string> MovedPaths { get; }
		public IReadOnlyList<string> WrittenPaths { get; }
		public IReadOnlyList<string> DeletedPaths { get; }

		public AidPlanApplyResult(IEnumerable<string> movedPaths, IEnumerable<string> writtenPaths,
			IEnumerable<string> deletedPaths)
		{
			MovedPaths = ModelCollections.Copy(movedPaths, nameof(movedPaths));
			WrittenPaths = ModelCollections.Copy(writtenPaths, nameof(writtenPaths));
			DeletedPaths = ModelCollections.Copy(deletedPaths, nameof(deletedPaths));
		}
	}
}
