using System.Collections.Generic;

namespace LazyRedpaw.AID.Editor
{
	internal interface IAidRegistrySource
	{
		IReadOnlyList<string> FindRegistryPaths();
		string GetAssetGuid(string assetPath);
		string GetImportState(string assetPath);
		byte[] ReadBytes(string assetPath);
		bool Exists(string assetPath);
		bool IsReadOnly(string assetPath);
	}
}
