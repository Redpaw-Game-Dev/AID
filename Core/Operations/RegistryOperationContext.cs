using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryOperationContext
	{
		public IReadOnlyList<GenerationRegistry> Registries { get; }
		public IReadOnlyList<RegistryModel> Models { get; }
		public bool HasUnparsedRegistries { get; }
		public GeneratedCategories GeneratedCategories { get; }

		public RegistryOperationContext(IEnumerable<GenerationRegistry> registries, bool hasUnparsedRegistries,
			GeneratedCategories generatedCategories)
		{
			Registries = ModelCollections.Copy(registries, nameof(registries));
			GeneratedCategories = generatedCategories ?? throw new ArgumentNullException(nameof(generatedCategories));
			HasUnparsedRegistries = hasUnparsedRegistries;
			var paths = new HashSet<string>(StringComparer.Ordinal);
			var models = new List<RegistryModel>(Registries.Count);
			foreach (GenerationRegistry registry in Registries)
			{
				if (!paths.Add(registry.Path))
				{
					var message = "The same registry path is passed more than once.";
					throw new ArgumentException(message, nameof(registries));
				}

				models.Add(registry.Model);
			}

			Models = models;
		}

		public GenerationRegistry Find(string path)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			foreach (GenerationRegistry registry in Registries)
			{
				if (string.Equals(registry.Path, path, StringComparison.Ordinal))
				{
					return registry;
				}
			}

			return null;
		}

		public bool HasGeneratedCode(RegistryModel registry, ulong categoryID)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			return GeneratedCategories.Contains(registry.DataGuid, categoryID);
		}
	}
}
