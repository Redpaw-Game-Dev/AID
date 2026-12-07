using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class SkippedFile
	{
		public string Path { get; }
		public string Reason { get; }

		public SkippedFile(string path, string reason)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Reason = reason ?? throw new ArgumentNullException(nameof(reason));
		}
	}
}
