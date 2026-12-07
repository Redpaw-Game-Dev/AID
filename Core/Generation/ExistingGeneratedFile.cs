using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExistingGeneratedFile
	{
		public string Path { get; }
		public string Text { get; }
		public GeneratedFileHeader Header { get; }

		public ExistingGeneratedFile(string path, string text)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Header = GeneratedFileHeader.Read(text);
		}
	}
}
