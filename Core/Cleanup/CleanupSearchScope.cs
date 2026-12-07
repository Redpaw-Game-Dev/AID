using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CleanupSearchScope
	{
		public IReadOnlyList<string> SearchNames { get; }
		public IReadOnlyList<string> TargetAssemblies { get; }

		private CleanupSearchScope(IEnumerable<string> searchNames, IEnumerable<string> targetAssemblies)
		{
			SearchNames = searchNames.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
			TargetAssemblies = targetAssemblies.Distinct(StringComparer.Ordinal)
				.OrderBy(a => a, StringComparer.Ordinal)
				.ToList();
		}

		public static CleanupSearchScope Create(IReadOnlyList<GenerationRegistry> registries,
			GeneratedCategories generated, IReadOnlyList<CleanupItem> items)
		{
			return Create(new CurrentCodeClasses(registries, generated), items);
		}

		public static CleanupSearchScope Create(CurrentCodeClasses classes, IReadOnlyList<CleanupItem> items)
		{
			if (classes == null)
			{
				throw new ArgumentNullException(nameof(classes));
			}

			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			var names = new List<string>();
			var assemblies = new List<string>();
			foreach (CleanupItem item in items)
			{
				if (item.IsConstant)
				{
					names.Add(item.Name);
					foreach (CodeClass codeClass in classes.ClassesReaching(item.Name, item.EntryID))
					{
						names.Add(codeClass.Name);
						assemblies.AddRange(classes.AssembliesOf(codeClass.FullName));
					}
				}
				else if (item.IsClass)
				{
					names.Add(item.Name);
					assemblies.AddRange(classes.AssembliesOf(item.FullName));
				}
			}

			return new CleanupSearchScope(names, assemblies);
		}
	}
}
