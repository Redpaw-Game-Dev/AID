using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidGenerationConsole
	{
		private static readonly AidGenerationDiagnosticLog Log = new();

		public static void LogNew(AidRegistrySnapshot snapshot, CodeGenerationPlan plan)
		{
			Write(snapshot, plan, false);
		}

		public static void LogAll(AidRegistrySnapshot snapshot, CodeGenerationPlan plan)
		{
			Write(snapshot, plan, true);
		}

		private static void Write(AidRegistrySnapshot snapshot, CodeGenerationPlan plan, bool isFullReport)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			IReadOnlyList<AidGenerationDiagnostic> diagnostics = AidGenerationDiagnostic.Create(snapshot,
				plan.Diagnostics);
			foreach (AidGenerationDiagnostic diagnostic in Log.Update(diagnostics, isFullReport))
			{
				LogType logType = diagnostic.Diagnostic.Severity == DiagnosticSeverity.Error
					? LogType.Error
					: LogType.Warning;
				UnityEngine.Object context = diagnostic.AssetPath.Length > 0
					? AssetDatabase.LoadMainAssetAtPath(diagnostic.AssetPath)
					: null;
				Debug.LogFormat(logType, LogOption.NoStacktrace, context, "{0}", diagnostic.FormatMessage());
			}
		}
	}
}
