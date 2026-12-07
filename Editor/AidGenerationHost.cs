using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidGenerationHost : IAidGenerationHost
	{
		public GenerationEnvironment CollectEnvironment()
		{
			return AidCodeGeneration.CollectEnvironment();
		}

		public void Apply(CodeGenerationPlan plan)
		{
			AidCodePlanApplier.Apply(plan);
		}
	}
}
