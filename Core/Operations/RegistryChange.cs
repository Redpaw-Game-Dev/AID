using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryChange
	{
		public GenerationRegistry Registry { get; }
		public bool IsCreated { get; }
		public bool IsDeleted { get; }

		public string Path
		{
			get { return Registry.Path; }
		}

		public RegistryModel Model
		{
			get { return IsDeleted ? null : Registry.Model; }
		}

		public RegistryChange(GenerationRegistry registry, bool isCreated)
			: this(registry, isCreated, false)
		{
		}

		private RegistryChange(GenerationRegistry registry, bool isCreated, bool isDeleted)
		{
			Registry = registry ?? throw new ArgumentNullException(nameof(registry));
			IsCreated = isCreated;
			IsDeleted = isDeleted;
		}

		public static RegistryChange Deleted(GenerationRegistry registry)
		{
			return new RegistryChange(registry, false, true);
		}
	}
}
