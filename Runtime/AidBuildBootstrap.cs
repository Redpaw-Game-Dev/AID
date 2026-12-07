using UnityEngine;

namespace LazyRedpaw.AID
{
	internal static class AidBuildBootstrap
	{
		public static AidBuildRegistries BuildRegistries { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void LoadBuildRegistries()
		{
			if (Application.isEditor)
			{
				return;
			}

			BuildRegistries = Resources.Load<AidBuildRegistries>(AidBuildRegistries.ResourcesPath);
		}
	}
}
