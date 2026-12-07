using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidUndoStack : ScriptableSingleton<AidUndoStack>
	{
		[SerializeField] private AidUndoHistory _history = new();

		public AidUndoHistory History
		{
			get { return _history; }
		}
	}
}
