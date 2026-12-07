using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class WindowRegistryInput
	{
		public string AssetPath { get; }
		public string AssetGuid { get; }
		public bool IsReadOnly { get; }
		public AidFileParseResult ParseResult { get; }

		public string FileName
		{
			get { return AssetPath.Substring(AssetPath.LastIndexOf('/') + 1); }
		}

		public RegistryModel Model
		{
			get { return ParseResult.Registry; }
		}

		public WindowRegistryInput(string assetPath, string assetGuid, bool isReadOnly, AidFileParseResult parseResult)
		{
			AssetPath = assetPath ?? throw new ArgumentNullException(nameof(assetPath));
			AssetGuid = assetGuid ?? throw new ArgumentNullException(nameof(assetGuid));
			IsReadOnly = isReadOnly;
			ParseResult = parseResult ?? throw new ArgumentNullException(nameof(parseResult));
		}
	}
}
