using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AliasScope
	{
		public static readonly AliasScope None = new(string.Empty, string.Empty, false,
			new HashSet<string>(StringComparer.Ordinal));

		public string ClassName { get; }
		public string BaseClassName { get; }
		public bool IsDeleted { get; }
		public HashSet<string> ClassNames { get; }

		private AliasScope(string className, string baseClassName, bool isDeleted, HashSet<string> classNames)
		{
			ClassName = className;
			BaseClassName = baseClassName;
			IsDeleted = isDeleted;
			ClassNames = classNames;
		}

		public static Dictionary<ulong, AliasScope> BuildAll(ValidationContext context, RegistryModel registry)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			var scopes = new Dictionary<ulong, AliasScope>();
			foreach (CategoryModel category in registry.Categories)
			{
				if (!scopes.ContainsKey(category.ID))
				{
					scopes.Add(category.ID, Create(context, category));
				}
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				if (!scopes.ContainsKey(tombstone.ID))
				{
					var classNames = new HashSet<string>(StringComparer.Ordinal) { tombstone.ClassName };
					scopes.Add(tombstone.ID, new AliasScope(tombstone.ClassName, string.Empty, true, classNames));
				}
			}

			return scopes;
		}

		public static AliasScope Find(ValidationContext context, RegistryModel registry, ulong categoryID)
		{
			return BuildAll(context, registry).TryGetValue(categoryID, out AliasScope scope) ? scope : None;
		}

		public static bool IsOldNameError(AliasScope live, AliasScope oldName, bool isReservation,
			bool isOwnerDeleted)
		{
			if (live == null)
			{
				throw new ArgumentNullException(nameof(live));
			}

			if (oldName == null)
			{
				throw new ArgumentNullException(nameof(oldName));
			}

			if (oldName.ClassName.Length == 0 || IsSame(oldName.ClassName, live.ClassName)
				|| IsSame(oldName.ClassName, live.BaseClassName))
			{
				return true;
			}

			return isReservation && !isOwnerDeleted && IsSame(oldName.BaseClassName, live.ClassName);
		}

		public static bool IsStateError(AliasScope live, AliasScope oldName, bool isReservation, bool isOwnerDeleted)
		{
			return IsOldNameError(live, oldName, isReservation, isOwnerDeleted) && !IsInheritedOldName(live, oldName);
		}

		public static bool IsInheritedOldName(AliasScope live, AliasScope oldName)
		{
			if (live == null)
			{
				throw new ArgumentNullException(nameof(live));
			}

			if (oldName == null)
			{
				throw new ArgumentNullException(nameof(oldName));
			}

			return !IsSame(oldName.ClassName, live.ClassName) && IsSame(oldName.ClassName, live.BaseClassName);
		}

		public static bool IsOwnOldName(RegistryModel registry, ulong categoryID, ulong entryID, string alias)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (alias == null)
			{
				throw new ArgumentNullException(nameof(alias));
			}

			EntryModel entry = registry.Categories
				.Where(c => c.ID == categoryID && !c.IsDeleted)
				.SelectMany(c => c.Entries)
				.FirstOrDefault(e => e.ID == entryID);
			if (entry == null)
			{
				return false;
			}

			return entry.ObsoleteAliases.Contains(alias, StringComparer.Ordinal)
				|| registry.ReservedAliases.Any(r => r.CategoryID == categoryID && r.EntryID == entryID
					&& string.Equals(r.Alias, alias, StringComparison.Ordinal));
		}

		public static bool IsDerivedFrom(AliasScope derived, AliasScope baseScope)
		{
			if (derived == null)
			{
				throw new ArgumentNullException(nameof(derived));
			}

			if (baseScope == null)
			{
				throw new ArgumentNullException(nameof(baseScope));
			}

			return !derived.IsDeleted && !IsSame(derived.ClassName, baseScope.ClassName)
				&& IsSame(derived.BaseClassName, baseScope.ClassName);
		}

		public bool IsDeletedOwner(RegistryModel registry, ulong ownerID)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (IsDeleted)
			{
				return true;
			}

			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.ID == ownerID)
				{
					return true;
				}
			}

			return false;
		}

		private static AliasScope Create(ValidationContext context, CategoryModel category)
		{
			var classNames = new HashSet<string>(StringComparer.Ordinal) { category.ClassName };
			AddObsoleteClassNames(classNames, category);
			if (context.IsPartialExtension(category)
				&& context.TryGetBaseCategory(category.ID, out CategoryModel baseCategory))
			{
				AddObsoleteClassNames(classNames, baseCategory);
			}

			return new AliasScope(category.ClassName, FindBaseClassName(context, category), category.IsDeleted,
				classNames);
		}

		private static string FindBaseClassName(ValidationContext context, CategoryModel category)
		{
			if (!category.IsExtension || context.IsPartialExtension(category))
			{
				return string.Empty;
			}

			if (context.TryGetBaseCategory(category.ID, out CategoryModel baseCategory))
			{
				return baseCategory.ClassName;
			}

			return context.TryGetDeletedCategory(category.ID, out CategoryTombstoneModel tombstone)
				? tombstone.ClassName
				: string.Empty;
		}

		private static void AddObsoleteClassNames(HashSet<string> classNames, CategoryModel category)
		{
			foreach (ObsoleteClassModel obsoleteClass in category.ObsoleteClasses)
			{
				classNames.Add(obsoleteClass.ClassName);
			}
		}

		private static bool IsSame(string className, string other)
		{
			return className.Length > 0 && string.Equals(className, other, StringComparison.Ordinal);
		}
	}
}
