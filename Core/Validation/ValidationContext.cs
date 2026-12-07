using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ValidationContext
	{
		private readonly List<Diagnostic> _diagnostics = new();
		private readonly Dictionary<ulong, CategoryModel> _baseCategories = new();
		private readonly Dictionary<ulong, CategoryTombstoneModel> _deletedCategories = new();

		public IReadOnlyList<RegistryModel> Registries { get; }
		public IReadOnlyList<Diagnostic> Diagnostics
		{
			get { return _diagnostics; }
		}

		public ValidationContext(IReadOnlyList<RegistryModel> registries)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			var seen = new HashSet<RegistryModel>();
			foreach (RegistryModel registry in registries)
			{
				if (registry == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(registries));
				}

				if (!seen.Add(registry))
				{
					var message = "The same registry is passed more than once.";
					throw new ArgumentException(message, nameof(registries));
				}

				IndexCategories(registry);
			}

			Registries = registries;
		}

		public bool TryGetBaseCategory(ulong categoryID, out CategoryModel category)
		{
			return _baseCategories.TryGetValue(categoryID, out category);
		}

		public bool TryGetDeletedCategory(ulong categoryID, out CategoryTombstoneModel tombstone)
		{
			return _deletedCategories.TryGetValue(categoryID, out tombstone);
		}

		public bool IsPartialExtension(CategoryModel category)
		{
			if (category == null)
			{
				throw new ArgumentNullException(nameof(category));
			}

			if (!category.IsExtension)
			{
				return false;
			}

			if (_baseCategories.TryGetValue(category.ID, out CategoryModel baseCategory))
			{
				return string.Equals(category.ClassName, baseCategory.ClassName, StringComparison.Ordinal);
			}

			return _deletedCategories.TryGetValue(category.ID, out CategoryTombstoneModel tombstone)
				&& string.Equals(category.ClassName, tombstone.ClassName, StringComparison.Ordinal);
		}

		public bool AreCopies(RegistryModel first, RegistryModel second)
		{
			if (first == null)
			{
				throw new ArgumentNullException(nameof(first));
			}

			if (second == null)
			{
				throw new ArgumentNullException(nameof(second));
			}

			return first != second && first.DataGuid != Guid.Empty && first.DataGuid == second.DataGuid;
		}

		public void Report(DiagnosticSeverity severity, DiagnosticCode code, RegistryModel registry, ulong categoryID,
			ulong entryID, string format, params object[] args)
		{
			string message = string.Format(CultureInfo.InvariantCulture, format, args);
			_diagnostics.Add(new Diagnostic(severity, code, message, registry, categoryID, entryID));
		}

		private void IndexCategories(RegistryModel registry)
		{
			foreach (CategoryModel category in registry.Categories)
			{
				if (!category.IsExtension && !_baseCategories.ContainsKey(category.ID))
				{
					_baseCategories.Add(category.ID, category);
				}
			}

			foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
			{
				if (!_deletedCategories.TryGetValue(tombstone.ID, out CategoryTombstoneModel indexed)
					|| (!indexed.HasObsoleteClass && tombstone.HasObsoleteClass))
				{
					_deletedCategories[tombstone.ID] = tombstone;
				}
			}
		}
	}
}
