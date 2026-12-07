using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class ReservationRelease
	{
		public static RegistryOperationResult ReleaseAlias(RegistryOperationContext context, string path,
			ulong categoryID, ulong ownEntryID, string alias,
			Func<RegistryOperationContext, RegistryOperationResult> operation)
		{
			GenerationRegistry target = context.Find(path);
			if (target == null)
			{
				throw new ArgumentException("The registry is not in the context.", nameof(path));
			}

			var validation = new ValidationContext(context.Models);
			AliasScope liveScope = AliasScope.Find(validation, target.Model, categoryID);
			bool isOwnOldName = AliasScope.IsOwnOldName(target.Model, categoryID, ownEntryID, alias);
			var registries = new List<GenerationRegistry>(context.Registries.Count);
			var released = new List<RegistryChange>();
			foreach (GenerationRegistry registry in context.Registries)
			{
				var scopes = new ReleaseScopes(liveScope, AliasScope.Find(validation, registry.Model, categoryID),
					isOwnOldName, ShieldsOf(validation, registry.Model, categoryID));
				RegistryOperationResult refusal = ReleaseAliasIn(registry, scopes, categoryID, ownEntryID, alias,
					out RegistryModel model);
				if (refusal != null)
				{
					return refusal;
				}

				registries.Add(Track(registry, model, released));
			}

			return Run(context, registries, released, operation);
		}

		public static RegistryOperationResult ReleaseClassName(RegistryOperationContext context, string ownerPath,
			ulong ownCategoryID, string namespaceName, string className,
			Func<RegistryOperationContext, RegistryOperationResult> operation)
		{
			var registries = new List<GenerationRegistry>(context.Registries.Count);
			var released = new List<RegistryChange>();
			foreach (GenerationRegistry registry in context.Registries)
			{
				bool isOwner = ownerPath != null && string.Equals(registry.Path, ownerPath, StringComparison.Ordinal);
				RegistryOperationResult refusal = ReleaseClassNameIn(registry, isOwner ? ownCategoryID : 0,
					namespaceName, className, out RegistryModel model);
				if (refusal != null)
				{
					return refusal;
				}

				registries.Add(Track(registry, model, released));
			}

			return Run(context, registries, released, operation);
		}

		private static GenerationRegistry Track(GenerationRegistry registry, RegistryModel model,
			List<RegistryChange> released)
		{
			if (model == registry.Model)
			{
				return registry;
			}

			GenerationRegistry changed = registry.WithModel(model);
			released.Add(new RegistryChange(changed, false));
			return changed;
		}

		private static RegistryOperationResult Run(RegistryOperationContext context,
			List<GenerationRegistry> registries, List<RegistryChange> released,
			Func<RegistryOperationContext, RegistryOperationResult> operation)
		{
			var releasedContext = new RegistryOperationContext(registries, context.HasUnparsedRegistries,
				context.GeneratedCategories);
			RegistryOperationResult result = operation(releasedContext);
			if (result.IsRefused)
			{
				return result;
			}

			var changes = new List<RegistryChange>(result.Changes);
			foreach (RegistryChange change in released)
			{
				if (!changes.Any(c => string.Equals(c.Path, change.Path, StringComparison.Ordinal)))
				{
					changes.Add(change);
				}
			}

			return RegistryOperationResult.Changed(changes, result.CreatedID);
		}

		private static RegistryOperationResult ReleaseAliasIn(GenerationRegistry registry, ReleaseScopes scopes,
			ulong categoryID, ulong ownEntryID, string alias, out RegistryModel released)
		{
			RegistryModel model = registry.Model;
			released = model;
			if (scopes.IsError(false, false))
			{
				foreach (CategoryModel category in model.Categories.Where(c => c.ID == categoryID))
				{
					foreach (EntryModel entry in category.Entries.Where(e => e.ID != ownEntryID))
					{
						string obsoleteAlias = entry.ObsoleteAliases.FirstOrDefault(a => IsSameName(a, alias));
						if (obsoleteAlias != null)
						{
							return AliasHasObsoleteCode(alias, obsoleteAlias, entry.ID);
						}
					}
				}
			}

			bool isChanged = false;
			var tombstones = new List<EntryTombstoneModel>(model.EntryTombstones.Count);
			foreach (EntryTombstoneModel tombstone in model.EntryTombstones)
			{
				bool isMatch = tombstone.CategoryID == categoryID && tombstone.ID != ownEntryID
					&& IsSameName(tombstone.Alias, alias) && scopes.IsError(!tombstone.HasObsoleteConstant, true);
				if (isMatch && tombstone.HasObsoleteConstant)
				{
					return AliasHasObsoleteCode(alias, tombstone.Alias, tombstone.ID);
				}

				if (!isMatch || !tombstone.IsAliasReserved)
				{
					tombstones.Add(tombstone);
					continue;
				}

				if (scopes.IsShielded(tombstone.Alias, tombstone.ID))
				{
					return AliasHasShield(alias, tombstone.Alias, tombstone.ID);
				}

				if (registry.IsReadOnly)
				{
					return AliasInReadOnly(alias, tombstone.Alias, tombstone.ID, registry.Path);
				}

				tombstones.Add(new EntryTombstoneModel(tombstone.ID, tombstone.CategoryID, tombstone.Alias, false,
					false));
				isChanged = true;
			}

			var reservedAliases = new List<ReservedAliasModel>(model.ReservedAliases.Count);
			foreach (ReservedAliasModel reserved in model.ReservedAliases)
			{
				bool isMatch = reserved.CategoryID == categoryID && reserved.EntryID != ownEntryID
					&& IsSameName(reserved.Alias, alias)
					&& scopes.IsError(true, scopes.OldName.IsDeletedOwner(model, reserved.EntryID));
				if (!isMatch)
				{
					reservedAliases.Add(reserved);
					continue;
				}

				if (scopes.IsShielded(reserved.Alias, reserved.EntryID))
				{
					return AliasHasShield(alias, reserved.Alias, reserved.EntryID);
				}

				if (registry.IsReadOnly)
				{
					return AliasInReadOnly(alias, reserved.Alias, reserved.EntryID, registry.Path);
				}

				isChanged = true;
			}

			if (isChanged)
			{
				released = new RegistryModel(model.DataGuid, model.Settings, model.Categories, tombstones,
					model.CategoryTombstones, reservedAliases, model.ReservedClassNames);
			}

			return null;
		}

		private static RegistryOperationResult ReleaseClassNameIn(GenerationRegistry registry, ulong ownCategoryID,
			string namespaceName, string className, out RegistryModel released)
		{
			RegistryModel model = registry.Model;
			released = model;
			foreach (CategoryModel category in model.Categories.Where(c => !IsOwn(c.ID, ownCategoryID)))
			{
				ObsoleteClassModel obsoleteClass = category.ObsoleteClasses.FirstOrDefault(o =>
					IsSameClass(o.Namespace, o.ClassName, namespaceName, className));
				if (obsoleteClass != null)
				{
					return ClassHasObsoleteCode(className, obsoleteClass.Namespace, obsoleteClass.ClassName,
						category.ID);
				}

				if (category.IsDeleted && IsSameClass(category.Namespace, category.ClassName, namespaceName, className))
				{
					return ClassHasObsoleteCode(className, category.Namespace, category.ClassName, category.ID);
				}
			}

			bool isChanged = false;
			var tombstones = new List<CategoryTombstoneModel>(model.CategoryTombstones.Count);
			foreach (CategoryTombstoneModel tombstone in model.CategoryTombstones)
			{
				bool isMatch = !IsOwn(tombstone.ID, ownCategoryID)
					&& IsSameClass(tombstone.Namespace, tombstone.ClassName, namespaceName, className);
				if (isMatch && tombstone.HasObsoleteClass)
				{
					return ClassHasObsoleteCode(className, tombstone.Namespace, tombstone.ClassName, tombstone.ID);
				}

				if (!isMatch || !tombstone.IsClassNameReserved)
				{
					tombstones.Add(tombstone);
					continue;
				}

				if (registry.IsReadOnly)
				{
					return ClassInReadOnly(className, tombstone.Namespace, tombstone.ClassName, tombstone.ID,
						registry.Path);
				}

				tombstones.Add(new CategoryTombstoneModel(tombstone.ID, tombstone.ClassName, tombstone.Namespace,
					false, false));
				isChanged = true;
			}

			var reservedClassNames = new List<ReservedClassNameModel>(model.ReservedClassNames.Count);
			foreach (ReservedClassNameModel reserved in model.ReservedClassNames)
			{
				bool isMatch = !IsOwn(reserved.CategoryID, ownCategoryID)
					&& IsSameClass(reserved.Namespace, reserved.ClassName, namespaceName, className);
				if (!isMatch)
				{
					reservedClassNames.Add(reserved);
					continue;
				}

				if (registry.IsReadOnly)
				{
					return ClassInReadOnly(className, reserved.Namespace, reserved.ClassName, reserved.CategoryID,
						registry.Path);
				}

				isChanged = true;
			}

			if (isChanged)
			{
				released = new RegistryModel(model.DataGuid, model.Settings, model.Categories, model.EntryTombstones,
					tombstones, model.ReservedAliases, reservedClassNames);
			}

			return null;
		}

		private static RegistryOperationResult AliasHasObsoleteCode(string alias, string oldName, ulong ownerID)
		{
			var format = "Alias '{0}' cannot be reused: '{1}' of ID {2} still has obsolete code. Clean it up first.";
			return RegistryOperationResult.Refused(OperationRefusal.ReservedNameHasObsoleteCode, format, alias,
				oldName, ownerID);
		}

		private static RegistryOperationResult AliasHasShield(string alias, string oldName, ulong ownerID)
		{
			var format = "Alias '{0}' cannot be reused: generated code keeps an obsolete constant '{1}' of ID {2}, so "
				+ "that old code does not reach a constant of the base class. It can be reused once the base class no "
				+ "longer has '{1}'.";
			return RegistryOperationResult.Refused(OperationRefusal.ReservedNameHasObsoleteCode, format, alias,
				oldName, ownerID);
		}

		private static InheritedNameShields ShieldsOf(ValidationContext context, RegistryModel model,
			ulong categoryID)
		{
			CategoryModel category = model.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsDeleted);
			return category == null ? InheritedNameShields.None : InheritedNameShields.For(context, model, category);
		}

		private static RegistryOperationResult AliasInReadOnly(string alias, string oldName, ulong ownerID,
			string path)
		{
			var format = "Alias '{0}' cannot be reused: '{1}' of ID {2} is reserved in the read-only registry {3}, "
				+ "which AID never changes.";
			return RegistryOperationResult.Refused(OperationRefusal.ReservedNameReadOnly, format, alias, oldName,
				ownerID, path);
		}

		private static RegistryOperationResult ClassHasObsoleteCode(string className, string oldNamespace,
			string oldClassName, ulong categoryID)
		{
			var format = "Class name '{0}' cannot be reused: {1} of category {2} still has obsolete code. Clean it "
				+ "up first.";
			return RegistryOperationResult.Refused(OperationRefusal.ReservedNameHasObsoleteCode, format, className,
				OperationTexts.QualifiedClass(oldNamespace, oldClassName), categoryID);
		}

		private static RegistryOperationResult ClassInReadOnly(string className, string oldNamespace,
			string oldClassName, ulong categoryID, string path)
		{
			var format = "Class name '{0}' cannot be reused: {1} of category {2} is reserved in the read-only "
				+ "registry {3}, which AID never changes.";
			return RegistryOperationResult.Refused(OperationRefusal.ReservedNameReadOnly, format, className,
				OperationTexts.QualifiedClass(oldNamespace, oldClassName), categoryID, path);
		}

		private static bool IsOwn(ulong categoryID, ulong ownCategoryID)
		{
			return ownCategoryID != 0 && categoryID == ownCategoryID;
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

		private sealed class ReleaseScopes
		{
			private readonly bool _isOwnOldName;
			private readonly InheritedNameShields _shields;

			public AliasScope Live { get; }
			public AliasScope OldName { get; }

			public ReleaseScopes(AliasScope live, AliasScope oldName, bool isOwnOldName, InheritedNameShields shields)
			{
				_isOwnOldName = isOwnOldName;
				_shields = shields;
				Live = live;
				OldName = oldName;
			}

			public bool IsError(bool isReservation, bool isOwnerDeleted)
			{
				if (_isOwnOldName && AliasScope.IsInheritedOldName(Live, OldName))
				{
					return false;
				}

				return AliasScope.IsOldNameError(Live, OldName, isReservation, isOwnerDeleted);
			}

			public bool IsShielded(string oldName, ulong ownerID)
			{
				return _shields.Contains(oldName, out ulong shieldOwnerID) && shieldOwnerID == ownerID;
			}
		}
	}
}
