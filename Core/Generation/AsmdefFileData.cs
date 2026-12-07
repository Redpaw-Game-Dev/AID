using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AsmdefFileData
	{
		private const string EditorPlatform = "Editor";

		public string Path { get; }
		public string Guid { get; }
		public string Name { get; }
		public IReadOnlyList<string> References { get; }
		public IReadOnlyList<string> IncludePlatforms { get; }
		public string RootNamespace { get; }
		public bool IsAutoReferenced { get; }

		public bool IsEditorOnly
		{
			get
			{
				return IncludePlatforms.Count == 1
					&& string.Equals(IncludePlatforms[0], EditorPlatform, StringComparison.Ordinal);
			}
		}

		public AsmdefFileData(string path, string guid, string name, IEnumerable<string> references,
			IEnumerable<string> includePlatforms, string rootNamespace, bool isAutoReferenced)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Guid = guid ?? throw new ArgumentNullException(nameof(guid));
			Name = name ?? throw new ArgumentNullException(nameof(name));
			References = ModelCollections.Copy(references, nameof(references));
			IncludePlatforms = ModelCollections.Copy(includePlatforms, nameof(includePlatforms));
			RootNamespace = rootNamespace ?? throw new ArgumentNullException(nameof(rootNamespace));
			IsAutoReferenced = isAutoReferenced;
		}
	}
}
