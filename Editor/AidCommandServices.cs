using System;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCommandServices
	{
		private readonly Func<CodeGenerationPlan> _regenerate;
		private readonly Func<CodeGenerationPlan> _planRegeneration;

		public AidRegistryDatabase Database { get; }
		public IAidGenerationHost Host { get; }
		public IAidSourceFiles SourceFiles { get; }
		public IDGenerator IDGenerator { get; }
		public string BuildListPath { get; }

		public AidCommandServices(AidRegistryDatabase database, IAidGenerationHost host, IAidSourceFiles sourceFiles,
			IDGenerator idGenerator, Func<CodeGenerationPlan> regenerate, string buildListPath,
			Func<CodeGenerationPlan> planRegeneration)
		{
			Database = database ?? throw new ArgumentNullException(nameof(database));
			Host = host ?? throw new ArgumentNullException(nameof(host));
			SourceFiles = sourceFiles ?? throw new ArgumentNullException(nameof(sourceFiles));
			IDGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
			_regenerate = regenerate ?? throw new ArgumentNullException(nameof(regenerate));
			BuildListPath = buildListPath ?? throw new ArgumentNullException(nameof(buildListPath));
			_planRegeneration = planRegeneration ?? throw new ArgumentNullException(nameof(planRegeneration));
		}

		public static AidCommandServices CreateShared()
		{
			return new AidCommandServices(AidRegistryDatabase.Shared, new AidGenerationHost(),
				new AssetDatabaseSourceFiles(false), new IDGenerator(new CryptographicRandomByteSource()),
				AidCodeGeneration.RegenerateAll, AidBuildRegistries.AssetPath, AidCodeGeneration.PlanRegeneration);
		}

		public AidOperations CreateOperations()
		{
			return CreateOperations(false);
		}

		public AidOperations CreateOperations(bool isDryRun)
		{
			return new AidOperations(Database, Host, new AidUndoHistory(), IDGenerator, SourceFiles, true, isDryRun);
		}

		public CodeGenerationPlan Regenerate()
		{
			return _regenerate();
		}

		public CodeGenerationPlan PlanRegeneration()
		{
			return _planRegeneration();
		}
	}
}
