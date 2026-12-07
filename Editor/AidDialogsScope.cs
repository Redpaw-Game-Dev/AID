using System;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidDialogsScope : IDisposable
	{
		private bool _isDisposed;

		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			AidDialogs.RestoreEditorDialogs();
		}
	}
}
