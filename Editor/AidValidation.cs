using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidValidation
	{
		public int RegistryCount { get; }
		public IReadOnlyList<AidValidationProblem> Problems { get; }
		public int ErrorCount { get; }
		public int WarningCount { get; }
		public bool IsBuildBlocked { get; }

		public AidValidation(int registryCount, IEnumerable<AidValidationProblem> problems)
		{
			if (registryCount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(registryCount));
			}

			var comparer = Comparer<AidValidationProblem>.Create(AidValidationProblem.Compare);
			List<AidValidationProblem> sorted = ModelCollections.Copy(problems, nameof(problems))
				.OrderBy(p => p, comparer)
				.ToList();
			RegistryCount = registryCount;
			Problems = sorted;
			ErrorCount = sorted.Count(p => p.Severity == DiagnosticSeverity.Error);
			WarningCount = sorted.Count - ErrorCount;
			IsBuildBlocked = sorted.Any(p => p.BlocksBuild);
		}

		public static AidValidation Run(AidRegistrySnapshot snapshot, GenerationEnvironment environment,
			IEnumerable<string> buildMembers, string path)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (environment == null)
			{
				throw new ArgumentNullException(nameof(environment));
			}

			if (buildMembers == null)
			{
				throw new ArgumentNullException(nameof(buildMembers));
			}

			CodeGenerationInput input = environment.CreateInput(AidCodeGeneration.CreateRegistries(snapshot),
				snapshot.Diagnostics.Select(d => d.Diagnostic), AidCodeGeneration.HasUnparsedRegistries(snapshot));
			CodeGenerationPlan plan = CodeGenerationPlanner.Plan(input);
			return Create(snapshot, plan.Diagnostics, buildMembers, path);
		}

		public static AidValidation Create(AidRegistrySnapshot snapshot,
			IEnumerable<GenerationDiagnostic> generationDiagnostics, IEnumerable<string> buildMembers, string path)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (generationDiagnostics == null)
			{
				throw new ArgumentNullException(nameof(generationDiagnostics));
			}

			if (buildMembers == null)
			{
				throw new ArgumentNullException(nameof(buildMembers));
			}

			var members = new HashSet<string>(buildMembers, StringComparer.Ordinal);
			var problems = new List<AidValidationProblem>();
			int registryCount = 0;
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (IsSelected(record.AssetPath, path))
				{
					registryCount++;
					AddParseProblems(problems, record, members);
				}
			}

			foreach (AidRegistryDiagnostic diagnostic in snapshot.Diagnostics)
			{
				if (IsSelected(diagnostic.Record.AssetPath, path))
				{
					problems.Add(CreateProblem(diagnostic, members));
				}
			}

			IReadOnlyList<AidGenerationDiagnostic> generation = AidGenerationDiagnostic.Create(snapshot,
				generationDiagnostics);
			foreach (AidGenerationDiagnostic diagnostic in generation)
			{
				bool isOfRegistry = diagnostic.Diagnostic.Registry != null;
				if (path == null || (isOfRegistry && IsSelected(diagnostic.AssetPath, path)))
				{
					problems.Add(CreateProblem(diagnostic));
				}
			}

			return new AidValidation(registryCount, problems);
		}

		private static bool IsSelected(string assetPath, string path)
		{
			return path == null || string.Equals(assetPath, path, StringComparison.Ordinal);
		}

		private static void AddParseProblems(List<AidValidationProblem> problems, AidRegistryRecord record,
			ISet<string> members)
		{
			bool blocksBuild = AidBuildCheck.BlocksBuild(members, record, DiagnosticSeverity.Error);
			foreach (AidFileDiagnostic diagnostic in record.ParseResult.Diagnostics)
			{
				problems.Add(new AidValidationProblem(record.AssetPath, diagnostic.Line, diagnostic.Column,
					DiagnosticSeverity.Error, AidValidationSource.Parse, diagnostic.Code.ToString(), diagnostic.Message,
					0, 0, blocksBuild));
			}
		}

		private static AidValidationProblem CreateProblem(AidRegistryDiagnostic diagnostic, ISet<string> members)
		{
			Diagnostic source = diagnostic.Diagnostic;
			bool blocksBuild = AidBuildCheck.BlocksBuild(members, diagnostic.Record, source.Severity);
			return new AidValidationProblem(diagnostic.Record.AssetPath, diagnostic.Line, 0, source.Severity,
				AidValidationSource.Registry, source.Code.ToString(), source.Message, source.CategoryID,
				source.EntryID, blocksBuild);
		}

		private static AidValidationProblem CreateProblem(AidGenerationDiagnostic diagnostic)
		{
			GenerationDiagnostic source = diagnostic.Diagnostic;
			return new AidValidationProblem(diagnostic.AssetPath, diagnostic.Line, diagnostic.Column,
				source.Severity, AidValidationSource.Generation, source.Code.ToString(), source.Message,
				source.CategoryID, 0, false);
		}
	}
}
