using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class AidFileWriter
	{
		private const string NewLine = "\n";
		private const string ItemSeparator = ", ";

		public static string Write(RegistryModel registry)
		{
			if (registry == null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			var builder = new StringBuilder();
			builder.Append('{').Append(NewLine);
			AppendMemberStart(builder, 1, AidFileFormat.FormatVersionKey);
			builder.Append(AidFileFormat.CurrentVersion.ToString(CultureInfo.InvariantCulture));
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.DataGuidKey);
			JsonStringEscaper.AppendQuoted(builder, registry.DataGuid.ToString("D"));
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.SettingsKey);
			AppendSettings(builder, registry.Settings);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.CategoriesKey);
			AppendLineArray(builder, 1, Sorted(registry.Categories), AppendCategory);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.EntryTombstonesKey);
			AppendLineArray(builder, 1, Sorted(registry.EntryTombstones), AppendEntryTombstone);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.CategoryTombstonesKey);
			AppendLineArray(builder, 1, Sorted(registry.CategoryTombstones), AppendCategoryTombstone);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.ReservedAliasesKey);
			AppendLineArray(builder, 1, Sorted(registry.ReservedAliases), AppendReservedAlias);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 1, AidFileFormat.ReservedClassNamesKey);
			AppendLineArray(builder, 1, Sorted(registry.ReservedClassNames), AppendReservedClassName);
			AppendMemberEnd(builder, true);
			builder.Append('}').Append(NewLine);
			return builder.ToString();
		}

		private static void AppendSettings(StringBuilder builder, RegistrySettings settings)
		{
			builder.Append('{').Append(NewLine);
			AppendMemberStart(builder, 2, AidFileFormat.NamespaceKey);
			JsonStringEscaper.AppendQuoted(builder, settings.Namespace);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 2, AidFileFormat.TargetAssemblyKey);
			JsonStringEscaper.AppendQuoted(builder, settings.TargetAssembly);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 2, AidFileFormat.GenerateCodeKey);
			AppendBool(builder, settings.IsCodeGenerationEnabled);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 2, AidFileFormat.IncludeInBuildKey);
			AppendBool(builder, settings.IsIncludedInBuild);
			AppendMemberEnd(builder, true);
			AppendIndent(builder, 1);
			builder.Append('}');
		}

		private static void AppendCategory(StringBuilder builder, CategoryModel category)
		{
			builder.Append('{').Append(NewLine);
			AppendMemberStart(builder, 3, AidFileFormat.IDKey);
			AppendID(builder, category.ID);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.ClassKey);
			JsonStringEscaper.AppendQuoted(builder, category.ClassName);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.NamespaceKey);
			JsonStringEscaper.AppendQuoted(builder, category.Namespace);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.ExtensionKey);
			AppendBool(builder, category.IsExtension);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.DeletedKey);
			AppendBool(builder, category.IsDeleted);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.ObsoleteClassesKey);
			AppendLineArray(builder, 3, Sorted(category.ObsoleteClasses), AppendObsoleteClass);
			AppendMemberEnd(builder, false);
			AppendMemberStart(builder, 3, AidFileFormat.EntriesKey);
			AppendLineArray(builder, 3, Sorted(category.Entries), AppendEntry);
			AppendMemberEnd(builder, true);
			AppendIndent(builder, 2);
			builder.Append('}');
		}

		private static void AppendObsoleteClass(StringBuilder builder, ObsoleteClassModel obsoleteClass)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.NamespaceKey);
			JsonStringEscaper.AppendQuoted(builder, obsoleteClass.Namespace);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ClassKey);
			JsonStringEscaper.AppendQuoted(builder, obsoleteClass.ClassName);
			builder.Append('}');
		}

		private static void AppendEntry(StringBuilder builder, EntryModel entry)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.IDKey);
			AppendID(builder, entry.ID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.AliasKey);
			JsonStringEscaper.AppendQuoted(builder, entry.Alias);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ObsoleteAliasesKey);
			builder.Append('[');
			IReadOnlyList<string> obsoleteAliases = Sorted(entry.ObsoleteAliases);
			for (int i = 0; i < obsoleteAliases.Count; i++)
			{
				if (i > 0)
				{
					builder.Append(ItemSeparator);
				}

				JsonStringEscaper.AppendQuoted(builder, obsoleteAliases[i]);
			}

			builder.Append(']');
			builder.Append('}');
		}

		private static void AppendEntryTombstone(StringBuilder builder, EntryTombstoneModel tombstone)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.IDKey);
			AppendID(builder, tombstone.ID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.CategoryKey);
			AppendID(builder, tombstone.CategoryID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.AliasKey);
			JsonStringEscaper.AppendQuoted(builder, tombstone.Alias);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.AliasReservedKey);
			AppendBool(builder, tombstone.IsAliasReserved);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ObsoleteConstantKey);
			AppendBool(builder, tombstone.HasObsoleteConstant);
			builder.Append('}');
		}

		private static void AppendCategoryTombstone(StringBuilder builder, CategoryTombstoneModel tombstone)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.IDKey);
			AppendID(builder, tombstone.ID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ClassKey);
			JsonStringEscaper.AppendQuoted(builder, tombstone.ClassName);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.NamespaceKey);
			JsonStringEscaper.AppendQuoted(builder, tombstone.Namespace);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ClassReservedKey);
			AppendBool(builder, tombstone.IsClassNameReserved);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ObsoleteClassKey);
			AppendBool(builder, tombstone.HasObsoleteClass);
			builder.Append('}');
		}

		private static void AppendReservedAlias(StringBuilder builder, ReservedAliasModel reservation)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.CategoryKey);
			AppendID(builder, reservation.CategoryID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.EntryKey);
			AppendID(builder, reservation.EntryID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.AliasKey);
			JsonStringEscaper.AppendQuoted(builder, reservation.Alias);
			builder.Append('}');
		}

		private static void AppendReservedClassName(StringBuilder builder, ReservedClassNameModel reservation)
		{
			builder.Append('{');
			AppendInlineName(builder, AidFileFormat.CategoryKey);
			AppendID(builder, reservation.CategoryID);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.NamespaceKey);
			JsonStringEscaper.AppendQuoted(builder, reservation.Namespace);
			builder.Append(ItemSeparator);
			AppendInlineName(builder, AidFileFormat.ClassKey);
			JsonStringEscaper.AppendQuoted(builder, reservation.ClassName);
			builder.Append('}');
		}

		private static void AppendLineArray<T>(StringBuilder builder, int indent, IReadOnlyList<T> items,
			Action<StringBuilder, T> appendItem)
		{
			if (items.Count == 0)
			{
				builder.Append("[]");
				return;
			}

			builder.Append('[').Append(NewLine);
			for (int i = 0; i < items.Count; i++)
			{
				AppendIndent(builder, indent + 1);
				appendItem(builder, items[i]);
				if (i < items.Count - 1)
				{
					builder.Append(',');
				}

				builder.Append(NewLine);
			}

			AppendIndent(builder, indent);
			builder.Append(']');
		}

		private static void AppendMemberStart(StringBuilder builder, int indent, string name)
		{
			AppendIndent(builder, indent);
			AppendInlineName(builder, name);
		}

		private static void AppendMemberEnd(StringBuilder builder, bool isLast)
		{
			if (!isLast)
			{
				builder.Append(',');
			}

			builder.Append(NewLine);
		}

		private static void AppendInlineName(StringBuilder builder, string name)
		{
			JsonStringEscaper.AppendQuoted(builder, name);
			builder.Append(": ");
		}

		private static void AppendIndent(StringBuilder builder, int indent)
		{
			builder.Append('\t', indent);
		}

		private static void AppendID(StringBuilder builder, ulong id)
		{
			builder.Append('"').Append(id.ToString(CultureInfo.InvariantCulture)).Append('"');
		}

		private static void AppendBool(StringBuilder builder, bool value)
		{
			builder.Append(value ? "true" : "false");
		}

		private static IReadOnlyList<CategoryModel> Sorted(IEnumerable<CategoryModel> items)
		{
			return items
				.OrderBy(c => c.ID)
				.ThenBy(c => c.Namespace, StringComparer.Ordinal)
				.ThenBy(c => c.ClassName, StringComparer.Ordinal)
				.ThenBy(c => c.IsExtension)
				.ThenBy(c => c.IsDeleted)
				.ToList();
		}

		private static IReadOnlyList<ObsoleteClassModel> Sorted(IEnumerable<ObsoleteClassModel> items)
		{
			return items
				.OrderBy(c => c.Namespace, StringComparer.Ordinal)
				.ThenBy(c => c.ClassName, StringComparer.Ordinal)
				.ToList();
		}

		private static IReadOnlyList<EntryModel> Sorted(IEnumerable<EntryModel> items)
		{
			return items
				.OrderBy(e => e.ID)
				.ThenBy(e => e.Alias, StringComparer.Ordinal)
				.ToList();
		}

		private static IReadOnlyList<string> Sorted(IEnumerable<string> items)
		{
			return items.OrderBy(v => v, StringComparer.Ordinal).ToList();
		}

		private static IReadOnlyList<EntryTombstoneModel> Sorted(IEnumerable<EntryTombstoneModel> items)
		{
			return items
				.OrderBy(t => t.ID)
				.ThenBy(t => t.CategoryID)
				.ThenBy(t => t.Alias, StringComparer.Ordinal)
				.ToList();
		}

		private static IReadOnlyList<CategoryTombstoneModel> Sorted(IEnumerable<CategoryTombstoneModel> items)
		{
			return items
				.OrderBy(t => t.ID)
				.ThenBy(t => t.Namespace, StringComparer.Ordinal)
				.ThenBy(t => t.ClassName, StringComparer.Ordinal)
				.ToList();
		}

		private static IReadOnlyList<ReservedAliasModel> Sorted(IEnumerable<ReservedAliasModel> items)
		{
			return items
				.OrderBy(r => r.CategoryID)
				.ThenBy(r => r.EntryID)
				.ThenBy(r => r.Alias, StringComparer.Ordinal)
				.ToList();
		}

		private static IReadOnlyList<ReservedClassNameModel> Sorted(IEnumerable<ReservedClassNameModel> items)
		{
			return items
				.OrderBy(r => r.CategoryID)
				.ThenBy(r => r.Namespace, StringComparer.Ordinal)
				.ThenBy(r => r.ClassName, StringComparer.Ordinal)
				.ToList();
		}
	}
}
