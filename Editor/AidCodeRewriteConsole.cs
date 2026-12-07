using System;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCodeRewriteConsole
	{
		public static void Log(string label, AidCodeRewrite rewrite)
		{
			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			if (rewrite == null)
			{
				throw new ArgumentNullException(nameof(rewrite));
			}

			string message = OperationTexts.CodeRewriteLog(label, rewrite.Plan, rewrite.SkippedFiles);
			if (message.Length > 0)
			{
				Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", message);
			}
		}
	}
}
