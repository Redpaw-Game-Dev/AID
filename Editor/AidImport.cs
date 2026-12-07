using System;
using System.Collections.Generic;
using System.Globalization;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidImport
	{
		public static AidImportResult Read(byte[] bytes)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			AidFileParseResult parseResult = AidFileParser.Parse(bytes);
			RuntimeRegistryData data = parseResult.IsValid
				? RuntimeRegistryProjection.Project(parseResult.Registry)
				: null;
			return new AidImportResult(data, parseResult.Diagnostics);
		}

		public static AidRegistry CreateRegistry(AidImportResult result, string name)
		{
			if (result == null)
			{
				throw new ArgumentNullException(nameof(result));
			}

			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			var registry = ScriptableObject.CreateInstance<AidRegistry>();
			registry.name = name;
			if (result.IsValid)
			{
				RuntimeRegistryData data = result.Data;
				registry.Fill(data.DataGuid.ToString("D"), true, CreateEntries(data.Entries),
					CreateCategories(data.Categories));
			}
			else
			{
				registry.Fill(string.Empty, false, Array.Empty<AidRegistryEntry>(), Array.Empty<AidRegistryCategory>());
			}

			return registry;
		}

		public static string FormatDiagnostic(string assetPath, AidFileDiagnostic diagnostic)
		{
			if (assetPath == null)
			{
				throw new ArgumentNullException(nameof(assetPath));
			}

			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			return string.Format(CultureInfo.InvariantCulture, "{0}({1},{2}): {3}: {4}", assetPath, diagnostic.Line,
				diagnostic.Column, diagnostic.Code, diagnostic.Message);
		}

		private static AidRegistryEntry[] CreateEntries(IReadOnlyList<RuntimeEntryData> entries)
		{
			var result = new AidRegistryEntry[entries.Count];
			for (int i = 0; i < entries.Count; i++)
			{
				RuntimeEntryData entry = entries[i];
				var obsoleteAliases = new string[entry.ObsoleteAliases.Count];
				for (int j = 0; j < obsoleteAliases.Length; j++)
				{
					obsoleteAliases[j] = entry.ObsoleteAliases[j];
				}

				result[i] = new AidRegistryEntry(entry.ID, entry.Alias, entry.CategoryID, entry.ClassName,
					obsoleteAliases);
			}

			return result;
		}

		private static AidRegistryCategory[] CreateCategories(IReadOnlyList<RuntimeCategoryData> categories)
		{
			var result = new AidRegistryCategory[categories.Count];
			for (int i = 0; i < categories.Count; i++)
			{
				RuntimeCategoryData category = categories[i];
				result[i] = new AidRegistryCategory(category.ID, category.ClassName, category.Namespace);
			}

			return result;
		}
	}
}
