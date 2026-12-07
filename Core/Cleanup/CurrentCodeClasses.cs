using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CurrentCodeClasses
	{
		private readonly Dictionary<string, SortedSet<string>> _assemblies = new(StringComparer.Ordinal);

		public CodeClassTable Table { get; }

		public CurrentCodeClasses(IReadOnlyList<GenerationRegistry> registries, GeneratedCategories generated)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (generated == null)
			{
				throw new ArgumentNullException(nameof(generated));
			}

			var context = new ValidationContext(registries.Select(r => r.Model).ToList());
			var classes = new List<GeneratedClass>();
			foreach (GenerationRegistry registry in registries)
			{
				bool shipsCode = registry.IsReadOnly && registry.Model.Settings.IsCodeGenerationEnabled;
				foreach (GeneratedClass generatedClass in GeneratedClassFactory.Create(registry.Model, context))
				{
					if (!shipsCode && !generated.Contains(generatedClass.RegistryGuid, generatedClass.CategoryID))
					{
						continue;
					}

					classes.Add(generatedClass);
					AddAssembly(generatedClass.Namespace, generatedClass.ClassName, registry.TargetAssembly);
					foreach (ObsoleteClassModel obsoleteClass in generatedClass.ObsoleteClasses
						.Concat(generatedClass.ObsoleteParts))
					{
						AddAssembly(obsoleteClass.Namespace, obsoleteClass.ClassName, registry.TargetAssembly);
					}
				}
			}

			Table = new CodeClassTable(classes);
		}

		public IReadOnlyCollection<string> AssembliesOf(string fullName)
		{
			if (fullName == null)
			{
				throw new ArgumentNullException(nameof(fullName));
			}

			return _assemblies.TryGetValue(fullName, out SortedSet<string> assemblies)
				? assemblies
				: (IReadOnlyCollection<string>)Array.Empty<string>();
		}

		public IEnumerable<CodeClass> ClassesReaching(string name, ulong id)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			return Table.Classes.Where(c => Table.MayFind(c, name, id));
		}

		private void AddAssembly(string namespaceName, string className, string assemblyName)
		{
			string fullName = NamespaceDeclaration.Combine(namespaceName, className);
			if (!_assemblies.TryGetValue(fullName, out SortedSet<string> assemblies))
			{
				assemblies = new SortedSet<string>(StringComparer.Ordinal);
				_assemblies.Add(fullName, assemblies);
			}

			if (assemblyName.Length > 0)
			{
				assemblies.Add(assemblyName);
			}
		}
	}
}
