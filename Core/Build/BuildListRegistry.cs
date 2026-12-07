using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class BuildListRegistry
	{
		public string AssetGuid { get; }
		public bool IsParsed { get; }
		public bool IsIncludedInBuild { get; }

		private BuildListRegistry(string assetGuid, bool isParsed, bool isIncludedInBuild)
		{
			AssetGuid = assetGuid ?? throw new ArgumentNullException(nameof(assetGuid));
			IsParsed = isParsed;
			IsIncludedInBuild = isIncludedInBuild;
		}

		public static BuildListRegistry Parsed(string assetGuid, bool isIncludedInBuild)
		{
			return new BuildListRegistry(assetGuid, true, isIncludedInBuild);
		}

		public static BuildListRegistry Unparsed(string assetGuid)
		{
			return new BuildListRegistry(assetGuid, false, false);
		}
	}
}
