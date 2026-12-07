using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ConflictMarkerLine
	{
		public int Line { get; }
		public string Marker { get; }

		public ConflictMarkerLine(int line, string marker)
		{
			Line = line;
			Marker = marker ?? throw new ArgumentNullException(nameof(marker));
		}
	}
}
