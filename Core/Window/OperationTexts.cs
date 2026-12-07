using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class OperationTexts
	{
		public const int CodeRewriteLogLineLimit = 200;
		public const string CodeRewriteCanceled = "The code rewrite was canceled, so nothing was changed.";
		public const string CleanupCanceled = "The search for references was canceled, so nothing was changed.";
		public const string CleanupRisk = "Code on other branches, in other projects and in consumers of a package "
			+ "that still uses these names fails to compile once it gets this registry, and the runtime lookups listed "
			+ "as warnings stop resolving. AID Undo restores the registry in this project, not code elsewhere.";
		public const string ReuseDialogTitle = "Reuse reserved name?";
		public const string ReuseDialogConfirm = "Reuse";
		public const string ReuseDialogCancel = "Cancel";
		public const string FormChangeDialogTitle = "Change extension form?";
		public const string FormChangeDialogConfirm = "Change form";
		public const string FormChangeDialogCancel = "Cancel";
		public const string DeleteRegistryDialogTitle = "Delete registry?";
		public const string DeleteRegistryDialogConfirm = "Delete";
		public const string DeleteRegistryDialogCancel = "Cancel";
		public const int ConfirmationListLimit = 10;
		public const string DeleteRegistryConsequences = "Its IDs are no longer known to the project: data that "
			+ "stores them shows Unknown, and new IDs are no longer checked against them. Code that uses its classes "
			+ "and constants fails to compile, because no obsolete names stay. Code on other branches and in other "
			+ "projects that uses them fails as well.";
		public const string DeleteRegistryRestore = "AID Undo restores the registry in this Editor session. After a "
			+ "restart, restore the file from version control or the system trash.";

		private const string FormChangeUndo = "AID Undo restores the registry and rewrites the references back in "
			+ "this project only.";
		private const string CodeNotRegenerated = "Code is not regenerated because its group has errors, so references "
			+ "in code are not rewritten.";

		public static string AddedCategory(string namespaceName, string className, ulong id)
		{
			return Format("Added category {0} (ID {1}).", QualifiedClass(namespaceName, className), id);
		}

		public static string AddedEntry(string className, string alias, ulong id)
		{
			return Format("Added entry {0}.{1} (ID {2}).", className, alias, id);
		}

		public static string RenamedEntry(string className, string oldAlias, string alias, bool keepsOldName)
		{
			string text = Format("Renamed {0}.{1} to {0}.{2}.", className, oldAlias, alias);
			return keepsOldName
				? text + Format(" {0} stays as an obsolete constant, so old code still compiles.", oldAlias)
				: text;
		}

		public static string RenamedCategory(string oldNamespace, string oldClassName, string namespaceName,
			string className, bool keepsOldClass, int partialExtensionCount, int movedExtensionCount = 0)
		{
			string oldName = QualifiedClass(oldNamespace, oldClassName);
			string text = Format("Renamed {0} to {1}.", oldName, QualifiedClass(namespaceName, className));
			if (keepsOldClass)
			{
				text += Format(" {0} stays as an obsolete class, so old code still compiles.", oldName);
			}

			if (movedExtensionCount > 0)
			{
				string count = WindowTexts.Count(movedExtensionCount, "extension", "extensions");
				text += Format(" {0} moved to {1} with it.", count, namespaceName);
			}
			else if (partialExtensionCount > 0)
			{
				string count = WindowTexts.Count(partialExtensionCount, "partial extension was",
					"partial extensions were");
				text += " " + count + " renamed with it.";
			}

			return text;
		}

		public static string DeletedEntry(string className, string alias, bool keepsObsoleteConstant)
		{
			string text = Format("Deleted {0}.{1}. Its ID stays reserved.", className, alias);
			return keepsObsoleteConstant
				? text + " An obsolete constant stays in generated code, so code that still uses it fails with a "
					+ "clear message."
				: text + " The category has no generated code, so no constant stays.";
		}

		public static string DeletedCategory(string namespaceName, string className, int entryCount,
			bool keepsObsoleteClass, bool isShowingDeleted)
		{
			string text = Format("Deleted category {0}.", QualifiedClass(namespaceName, className));
			text += entryCount > 0
				? Format(" Its ID and the IDs of its {0} stay reserved.", WindowTexts.Count(entryCount, "entry",
					"entries"))
				: " Its ID stays reserved.";
			var keptFormat = " {0} stays as an obsolete class in generated code, so code that still uses it fails "
				+ "with a clear message, and its class name stays reserved.";
			text += keepsObsoleteClass
				? Format(keptFormat, className)
				: " The category has no generated code, so no obsolete class stays.";
			return isShowingDeleted ? text : text + " Turn on Show deleted to see its tombstone.";
		}

		public static string AddedExtension(ExtensionBase extensionBase, string className, string targetAssembly,
			bool isCodeGenerated)
		{
			if (extensionBase == null)
			{
				throw new ArgumentNullException(nameof(extensionBase));
			}

			if (className == null)
			{
				throw new ArgumentNullException(nameof(className));
			}

			if (targetAssembly == null)
			{
				throw new ArgumentNullException(nameof(targetAssembly));
			}

			string form = extensionBase.IsPartial(className) ? "a partial part" : "a derived class";
			string text = Format("Added extension {0} of {1}, {2}", QualifiedClass(extensionBase.Namespace,
				className), extensionBase.QualifiedName, form);
			if (!isCodeGenerated)
			{
				return text + ". Code generation is off in this registry, so no code is generated.";
			}

			return targetAssembly.Length > 0 ? text + " in " + targetAssembly + "." : text + ".";
		}

		public static string RenamedExtension(string namespaceName, string oldClassName, string className,
			bool keepsOldClass)
		{
			string oldName = QualifiedClass(namespaceName, oldClassName);
			string text = Format("Renamed extension {0} to {1}.", oldName, QualifiedClass(namespaceName, className));
			var keptFormat = " {0} stays as an obsolete class, so old code still compiles.";
			return keepsOldClass ? text + Format(keptFormat, oldName) : text;
		}

		public static string ChangedExtensionForm(ExtensionFormChange change, bool keepsObsoleteClass)
		{
			if (change == null)
			{
				throw new ArgumentNullException(nameof(change));
			}

			string oldName = QualifiedClass(change.Namespace, change.OldClassName);
			string newName = QualifiedClass(change.Namespace, change.NewClassName);
			string format = change.IsPartialBefore
				? "Changed the form of extension {0}: it is now the derived class {1} : {2}, referenced as {3}."
				: "Changed the form of extension {0}: it is now a partial part of {2}, referenced as {3}.";
			string text = Format(format, oldName, newName, change.BaseQualifiedName,
				change.Reference(change.NewClassName));
			if (keepsObsoleteClass)
			{
				return text + Format(" {0} stays as an obsolete class, so old code still compiles.", oldName);
			}

			return change.IsPartialBefore
				? text + " No obsolete class stays, so references that were not rewritten stop compiling."
				: text + " The extension had no generated code, so no obsolete class stays.";
		}

		public static string FormChangeCheck(ExtensionFormChange change)
		{
			if (change == null)
			{
				throw new ArgumentNullException(nameof(change));
			}

			string format = change.IsPartialBefore
				? "Changes the form: the partial part of {2} becomes the derived class {1}, and {3} becomes {4}."
				: "Changes the form: the derived class {0} becomes a partial part of {2}, and {3} becomes {4}.";
			string text = Format(format, QualifiedClass(change.Namespace, change.OldClassName),
				QualifiedClass(change.Namespace, change.NewClassName), change.BaseQualifiedName,
				change.Reference(change.OldClassName), change.Reference(change.NewClassName));
			return text + " " + FormChangeFallback(change) + " Enter asks first.";
		}

		public static string FormChangeDialogMessage(ExtensionFormChange change)
		{
			if (change == null)
			{
				throw new ArgumentNullException(nameof(change));
			}

			string formFormat = change.IsPartialBefore
				? "The partial part of {2} becomes the derived class {1} : {2}."
				: "The derived class {0} becomes a partial part of {2}.";
			var referenceFormat = "Its entries are referenced as {0} instead of {1}.";
			var builder = new StringBuilder();
			builder.Append(Format(formFormat, QualifiedClass(change.Namespace, change.OldClassName),
				QualifiedClass(change.Namespace, change.NewClassName), change.BaseQualifiedName));
			builder.Append("\n\n").Append(Format(referenceFormat, change.Reference(change.NewClassName),
				change.Reference(change.OldClassName)));
			if (change.HasGeneratedCode)
			{
				string rewriteFormat = change.IsPartialBefore
					? " AID rewrites qualified references in this project's code, also those through obsolete classes "
						+ "of the base category."
					: " AID rewrites references to {0} in this project's code.";
				builder.Append(Format(rewriteFormat, change.OldClassName));
			}

			builder.Append("\n\n").Append(FormChangeFallback(change));
			if (change.IsPartialBefore && change.HasGeneratedCode)
			{
				var missedFormat = " {0} cannot stay next to {1}. Bare names under using static {2}, code on other "
					+ "branches, in other projects and in immutable packages are not rewritten and stop compiling.";
				builder.Append(Format(missedFormat, change.Reference(change.OldClassName), change.NewClassName,
					change.BaseClassName));
			}

			builder.Append("\n\n").Append(FormChangeUndo);
			return builder.ToString();
		}

		public static string DeletedExtension(string namespaceName, string className, bool isPartial, int entryCount,
			bool keepsGeneratedCode, bool isShowingDeleted)
		{
			string text = Format("Deleted extension {0}.", QualifiedClass(namespaceName, className));
			var tombstonedFormat = " Its {0} entries were tombstoned, and their IDs stay reserved.";
			if (entryCount == 1)
			{
				text += " Its entry was tombstoned, and its ID stays reserved.";
			}
			else
			{
				text += entryCount > 0 ? Format(tombstonedFormat, entryCount) : " It had no entries.";
			}

			if (!keepsGeneratedCode)
			{
				return text + " It was removed, because it had no generated code.";
			}

			text += Format(KeptExtensionCodeFormat(isPartial, entryCount), className);
			text += " It stays in the registry as a deleted extension until cleanup.";
			return isShowingDeleted ? text : text + " Turn on Show deleted to see it.";
		}

		public static string DeletedRegistry(string fileName, int deletedFileCount)
		{
			string files = deletedFileCount > 0
				? Format(" and {0}", WindowTexts.Count(deletedFileCount, "generated file", "generated files"))
				: string.Empty;
			return Format("Deleted registry {0}{1}. AID Undo restores the registry.", fileName, files);
		}

		public static string KeptRegistry(string fileName)
		{
			return Format("Kept registry {0}.", fileName);
		}

		public static string RestoredWithNewGuid(IReadOnlyList<string> paths)
		{
			if (paths == null)
			{
				throw new ArgumentNullException(nameof(paths));
			}

			if (paths.Count == 0)
			{
				return string.Empty;
			}

			var format = "{0} got a new asset GUID, because its old GUID now belongs to another asset. References to "
				+ "the registry asset, its AssetBundle name and Addressables entries must be set again.";
			return Format(format, string.Join(", ", paths));
		}

		public static string DeleteRegistryConfirmation(string fileName, RegistryModel model,
			IEnumerable<RegistryModel> otherModels, IReadOnlyList<string> deletedFiles)
		{
			if (fileName == null)
			{
				throw new ArgumentNullException(nameof(fileName));
			}

			if (model == null)
			{
				throw new ArgumentNullException(nameof(model));
			}

			if (otherModels == null)
			{
				throw new ArgumentNullException(nameof(otherModels));
			}

			if (deletedFiles == null)
			{
				throw new ArgumentNullException(nameof(deletedFiles));
			}

			List<RegistryModel> others = otherModels.ToList();
			List<string> categories = model.Categories
				.Where(c => !c.IsExtension)
				.Select(c => Format("{0}, {1}", QualifiedClass(c.Namespace, c.ClassName),
					WindowTexts.Count(c.Entries.Count, "entry", "entries")))
				.ToList();
			List<string> extensions = model.Categories
				.Where(c => c.IsExtension)
				.Select(c => ExtensionLine(c, others))
				.ToList();
			var builder = new StringBuilder("Delete registry ").Append(fileName).Append('?');
			if (categories.Count == 0 && extensions.Count == 0)
			{
				builder.Append("\n\nIt has no categories or extensions.");
			}

			AppendSection(builder, "Categories", categories);
			AppendSection(builder, "Extensions", extensions);
			AppendSection(builder, "Generated files to delete", deletedFiles);
			builder.Append("\n\n").Append(LostHistory(model)).Append("\n\n").Append(DeleteRegistryConsequences)
				.Append("\n\n").Append(DeleteRegistryRestore);
			return builder.ToString();
		}

		public static string ChangedSettings(string fileName, RegistrySettings before, RegistrySettings after,
			string folderAssembly)
		{
			if (before == null)
			{
				throw new ArgumentNullException(nameof(before));
			}

			if (after == null)
			{
				throw new ArgumentNullException(nameof(after));
			}

			var changes = new List<string>();
			if (!string.Equals(before.Namespace, after.Namespace, StringComparison.Ordinal))
			{
				changes.Add(after.Namespace.Length > 0 ? "namespace " + after.Namespace : "no namespace");
			}

			if (!string.Equals(before.TargetAssembly, after.TargetAssembly, StringComparison.Ordinal))
			{
				changes.Add("target assembly " + TargetAssemblyText(after.TargetAssembly, folderAssembly));
			}

			if (before.IsCodeGenerationEnabled != after.IsCodeGenerationEnabled)
			{
				changes.Add(after.IsCodeGenerationEnabled ? "code generation on" : "code generation off");
			}

			if (before.IsIncludedInBuild != after.IsIncludedInBuild)
			{
				changes.Add(after.IsIncludedInBuild ? "included in build" : "not included in build");
			}

			return Format("Changed settings of {0}: {1}.", fileName, string.Join(", ", changes));
		}

		public static string TargetAssemblyText(string targetAssembly, string folderAssembly)
		{
			if (targetAssembly == null)
			{
				throw new ArgumentNullException(nameof(targetAssembly));
			}

			if (folderAssembly == null)
			{
				throw new ArgumentNullException(nameof(folderAssembly));
			}

			return targetAssembly.Length > 0
				? targetAssembly
				: "Folder assembly (" + (folderAssembly.Length > 0 ? folderAssembly : "none") + ")";
		}

		public static string Undid(string label, bool isCodeRewritten)
		{
			string format = isCodeRewritten
				? "Undid {0}. Registry files are restored, code is regenerated and references in code are rewritten "
					+ "back."
				: "Undid {0}. Registry files are restored and code is regenerated.";
			return Format(format, label);
		}

		public static string Redid(string label, bool isCodeRewritten)
		{
			string format = isCodeRewritten
				? "Redid {0}. Registry files are restored, code is regenerated and references in code are rewritten "
					+ "again."
				: "Redid {0}. Registry files are restored and code is regenerated.";
			return Format(format, label);
		}

		public static string CodeRewrite(CodeRewritePlan plan, int skippedFileCount, bool isCodeRewritten,
			bool isCodeRewriteStopped)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			var parts = new List<string>();
			if (isCodeRewritten)
			{
				parts.Add(RewriteSummary(plan, skippedFileCount, "; see the Console."));
			}

			if (isCodeRewriteStopped)
			{
				parts.Add(CodeNotRegenerated);
			}

			return string.Join(" ", parts);
		}

		public static string CodeRewriteBlocked(IEnumerable<RewriteProblem> problems)
		{
			if (problems == null)
			{
				throw new ArgumentNullException(nameof(problems));
			}

			var builder = new StringBuilder("References in code cannot be rewritten, so nothing was changed:");
			foreach (RewriteProblem problem in problems)
			{
				builder.Append("\n- ").Append(Location(problem.Path, problem.Line, problem.Column)).Append(": ")
					.Append(problem.Message);
			}

			return builder.ToString();
		}

		public static string CodeRewriteLog(string label, CodeRewritePlan plan, IReadOnlyList<SkippedFile> skippedFiles)
		{
			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (skippedFiles == null)
			{
				throw new ArgumentNullException(nameof(skippedFiles));
			}

			List<string> lines = plan.Edits
				.Select(e => Format("{0}: {1} → {2}", Location(e.Path, e.Line, e.Column), e.OldText, e.NewText))
				.Concat(plan.RenamedPartials.Select(p => Format("{0}: partial class {1} → {2}",
					Location(p.Path, p.Line, p.Column), p.OldFullName, p.NewFullName)))
				.Concat(plan.Skipped.Select(s => Format("{0}: skipped: {1}", Location(s.Path, s.Line, s.Column),
					s.Reason)))
				.Concat(skippedFiles.Select(f => Format("{0}: skipped file: {1}", f.Path, f.Reason)))
				.ToList();
			if (lines.Count == 0)
			{
				return string.Empty;
			}

			var builder = new StringBuilder("AID: ").Append(label).Append(": ")
				.Append(RewriteSummary(plan, skippedFiles.Count, "."));
			AppendLimited(builder, lines);
			return builder.ToString();
		}

		public static string CleanedUp(int removedCount, IReadOnlyList<CleanupKeptItem> kept,
			IReadOnlyList<CleanupKey> missing)
		{
			if (kept == null)
			{
				throw new ArgumentNullException(nameof(kept));
			}

			if (missing == null)
			{
				throw new ArgumentNullException(nameof(missing));
			}

			string text = RemovedText(removedCount);
			if (kept.Count > 0)
			{
				CleanupKeptItem first = kept[0];
				text += Format(" {0}, first {1}: {2}", WindowTexts.Count(kept.Count, "stays", "stay"),
					first.Item.Description, first.Message);
			}

			return missing.Count > 0 ? text + " " + MissingText(missing.Count) : text;
		}

		public static string CleanupLog(string label, IReadOnlyList<CleanupRemovableItem> removed,
			IReadOnlyList<CleanupKeptItem> kept, IReadOnlyList<CleanupKey> missing)
		{
			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			if (removed == null)
			{
				throw new ArgumentNullException(nameof(removed));
			}

			if (kept == null)
			{
				throw new ArgumentNullException(nameof(kept));
			}

			if (missing == null)
			{
				throw new ArgumentNullException(nameof(missing));
			}

			var lines = new List<string>();
			foreach (CleanupRemovableItem item in removed)
			{
				lines.Add(Format("Removed: {0}. {1}", item.Item.Description, item.Item.Outcome));
				lines.AddRange(item.StringWarnings.Select(w => Format("  {0}: string stops resolving at runtime: {1}",
					w.Location, OneLine(w.Text))));
			}

			foreach (CleanupKeptItem item in kept)
			{
				lines.Add(Format("Stays: {0}. {1}", item.Item.Description, item.Message));
				lines.AddRange(item.References.Select(r => Format("  {0}: {1}", r.Location, OneLine(r.Text))));
				lines.AddRange(item.Files.Select(f => Format("  {0}: could not be read", f)));
			}

			lines.AddRange(missing.Select(k => Format("No longer exists: {0} in {1}", k.Name, k.RegistryPath)));
			if (lines.Count == 0)
			{
				return string.Empty;
			}

			var builder = new StringBuilder("AID: ").Append(label).Append(": ").Append(RemovedText(removed.Count));
			if (kept.Count > 0)
			{
				builder.Append(' ').Append(WindowTexts.Count(kept.Count, "stays.", "stay."));
			}

			if (missing.Count > 0)
			{
				builder.Append(' ').Append(MissingText(missing.Count));
			}

			AppendLimited(builder, lines);
			return builder.ToString();
		}

		public static string ReuseDialogMessage(string qualifiedName, bool isCategory)
		{
			if (qualifiedName == null)
			{
				throw new ArgumentNullException(nameof(qualifiedName));
			}

			var format = "Old code on other branches, in other projects and in consumers of a package that still uses "
				+ "{0} compiles against the new {1} without a warning. Data that stored the old owner's ID keeps "
				+ "showing Deleted. AID Undo restores the registry here, but not code elsewhere.";
			return Format(format, qualifiedName, isCategory ? "category" : "entry");
		}

		public static string ReleasedReservedName(string qualifiedName, bool isCategory)
		{
			if (qualifiedName == null)
			{
				throw new ArgumentNullException(nameof(qualifiedName));
			}

			var format = "The reserved name {0} was released: old code that uses it now refers to this {1}.";
			return Format(format, qualifiedName, isCategory ? "category" : "entry");
		}

		public static string Discarded(string label)
		{
			return Format("Discarded the step '{0}'. Older steps can be undone again.", label);
		}

		public static string GaveNewIdentity(string fileName)
		{
			return Format("Gave {0} a new identity: new IDs and a new identity GUID.", fileName);
		}

		public static string QualifiedClass(string namespaceName, string className)
		{
			return string.IsNullOrEmpty(namespaceName) ? className : namespaceName + "." + className;
		}

		private static string FormChangeFallback(ExtensionFormChange change)
		{
			if (!change.HasGeneratedCode)
			{
				return "The extension has no generated code, so no references are rewritten and no obsolete class "
					+ "stays.";
			}

			if (change.IsPartialBefore)
			{
				return "References are rewritten. There is no obsolete fallback: references the rewrite misses stop "
					+ "compiling.";
			}

			var format = "References are rewritten. {0} stays as an obsolete class, so missed references still compile "
				+ "with a warning.";
			return Format(format, change.OldClassName);
		}

		private static string KeptExtensionCodeFormat(bool isPartial, int entryCount)
		{
			if (isPartial)
			{
				switch (entryCount)
				{
					case 0:
						return " No constant of it stays in generated code.";
					case 1:
						return " The obsolete constant of its entry stays in {0}, so code that still uses it fails "
							+ "with a clear message.";
					default:
						return " The obsolete constants of its entries stay in {0}, so code that still uses them fails "
							+ "with a clear message.";
				}
			}

			switch (entryCount)
			{
				case 0:
					return " {0} stays as an obsolete class, so code that still uses it fails with a clear message.";
				case 1:
					return " {0} stays as an obsolete class with the obsolete constant of its entry, so code that "
						+ "still uses them fails with a clear message.";
				default:
					return " {0} stays as an obsolete class with the obsolete constants of its entries, so code that "
						+ "still uses them fails with a clear message.";
			}
		}

		private static string ExtensionLine(CategoryModel extension, List<RegistryModel> others)
		{
			string baseName = extension.ID.ToString(CultureInfo.InvariantCulture);
			CategoryModel baseCategory = others.SelectMany(m => m.Categories)
				.FirstOrDefault(c => !c.IsExtension && c.ID == extension.ID);
			CategoryTombstoneModel tombstone = others.SelectMany(m => m.CategoryTombstones)
				.FirstOrDefault(t => t.ID == extension.ID);
			if (baseCategory != null)
			{
				baseName = QualifiedClass(baseCategory.Namespace, baseCategory.ClassName);
			}
			else if (tombstone != null)
			{
				baseName = "deleted " + QualifiedClass(tombstone.Namespace, tombstone.ClassName);
			}

			return extension.IsDeleted
				? Format("{0} extends {1}, deleted", extension.ClassName, baseName)
				: Format("{0} extends {1}, {2}", extension.ClassName, baseName,
					WindowTexts.Count(extension.Entries.Count, "entry", "entries"));
		}

		private static string LostHistory(RegistryModel model)
		{
			int oldNameCount = model.Categories.Sum(c => c.ObsoleteClasses.Count
				+ c.Entries.Sum(e => e.ObsoleteAliases.Count));
			var counts = new List<string>();
			AddCount(counts, model.EntryTombstones.Count, "deleted entry", "deleted entries");
			AddCount(counts, model.CategoryTombstones.Count, "deleted category", "deleted categories");
			AddCount(counts, model.Categories.Count(c => c.IsDeleted), "deleted extension", "deleted extensions");
			AddCount(counts, model.ReservedAliases.Count + model.ReservedClassNames.Count, "reserved name",
				"reserved names");
			AddCount(counts, oldNameCount, "old name in generated code", "old names in generated code");
			return counts.Count > 0
				? "History that is lost: " + string.Join(", ", counts) + "."
				: "It has no history to lose: no deleted entries, categories or extensions, reserved names or old "
					+ "names.";
		}

		private static void AddCount(List<string> counts, int count, string singular, string plural)
		{
			if (count > 0)
			{
				counts.Add(WindowTexts.Count(count, singular, plural));
			}
		}

		private static void AppendSection(StringBuilder builder, string heading, IReadOnlyList<string> lines)
		{
			if (lines.Count == 0)
			{
				return;
			}

			builder.Append("\n\n").Append(heading).Append(" (").Append(lines.Count.ToString(CultureInfo.InvariantCulture))
				.Append("):");
			foreach (string line in lines.Take(ConfirmationListLimit))
			{
				builder.Append("\n- ").Append(line);
			}

			if (lines.Count > ConfirmationListLimit)
			{
				builder.Append('\n').Append(Format("… and {0} more", lines.Count - ConfirmationListLimit));
			}
		}

		private static void AppendLimited(StringBuilder builder, List<string> lines)
		{
			foreach (string line in lines.Take(CodeRewriteLogLineLimit))
			{
				builder.Append('\n').Append(line);
			}

			if (lines.Count > CodeRewriteLogLineLimit)
			{
				builder.Append('\n').Append(Format("… and {0} more", lines.Count - CodeRewriteLogLineLimit));
			}
		}

		private static string RemovedText(int removedCount)
		{
			return removedCount > 0
				? Format("Removed {0}.", WindowTexts.Count(removedCount, "old name", "old names"))
				: "Removed no old names.";
		}

		private static string MissingText(int missingCount)
		{
			return WindowTexts.Count(missingCount, "selected name no longer exists.",
				"selected names no longer exist.");
		}

		private static string OneLine(string text)
		{
			return text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
		}

		private static string RewriteSummary(CodeRewritePlan plan, int skippedFileCount, string skippedEnding)
		{
			var builder = new StringBuilder();
			if (plan.Edits.Count == 0)
			{
				builder.Append("Found no references to rewrite.");
			}
			else
			{
				string references = WindowTexts.Count(plan.Edits.Count, "reference", "references");
				builder.Append(Format("Rewrote {0} in {1}.", references, WindowTexts.Count(plan.Files.Count, "file",
					"files")));
			}

			if (plan.RenamedPartials.Count > 0)
			{
				string parts = WindowTexts.Count(plan.RenamedPartials.Count, "partial part", "partial parts");
				builder.Append(" Renamed ").Append(parts).Append('.');
			}

			var skipped = new List<string>();
			if (plan.Skipped.Count > 0)
			{
				skipped.Add(WindowTexts.Count(plan.Skipped.Count, "place", "places"));
			}

			if (skippedFileCount > 0)
			{
				skipped.Add(WindowTexts.Count(skippedFileCount, "file", "files"));
			}

			if (skipped.Count > 0)
			{
				builder.Append(" Skipped ").Append(string.Join(" and ", skipped)).Append(skippedEnding);
			}

			return builder.ToString();
		}

		private static string Location(string path, int line, int column)
		{
			return Format("{0}({1},{2})", path, line, column);
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}
	}
}
