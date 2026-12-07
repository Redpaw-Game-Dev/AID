using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GenerationRegistry
	{
		public RegistryModel Model { get; }
		public string FileName { get; }
		public string Path { get; }
		public bool IsReadOnly { get; }
		public string FolderAssembly { get; }

		public string TargetAssembly
		{
			get { return Model.Settings.TargetAssembly.Length > 0 ? Model.Settings.TargetAssembly : FolderAssembly; }
		}

		public GenerationRegistry(RegistryModel model, string fileName, string path, bool isReadOnly,
			string folderAssembly)
		{
			Model = model ?? throw new ArgumentNullException(nameof(model));
			FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
			Path = path ?? throw new ArgumentNullException(nameof(path));
			IsReadOnly = isReadOnly;
			FolderAssembly = folderAssembly ?? throw new ArgumentNullException(nameof(folderAssembly));
			if (fileName.Length == 0)
			{
				throw new ArgumentException("A registry needs a file name.", nameof(fileName));
			}
		}

		public GenerationRegistry WithModel(RegistryModel model)
		{
			return new GenerationRegistry(model, FileName, Path, IsReadOnly, FolderAssembly);
		}
	}
}
