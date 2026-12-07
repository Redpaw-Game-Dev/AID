using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class NameChecks
	{
		private const string CleanUpFirst = "Clean it up first; after that the name can be reused.";

		public static NameCheck CheckAlias(IReadOnlyList<RegistryModel> registries, RegistryModel registry,
			ulong categoryID, ulong entryID, string alias, IReadOnlyCollection<RegistryModel> readOnlyRegistries = null)
		{
			ValidateRegistries(registries, registry);
			if (alias == null)
			{
				throw new ArgumentNullException(nameof(alias));
			}

			CategoryModel contribution = registry.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsDeleted);
			if (contribution == null)
			{
				var message = "The registry has no live contribution to the category.";
				throw new ArgumentException(message, nameof(categoryID));
			}

			EntryModel entry = contribution.Entries.FirstOrDefault(e => e.ID == entryID);
			if (entry != null && string.Equals(entry.Alias, alias, StringComparison.Ordinal))
			{
				return NameCheck.Unchanged;
			}

			if (alias.Length == 0)
			{
				return NameCheck.Error("Enter an alias.");
			}

			var context = new ValidationContext(registries);
			NameRuleViolation violation = NameRules.CheckMemberName(alias, ClassNamesOf(context, contribution));
			if (violation != null)
			{
				return NameCheck.Error("{0}", violation.Message);
			}

			NameCheck warning = NameCheck.Valid;
			var owners = new List<string>();
			AliasScope liveScope = AliasScope.Find(context, registry, categoryID);
			bool isOwnOldName = entry != null && AliasScope.IsOwnOldName(registry, categoryID, entry.ID, alias);
			bool isOwnObsoleteAlias = entry != null && entry.ObsoleteAliases.Contains(alias, StringComparer.Ordinal);
			foreach (RegistryModel other in registries)
			{
				if (context.AreCopies(registry, other))
				{
					continue;
				}

				var target = new AliasTarget(context, contribution, liveScope,
					AliasScope.Find(context, other, categoryID), entryID, alias, isOwnOldName, isOwnObsoleteAlias);
				NameCheck check = CheckAliasIn(other, target, IsReadOnly(readOnlyRegistries, other), owners);
				if (check.State == NameCheckState.Error)
				{
					return check;
				}

				if (check.State == NameCheckState.Warning && warning.State == NameCheckState.Valid)
				{
					warning = check;
				}
			}

			if (owners.Count > 0)
			{
				var format = "Alias '{0}' is reserved in this category by {1}. Enter asks before reusing it: old code "
					+ "that still uses it would then refer to this entry.";
				return NameCheck.Reserved(format, alias, string.Join(", ", owners));
			}

			return warning;
		}

		public static NameCheck CheckClassName(IReadOnlyList<RegistryModel> registries, RegistryModel registry,
			ulong categoryID, string namespaceName, string className,
			IReadOnlyCollection<RegistryModel> readOnlyRegistries = null)
		{
			ValidateRegistries(registries, registry);
			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			CategoryModel category = categoryID == 0
				? null
				: registry.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsExtension);
			if (category != null && string.Equals(category.ClassName, className, StringComparison.Ordinal)
				&& string.Equals(category.Namespace, namespaceName, StringComparison.Ordinal))
			{
				return NameCheck.Unchanged;
			}

			if (className.Length == 0)
			{
				return NameCheck.Error("Enter a class name.");
			}

			NameRuleViolation violation = NameRules.CheckClassName(className);
			if (violation != null)
			{
				return NameCheck.Error("{0}", violation.Message);
			}

			NameCheck namespaceCheck = CheckNamespace(namespaceName, true);
			if (namespaceCheck.State == NameCheckState.Error)
			{
				return namespaceCheck;
			}

			var context = new ValidationContext(registries);
			if (category != null)
			{
				NameCheck memberCheck = CheckMembersOf(registries, category, className);
				if (memberCheck.State == NameCheckState.Error)
				{
					return memberCheck;
				}

				NameCheck extensionCheck = CheckReadOnlyExtensions(category, namespaceName, className,
					readOnlyRegistries);
				if (extensionCheck.State == NameCheckState.Error)
				{
					return extensionCheck;
				}
			}

			var owners = new List<string>();
			foreach (RegistryModel other in registries)
			{
				if (context.AreCopies(registry, other))
				{
					continue;
				}

				ulong ownCategoryID = other == registry && category != null ? category.ID : 0;
				NameCheck check = CheckClassNameIn(context, other, ownCategoryID, namespaceName, className,
					IsReadOnly(readOnlyRegistries, other), owners);
				if (check.State == NameCheckState.Error)
				{
					return check;
				}
			}

			if (owners.Count > 0)
			{
				var format = "Class name '{0}' in namespace '{1}' is reserved by {2}. Enter asks before reusing it: "
					+ "old code that still uses it would then refer to this category.";
				return NameCheck.Reserved(format, className, namespaceName, string.Join(", ", owners));
			}

			return NameCheck.Valid;
		}

		public static NameCheck CheckExtensionClassName(IReadOnlyList<RegistryModel> registries,
			RegistryModel registry, ulong categoryID, string className, ExtensionTargets targets,
			IReadOnlyCollection<RegistryModel> readOnlyRegistries = null)
		{
			ValidateRegistries(registries, registry);
			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (targets == null)
			{
				throw new ArgumentNullException(nameof(targets));
			}

			CategoryModel extension = registry.Categories.FirstOrDefault(c => c.ID == categoryID && c.IsExtension
				&& !c.IsDeleted);
			if (extension != null && string.Equals(extension.ClassName, className, StringComparison.Ordinal))
			{
				return NameCheck.Unchanged;
			}

			if (className.Length == 0)
			{
				return NameCheck.Error("Enter a class name.");
			}

			ExtensionBase extensionBase = ExtensionBase.Find(registries, categoryID);
			if (extensionBase == null)
			{
				return NameCheck.Error("No parsed registry defines the base category {0}.", categoryID);
			}

			bool isPartial = extensionBase.IsPartial(className);
			var owners = new List<string>();
			if (!isPartial)
			{
				NameCheck nameCheck = CheckDerivedClassName(registries, registry, extension, extensionBase, className,
					readOnlyRegistries, owners);
				if (nameCheck.State == NameCheckState.Error)
				{
					return nameCheck;
				}
			}

			ExtensionAssemblyCheck assemblyCheck = targets.Check(registry, extensionBase, className);
			if (assemblyCheck.HasProblem)
			{
				return NameCheck.Error("{0}", assemblyCheck.Message);
			}

			ExtensionFormChange formChange = ExtensionFormChange.Find(registries, registry, categoryID, className,
				targets.HasGeneratedCode(registry, categoryID));
			NameCheck formCheck = formChange != null
				? NameCheck.FormChange("{0}", OperationTexts.FormChangeCheck(formChange))
				: null;
			if (owners.Count > 0)
			{
				var format = "Class name '{0}' in namespace '{1}' is reserved by {2}. Enter asks before reusing it: "
					+ "old code that still uses it would then refer to this extension.";
				NameCheck reserved = NameCheck.Reserved(format, className, extensionBase.Namespace,
					string.Join(", ", owners));
				return formCheck != null ? reserved.WithFormChange(formCheck) : reserved;
			}

			return formCheck ?? NameCheck.Valid;
		}

		public static string DefaultExtensionClassName(IReadOnlyList<RegistryModel> registries,
			RegistryModel registry, string registryFileName, ulong baseCategoryID, ExtensionTargets targets,
			IReadOnlyCollection<RegistryModel> readOnlyRegistries = null)
		{
			ValidateRegistries(registries, registry);
			if (registryFileName == null)
			{
				throw new ArgumentNullException(nameof(registryFileName));
			}

			if (targets == null)
			{
				throw new ArgumentNullException(nameof(targets));
			}

			ExtensionBase extensionBase = ExtensionBase.Find(registries, baseCategoryID);
			if (extensionBase == null)
			{
				return string.Empty;
			}

			string target = targets.TargetAssemblyOf(registry);
			bool isBaseAssembly = target.Length > 0
				&& string.Equals(target, targets.TargetAssemblyOf(extensionBase.Registry), StringComparison.Ordinal);
			if (!registry.Settings.IsCodeGenerationEnabled || isBaseAssembly)
			{
				return extensionBase.ClassName;
			}

			int extensionStart = registryFileName.LastIndexOf('.');
			string stem = extensionStart > 0 ? registryFileName.Substring(0, extensionStart) : registryFileName;
			string className = stem + extensionBase.ClassName;
			NameCheck check = CheckExtensionClassName(registries, registry, baseCategoryID, className,
				ExtensionTargets.None, readOnlyRegistries);
			return check.State == NameCheckState.Valid ? className : string.Empty;
		}

		public static NameCheck CheckNamespace(string namespaceName, bool isRequired)
		{
			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			if (namespaceName.Length == 0)
			{
				return isRequired ? NameCheck.Error("Enter a namespace.") : NameCheck.Valid;
			}

			return IdentifierRules.IsValidNamespace(namespaceName)
				? NameCheck.Valid
				: NameCheck.Error("Namespace '{0}' is not a valid C# namespace.", namespaceName);
		}

		private static NameCheck CheckDerivedClassName(IReadOnlyList<RegistryModel> registries, RegistryModel registry,
			CategoryModel extension, ExtensionBase extensionBase, string className,
			IReadOnlyCollection<RegistryModel> readOnlyRegistries, List<string> owners)
		{
			NameRuleViolation violation = NameRules.CheckClassName(className);
			if (violation != null)
			{
				return NameCheck.Error("{0}", violation.Message);
			}

			if (extension != null)
			{
				NameCheck memberCheck = CheckMembersOf(registries, extension, className);
				if (memberCheck.State == NameCheckState.Error)
				{
					return memberCheck;
				}
			}

			var context = new ValidationContext(registries);
			foreach (RegistryModel other in registries)
			{
				if (context.AreCopies(registry, other))
				{
					continue;
				}

				ulong ownCategoryID = other == registry ? extensionBase.CategoryID : 0;
				NameCheck check = CheckClassNameIn(context, other, ownCategoryID, extensionBase.Namespace, className,
					IsReadOnly(readOnlyRegistries, other), owners);
				if (check.State == NameCheckState.Error)
				{
					return check;
				}
			}

			return NameCheck.Valid;
		}

		private static HashSet<string> ClassNamesOf(ValidationContext context, CategoryModel contribution)
		{
			var classNames = new HashSet<string>(StringComparer.Ordinal) { contribution.ClassName };
			classNames.UnionWith(contribution.ObsoleteClasses.Select(o => o.ClassName));
			if (context.IsPartialExtension(contribution)
				&& context.TryGetBaseCategory(contribution.ID, out CategoryModel baseCategory))
			{
				classNames.UnionWith(baseCategory.ObsoleteClasses.Select(o => o.ClassName));
			}

			return classNames;
		}

		private static NameCheck CheckAliasIn(RegistryModel registry, AliasTarget target, bool isReadOnly,
			List<string> owners)
		{
			NameCheck warning = NameCheck.Valid;
			foreach (CategoryModel category in registry.Categories)
			{
				if (category.ID != target.Contribution.ID)
				{
					continue;
				}

				foreach (EntryModel entry in category.Entries)
				{
					if (entry.ID == target.EntryID)
					{
						continue;
					}

					if (IsSameName(entry.Alias, target.Alias))
					{
						if (string.Equals(category.ClassName, target.Contribution.ClassName, StringComparison.Ordinal))
						{
							var format = "Alias '{0}' is already used by '{1}' (ID {2}) in this class. Aliases are "
								+ "unique in a category, ignoring case.";
							return NameCheck.Error(format, target.Alias, entry.Alias, entry.ID);
						}

						if (warning.State == NameCheckState.Valid)
						{
							var format = "Alias '{0}' is also used by '{1}' (ID {2}) in class {3}. Each constant stays "
								+ "reachable through its own class.";
							warning = NameCheck.Warning(format, target.Alias, entry.Alias, entry.ID,
								category.ClassName);
						}
					}

					string obsoleteAlias = entry.ObsoleteAliases.FirstOrDefault(a => IsSameName(a, target.Alias));
					if (obsoleteAlias == null)
					{
						continue;
					}

					if (target.IsError(false, false))
					{
						var format = "Alias '{0}' still has obsolete code: '{1}' is an old name of ID {2}. "
							+ CleanUpFirst;
						return NameCheck.Error(format, target.Alias, obsoleteAlias, entry.ID);
					}

					warning = OldNameWarning(warning, target, obsoleteAlias, entry.ID);
				}
			}

			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.CategoryID != target.Contribution.ID || tombstone.ID == target.EntryID
					|| !IsSameName(tombstone.Alias, target.Alias))
				{
					continue;
				}

				bool isReservation = !tombstone.HasObsoleteConstant;
				if (isReservation && !tombstone.IsAliasReserved)
				{
					continue;
				}

				NameCheck shieldCheck = CheckNewShield(registry, target, isReservation, true, isReadOnly,
					tombstone.Alias, tombstone.ID);
				if (shieldCheck != null)
				{
					return shieldCheck;
				}

				if (!target.IsError(isReservation, true))
				{
					warning = OldNameWarning(warning, target, tombstone.Alias, tombstone.ID);
					continue;
				}

				if (isReservation && target.IsShielded(registry, tombstone.Alias, tombstone.ID))
				{
					return ShieldedReservation(target, tombstone.Alias, tombstone.ID);
				}

				if (!isReservation)
				{
					var format = "Alias '{0}' still has obsolete code: deleted entry '{1}' (ID {2}) keeps an obsolete "
						+ "constant. " + CleanUpFirst;
					return NameCheck.Error(format, target.Alias, tombstone.Alias, tombstone.ID);
				}

				string owner = Format("deleted entry '{0}' (ID {1})", tombstone.Alias, tombstone.ID);
				NameCheck readOnlyCheck = AddAliasOwner(owners, isReadOnly, target.Alias, owner);
				if (readOnlyCheck != null)
				{
					return readOnlyCheck;
				}
			}

			foreach (ReservedAliasModel reserved in registry.ReservedAliases)
			{
				if (reserved.CategoryID != target.Contribution.ID || reserved.EntryID == target.EntryID
					|| !IsSameName(reserved.Alias, target.Alias))
				{
					continue;
				}

				bool isOwnerDeleted = target.OldNameScope.IsDeletedOwner(registry, reserved.EntryID);
				NameCheck shieldCheck = CheckNewShield(registry, target, true, isOwnerDeleted, isReadOnly,
					reserved.Alias, reserved.EntryID);
				if (shieldCheck != null)
				{
					return shieldCheck;
				}

				if (!target.IsError(true, isOwnerDeleted))
				{
					warning = OldNameWarning(warning, target, reserved.Alias, reserved.EntryID);
					continue;
				}

				if (target.IsShielded(registry, reserved.Alias, reserved.EntryID))
				{
					return ShieldedReservation(target, reserved.Alias, reserved.EntryID);
				}

				string owner = Format("old name '{0}' of ID {1}", reserved.Alias, reserved.EntryID);
				NameCheck readOnlyCheck = AddAliasOwner(owners, isReadOnly, target.Alias, owner);
				if (readOnlyCheck != null)
				{
					return readOnlyCheck;
				}
			}

			return warning;
		}

		private static NameCheck CheckNewShield(RegistryModel registry, AliasTarget target, bool isReservation,
			bool isOwnerDeleted, bool isReadOnly, string oldName, ulong ownerID)
		{
			if (!target.IsNewShield(registry, isReservation, isOwnerDeleted, oldName))
			{
				return null;
			}

			if (isReadOnly)
			{
				var format = "Alias '{0}' is reserved by deleted entry {1} of class {2} in a read-only registry. Its "
					+ "generated code cannot get the constant that keeps old code {2}.{0} on ID {1}, so that code "
					+ "would silently refer to this entry.";
				return NameCheck.Error(format, target.Alias, ownerID, target.OldNameScope.ClassName);
			}

			if (target.OldNameScope.ClassNames.Contains(target.Alias))
			{
				var format = "Alias '{0}' is reserved by deleted entry {1} of class {2}. Its generated code would get "
					+ "a constant '{0}' that keeps old code on ID {1}, and that constant would equal the name of a "
					+ "class it is generated into.";
				return NameCheck.Error(format, target.Alias, ownerID, target.OldNameScope.ClassName);
			}

			return null;
		}

		private static NameCheck ShieldedReservation(AliasTarget target, string oldName, ulong ownerID)
		{
			var format = "Alias '{0}' still has obsolete code: class {1} keeps an obsolete constant '{2}' of ID {3}, "
				+ "so that old code does not reach a constant of its base class. It can be reused once the base "
				+ "class no longer has '{2}'.";
			return NameCheck.Error(format, target.Alias, target.OldNameScope.ClassName, oldName, ownerID);
		}

		private static NameCheck OldNameWarning(NameCheck warning, AliasTarget target, string oldName, ulong ownerID)
		{
			if (warning.State != NameCheckState.Valid)
			{
				return warning;
			}

			var format = "Alias '{0}' matches the old name '{1}' of ID {2} in class {3}. Old code that names class {3} "
				+ "is not redirected to this entry.";
			return NameCheck.Warning(format, target.Alias, oldName, ownerID, target.OldNameScope.ClassName);
		}

		private static NameCheck AddAliasOwner(List<string> owners, bool isReadOnly, string alias, string owner)
		{
			if (isReadOnly)
			{
				var format = "Alias '{0}' is reserved by {1} in a read-only registry, so it cannot be released.";
				return NameCheck.Error(format, alias, owner);
			}

			owners.Add(owner);
			return null;
		}

		private static NameCheck CheckMembersOf(IReadOnlyList<RegistryModel> registries, CategoryModel category,
			string className)
		{
			var context = new ValidationContext(registries);
			foreach (RegistryModel registry in registries)
			{
				foreach (CategoryModel contribution in registry.Categories)
				{
					bool isSameClass = contribution.ID == category.ID
						&& string.Equals(contribution.ClassName, category.ClassName, StringComparison.Ordinal);
					if (!isSameClass)
					{
						continue;
					}

					foreach (EntryModel entry in contribution.Entries)
					{
						if (string.Equals(entry.Alias, className, StringComparison.Ordinal)
							|| entry.ObsoleteAliases.Contains(className, StringComparer.Ordinal))
						{
							return MemberConflict(className, entry.ID);
						}
					}

					EntryTombstoneModel tombstone = registry.EntryTombstones.FirstOrDefault(t =>
						t.CategoryID == category.ID && t.HasObsoleteConstant
						&& string.Equals(t.Alias, className, StringComparison.Ordinal));
					if (tombstone != null)
					{
						return MemberConflict(className, tombstone.ID);
					}

					InheritedNameShields shields = InheritedNameShields.For(context, registry, contribution);
					if (shields.Contains(className, out ulong ownerID))
					{
						return MemberConflict(className, ownerID);
					}
				}
			}

			return NameCheck.Valid;
		}

		private static NameCheck CheckReadOnlyExtensions(CategoryModel category, string namespaceName,
			string className, IReadOnlyCollection<RegistryModel> readOnlyRegistries)
		{
			if (readOnlyRegistries == null)
			{
				return NameCheck.Valid;
			}

			bool isNamespaceChanged = !string.Equals(category.Namespace, namespaceName, StringComparison.Ordinal);
			bool isClassChanged = !string.Equals(category.ClassName, className, StringComparison.Ordinal);
			foreach (RegistryModel registry in readOnlyRegistries)
			{
				CategoryModel extension = registry.Categories.FirstOrDefault(c => c.IsExtension && c.ID == category.ID);
				if (extension == null)
				{
					continue;
				}

				if (isNamespaceChanged)
				{
					var format = "The namespace of {0} cannot change: a read-only registry extends it with {1}, which "
						+ "could not move with it.";
					return NameCheck.Error(format, category.ClassName, extension.ClassName);
				}

				if (isClassChanged && string.Equals(extension.ClassName, category.ClassName, StringComparison.Ordinal))
				{
					var format = "{0} cannot be renamed: a read-only registry extends it as a partial part, which "
						+ "could not be renamed with it.";
					return NameCheck.Error(format, category.ClassName);
				}
			}

			return NameCheck.Valid;
		}

		private static NameCheck MemberConflict(string className, ulong entryID)
		{
			var format = "Class name '{0}' equals a constant of ID {1} that is generated into the class.";
			return NameCheck.Error(format, className, entryID);
		}

		private static NameCheck CheckClassNameIn(ValidationContext context, RegistryModel registry,
			ulong ownCategoryID, string namespaceName, string className, bool isReadOnly, List<string> owners)
		{
			foreach (CategoryModel category in registry.Categories)
			{
				bool isOwn = ownCategoryID != 0 && category.ID == ownCategoryID;
				if (!isOwn && !context.IsPartialExtension(category)
					&& IsSameClass(category.Namespace, category.ClassName, namespaceName, className))
				{
					if (category.IsExtension && category.IsDeleted)
					{
						var deletedFormat = "Class name '{0}' still has obsolete code: deleted extension {1} of "
							+ "category {2} is still generated. " + CleanUpFirst;
						return NameCheck.Error(deletedFormat, className,
							OperationTexts.QualifiedClass(category.Namespace, category.ClassName), category.ID);
					}

					var format = "Class {0}.{1} already exists (category {2}). Class names are unique in a namespace, "
						+ "ignoring case.";
					return NameCheck.Error(format, category.Namespace, category.ClassName, category.ID);
				}

				foreach (ObsoleteClassModel obsoleteClass in category.ObsoleteClasses)
				{
					if (!IsSameClass(obsoleteClass.Namespace, obsoleteClass.ClassName, namespaceName, className))
					{
						continue;
					}

					if (!isOwn)
					{
						var obsoleteFormat = "Class name '{0}' still has obsolete code: {1} is an old class of "
							+ "category {2}. " + CleanUpFirst;
						string obsoleteName = OperationTexts.QualifiedClass(obsoleteClass.Namespace,
							obsoleteClass.ClassName);
						return NameCheck.Error(obsoleteFormat, className, obsoleteName, category.ID);
					}

					if (!string.Equals(obsoleteClass.ClassName, className, StringComparison.Ordinal))
					{
						var format = "Class name '{0}' differs only by case from the old name {1} of this category.";
						return NameCheck.Error(format, className, obsoleteClass.ClassName);
					}
				}
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				if (!IsSameClass(tombstone.Namespace, tombstone.ClassName, namespaceName, className))
				{
					continue;
				}

				if (tombstone.HasObsoleteClass)
				{
					var format = "Class name '{0}' still has obsolete code: deleted category {1} keeps its obsolete "
						+ "class. " + CleanUpFirst;
					return NameCheck.Error(format, className, tombstone.ID);
				}

				if (tombstone.IsClassNameReserved)
				{
					string owner = Format("deleted category {0} (ID {1})",
						OperationTexts.QualifiedClass(tombstone.Namespace, tombstone.ClassName), tombstone.ID);
					NameCheck readOnlyCheck = AddClassOwner(owners, isReadOnly, className, owner);
					if (readOnlyCheck != null)
					{
						return readOnlyCheck;
					}
				}
			}

			foreach (ReservedClassNameModel reserved in registry.ReservedClassNames)
			{
				bool isOwn = ownCategoryID != 0 && reserved.CategoryID == ownCategoryID;
				if (!isOwn && IsSameClass(reserved.Namespace, reserved.ClassName, namespaceName, className))
				{
					string owner = Format("old name {0} of category {1}",
						OperationTexts.QualifiedClass(reserved.Namespace, reserved.ClassName), reserved.CategoryID);
					NameCheck readOnlyCheck = AddClassOwner(owners, isReadOnly, className, owner);
					if (readOnlyCheck != null)
					{
						return readOnlyCheck;
					}
				}
			}

			return NameCheck.Valid;
		}

		private static NameCheck AddClassOwner(List<string> owners, bool isReadOnly, string className, string owner)
		{
			if (isReadOnly)
			{
				var format = "Class name '{0}' is reserved by {1} in a read-only registry, so it cannot be released.";
				return NameCheck.Error(format, className, owner);
			}

			owners.Add(owner);
			return null;
		}

		private static bool IsReadOnly(IReadOnlyCollection<RegistryModel> readOnlyRegistries, RegistryModel registry)
		{
			return readOnlyRegistries != null && readOnlyRegistries.Contains(registry);
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}

		private static bool IsSameName(string name, string other)
		{
			return name.Length > 0 && string.Equals(name, other, StringComparison.OrdinalIgnoreCase);
		}

		private static bool IsSameClass(string namespaceName, string className, string otherNamespace,
			string otherClassName)
		{
			return string.Equals(namespaceName, otherNamespace, StringComparison.Ordinal)
				&& string.Equals(className, otherClassName, StringComparison.OrdinalIgnoreCase);
		}

		private static void ValidateRegistries(IReadOnlyList<RegistryModel> registries, RegistryModel registry)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (!registries.Contains(registry))
			{
				throw new ArgumentException("The registry is not in the list.", nameof(registry));
			}
		}

		private sealed class AliasTarget
		{
			private readonly ValidationContext _context;

			public CategoryModel Contribution { get; }
			public AliasScope LiveScope { get; }
			public AliasScope OldNameScope { get; }
			public ulong EntryID { get; }
			public string Alias { get; }
			public bool IsOwnOldName { get; }
			public bool IsOwnObsoleteAlias { get; }

			public AliasTarget(ValidationContext context, CategoryModel contribution, AliasScope liveScope,
				AliasScope oldNameScope, ulong entryID, string alias, bool isOwnOldName, bool isOwnObsoleteAlias)
			{
				_context = context;
				Contribution = contribution;
				LiveScope = liveScope;
				OldNameScope = oldNameScope;
				EntryID = entryID;
				Alias = alias;
				IsOwnOldName = isOwnOldName;
				IsOwnObsoleteAlias = isOwnObsoleteAlias;
			}

			public bool IsError(bool isReservation, bool isOwnerDeleted)
			{
				if (IsOwnOldName && AliasScope.IsInheritedOldName(LiveScope, OldNameScope))
				{
					return false;
				}

				return AliasScope.IsOldNameError(LiveScope, OldNameScope, isReservation, isOwnerDeleted);
			}

			public bool IsNewShield(RegistryModel registry, bool isReservation, bool isOwnerDeleted, string oldName)
			{
				return !IsOwnObsoleteAlias && isReservation && isOwnerDeleted
					&& registry.Settings.IsCodeGenerationEnabled
					&& string.Equals(Alias, oldName, StringComparison.Ordinal)
					&& AliasScope.IsDerivedFrom(OldNameScope, LiveScope);
			}

			public bool IsShielded(RegistryModel registry, string oldName, ulong ownerID)
			{
				CategoryModel category = registry.Categories.FirstOrDefault(c => c.ID == Contribution.ID
					&& !c.IsDeleted);
				return category != null
					&& InheritedNameShields.For(_context, registry, category).Contains(oldName, out ulong shieldOwnerID)
					&& shieldOwnerID == ownerID;
			}
		}
	}
}
