using System.Collections.Generic;

namespace LazyRedpaw.AID.Editor
{
	internal interface IAidSourceFiles
	{
		IReadOnlyList<string> FindPaths();
		IReadOnlyList<string> FindAllPaths();
		string GetAssemblyName(string assetPath);
		IReadOnlyDictionary<string, IReadOnlyList<string>> FindCompiledAssemblies();
		byte[] ReadBytes(string assetPath);
		void Write(string assetPath, byte[] bytes);
		bool ShowProgress(string title, string info, float progress);
		void ClearProgress();
	}
}
