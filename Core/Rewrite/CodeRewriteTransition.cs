using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeRewriteTransition
	{
		private readonly Dictionary<string, HashSet<string>> _beforeAssemblies = new(StringComparer.Ordinal);

		public IReadOnlyList<GenerationRegistry> Before { get; }
		public IReadOnlyList<GenerationRegistry> After { get; }
		public GeneratedCategories GeneratedBefore { get; }
		public GeneratedCategories GeneratedAfter { get; }
		public CodeClassTable BeforeClasses { get; }
		public CodeClassTable AfterClasses { get; }
		public IReadOnlyList<EntryRename> EntryRenames { get; }
		public IReadOnlyList<ClassRename> ClassRenames { get; }
		public IReadOnlyList<EntryMove> EntryMoves { get; }
		public IReadOnlyList<string> ClassNames { get; }
		public IReadOnlyList<string> QualifierNames { get; }
		public IReadOnlyList<string> SearchNames { get; }
		public bool HasStoppedRenames { get; }

		public bool HasRenames
		{
			get { return EntryRenames.Count > 0 || ClassRenames.Count > 0 || EntryMoves.Count > 0; }
		}

		public CodeRewriteTransition(IEnumerable<GenerationRegistry> before, IEnumerable<GenerationRegistry> after,
			GeneratedCategories generatedBefore, GeneratedCategories generatedAfter)
		{
			Before = ModelCollections.Copy(before, nameof(before));
			After = ModelCollections.Copy(after, nameof(after));
			GeneratedBefore = generatedBefore ?? throw new ArgumentNullException(nameof(generatedBefore));
			GeneratedAfter = generatedAfter ?? throw new ArgumentNullException(nameof(generatedAfter));
			List<OwnedClass> beforeClasses = CreateClasses(Before);
			List<OwnedClass> afterClasses = CreateClasses(After);
			List<OwnedClass> beforeWithCode = beforeClasses.Where(c => HasCode(c, GeneratedBefore)).ToList();
			BeforeClasses = new CodeClassTable(beforeWithCode.Select(c => c.Class));
			AddAssemblies(beforeWithCode);
			AfterClasses = new CodeClassTable(afterClasses
				.Where(c => HasCode(c, GeneratedAfter))
				.Concat(beforeClasses.Where(c => IsKeptInCode(c)))
				.Select(c => c.Class));
			var stoppedCategoryIDs = new List<ulong>();
			EntryRenames = FindEntryRenames(stoppedCategoryIDs);
			List<FormChange> formChanges = FindFormChanges(stoppedCategoryIDs);
			ClassRenames = FindBaseCategoryRenames(stoppedCategoryIDs)
				.Concat(FindDerivedExtensionRenames(stoppedCategoryIDs))
				.Concat(formChanges.Where(c => !c.IsPartialBefore)
					.Select(c => CreateRename(c.Before, c.After.Category)))
				.ToList();
			EntryMoves = formChanges.Where(c => c.IsPartialBefore).SelectMany(CreateMoves).ToList();
			HasStoppedRenames = stoppedCategoryIDs.Count > 0;
			ClassNames = CollectClassNames();
			QualifierNames = CollectQualifierNames();
			SearchNames = ClassNames.Concat(QualifierNames).Concat(EntryRenames.Select(r => r.OldAlias))
				.Concat(EntryMoves.Select(m => m.Alias))
				.Distinct(StringComparer.Ordinal)
				.OrderBy(n => n, StringComparer.Ordinal)
				.ToList();
		}

		public bool IsGeneratedBeforeIn(string fullName, string assemblyName)
		{
			if (fullName == null)
			{
				throw new ArgumentNullException(nameof(fullName));
			}

			if (assemblyName == null)
			{
				throw new ArgumentNullException(nameof(assemblyName));
			}

			return _beforeAssemblies.TryGetValue(fullName, out HashSet<string> assemblies)
				&& assemblies.Contains(assemblyName);
		}

		private void AddAssemblies(IEnumerable<OwnedClass> ownedClasses)
		{
			foreach (OwnedClass ownedClass in ownedClasses)
			{
				GeneratedClass generatedClass = ownedClass.Class;
				string assemblyName = ownedClass.Registry.TargetAssembly;
				AddAssembly(NamespaceDeclaration.Combine(generatedClass.Namespace, generatedClass.ClassName),
					assemblyName);
				foreach (ObsoleteClassModel obsoleteClass in generatedClass.ObsoleteClasses
					.Concat(generatedClass.ObsoleteParts))
				{
					AddAssembly(NamespaceDeclaration.Combine(obsoleteClass.Namespace, obsoleteClass.ClassName),
						assemblyName);
				}
			}
		}

		private void AddAssembly(string fullName, string assemblyName)
		{
			if (!_beforeAssemblies.TryGetValue(fullName, out HashSet<string> assemblies))
			{
				assemblies = new HashSet<string>(StringComparer.Ordinal);
				_beforeAssemblies.Add(fullName, assemblies);
			}

			assemblies.Add(assemblyName);
		}

		private bool IsKeptInCode(OwnedClass ownedClass)
		{
			GeneratedClass generatedClass = ownedClass.Class;
			return GeneratedBefore.Contains(generatedClass.RegistryGuid, generatedClass.CategoryID)
				&& !GeneratedAfter.Contains(generatedClass.RegistryGuid, generatedClass.CategoryID);
		}

		private List<EntryRename> FindEntryRenames(List<ulong> stoppedCategoryIDs)
		{
			Dictionary<ulong, EntryOwner> afterEntries = ListEntries(After).ToDictionary(e => e.Entry.ID);
			var renames = new List<EntryRename>();
			foreach (EntryOwner owner in ListEntries(Before))
			{
				if (!afterEntries.TryGetValue(owner.Entry.ID, out EntryOwner afterOwner)
					|| string.Equals(owner.Entry.Alias, afterOwner.Entry.Alias, StringComparison.Ordinal)
					|| !IsRewritable(owner.Registry, afterOwner.Registry, owner.Category.ID, stoppedCategoryIDs))
				{
					continue;
				}

				renames.Add(new EntryRename(owner.Entry.ID, owner.Category.ID, owner.Entry.Alias,
					afterOwner.Entry.Alias));
			}

			return renames;
		}

		private List<ClassRename> FindBaseCategoryRenames(List<ulong> stoppedCategoryIDs)
		{
			List<CategoryOwner> afterCategories = ListBaseCategories(After);
			var renames = new List<ClassRename>();
			foreach (CategoryOwner owner in ListBaseCategories(Before))
			{
				CategoryOwner afterOwner = afterCategories.Find(c => c.Category.ID == owner.Category.ID);
				if (afterOwner != null && IsRenamed(owner.Category, afterOwner.Category)
					&& IsRewritable(owner.Registry, afterOwner.Registry, owner.Category.ID, stoppedCategoryIDs))
				{
					renames.Add(CreateRename(owner, afterOwner.Category));
				}
			}

			return renames;
		}

		private List<ClassRename> FindDerivedExtensionRenames(List<ulong> stoppedCategoryIDs)
		{
			List<CategoryOwner> afterExtensions = ListExtensions(After, false);
			var renames = new List<ClassRename>();
			foreach (CategoryOwner owner in ListExtensions(Before, false))
			{
				CategoryOwner afterOwner = afterExtensions.Find(e => IsSameContribution(e, owner));
				if (afterOwner != null && IsRenamed(owner.Category, afterOwner.Category)
					&& IsRewritable(owner.Registry, afterOwner.Registry, owner.Category.ID, stoppedCategoryIDs))
				{
					renames.Add(CreateRename(owner, afterOwner.Category));
				}
			}

			return renames;
		}

		private List<FormChange> FindFormChanges(List<ulong> stoppedCategoryIDs)
		{
			var changes = new List<FormChange>();
			foreach (bool isPartialBefore in new[] { true, false })
			{
				List<CategoryOwner> afterExtensions = ListExtensions(After, !isPartialBefore);
				foreach (CategoryOwner owner in ListExtensions(Before, isPartialBefore))
				{
					CategoryOwner afterOwner = afterExtensions.Find(e => IsSameContribution(e, owner));
					if (afterOwner != null
						&& IsRewritable(owner.Registry, afterOwner.Registry, owner.Category.ID, stoppedCategoryIDs))
					{
						changes.Add(new FormChange(owner, afterOwner, isPartialBefore));
					}
				}
			}

			return changes;
		}

		private static IEnumerable<EntryMove> CreateMoves(FormChange change)
		{
			CategoryModel after = change.After.Category;
			var afterIDs = new HashSet<ulong>(after.Entries.Select(e => e.ID));
			foreach (EntryModel entry in change.Before.Category.Entries)
			{
				if (afterIDs.Contains(entry.ID))
				{
					yield return new EntryMove(entry.ID, after.ID, entry.Alias, after.Namespace, after.ClassName);
				}
			}
		}

		private static bool IsSameContribution(CategoryOwner owner, CategoryOwner other)
		{
			return owner.Category.ID == other.Category.ID
				&& string.Equals(owner.Registry.Path, other.Registry.Path, StringComparison.Ordinal);
		}

		private bool IsRewritable(GenerationRegistry before, GenerationRegistry after, ulong categoryID,
			List<ulong> stoppedCategoryIDs)
		{
			if (!GeneratedBefore.Contains(before.Model.DataGuid, categoryID))
			{
				return false;
			}

			if (GeneratedAfter.Contains(after.Model.DataGuid, categoryID))
			{
				return true;
			}

			stoppedCategoryIDs.Add(categoryID);
			return false;
		}

		private List<string> CollectClassNames()
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (ClassRename rename in ClassRenames)
			{
				names.Add(rename.OldName);
				names.Add(rename.NewName);
			}

			foreach (EntryRename rename in EntryRenames)
			{
				AddReachingClasses(names, BeforeClasses, rename.OldAlias, rename.EntryID);
				AddReachingClasses(names, AfterClasses, rename.NewAlias, rename.EntryID);
			}

			foreach (EntryMove move in EntryMoves)
			{
				AddReachingClasses(names, BeforeClasses, move.Alias, move.EntryID);
				names.Add(move.NewClassName);
			}

			return names.OrderBy(n => n, StringComparer.Ordinal).ToList();
		}

		private List<string> CollectQualifierNames()
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (ClassRename rename in ClassRenames)
			{
				if (!rename.IsNamespaceChanged || rename.OldNamespace.Length == 0 || rename.NewNamespace.Length == 0)
				{
					continue;
				}

				string[] oldSegments = rename.OldNamespace.Split('.');
				string[] newSegments = rename.NewNamespace.Split('.');
				for (int k = 1; k < newSegments.Length && k <= oldSegments.Length
					&& string.Equals(oldSegments[k - 1], newSegments[k - 1], StringComparison.Ordinal); k++)
				{
					names.Add(newSegments[k]);
				}
			}

			return names.OrderBy(n => n, StringComparer.Ordinal).ToList();
		}

		private static void AddReachingClasses(HashSet<string> names, CodeClassTable table, string alias, ulong id)
		{
			foreach (CodeClass codeClass in table.Classes)
			{
				if (table.TryLookup(codeClass, alias, out ulong found) && found == id)
				{
					names.Add(codeClass.Name);
				}
			}
		}

		private static ClassRename CreateRename(CategoryOwner owner, CategoryModel renamed)
		{
			CategoryModel category = owner.Category;
			return new ClassRename(category.ID, category.Namespace, category.ClassName, renamed.Namespace,
				renamed.ClassName, owner.Registry.TargetAssembly);
		}

		private static bool IsRenamed(CategoryModel before, CategoryModel after)
		{
			return !string.Equals(before.ClassName, after.ClassName, StringComparison.Ordinal)
				|| !string.Equals(before.Namespace, after.Namespace, StringComparison.Ordinal);
		}

		private static bool HasCode(OwnedClass ownedClass, GeneratedCategories generated)
		{
			GenerationRegistry registry = ownedClass.Registry;
			return generated.Contains(ownedClass.Class.RegistryGuid, ownedClass.Class.CategoryID)
				|| (registry.IsReadOnly && registry.Model.Settings.IsCodeGenerationEnabled);
		}

		private static List<OwnedClass> CreateClasses(IReadOnlyList<GenerationRegistry> registries)
		{
			var context = new ValidationContext(registries.Select(r => r.Model).ToList());
			var result = new List<OwnedClass>();
			foreach (GenerationRegistry registry in registries)
			{
				foreach (GeneratedClass generatedClass in GeneratedClassFactory.Create(registry.Model, context))
				{
					result.Add(new OwnedClass(registry, generatedClass));
				}
			}

			return result;
		}

		private static List<EntryOwner> ListEntries(IEnumerable<GenerationRegistry> registries)
		{
			var entries = new List<EntryOwner>();
			var ids = new HashSet<ulong>();
			foreach (GenerationRegistry registry in registries)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					foreach (EntryModel entry in category.Entries)
					{
						if (ids.Add(entry.ID))
						{
							entries.Add(new EntryOwner(registry, category, entry));
						}
					}
				}
			}

			return entries;
		}

		private static List<CategoryOwner> ListBaseCategories(IEnumerable<GenerationRegistry> registries)
		{
			var categories = new List<CategoryOwner>();
			var ids = new HashSet<ulong>();
			foreach (GenerationRegistry registry in registries)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					if (!category.IsExtension && ids.Add(category.ID))
					{
						categories.Add(new CategoryOwner(registry, category));
					}
				}
			}

			return categories;
		}

		private static List<CategoryOwner> ListExtensions(IReadOnlyList<GenerationRegistry> registries,
			bool isPartial)
		{
			var context = new ValidationContext(registries.Select(r => r.Model).ToList());
			var extensions = new List<CategoryOwner>();
			foreach (GenerationRegistry registry in registries)
			{
				foreach (CategoryModel category in registry.Model.Categories)
				{
					if (category.IsExtension && !category.IsDeleted
						&& context.IsPartialExtension(category) == isPartial)
					{
						extensions.Add(new CategoryOwner(registry, category));
					}
				}
			}

			return extensions;
		}

		private sealed class OwnedClass
		{
			public GenerationRegistry Registry { get; }
			public GeneratedClass Class { get; }

			public OwnedClass(GenerationRegistry registry, GeneratedClass generatedClass)
			{
				Registry = registry;
				Class = generatedClass;
			}
		}

		private sealed class CategoryOwner
		{
			public GenerationRegistry Registry { get; }
			public CategoryModel Category { get; }

			public CategoryOwner(GenerationRegistry registry, CategoryModel category)
			{
				Registry = registry;
				Category = category;
			}
		}

		private sealed class FormChange
		{
			public CategoryOwner Before { get; }
			public CategoryOwner After { get; }
			public bool IsPartialBefore { get; }

			public FormChange(CategoryOwner before, CategoryOwner after, bool isPartialBefore)
			{
				Before = before;
				After = after;
				IsPartialBefore = isPartialBefore;
			}
		}

		private sealed class EntryOwner
		{
			public GenerationRegistry Registry { get; }
			public CategoryModel Category { get; }
			public EntryModel Entry { get; }

			public EntryOwner(GenerationRegistry registry, CategoryModel category, EntryModel entry)
			{
				Registry = registry;
				Category = category;
				Entry = entry;
			}
		}
	}
}
