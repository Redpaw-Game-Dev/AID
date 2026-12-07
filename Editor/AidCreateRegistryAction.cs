using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCreateRegistryAction : AssetCreationEndAction
	{
		public override void Action(EntityId entityId, string pathName, string resourceFile)
		{
			AidCreateRegistryMenu.CompleteCreation(pathName);
		}
	}
}
