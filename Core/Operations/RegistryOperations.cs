using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class RegistryOperations
	{
		public static RegistryOperationResult CreateRegistry(RegistryOperationContext context, string path,
			string fileName, string folderAssembly, string namespaceName)
		{
			ValidateContext(context);
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			if (context.Registries.Any(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase)))
			{
				return RegistryOperationResult.Refused(OperationRefusal.RegistryExists, "Registry {0} already exists.",
					path);
			}

			var settings = new RegistrySettings(namespaceName, string.Empty, true, true);
			var model = new RegistryModel(NewDataGuid(context, Guid.Empty), settings, Array.Empty<CategoryModel>(),
				Array.Empty<EntryTombstoneModel>(), Array.Empty<CategoryTombstoneModel>(),
				Array.Empty<ReservedAliasModel>(), Array.Empty<ReservedClassNameModel>());
			var registry = new GenerationRegistry(model, fileName, path, false, folderAssembly);
			return RegistryOperationResult.Changed(new[] { new RegistryChange(registry, true) }, 0);
		}

		public static RegistryOperationResult NewIdentity(RegistryOperationContext context, string path,
			IDGenerator idGenerator)
		{
			ValidateContext(context);
			ValidateGenerator(idGenerator);
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			RegistryModel model = registry.Model;
			HashSet<ulong> usedIDs = IDGenerator.CollectUsedIDs(context.Models);
			var newIDs = new Dictionary<ulong, ulong>();
			var categories = new List<CategoryModel>();
			foreach (CategoryModel category in model.Categories)
			{
				if (category.IsDeleted)
				{
					continue;
				}

				ulong categoryID = category.IsExtension
					? category.ID
					: MapID(newIDs, category.ID, idGenerator, usedIDs);
				var entries = new List<EntryModel>(category.Entries.Count);
				foreach (EntryModel entry in category.Entries)
				{
					entries.Add(new EntryModel(MapID(newIDs, entry.ID, idGenerator, usedIDs), entry.Alias,
						Array.Empty<string>()));
				}

				categories.Add(new CategoryModel(categoryID, category.ClassName, category.Namespace,
					category.IsExtension, false, Array.Empty<ObsoleteClassModel>(), entries));
			}

			var newModel = new RegistryModel(NewDataGuid(context, model.DataGuid), model.Settings, categories,
				Array.Empty<EntryTombstoneModel>(), Array.Empty<CategoryTombstoneModel>(),
				Array.Empty<ReservedAliasModel>(), Array.Empty<ReservedClassNameModel>());
			return Changed(registry, newModel, 0);
		}

		public static RegistryOperationResult AddCategory(RegistryOperationContext context, string path,
			string className, IDGenerator idGenerator, bool releaseReservations = false)
		{
			ValidateContext(context);
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			return AddCategory(context, path, className, registry.Model.Settings.Namespace, idGenerator,
				releaseReservations);
		}

		public static RegistryOperationResult AddCategory(RegistryOperationContext context, string path,
			string className, string namespaceName, IDGenerator idGenerator, bool releaseReservations = false)
		{
			ValidateContext(context);
			ValidateGenerator(idGenerator);
			ValidateName(className, nameof(className));
			ValidateName(namespaceName, nameof(namespaceName));
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			if (releaseReservations)
			{
				return ReservationRelease.ReleaseClassName(context, null, 0, namespaceName, className,
					c => AddCategory(c, path, className, namespaceName, idGenerator));
			}

			RegistryModel model = registry.Model;
			ulong id = idGenerator.Generate(context.Models);
			var category = new CategoryModel(id, className, namespaceName, false, false,
				Array.Empty<ObsoleteClassModel>(), Array.Empty<EntryModel>());
			RegistryModel newModel = WithCategories(model, model.Categories.Append(category));
			return Changed(registry, newModel, id);
		}

		public static RegistryOperationResult RenameCategory(RegistryOperationContext context, string path,
			ulong categoryID, string className, string namespaceName, bool releaseReservations = false)
		{
			ValidateContext(context);
			ValidateName(className, nameof(className));
			ValidateName(namespaceName, nameof(namespaceName));
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			if (releaseReservations)
			{
				return ReservationRelease.ReleaseClassName(context, path, categoryID, namespaceName, className,
					c => RenameCategory(c, path, categoryID, className, namespaceName));
			}

			if (context.HasUnparsedRegistries)
			{
				var format = "Category {0} cannot be renamed while a registry file fails to parse: a partial "
					+ "extension in that file could not be renamed with it. Fix the file first.";
				return RegistryOperationResult.Refused(OperationRefusal.UnparsedRegistries, format, categoryID);
			}

			RegistryModel model = registry.Model;
			CategoryModel category = model.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsExtension);
			if (category == null)
			{
				var format = "Registry {0} defines no category {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, path, categoryID);
			}

			bool isClassChanged = !string.Equals(category.ClassName, className, StringComparison.Ordinal);
			bool isNamespaceChanged = !string.Equals(category.Namespace, namespaceName, StringComparison.Ordinal);
			if (!isClassChanged && !isNamespaceChanged)
			{
				var format = "Category {0}.{1} already has this name.";
				return RegistryOperationResult.Refused(OperationRefusal.NameUnchanged, format, category.Namespace,
					category.ClassName);
			}

			List<GenerationRegistry> movedRegistries = context.Registries
				.Where(r => r.Model.Categories.Any(c => c.IsExtension && c.ID == categoryID
					&& (isNamespaceChanged || IsPartialPart(c, category))))
				.ToList();
			List<GenerationRegistry> readOnlyRegistries = movedRegistries.Where(r => r.IsReadOnly).ToList();
			if (readOnlyRegistries.Count > 0)
			{
				string format = isNamespaceChanged
					? "The namespace of {0} cannot change: read-only registries extend it, and their extensions "
						+ "could not move with it, because extensions share the base namespace: {1}."
					: "Category {0} cannot be renamed: read-only registries extend it as partial parts and could not "
						+ "be renamed with it: {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.ExtensionReadOnly, format, category.ClassName,
					JoinPaths(readOnlyRegistries));
			}

			bool hasGeneratedCode = context.HasGeneratedCode(model, categoryID);
			bool isCaseOnly = !isNamespaceChanged
				&& string.Equals(category.ClassName, className, StringComparison.OrdinalIgnoreCase);
			if (isCaseOnly && hasGeneratedCode)
			{
				var format = "{0} cannot be renamed to {1}: the category has generated code, and its obsolete class "
					+ "would differ from the new class only by case.";
				return RegistryOperationResult.Refused(OperationRefusal.CaseOnlyRenameWithGeneratedCode, format,
					category.ClassName, className);
			}

			var changes = new List<RegistryChange>
			{
				new RegistryChange(registry.WithModel(RenameContribution(model, category, className, namespaceName,
					hasGeneratedCode)), false)
			};
			foreach (GenerationRegistry movedRegistry in movedRegistries)
			{
				RegistryModel movedModel = movedRegistry.Model;
				CategoryModel extension = movedModel.Categories.First(c => c.IsExtension && c.ID == categoryID);
				RegistryModel newModel = IsPartialPart(extension, category)
					? ReplaceCategory(movedModel, extension, WithName(extension, className, namespaceName,
						extension.ObsoleteClasses))
					: MoveDerivedExtension(movedModel, extension, namespaceName,
						context.HasGeneratedCode(movedModel, categoryID));
				changes.Add(new RegistryChange(movedRegistry.WithModel(newModel), false));
			}

			return RegistryOperationResult.Changed(changes, 0);
		}

		public static RegistryOperationResult AddEntry(RegistryOperationContext context, string path,
			ulong categoryID, string alias, IDGenerator idGenerator, bool releaseReservations = false)
		{
			ValidateContext(context);
			ValidateGenerator(idGenerator);
			ValidateName(alias, nameof(alias));
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			if (releaseReservations)
			{
				return ReservationRelease.ReleaseAlias(context, path, categoryID, 0, alias,
					c => AddEntry(c, path, categoryID, alias, idGenerator));
			}

			RegistryModel model = registry.Model;
			CategoryModel category = model.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsDeleted);
			if (category == null)
			{
				var format = "Registry {0} has no live contribution to category {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, path, categoryID);
			}

			ulong id = idGenerator.Generate(context.Models);
			var entry = new EntryModel(id, alias, Array.Empty<string>());
			CategoryModel newCategory = WithEntries(category, category.Entries.Append(entry));
			return Changed(registry, ReplaceCategory(model, category, newCategory), id);
		}

		public static RegistryOperationResult AddEntries(RegistryOperationContext context, string path,
			ulong categoryID, IReadOnlyList<string> aliases, IDGenerator idGenerator)
		{
			ValidateContext(context);
			ValidateGenerator(idGenerator);
			ValidateAliases(aliases);
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			RegistryModel model = registry.Model;
			CategoryModel category = model.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsDeleted);
			if (category == null)
			{
				var format = "Registry {0} has no live contribution to category {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, path, categoryID);
			}

			HashSet<ulong> usedIDs = IDGenerator.CollectUsedIDs(context.Models);
			var entries = new List<EntryModel>(category.Entries);
			foreach (string alias in aliases)
			{
				entries.Add(new EntryModel(idGenerator.GenerateInto(usedIDs), alias, Array.Empty<string>()));
			}

			return Changed(registry, ReplaceCategory(model, category, WithEntries(category, entries)), 0);
		}

		public static RegistryOperationResult RenameEntry(RegistryOperationContext context, string path,
			ulong entryID, string alias, bool releaseReservations = false)
		{
			ValidateContext(context);
			ValidateName(alias, nameof(alias));
			RegistryOperationResult refusal = FindEntry(context, path, entryID, out GenerationRegistry registry,
				out CategoryModel category, out EntryModel entry);
			if (refusal != null)
			{
				return refusal;
			}

			if (releaseReservations)
			{
				return ReservationRelease.ReleaseAlias(context, path, category.ID, entryID, alias,
					c => RenameEntry(c, path, entryID, alias));
			}

			if (string.Equals(entry.Alias, alias, StringComparison.Ordinal))
			{
				var format = "Entry {0}.{1} already has this alias.";
				return RegistryOperationResult.Refused(OperationRefusal.NameUnchanged, format, category.ClassName,
					entry.Alias);
			}

			RegistryModel model = registry.Model;
			List<string> obsoleteAliases = entry.ObsoleteAliases
				.Where(a => !string.Equals(a, alias, StringComparison.Ordinal))
				.ToList();
			if (context.HasGeneratedCode(model, category.ID) && !obsoleteAliases.Contains(entry.Alias))
			{
				obsoleteAliases.Add(entry.Alias);
			}

			var newEntry = new EntryModel(entry.ID, alias, obsoleteAliases);
			CategoryModel newCategory = WithEntries(category, category.Entries.Select(e => e == entry ? newEntry : e));
			IEnumerable<ReservedAliasModel> reservedAliases = model.ReservedAliases
				.Where(r => !IsOwnReservation(r, category.ID, entry.ID, alias));
			RegistryModel newModel = WithHistory(ReplaceCategory(model, category, newCategory), model.EntryTombstones,
				reservedAliases);
			return Changed(registry, newModel, 0);
		}

		public static RegistryOperationResult DeleteEntry(RegistryOperationContext context, string path,
			ulong entryID)
		{
			ValidateContext(context);
			RegistryOperationResult refusal = FindEntry(context, path, entryID, out GenerationRegistry registry,
				out CategoryModel category, out EntryModel entry);
			if (refusal != null)
			{
				return refusal;
			}

			RegistryModel model = registry.Model;
			bool hasGeneratedCode = context.HasGeneratedCode(model, category.ID);
			CategoryModel newCategory = WithEntries(category, category.Entries.Where(e => e != entry));
			var tombstone = new EntryTombstoneModel(entry.ID, category.ID, entry.Alias, hasGeneratedCode,
				hasGeneratedCode);
			IEnumerable<ReservedAliasModel> reservedAliases = hasGeneratedCode
				? model.ReservedAliases.Concat(entry.ObsoleteAliases
					.Select(a => new ReservedAliasModel(category.ID, entry.ID, a)))
				: model.ReservedAliases;
			RegistryModel newModel = WithHistory(ReplaceCategory(model, category, newCategory),
				model.EntryTombstones.Append(tombstone), reservedAliases);
			return Changed(registry, newModel, 0);
		}

		public static RegistryOperationResult DeleteCategory(RegistryOperationContext context, string path,
			ulong categoryID)
		{
			ValidateContext(context);
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			if (context.HasUnparsedRegistries)
			{
				var format = "Category {0} cannot be deleted while a registry file fails to parse: that file may "
					+ "extend it. Fix the file first.";
				return RegistryOperationResult.Refused(OperationRefusal.UnparsedRegistries, format, categoryID);
			}

			RegistryModel model = registry.Model;
			CategoryModel category = model.Categories.FirstOrDefault(c => c.ID == categoryID && !c.IsExtension);
			if (category == null)
			{
				var format = "Registry {0} defines no category {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, path, categoryID);
			}

			IReadOnlyList<RegistryModel> extending = DeletionLinks.FindLiveExtensions(context.Models, model,
				categoryID);
			if (extending.Count > 0)
			{
				var format = "Category {0} cannot be deleted while other registries extend it: {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryHasExtensions, format,
					category.ClassName, JoinPaths(RegistriesOf(context, extending)));
			}

			bool hasGeneratedCode = context.HasGeneratedCode(model, categoryID);
			return Changed(registry, TombstoneCategory(model, category, hasGeneratedCode), 0);
		}

		public static RegistryOperationResult AddExtension(RegistryOperationContext context, string path,
			ulong baseCategoryID, string className, bool releaseReservations = false)
		{
			ValidateContext(context);
			ValidateName(className, nameof(className));
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			refusal = FindExtensionBase(context, registry, baseCategoryID, out CategoryModel baseCategory);
			if (refusal != null)
			{
				return refusal;
			}

			string namespaceName = baseCategory.Namespace;
			bool isPartial = string.Equals(className, baseCategory.ClassName, StringComparison.Ordinal);
			if (releaseReservations && !isPartial)
			{
				return ReservationRelease.ReleaseClassName(context, path, baseCategoryID, namespaceName, className,
					c => AddExtension(c, path, baseCategoryID, className));
			}

			RegistryModel model = registry.Model;
			var extension = new CategoryModel(baseCategoryID, className, namespaceName, true, false,
				Array.Empty<ObsoleteClassModel>(), Array.Empty<EntryModel>());
			IEnumerable<ReservedClassNameModel> reservedClassNames = model.ReservedClassNames
				.Where(r => r.CategoryID != baseCategoryID
					|| !IsSameClass(r.Namespace, r.ClassName, namespaceName, className));
			var newModel = new RegistryModel(model.DataGuid, model.Settings, model.Categories.Append(extension),
				model.EntryTombstones, model.CategoryTombstones, model.ReservedAliases, reservedClassNames);
			return Changed(registry, newModel, 0);
		}

		public static RegistryOperationResult RenameExtension(RegistryOperationContext context, string path,
			ulong categoryID, string className, bool releaseReservations = false, bool confirmFormChange = false)
		{
			ValidateContext(context);
			ValidateName(className, nameof(className));
			RegistryOperationResult refusal = FindExtension(context, path, categoryID, out GenerationRegistry registry,
				out CategoryModel extension);
			if (refusal != null)
			{
				return refusal;
			}

			var validation = new ValidationContext(context.Models);
			string baseClassName = BaseClassNameOf(validation, categoryID);
			bool becomesPartial = string.Equals(className, baseClassName, StringComparison.Ordinal);
			if (releaseReservations && !becomesPartial)
			{
				return ReservationRelease.ReleaseClassName(context, path, categoryID, extension.Namespace, className,
					c => RenameExtension(c, path, categoryID, className, false, confirmFormChange));
			}

			if (string.Equals(extension.ClassName, className, StringComparison.Ordinal))
			{
				var format = "Extension {0}.{1} already has this name.";
				return RegistryOperationResult.Refused(OperationRefusal.NameUnchanged, format, extension.Namespace,
					extension.ClassName);
			}

			bool isPartial = validation.IsPartialExtension(extension);
			if (isPartial != becomesPartial && !confirmFormChange)
			{
				string format = isPartial
					? "Renaming {0} to {1} turns the partial part of {2} into a derived class, so its entries are "
						+ "referenced as {1}.X instead of {0}.X. Confirm the form change."
					: "Renaming {0} to {1} turns the derived class into a partial part of {2}, so its entries are "
						+ "referenced as {1}.X instead of {0}.X. Confirm the form change.";
				return RegistryOperationResult.Refused(OperationRefusal.FormChangeNotConfirmed, format,
					extension.ClassName, className, OperationTexts.QualifiedClass(extension.Namespace, baseClassName));
			}

			RegistryModel model = registry.Model;
			bool hasGeneratedCode = context.HasGeneratedCode(model, categoryID);
			bool isCaseOnly = string.Equals(extension.ClassName, className, StringComparison.OrdinalIgnoreCase);
			if (isCaseOnly && hasGeneratedCode && !isPartial)
			{
				var format = "{0} cannot be renamed to {1}: the extension has generated code, and its obsolete class "
					+ "would differ from the new class only by case.";
				return RegistryOperationResult.Refused(OperationRefusal.CaseOnlyRenameWithGeneratedCode, format,
					extension.ClassName, className);
			}

			return Changed(registry, RenameContribution(model, extension, className, extension.Namespace,
				hasGeneratedCode && !isPartial), 0);
		}

		public static RegistryOperationResult DeleteExtension(RegistryOperationContext context, string path,
			ulong categoryID)
		{
			ValidateContext(context);
			RegistryOperationResult refusal = FindExtension(context, path, categoryID, out GenerationRegistry registry,
				out CategoryModel extension);
			if (refusal != null)
			{
				return refusal;
			}

			RegistryModel model = registry.Model;
			RegistryModel newModel = context.HasGeneratedCode(model, categoryID)
				? MarkExtensionDeleted(model, extension)
				: RemoveExtension(model, extension);
			return Changed(registry, newModel, 0);
		}

		public static RegistryOperationResult DeleteRegistry(RegistryOperationContext context, string path)
		{
			ValidateContext(context);
			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			if (context.HasUnparsedRegistries)
			{
				var format = "Registry {0} cannot be deleted while another registry file fails to parse: that file "
					+ "may extend its categories. Fix the file first.";
				return RegistryOperationResult.Refused(OperationRefusal.UnparsedRegistries, format, path);
			}

			IReadOnlyList<RegistryModel> extending = DeletionLinks.FindRegistryExtensions(context.Models,
				registry.Model);
			if (extending.Count > 0)
			{
				var format = "Registry {0} cannot be deleted while other registries extend its categories: {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.RegistryHasExtensions, format, path,
					JoinPaths(RegistriesOf(context, extending)));
			}

			return RegistryOperationResult.Changed(new[] { RegistryChange.Deleted(registry) }, 0);
		}

		public static CleanupOperationResult CleanUp(RegistryOperationContext context, CleanupScan scan,
			IEnumerable<CleanupKey> keys)
		{
			ValidateContext(context);
			if (scan == null)
			{
				throw new ArgumentNullException(nameof(scan));
			}

			if (keys == null)
			{
				throw new ArgumentNullException(nameof(keys));
			}

			return CleanupChanges.Apply(context, scan, keys);
		}

		public static RegistryOperationResult ChangeSettings(RegistryOperationContext context, string path,
			RegistrySettings settings)
		{
			ValidateContext(context);
			if (settings == null)
			{
				throw new ArgumentNullException(nameof(settings));
			}

			RegistryOperationResult refusal = FindWritable(context, path, out GenerationRegistry registry);
			if (refusal != null)
			{
				return refusal;
			}

			RegistryModel model = registry.Model;
			if (AreSameSettings(model.Settings, settings))
			{
				var format = "Registry {0} already has these settings.";
				return RegistryOperationResult.Refused(OperationRefusal.SettingsUnchanged, format, path);
			}

			var newModel = new RegistryModel(model.DataGuid, settings, model.Categories, model.EntryTombstones,
				model.CategoryTombstones, model.ReservedAliases, model.ReservedClassNames);
			return Changed(registry, newModel, 0);
		}

		private static RegistryModel RenameContribution(RegistryModel model, CategoryModel category,
			string className, string namespaceName, bool hasGeneratedCode)
		{
			List<ObsoleteClassModel> obsoleteClasses = category.ObsoleteClasses
				.Where(o => !IsSameClass(o.Namespace, o.ClassName, namespaceName, className))
				.ToList();
			if (hasGeneratedCode
				&& !obsoleteClasses.Any(o => IsSameClass(o.Namespace, o.ClassName, category.Namespace,
					category.ClassName)))
			{
				obsoleteClasses.Add(new ObsoleteClassModel(category.Namespace, category.ClassName));
			}

			CategoryModel renamed = WithName(category, className, namespaceName, obsoleteClasses);
			IEnumerable<ReservedClassNameModel> reservedClassNames = model.ReservedClassNames
				.Where(r => r.CategoryID != category.ID
					|| !IsSameClass(r.Namespace, r.ClassName, namespaceName, className));
			RegistryModel replaced = ReplaceCategory(model, category, renamed);
			return new RegistryModel(replaced.DataGuid, replaced.Settings, replaced.Categories,
				replaced.EntryTombstones, replaced.CategoryTombstones, replaced.ReservedAliases, reservedClassNames);
		}

		private static RegistryModel MoveDerivedExtension(RegistryModel model, CategoryModel extension,
			string namespaceName, bool hasGeneratedCode)
		{
			string className = extension.ClassName;
			if (!extension.IsDeleted)
			{
				return RenameContribution(model, extension, className, namespaceName, hasGeneratedCode);
			}

			List<ReservedClassNameModel> reservedClassNames = model.ReservedClassNames
				.Where(r => r.CategoryID != extension.ID
					|| !IsSameClass(r.Namespace, r.ClassName, namespaceName, className))
				.ToList();
			bool isReserved = reservedClassNames.Any(r => r.CategoryID == extension.ID
				&& IsSameClass(r.Namespace, r.ClassName, extension.Namespace, className));
			if (hasGeneratedCode && !isReserved)
			{
				reservedClassNames.Add(new ReservedClassNameModel(extension.ID, extension.Namespace, className));
			}

			RegistryModel replaced = ReplaceCategory(model, extension, WithName(extension, className, namespaceName,
				extension.ObsoleteClasses));
			return new RegistryModel(replaced.DataGuid, replaced.Settings, replaced.Categories,
				replaced.EntryTombstones, replaced.CategoryTombstones, replaced.ReservedAliases, reservedClassNames);
		}

		private static RegistryModel TombstoneCategory(RegistryModel model, CategoryModel category,
			bool hasGeneratedCode)
		{
			ulong categoryID = category.ID;
			var categoryTombstone = new CategoryTombstoneModel(categoryID, category.ClassName, category.Namespace,
				hasGeneratedCode, hasGeneratedCode);
			IEnumerable<EntryTombstoneModel> existingTombstones = hasGeneratedCode
				? model.EntryTombstones
				: model.EntryTombstones.Select(t => t.CategoryID == categoryID ? WithoutObsoleteConstant(t) : t);
			IEnumerable<EntryTombstoneModel> entryTombstones = existingTombstones.Concat(category.Entries
				.Select(e => new EntryTombstoneModel(e.ID, categoryID, e.Alias, hasGeneratedCode, hasGeneratedCode)));
			IEnumerable<ReservedAliasModel> reservedAliases = hasGeneratedCode
				? model.ReservedAliases.Concat(category.Entries.SelectMany(e => e.ObsoleteAliases
					.Select(a => new ReservedAliasModel(categoryID, e.ID, a))))
				: model.ReservedAliases;
			IEnumerable<ReservedClassNameModel> reservedClassNames = hasGeneratedCode
				? model.ReservedClassNames.Concat(category.ObsoleteClasses
					.Select(o => new ReservedClassNameModel(categoryID, o.Namespace, o.ClassName)))
				: model.ReservedClassNames;
			return new RegistryModel(model.DataGuid, model.Settings, model.Categories.Where(c => c != category),
				entryTombstones, model.CategoryTombstones.Append(categoryTombstone), reservedAliases,
				reservedClassNames);
		}

		private static RegistryModel MarkExtensionDeleted(RegistryModel model, CategoryModel extension)
		{
			ulong categoryID = extension.ID;
			var deleted = new CategoryModel(categoryID, extension.ClassName, extension.Namespace, true, true,
				Array.Empty<ObsoleteClassModel>(), Array.Empty<EntryModel>());
			IEnumerable<EntryTombstoneModel> entryTombstones = model.EntryTombstones.Concat(extension.Entries
				.Select(e => new EntryTombstoneModel(e.ID, categoryID, e.Alias, true, true)));
			IEnumerable<ReservedAliasModel> reservedAliases = model.ReservedAliases.Concat(extension.Entries
				.SelectMany(e => e.ObsoleteAliases.Select(a => new ReservedAliasModel(categoryID, e.ID, a))));
			IEnumerable<ReservedClassNameModel> reservedClassNames = model.ReservedClassNames
				.Concat(extension.ObsoleteClasses.Select(o => new ReservedClassNameModel(categoryID, o.Namespace,
					o.ClassName)));
			return new RegistryModel(model.DataGuid, model.Settings,
				model.Categories.Select(c => c == extension ? deleted : c), entryTombstones, model.CategoryTombstones,
				reservedAliases, reservedClassNames);
		}

		private static RegistryModel RemoveExtension(RegistryModel model, CategoryModel extension)
		{
			ulong categoryID = extension.ID;
			IEnumerable<EntryTombstoneModel> entryTombstones = model.EntryTombstones
				.Select(t => t.CategoryID == categoryID ? WithoutObsoleteConstant(t) : t)
				.Concat(extension.Entries.Select(e => new EntryTombstoneModel(e.ID, categoryID, e.Alias, false,
					false)));
			return new RegistryModel(model.DataGuid, model.Settings, model.Categories.Where(c => c != extension),
				entryTombstones, model.CategoryTombstones, model.ReservedAliases, model.ReservedClassNames);
		}

		private static RegistryOperationResult FindExtensionBase(RegistryOperationContext context,
			GenerationRegistry registry, ulong baseCategoryID, out CategoryModel baseCategory)
		{
			baseCategory = null;
			string path = registry.Path;
			RegistryModel model = registry.Model;
			CategoryModel contribution = model.Categories.FirstOrDefault(c => c.ID == baseCategoryID);
			if ((contribution != null && !contribution.IsExtension)
				|| model.CategoryTombstones.Any(t => t.ID == baseCategoryID))
			{
				var format = "Registry {0} defines category {1} itself, so it cannot extend it.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryAlreadyContributed, format, path,
					baseCategoryID);
			}

			GenerationRegistry copy = context.Registries.FirstOrDefault(r => r != registry && IsCopy(r, registry)
				&& r.Model.Categories.Any(c => !c.IsExtension && c.ID == baseCategoryID));
			if (copy != null)
			{
				var format = "Registry {0} cannot extend category {1}: it is a copy of {2}, which defines that "
					+ "category. Give the copy a new identity first.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryAlreadyContributed, format, path,
					baseCategoryID, copy.Path);
			}

			if (contribution != null)
			{
				string format = contribution.IsDeleted
					? "Registry {0} still has the deleted extension {1} of category {2}. Clean it up first with Clean "
						+ "up old names; a registry contributes to a category only once."
					: "Registry {0} already extends category {2} with {1}. A registry contributes to a category only "
						+ "once.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryAlreadyContributed, format, path,
					contribution.ClassName, baseCategoryID);
			}

			baseCategory = context.Registries
				.Where(r => r != registry)
				.SelectMany(r => r.Model.Categories)
				.FirstOrDefault(c => !c.IsExtension && c.ID == baseCategoryID);
			if (baseCategory != null)
			{
				return null;
			}

			string notFoundFormat = context.Models.Any(m => m.CategoryTombstones.Any(t => t.ID == baseCategoryID))
				? "Category {0} was deleted, so it cannot be extended."
				: "No parsed registry defines category {0}.";
			return RegistryOperationResult.Refused(OperationRefusal.BaseCategoryNotFound, notFoundFormat,
				baseCategoryID);
		}

		private static RegistryOperationResult FindExtension(RegistryOperationContext context, string path,
			ulong categoryID, out GenerationRegistry registry, out CategoryModel extension)
		{
			extension = null;
			RegistryOperationResult refusal = FindWritable(context, path, out registry);
			if (refusal != null)
			{
				return refusal;
			}

			CategoryModel found = registry.Model.Categories.FirstOrDefault(c => c.ID == categoryID && c.IsExtension);
			if (found == null)
			{
				var format = "Registry {0} has no extension of category {1}.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, path, categoryID);
			}

			if (found.IsDeleted)
			{
				var format = "Extension {0} in registry {1} is already deleted.";
				return RegistryOperationResult.Refused(OperationRefusal.CategoryNotFound, format, found.ClassName,
					path);
			}

			extension = found;
			return null;
		}

		private static string BaseClassNameOf(ValidationContext validation, ulong categoryID)
		{
			if (validation.TryGetBaseCategory(categoryID, out CategoryModel baseCategory))
			{
				return baseCategory.ClassName;
			}

			return validation.TryGetDeletedCategory(categoryID, out CategoryTombstoneModel tombstone)
				? tombstone.ClassName
				: string.Empty;
		}

		private static bool IsCopy(GenerationRegistry registry, GenerationRegistry other)
		{
			Guid guid = registry.Model.DataGuid;
			return guid != Guid.Empty && guid == other.Model.DataGuid;
		}

		private static EntryTombstoneModel WithoutObsoleteConstant(EntryTombstoneModel tombstone)
		{
			return new EntryTombstoneModel(tombstone.ID, tombstone.CategoryID, tombstone.Alias,
				tombstone.IsAliasReserved, false);
		}

		private static IEnumerable<GenerationRegistry> RegistriesOf(RegistryOperationContext context,
			IReadOnlyList<RegistryModel> models)
		{
			return context.Registries.Where(r => models.Contains(r.Model));
		}

		private static RegistryOperationResult FindWritable(RegistryOperationContext context, string path,
			out GenerationRegistry registry)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			registry = context.Find(path);
			if (registry == null)
			{
				var format = "Registry {0} is not in the project or failed to parse.";
				return RegistryOperationResult.Refused(OperationRefusal.RegistryNotFound, format, path);
			}

			if (registry.IsReadOnly)
			{
				var format = "Registry {0} is read-only: it is inside an immutable package.";
				return RegistryOperationResult.Refused(OperationRefusal.RegistryReadOnly, format, path);
			}

			return null;
		}

		private static RegistryOperationResult FindEntry(RegistryOperationContext context, string path,
			ulong entryID, out GenerationRegistry registry, out CategoryModel category, out EntryModel entry)
		{
			category = null;
			entry = null;
			RegistryOperationResult refusal = FindWritable(context, path, out registry);
			if (refusal != null)
			{
				return refusal;
			}

			foreach (CategoryModel candidate in registry.Model.Categories)
			{
				entry = candidate.Entries.FirstOrDefault(e => e.ID == entryID);
				if (entry != null)
				{
					category = candidate;
					return null;
				}
			}

			var format = "Registry {0} has no entry {1}.";
			return RegistryOperationResult.Refused(OperationRefusal.EntryNotFound, format, path, entryID);
		}

		private static RegistryOperationResult Changed(GenerationRegistry registry, RegistryModel model,
			ulong createdID)
		{
			return RegistryOperationResult.Changed(new[] { new RegistryChange(registry.WithModel(model), false) },
				createdID);
		}

		private static ulong MapID(Dictionary<ulong, ulong> newIDs, ulong id, IDGenerator idGenerator,
			HashSet<ulong> usedIDs)
		{
			if (!newIDs.TryGetValue(id, out ulong newID))
			{
				newID = idGenerator.GenerateInto(usedIDs);
				newIDs.Add(id, newID);
			}

			return newID;
		}

		private static Guid NewDataGuid(RegistryOperationContext context, Guid previous)
		{
			while (true)
			{
				Guid guid = Guid.NewGuid();
				if (guid != Guid.Empty && guid != previous && context.Models.All(m => m.DataGuid != guid))
				{
					return guid;
				}
			}
		}

		private static bool AreSameSettings(RegistrySettings settings, RegistrySettings other)
		{
			return string.Equals(settings.Namespace, other.Namespace, StringComparison.Ordinal)
				&& string.Equals(settings.TargetAssembly, other.TargetAssembly, StringComparison.Ordinal)
				&& settings.IsCodeGenerationEnabled == other.IsCodeGenerationEnabled
				&& settings.IsIncludedInBuild == other.IsIncludedInBuild;
		}

		private static bool IsPartialPart(CategoryModel candidate, CategoryModel baseCategory)
		{
			return candidate.IsExtension && candidate.ID == baseCategory.ID
				&& string.Equals(candidate.ClassName, baseCategory.ClassName, StringComparison.Ordinal);
		}

		private static bool IsOwnReservation(ReservedAliasModel reservation, ulong categoryID, ulong entryID,
			string alias)
		{
			return reservation.CategoryID == categoryID && reservation.EntryID == entryID
				&& string.Equals(reservation.Alias, alias, StringComparison.Ordinal);
		}

		private static bool IsSameClass(string namespaceName, string className, string otherNamespace,
			string otherClassName)
		{
			return string.Equals(namespaceName, otherNamespace, StringComparison.Ordinal)
				&& string.Equals(className, otherClassName, StringComparison.Ordinal);
		}

		private static CategoryModel WithName(CategoryModel category, string className, string namespaceName,
			IEnumerable<ObsoleteClassModel> obsoleteClasses)
		{
			return new CategoryModel(category.ID, className, namespaceName, category.IsExtension, category.IsDeleted,
				obsoleteClasses, category.Entries);
		}

		private static CategoryModel WithEntries(CategoryModel category, IEnumerable<EntryModel> entries)
		{
			return new CategoryModel(category.ID, category.ClassName, category.Namespace, category.IsExtension,
				category.IsDeleted, category.ObsoleteClasses, entries);
		}

		private static RegistryModel ReplaceCategory(RegistryModel model, CategoryModel category,
			CategoryModel replacement)
		{
			return WithCategories(model, model.Categories.Select(c => c == category ? replacement : c));
		}

		private static RegistryModel WithCategories(RegistryModel model, IEnumerable<CategoryModel> categories)
		{
			return new RegistryModel(model.DataGuid, model.Settings, categories, model.EntryTombstones,
				model.CategoryTombstones, model.ReservedAliases, model.ReservedClassNames);
		}

		private static RegistryModel WithHistory(RegistryModel model, IEnumerable<EntryTombstoneModel> entryTombstones,
			IEnumerable<ReservedAliasModel> reservedAliases)
		{
			return new RegistryModel(model.DataGuid, model.Settings, model.Categories, entryTombstones,
				model.CategoryTombstones, reservedAliases, model.ReservedClassNames);
		}

		private static string JoinPaths(IEnumerable<GenerationRegistry> registries)
		{
			return string.Join(", ", registries.Select(r => r.Path).OrderBy(p => p, StringComparer.Ordinal));
		}

		private static void ValidateContext(RegistryOperationContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}
		}

		private static void ValidateGenerator(IDGenerator idGenerator)
		{
			if (idGenerator == null)
			{
				throw new ArgumentNullException(nameof(idGenerator));
			}
		}

		private static void ValidateName(string name, string parameterName)
		{
			if (name == null)
			{
				throw new ArgumentNullException(parameterName);
			}
		}

		private static void ValidateAliases(IReadOnlyList<string> aliases)
		{
			if (aliases == null)
			{
				throw new ArgumentNullException(nameof(aliases));
			}

			if (aliases.Count == 0)
			{
				throw new ArgumentException("The list of aliases is empty.", nameof(aliases));
			}

			if (aliases.Any(a => a == null))
			{
				throw new ArgumentException("The list of aliases contains null.", nameof(aliases));
			}
		}
	}
}
