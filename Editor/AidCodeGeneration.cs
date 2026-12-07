using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCodeGeneration
	{
		private static readonly List<AidGenerationSuppressionScope> SuppressionScopes = new();

		private static readonly CodeGenerationPlan EmptyPlan = new(Array.Empty<PlannedMove>(),
			Array.Empty<PlannedFile>(), Array.Empty<string>(), Array.Empty<GenerationDiagnostic>(),
			Array.Empty<string>());

		public static bool IsSuppressed
		{
			get { return SuppressionScopes.Count > 0; }
		}

		public static AidGenerationReport LatestReport { get; private set; }

		public static event Action ReportChanged;

		public static AidGenerationSuppressionScope Suppress()
		{
			var scope = new AidGenerationSuppressionScope();
			SuppressionScopes.Add(scope);
			return scope;
		}

		public static CodeGenerationPlan Run(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (IsSuppressed)
			{
				foreach (AidGenerationSuppressionScope scope in SuppressionScopes)
				{
					scope.RecordSkippedRun();
				}

				return null;
			}

			CodeGenerationPlan plan = PlanWithoutApplying(snapshot);
			AidCodePlanApplier.Apply(plan);
			PublishReport(snapshot, plan);
			return plan;
		}

		public static void PublishReport(AidRegistrySnapshot snapshot, CodeGenerationPlan plan)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			LatestReport = AidGenerationReport.Create(snapshot, plan, HasUnparsedRegistries(snapshot));
			ReportChanged?.Invoke();
		}

		public static void RestoreReport(AidGenerationReport report)
		{
			LatestReport = report;
		}

		public static CodeGenerationPlan PlanWithoutApplying(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			return Plan(CreateRegistries(snapshot), snapshot.Diagnostics.Select(d => d.Diagnostic),
				HasUnparsedRegistries(snapshot));
		}

		public static CodeGenerationPlan Plan(IReadOnlyList<GenerationRegistry> registries,
			IEnumerable<Diagnostic> validatorDiagnostics, bool hasUnparsedRegistries)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (validatorDiagnostics == null)
			{
				throw new ArgumentNullException(nameof(validatorDiagnostics));
			}

			IReadOnlyList<string> paths = AidGeneratedFileScanner.FindPaths();
			if (registries.Count == 0 && paths.Count == 0)
			{
				return EmptyPlan;
			}

			AidAssemblyCollection assemblies = registries.Count == 0
				? AidAssemblyCollection.Empty
				: AidAssemblyCollector.Collect();
			GenerationEnvironment environment = CreateEnvironment(assemblies, paths);
			return CodeGenerationPlanner.Plan(environment.CreateInput(registries, validatorDiagnostics,
				hasUnparsedRegistries));
		}

		public static GenerationEnvironment CollectEnvironment()
		{
			return CreateEnvironment(AidAssemblyCollector.Collect(), AidGeneratedFileScanner.FindPaths());
		}

		public static IReadOnlyList<GenerationRegistry> CreateRegistries(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			var registries = new List<GenerationRegistry>();
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (!record.ParseResult.IsValid)
				{
					continue;
				}

				string folder = AidAssemblyCollector.GetFolder(record.AssetPath);
				string folderAssembly = AidAssemblyCollector.GetFolderAssembly(folder);
				registries.Add(new GenerationRegistry(record.ParseResult.Registry,
					Path.GetFileNameWithoutExtension(record.AssetPath), record.AssetPath, record.IsReadOnly,
					folderAssembly));
			}

			return registries;
		}

		public static void GenerateAndLogNew()
		{
			AidRegistrySnapshot snapshot = AidRegistryDatabase.Shared.Snapshot;
			CodeGenerationPlan plan = Run(snapshot);
			if (plan != null)
			{
				AidGenerationConsole.LogNew(snapshot, plan);
			}
		}

		public static CodeGenerationPlan RegenerateAll()
		{
			AidRegistryDatabase database = AidRegistryDatabase.Shared;
			database.ClearCache();
			database.Refresh();
			AidRegistrySnapshot snapshot = database.Snapshot;
			CodeGenerationPlan plan = Run(snapshot);
			AidRegistryConsole.LogNew(AidRegistrySnapshot.Empty, snapshot);
			if (plan != null)
			{
				AidGenerationConsole.LogAll(snapshot, plan);
			}

			return plan;
		}

		public static CodeGenerationPlan PlanRegeneration()
		{
			return PlanRegeneration(AidRegistryDatabase.Shared, PlanWithoutApplying);
		}

		public static CodeGenerationPlan PlanRegeneration(AidRegistryDatabase database,
			Func<AidRegistrySnapshot, CodeGenerationPlan> plan)
		{
			if (database == null)
			{
				throw new ArgumentNullException(nameof(database));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			database.Refresh();
			return IsSuppressed ? null : plan(database.Snapshot);
		}

		public static void EndSuppression(AidGenerationSuppressionScope scope)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			SuppressionScopes.Remove(scope);
		}

		public static bool HasUnparsedRegistries(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			return snapshot.Records.Any(r => !r.ParseResult.IsValid);
		}

		private static GenerationEnvironment CreateEnvironment(AidAssemblyCollection assemblies,
			IReadOnlyList<string> generatedFilePaths)
		{
			return new GenerationEnvironment(assemblies.Assemblies, AidGeneratedFileScanner.Read(generatedFilePaths),
				assemblies.SettingsDiagnostics);
		}
	}
}
