using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class OutputFolderSetting
	{
		public string AssemblyName { get; }
		public string Folder { get; }

		public OutputFolderSetting(string assemblyName, string folder)
		{
			AssemblyName = assemblyName ?? throw new ArgumentNullException(nameof(assemblyName));
			Folder = folder ?? throw new ArgumentNullException(nameof(folder));
		}
	}
}
