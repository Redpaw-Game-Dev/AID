using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupSourceFile
	{
		public string Path { get; }
		public string Text { get; }
		public string AssemblyName { get; }
		public bool IsDecoded { get; }

		public CleanupSourceFile(string path, string text, string assemblyName, bool isDecoded)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Text = text ?? throw new ArgumentNullException(nameof(text));
			AssemblyName = assemblyName ?? throw new ArgumentNullException(nameof(assemblyName));
			IsDecoded = isDecoded;
		}
	}
}
