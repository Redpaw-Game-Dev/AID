using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class WindowAction
	{
		public static readonly WindowAction Enabled = new(true, string.Empty);

		public bool IsEnabled { get; }
		public string Reason { get; }

		private WindowAction(bool isEnabled, string reason)
		{
			IsEnabled = isEnabled;
			Reason = reason;
		}

		public static WindowAction Disabled(string reason)
		{
			if (reason == null)
			{
				throw new ArgumentNullException(nameof(reason));
			}

			if (reason.Length == 0)
			{
				throw new ArgumentException("A disabled action needs a reason.", nameof(reason));
			}

			return new WindowAction(false, reason);
		}
	}
}
