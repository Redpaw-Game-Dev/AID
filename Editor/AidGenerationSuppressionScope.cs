using System;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidGenerationSuppressionScope : IDisposable
	{
		private bool _isDisposed;

		public int SkippedRuns { get; private set; }

		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			AidCodeGeneration.EndSuppression(this);
		}

		public void RecordSkippedRun()
		{
			SkippedRuns++;
		}
	}
}
