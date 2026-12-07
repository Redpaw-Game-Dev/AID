using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal interface IAidGenerationHost
	{
		GenerationEnvironment CollectEnvironment();
		void Apply(CodeGenerationPlan plan);
	}
}
