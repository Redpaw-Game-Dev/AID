using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidRegenerateMenu
	{
		private const string MenuPath = "Tools/AID/Regenerate Code";

		[MenuItem(MenuPath)]
		private static void Regenerate()
		{
			AidCodeGeneration.RegenerateAll();
		}
	}
}
