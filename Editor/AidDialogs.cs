using System;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidDialogs
	{
		public static IAidDialogs Current { get; private set; } = EditorAidDialogs.Instance;

		public static AidDialogsScope Override(IAidDialogs dialogs)
		{
			if (dialogs == null)
			{
				throw new ArgumentNullException(nameof(dialogs));
			}

			if (Current != EditorAidDialogs.Instance)
			{
				throw new InvalidOperationException("The dialogs are already overridden.");
			}

			Current = dialogs;
			return new AidDialogsScope();
		}

		internal static void RestoreEditorDialogs()
		{
			Current = EditorAidDialogs.Instance;
		}
	}
}
