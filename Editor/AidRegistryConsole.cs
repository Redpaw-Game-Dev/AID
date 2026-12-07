using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidRegistryConsole
	{
		public static void LogNew(AidRegistrySnapshot previous, AidRegistrySnapshot current)
		{
			if (previous == null)
			{
				throw new ArgumentNullException(nameof(previous));
			}

			if (current == null)
			{
				throw new ArgumentNullException(nameof(current));
			}

			IReadOnlyList<AidRegistryDiagnostic> previousDiagnostics = previous.Diagnostics;
			IReadOnlyList<AidRegistryDiagnostic> currentDiagnostics = current.Diagnostics;
			foreach (AidRegistryDiagnostic diagnostic in AidRegistryDiagnosticDiff.FindNew(previousDiagnostics,
				currentDiagnostics))
			{
				Log(diagnostic);
			}
		}

		private static void Log(AidRegistryDiagnostic diagnostic)
		{
			LogType logType = diagnostic.Diagnostic.Severity == DiagnosticSeverity.Error
				? LogType.Error
				: LogType.Warning;
			UnityEngine.Object context = AssetDatabase.LoadMainAssetAtPath(diagnostic.Record.AssetPath);
			Debug.LogFormat(logType, LogOption.NoStacktrace, context, "{0}", diagnostic.FormatMessage());
		}
	}
}
