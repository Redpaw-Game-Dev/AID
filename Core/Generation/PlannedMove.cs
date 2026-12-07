using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class PlannedMove
	{
		public string FromPath { get; }
		public string ToPath { get; }

		public PlannedMove(string fromPath, string toPath)
		{
			FromPath = fromPath ?? throw new ArgumentNullException(nameof(fromPath));
			ToPath = toPath ?? throw new ArgumentNullException(nameof(toPath));
		}
	}
}
