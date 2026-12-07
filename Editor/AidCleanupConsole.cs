using System;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCleanupConsole
	{
		public static void Log(string label, AidCleanupResult result)
		{
			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			if (result == null)
			{
				throw new ArgumentNullException(nameof(result));
			}

			if (!result.HasOutcome)
			{
				return;
			}

			string message = OperationTexts.CleanupLog(label, result.Removed, result.Kept, result.Missing);
			if (message.Length > 0)
			{
				Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", message);
			}
		}
	}
}
