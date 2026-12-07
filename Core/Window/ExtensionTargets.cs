using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ExtensionTargets
	{
		public static readonly ExtensionTargets None = new(Array.Empty<GenerationRegistry>(),
			Array.Empty<GenerationAssembly>());

		private readonly Dictionary<RegistryModel, GenerationRegistry> _registries = new();
		private readonly Dictionary<string, GenerationAssembly> _assemblies = new(StringComparer.Ordinal);
		private readonly GeneratedCategories _generated;

		public ExtensionTargets(IEnumerable<GenerationRegistry> registries, IEnumerable<GenerationAssembly> assemblies)
			: this(registries, assemblies, GeneratedCategories.None)
		{
		}

		public ExtensionTargets(IEnumerable<GenerationRegistry> registries, IEnumerable<GenerationAssembly> assemblies,
			GeneratedCategories generated)
		{
			_generated = generated ?? throw new ArgumentNullException(nameof(generated));
			foreach (GenerationRegistry registry in ModelCollections.Copy(registries, nameof(registries)))
			{
				_registries.TryAdd(registry.Model, registry);
			}

			foreach (GenerationAssembly assembly in ModelCollections.Copy(assemblies, nameof(assemblies)))
			{
				_assemblies.TryAdd(assembly.Name, assembly);
			}
		}

		public string TargetAssemblyOf(RegistryModel registry)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			return _registries.TryGetValue(registry, out GenerationRegistry found)
				? found.TargetAssembly
				: string.Empty;
		}

		public bool HasGeneratedCode(RegistryModel registry, ulong categoryID)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			return _generated.Contains(registry.DataGuid, categoryID);
		}

		public ExtensionAssemblyCheck Check(RegistryModel registry, ExtensionBase extensionBase, string className)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (extensionBase == null)
			{
				throw new ArgumentNullException(nameof(extensionBase));
			}

			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (!_registries.TryGetValue(registry, out GenerationRegistry extensionRegistry)
				|| !_registries.TryGetValue(extensionBase.Registry, out GenerationRegistry baseRegistry))
			{
				return ExtensionAssemblyCheck.Allowed;
			}

			return ExtensionAssemblyRule.Check(className, extensionBase.ClassName, extensionBase.IsPartial(className),
				extensionRegistry, FindAssembly(extensionRegistry.TargetAssembly), baseRegistry,
				FindAssembly(baseRegistry.TargetAssembly));
		}

		private GenerationAssembly FindAssembly(string name)
		{
			return name.Length > 0 && _assemblies.TryGetValue(name, out GenerationAssembly assembly) ? assembly : null;
		}
	}
}
