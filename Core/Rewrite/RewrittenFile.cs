using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RewrittenFile
	{
		public string Path { get; }
		public string Text { get; }

		public RewrittenFile(string path, string text)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Text = text ?? throw new ArgumentNullException(nameof(text));
		}
	}
}
