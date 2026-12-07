using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidWindowData
	{
		public AidRegistrySnapshot Snapshot { get; }
		public AidGenerationReport Report { get; }
		public IdentityIndex Index { get; }
		public IReadOnlyList<WindowRegistryInput> Registries { get; }
		public IReadOnlyList<WindowDiagnostic> Diagnostics { get; }

		public bool IsLoading
		{
			get { return Snapshot == AidRegistrySnapshot.Empty; }
		}

		public AidWindowData(AidRegistrySnapshot snapshot, AidGenerationReport report, IdentityIndex index)
		{
			Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
			Index = index ?? throw new ArgumentNullException(nameof(index));
			Report = report;
			Registries = CreateInputs(snapshot);
			Diagnostics = WindowDiagnostics.Sort(CollectDiagnostics(snapshot, report));
		}

		public static AidWindowData Capture()
		{
			return new AidWindowData(AidRegistryDatabase.Shared.Snapshot, AidCodeGeneration.LatestReport,
				AidIdentityIndexCache.Current);
		}

		public static IReadOnlyList<WindowDiagnostic> CollectDiagnostics(AidRegistrySnapshot snapshot,
			AidGenerationReport report)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			var diagnostics = new List<WindowDiagnostic>();
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				foreach (AidFileDiagnostic diagnostic in record.ParseResult.Diagnostics)
				{
					diagnostics.Add(new WindowDiagnostic(DiagnosticSeverity.Error, WindowDiagnosticSource.Parser,
						record.AssetPath, diagnostic.Line, diagnostic.Column, diagnostic.Code.ToString(),
						diagnostic.Message, record.AssetPath, 0, 0));
				}
			}

			foreach (AidRegistryDiagnostic diagnostic in snapshot.Diagnostics)
			{
				Diagnostic source = diagnostic.Diagnostic;
				diagnostics.Add(new WindowDiagnostic(source.Severity, WindowDiagnosticSource.Validator,
					diagnostic.Record.AssetPath, diagnostic.Line, 0, source.Code.ToString(), source.Message,
					diagnostic.Record.AssetPath, source.CategoryID, source.EntryID));
			}

			if (report == null)
			{
				return diagnostics;
			}

			foreach (AidGenerationDiagnostic diagnostic in report.Diagnostics)
			{
				GenerationDiagnostic source = diagnostic.Diagnostic;
				string registryPath = source.Registry != null ? diagnostic.AssetPath : string.Empty;
				diagnostics.Add(new WindowDiagnostic(source.Severity, WindowDiagnosticSource.Generation,
					diagnostic.AssetPath, diagnostic.Line, diagnostic.Column, source.Code.ToString(), source.Message,
					registryPath, source.CategoryID, 0));
			}

			return diagnostics;
		}

		public WindowRegistryInput FindRegistry(string assetPath)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			foreach (WindowRegistryInput registry in Registries)
			{
				if (string.Equals(registry.AssetPath, assetPath, StringComparison.Ordinal))
				{
					return registry;
				}
			}

			return null;
		}

		private static IReadOnlyList<WindowRegistryInput> CreateInputs(AidRegistrySnapshot snapshot)
		{
			var inputs = new List<WindowRegistryInput>(snapshot.Records.Count);
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				inputs.Add(new WindowRegistryInput(record.AssetPath, record.AssetGuid, record.IsReadOnly,
					record.ParseResult));
			}

			return inputs;
		}
	}
}
