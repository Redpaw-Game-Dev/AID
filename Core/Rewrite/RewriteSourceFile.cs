using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RewriteSourceFile
	{
		public string Path { get; }
		public string Text { get; }
		public string AssemblyName { get; }
		public bool IsWritable { get; }

		public RewriteSourceFile(string path, string text, string assemblyName, bool isWritable)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Text = text ?? throw new ArgumentNullException(nameof(text));
			AssemblyName = assemblyName ?? throw new ArgumentNullException(nameof(assemblyName));
			IsWritable = isWritable;
		}
	}
}
