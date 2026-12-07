using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidOperations
	{
		private const string CreateRegistryLabel = "Create registry";
		private const string NewIdentityLabel = "New identity";
		private const string AddCategoryLabel = "Add category";
		private const string RenameCategoryLabel = "Rename category";
		private const string AddEntryLabel = "Add entry";
		private const string AddEntriesLabel = "Add entries";
		private const string RenameEntryLabel = "Rename entry";
		private const string DeleteEntryLabel = "Delete entry";
		private const string DeleteCategoryLabel = "Delete category";
		private const string AddExtensionLabel = "Add extension";
		private const string RenameExtensionLabel = "Rename extension";
		private const string ChangeExtensionFormLabel = "Change extension form";
		private const string DeleteExtensionLabel = "Delete extension";
		private const string DeleteRegistryLabel = "Delete registry";
		private const string MetaExtension = ".meta";
		private const string MetaGuidKey = "guid:";
		private const string ChangeSettingsLabel = "Change settings";
		private const string CleanUpLabel = "Clean up old names";
		private const string UndoLabelPrefix = "Undo ";
		private const string RedoLabelPrefix = "Redo ";

		private static readonly UTF8Encoding Utf8WithoutBom = new(false);

		private readonly AidRegistryDatabase _database;
		private readonly IAidGenerationHost _host;
		private readonly AidUndoHistory _history;
		private readonly IDGenerator _idGenerator;
		private readonly IAidSourceFiles _sourceFiles;
		private readonly bool _usesTrash;
		private readonly bool _isDryRun;

		public static AidOperations Shared { get; } = new(AidRegistryDatabase.Shared, new AidGenerationHost(),
			AidUndoStack.instance.History, new IDGenerator(new CryptographicRandomByteSource()),
			new AssetDatabaseSourceFiles(), true);

		public AidUndoHistory History
		{
			get { return _history; }
		}

		public bool IsDryRun
		{
			get { return _isDryRun; }
		}

		public AidOperations(AidRegistryDatabase database, IAidGenerationHost host, AidUndoHistory history,
			IDGenerator idGenerator, IAidSourceFiles sourceFiles, bool usesTrash)
			: this(database, host, history, idGenerator, sourceFiles, usesTrash, false)
		{
		}

		public AidOperations(AidRegistryDatabase database, IAidGenerationHost host, AidUndoHistory history,
			IDGenerator idGenerator, IAidSourceFiles sourceFiles, bool usesTrash, bool isDryRun)
		{
			_database = database ?? throw new ArgumentNullException(nameof(database));
			_host = host ?? throw new ArgumentNullException(nameof(host));
			_history = history ?? throw new ArgumentNullException(nameof(history));
			_idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
			_sourceFiles = sourceFiles ?? throw new ArgumentNullException(nameof(sourceFiles));
			_usesTrash = usesTrash;
			_isDryRun = isDryRun;
		}

		public AidOperationResult CreateRegistry(string path, string namespaceName)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (namespaceName == null)
			{
				throw new ArgumentNullException(nameof(namespaceName));
			}

			string folder = AidAssemblyCollector.GetFolder(path);
			string folderAssembly = AidAssemblyCollector.GetFolderAssembly(folder);
			string fileName = Path.GetFileNameWithoutExtension(path);
			return Execute(CreateRegistryLabel, null, false, false,
				c => RegistryOperations.CreateRegistry(c, path, fileName, folderAssembly, namespaceName));
		}

		public AidOperationResult PreviewNewIdentity(string path)
		{
			return Execute(NewIdentityLabel, path, false, true,
				c => RegistryOperations.NewIdentity(c, path, _idGenerator));
		}

		public AidOperationResult ApplyPreview(AidOperationPreview preview)
		{
			if (preview == null)
			{
				throw new ArgumentNullException(nameof(preview));
			}

			_database.Refresh();
			AidRegistrySnapshot snapshot = _database.Snapshot;
			if (!preview.IsBuiltFrom(snapshot) || !HoldsSnapshotContent(snapshot))
			{
				var format = "Registries changed after the preview of '{0}'. Run the command again.";
				return AidOperationResult.Refused(OperationRefusal.PreviewOutdated, Format(format, preview.Label));
			}

			return ExecuteOn(snapshot, preview.Label, preview.IsAcceptanceRequired, false, c => preview.Operation);
		}

		public AidOperationResult AddCategory(string path, string className, bool releaseReservations = false)
		{
			return Execute(AddCategoryLabel, path, true, false,
				c => RegistryOperations.AddCategory(c, path, className, _idGenerator, releaseReservations));
		}

		public AidOperationResult AddCategory(string path, string className, string namespaceName,
			bool releaseReservations = false)
		{
			return Execute(AddCategoryLabel, path, true, false,
				c => RegistryOperations.AddCategory(c, path, className, namespaceName, _idGenerator,
					releaseReservations));
		}

		public AidOperationResult RenameCategory(string path, ulong categoryID, string className,
			string namespaceName, bool releaseReservations = false)
		{
			return Execute(RenameCategoryLabel, path, true, false,
				c => RegistryOperations.RenameCategory(c, path, categoryID, className, namespaceName,
					releaseReservations));
		}

		public AidOperationResult AddEntry(string path, ulong categoryID, string alias,
			bool releaseReservations = false)
		{
			return Execute(AddEntryLabel, path, true, false,
				c => RegistryOperations.AddEntry(c, path, categoryID, alias, _idGenerator, releaseReservations));
		}

		public AidOperationResult PreviewAddEntry(string path, ulong categoryID, string alias)
		{
			return Execute(AddEntryLabel, path, true, true,
				c => RegistryOperations.AddEntry(c, path, categoryID, alias, _idGenerator));
		}

		public AidOperationResult AddEntries(string path, ulong categoryID, IReadOnlyList<string> aliases)
		{
			return AddEntries(path, categoryID, aliases, false);
		}

		public AidOperationResult PreviewAddEntries(string path, ulong categoryID, IReadOnlyList<string> aliases)
		{
			return AddEntries(path, categoryID, aliases, true);
		}

		public AidOperationResult RenameEntry(string path, ulong entryID, string alias,
			bool releaseReservations = false)
		{
			return Execute(RenameEntryLabel, path, true, false,
				c => RegistryOperations.RenameEntry(c, path, entryID, alias, releaseReservations));
		}

		public AidOperationResult DeleteEntry(string path, ulong entryID)
		{
			return Execute(DeleteEntryLabel, path, true, false,
				c => RegistryOperations.DeleteEntry(c, path, entryID));
		}

		public AidOperationResult DeleteCategory(string path, ulong categoryID)
		{
			return Execute(DeleteCategoryLabel, path, true, false,
				c => RegistryOperations.DeleteCategory(c, path, categoryID));
		}

		public AidOperationResult AddExtension(string path, ulong baseCategoryID, string className,
			bool releaseReservations = false)
		{
			return Execute(AddExtensionLabel, path, true, false,
				c => RegistryOperations.AddExtension(c, path, baseCategoryID, className, releaseReservations));
		}

		public AidOperationResult RenameExtension(string path, ulong categoryID, string className,
			bool releaseReservations = false, bool confirmFormChange = false)
		{
			string label = confirmFormChange ? ChangeExtensionFormLabel : RenameExtensionLabel;
			return Execute(label, path, true, false, c => RegistryOperations.RenameExtension(c, path, categoryID,
				className, releaseReservations, confirmFormChange));
		}

		public AidOperationResult DeleteExtension(string path, ulong categoryID)
		{
			return Execute(DeleteExtensionLabel, path, true, false,
				c => RegistryOperations.DeleteExtension(c, path, categoryID));
		}

		public ExtensionTargets CollectExtensionTargets(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			GenerationEnvironment environment = _host.CollectEnvironment();
			return new ExtensionTargets(AidCodeGeneration.CreateRegistries(snapshot), environment.Assemblies,
				GeneratedCategoriesOf(environment));
		}

		public AidOperationResult PreviewDeleteRegistry(string path)
		{
			return Execute(DeleteRegistryLabel, path, true, true, c => RegistryOperations.DeleteRegistry(c, path));
		}

		public AidOperationResult ChangeSettings(string path, RegistrySettings settings)
		{
			return Execute(ChangeSettingsLabel, path, true, false,
				c => RegistryOperations.ChangeSettings(c, path, settings));
		}

		public AidCleanupPreview PreviewCleanup(CleanupScope scope)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			_database.Refresh();
			GenerationEnvironment environment = _host.CollectEnvironment();
			RegistryOperationContext context = CreateContext(_database.Snapshot, environment);
			IReadOnlyList<CleanupItem> items = CleanupItems.Collect(context.Registries, scope);
			if (!AidCleanupScanner.TryScan(_sourceFiles, CleanUpLabel, context.Registries,
				context.GeneratedCategories, items, out CleanupScan scan))
			{
				return AidCleanupPreview.Canceled;
			}

			CleanupOutcome outcome = CleanupAcceptance.Accept(context, environment, scan, scan.RemovableKeys);
			return AidCleanupPreview.Scanned(scope, RemovableOf(scan, outcome.Removed),
				scan.Kept.Concat(outcome.Kept));
		}

		public AidCleanupResult CleanUp(IEnumerable<CleanupKey> keys)
		{
			if (keys == null)
			{
				throw new ArgumentNullException(nameof(keys));
			}

			ThrowIfDryRun(CleanUpLabel);

			List<CleanupKey> selected = keys.ToList();
			if (selected.Contains(null))
			{
				throw new ArgumentException("The collection contains null.", nameof(keys));
			}

			_database.Refresh();
			AidRegistrySnapshot snapshot = _database.Snapshot;
			GenerationEnvironment environment = _host.CollectEnvironment();
			RegistryOperationContext context = CreateContext(snapshot, environment);
			var selectedSet = new HashSet<CleanupKey>(selected);
			IReadOnlyList<CleanupItem> all = CleanupItems.Collect(context.Registries, CleanupScope.Project);
			List<CleanupItem> selectedClasses = all.Where(i => i.IsClass && selectedSet.Contains(i.Key)).ToList();
			List<CleanupItem> items = all
				.Where(i => selectedSet.Contains(i.Key) || selectedClasses.Any(c => c.Carries(i)))
				.ToList();
			if (!AidCleanupScanner.TryScan(_sourceFiles, CleanUpLabel, context.Registries,
				context.GeneratedCategories, items, out CleanupScan scan))
			{
				return AidCleanupResult.Refused(AidOperationResult.Refused(OperationRefusal.Canceled,
					OperationTexts.CleanupCanceled));
			}

			CleanupOutcome outcome = CleanupAcceptance.Accept(context, environment, scan, selected);
			if (!outcome.IsAccepted)
			{
				RegistryOperationOutcome refused = outcome.Outcome;
				AidOperationResult refusal = AidOperationResult.Refused(refused.Refusal, refused.Message,
					refused.NewErrors);
				return Report(AidCleanupResult.Completed(refusal, Array.Empty<CleanupRemovableItem>(), outcome.Kept,
					outcome.Missing));
			}

			AidOperationResult writeRefusal = CheckWrites(snapshot, outcome.Outcome, out List<AidUndoFile> undoFiles);
			if (writeRefusal != null)
			{
				return AidCleanupResult.Refused(writeRefusal);
			}

			AidOperationResult applied = Commit(CleanUpLabel, undoFiles, AidCodeRewrite.None, outcome.Outcome);
			return Report(AidCleanupResult.Completed(applied, RemovableOf(scan, outcome.Removed), outcome.Kept,
				outcome.Missing));
		}

		public AidOperationResult Undo()
		{
			ThrowIfDryRun("Undo");
			AidUndoRecord record = _history.PeekUndo();
			if (record == null)
			{
				return AidOperationResult.Refused(OperationRefusal.NothingToUndo, "There is nothing to undo.");
			}

			_database.Refresh();
			AidRegistrySnapshot snapshot = _database.Snapshot;
			foreach (AidUndoFile file in record.Files)
			{
				if (IsReadOnlyNow(snapshot, file.Path))
				{
					return RefuseReadOnlyHistory("undo", record, file.Path);
				}

				if (!HoldsText(file.Path, file.HasAfterText, file.AfterText))
				{
					return RefuseChangedHistory("undo", record, file.Path);
				}
			}

			IEnumerable<FileWrite> writes = record.Files.Select(f => f.IsDeleted
				? FileWrite.Restored(f.Path, f.BeforeText, f.MetaText)
				: new FileWrite(f.Path, f.HasBeforeText ? f.BeforeText : null));
			AidOperationResult result = Restore(record.Label, UndoLabelPrefix + record.Label, writes.ToList());
			if (result.IsAccepted)
			{
				_history.CompleteUndo();
			}

			return result;
		}

		public AidOperationResult Redo()
		{
			ThrowIfDryRun("Redo");
			AidUndoRecord record = _history.PeekRedo();
			if (record == null)
			{
				return AidOperationResult.Refused(OperationRefusal.NothingToRedo, "There is nothing to redo.");
			}

			_database.Refresh();
			AidRegistrySnapshot snapshot = _database.Snapshot;
			foreach (AidUndoFile file in record.Files)
			{
				if (IsReadOnlyNow(snapshot, file.Path))
				{
					return RefuseReadOnlyHistory("redo", record, file.Path);
				}

				if (!HoldsText(file.Path, file.HasBeforeText, file.BeforeText))
				{
					return RefuseChangedHistory("redo", record, file.Path);
				}
			}

			foreach (AidUndoFile file in record.Files.Where(f => f.IsDeleted))
			{
				file.ReplaceMetaText(ReadMetaText(file.Path));
			}

			AidOperationResult result = Restore(record.Label, RedoLabelPrefix + record.Label,
				record.Files.Select(WriteAfter).ToList());
			if (result.IsAccepted)
			{
				_history.CompleteRedo();
			}

			return result;
		}

		public AidOperationResult DiscardUndo()
		{
			AidUndoRecord record = _history.PeekUndo();
			if (record == null)
			{
				return AidOperationResult.Refused(OperationRefusal.NothingToUndo, "There is nothing to discard.");
			}

			_history.DiscardUndo();
			return AidOperationResult.Discarded(record.Label);
		}

		public AidOperationResult DiscardRedo()
		{
			AidUndoRecord record = _history.PeekRedo();
			if (record == null)
			{
				return AidOperationResult.Refused(OperationRefusal.NothingToRedo, "There is nothing to discard.");
			}

			_history.DiscardRedo();
			return AidOperationResult.Discarded(record.Label);
		}

		private void ThrowIfDryRun(string action)
		{
			if (_isDryRun)
			{
				var format = "{0} is not available on dry-run operations.";
				throw new InvalidOperationException(Format(format, action));
			}
		}

		private AidOperationResult AddEntries(string path, ulong categoryID, IReadOnlyList<string> aliases,
			bool isPreview)
		{
			if (aliases == null)
			{
				throw new ArgumentNullException(nameof(aliases));
			}

			string[] copy = aliases.ToArray();
			return Execute(AddEntriesLabel, path, true, isPreview,
				c => RegistryOperations.AddEntries(c, path, categoryID, copy, _idGenerator));
		}

		private AidOperationResult Execute(string label, string targetPath, bool isAcceptanceRequired,
			bool isPreview, Func<RegistryOperationContext, RegistryOperationResult> operation)
		{
			_database.Refresh();
			AidRegistrySnapshot snapshot = _database.Snapshot;
			AidRegistryRecord target = targetPath == null ? null : FindRecord(snapshot, targetPath);
			if (target != null && !target.ParseResult.IsValid)
			{
				var format = "Registry {0} failed to parse. Fix the file before changing it.";
				return AidOperationResult.Refused(OperationRefusal.RegistryNotParsed, Format(format, targetPath));
			}

			return ExecuteOn(snapshot, label, isAcceptanceRequired, isPreview, operation);
		}

		private AidOperationResult ExecuteOn(AidRegistrySnapshot snapshot, string label, bool isAcceptanceRequired,
			bool isPreview, Func<RegistryOperationContext, RegistryOperationResult> operation)
		{
			GenerationEnvironment environment = _host.CollectEnvironment();
			RegistryOperationContext context = CreateContext(snapshot, environment);
			RegistryOperationResult operationResult = operation(context);
			RegistryOperationOutcome outcome = OperationAcceptance.Accept(context, environment, operationResult,
				isAcceptanceRequired);
			if (!outcome.IsAccepted)
			{
				return AidOperationResult.Refused(outcome.Refusal, outcome.Message, outcome.NewErrors);
			}

			AidOperationResult refusal = CheckWrites(snapshot, outcome, out List<AidUndoFile> undoFiles);
			if (refusal != null)
			{
				return refusal;
			}

			if (isPreview)
			{
				var preview = new AidOperationPreview(label, operationResult, isAcceptanceRequired, snapshot);
				return AidOperationResult.Previewed(preview, undoFiles.Select(f => f.Path), outcome.Plan,
					outcome.Errors, outcome.NewErrors);
			}

			var transition = new CodeRewriteTransition(context.Registries, outcome.Registries,
				context.GeneratedCategories, outcome.Plan.GeneratedCategories);
			AidCodeRewrite rewrite = AidCodeRewriter.Prepare(_sourceFiles, label, transition);
			AidOperationResult rewriteRefusal = CheckRewrite(rewrite);
			if (rewriteRefusal != null)
			{
				return rewriteRefusal;
			}

			return Commit(label, undoFiles, rewrite, outcome);
		}

		private AidOperationResult CheckWrites(AidRegistrySnapshot snapshot, RegistryOperationOutcome outcome,
			out List<AidUndoFile> undoFiles)
		{
			undoFiles = new List<AidUndoFile>();
			foreach (RegistryChange change in outcome.Changes)
			{
				AidOperationResult refusal = CheckWrite(snapshot, change, undoFiles);
				if (refusal != null)
				{
					return refusal;
				}
			}

			return null;
		}

		private AidOperationResult Commit(string label, List<AidUndoFile> undoFiles, AidCodeRewrite rewrite,
			RegistryOperationOutcome outcome)
		{
			if (!_isDryRun)
			{
				Apply(undoFiles.Select(WriteAfter).ToList(), rewrite, outcome.Plan);
				_history.Push(new AidUndoRecord(label, undoFiles));
				AidCodeRewriteConsole.Log(label, rewrite);
			}

			return AidOperationResult.Accepted(label, !_isDryRun, outcome.CreatedID,
				undoFiles.Where(f => !f.IsDeleted).Select(f => f.Path),
				undoFiles.Where(f => f.IsDeleted).Select(f => f.Path), outcome.Plan, outcome.Errors, outcome.NewErrors,
				outcome.Changes, rewrite);
		}

		private AidOperationResult CheckWrite(AidRegistrySnapshot snapshot, RegistryChange change,
			List<AidUndoFile> undoFiles)
		{
			string path = change.Path;
			if (change.IsCreated)
			{
				string createdText = AidFileWriter.Write(change.Model);
				if (AidRegistryLocation.IsReadOnly(path))
				{
					return RefuseReadOnly(path);
				}

				if (_database.Source.Exists(path))
				{
					var format = "File {0} already exists.";
					return AidOperationResult.Refused(OperationRefusal.FileExists, Format(format, path));
				}

				undoFiles.Add(AidUndoFile.Created(path, createdText));
				return null;
			}

			AidRegistryRecord record = FindRecord(snapshot, path);
			if (record == null)
			{
				var message = "An operation changed a registry that is not in the snapshot.";
				throw new InvalidOperationException(message);
			}

			if (record.IsReadOnly)
			{
				return RefuseReadOnly(path);
			}

			byte[] bytes = _database.Source.Exists(path) ? _database.Source.ReadBytes(path) : null;
			if (bytes == null || !record.HasContent(bytes))
			{
				var format = "Registry {0} changed on disk after it was imported. Wait for the import to finish and "
					+ "try again.";
				return AidOperationResult.Refused(OperationRefusal.FileChangedOnDisk, Format(format, path));
			}

			string beforeText = Utf8WithoutBom.GetString(bytes);
			undoFiles.Add(change.IsDeleted
				? AidUndoFile.Deleted(path, beforeText, ReadMetaText(path))
				: AidUndoFile.Changed(path, beforeText, AidFileWriter.Write(change.Model)));
			return null;
		}

		private AidOperationResult Restore(string label, string logLabel, IReadOnlyList<FileWrite> writes)
		{
			AidRegistrySnapshot snapshot = _database.Snapshot;
			GenerationEnvironment environment = _host.CollectEnvironment();
			var writtenPaths = new HashSet<string>(writes.Select(w => w.Path), StringComparer.Ordinal);
			IReadOnlyList<GenerationRegistry> before = AidCodeGeneration.CreateRegistries(snapshot);
			List<GenerationRegistry> registries = before.ToList();
			foreach (FileWrite write in writes)
			{
				int index = registries.FindIndex(r => string.Equals(r.Path, write.Path, StringComparison.Ordinal));
				GenerationRegistry existing = index >= 0 ? registries[index] : null;
				if (existing != null)
				{
					registries.RemoveAt(index);
				}

				if (write.Text != null)
				{
					registries.Add(CreateRestoredRegistry(write, existing));
				}
			}

			bool hasUnparsedRegistries = snapshot.Records
				.Any(r => !r.ParseResult.IsValid && !writtenPaths.Contains(r.AssetPath));
			var remainingGuids = new HashSet<Guid>(registries.Select(r => r.Model.DataGuid));
			List<Guid> removedGuids = before.Select(r => r.Model.DataGuid)
				.Where(g => !remainingGuids.Contains(g))
				.ToList();
			OperationEvaluation evaluation = OperationAcceptance.Evaluate(environment, registries,
				hasUnparsedRegistries, removedGuids);
			var transition = new CodeRewriteTransition(before, registries, GeneratedCategoriesOf(environment),
				evaluation.Plan.GeneratedCategories);
			AidCodeRewrite rewrite = AidCodeRewriter.Prepare(_sourceFiles, logLabel, transition);
			AidOperationResult rewriteRefusal = CheckRewrite(rewrite);
			if (rewriteRefusal != null)
			{
				return rewriteRefusal;
			}

			IReadOnlyList<string> newGuidPaths = Apply(writes, rewrite, evaluation.Plan);
			AidCodeRewriteConsole.Log(logLabel, rewrite);
			return AidOperationResult.Accepted(label, true, 0, writes.Where(w => w.Text != null).Select(w => w.Path),
				writes.Where(w => w.Text == null).Select(w => w.Path), evaluation.Plan, evaluation.Errors,
				Array.Empty<OperationError>(), Array.Empty<RegistryChange>(), rewrite, newGuidPaths);
		}

		private IReadOnlyList<string> Apply(IReadOnlyList<FileWrite> writes, AidCodeRewrite rewrite,
			CodeGenerationPlan plan)
		{
			var newGuidPaths = new List<string>();
			AssetDatabase.StartAssetEditing();
			try
			{
				foreach (FileWrite write in writes)
				{
					if (write.Text == null)
					{
						Delete(write);
						continue;
					}

					if (write.MetaText != null && !TryWriteMeta(write.Path, write.MetaText))
					{
						newGuidPaths.Add(write.Path);
					}

					File.WriteAllText(Path.GetFullPath(write.Path), write.Text, Utf8WithoutBom);
					AssetDatabase.ImportAsset(write.Path);
				}

				rewrite.Write(_sourceFiles);
				_host.Apply(plan);
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}

			return newGuidPaths;
		}

		private void Delete(FileWrite write)
		{
			if (write.IsTrashed && _usesTrash && AssetDatabase.MoveAssetToTrash(write.Path))
			{
				return;
			}

			AssetDatabase.DeleteAsset(write.Path);
		}

		private static bool TryWriteMeta(string path, string metaText)
		{
			string guid = ReadMetaGuid(metaText);
			if (guid.Length == 0)
			{
				return false;
			}

			string owner = AssetDatabase.GUIDToAssetPath(guid);
			if (owner.Length > 0 && !string.Equals(owner, path, StringComparison.Ordinal)
				&& AssetDatabase.AssetPathExists(owner))
			{
				return false;
			}

			File.WriteAllText(Path.GetFullPath(path + MetaExtension), metaText, Utf8WithoutBom);
			return true;
		}

		private static string ReadMetaText(string path)
		{
			string metaPath = Path.GetFullPath(path + MetaExtension);
			return File.Exists(metaPath) ? File.ReadAllText(metaPath, Encoding.UTF8) : string.Empty;
		}

		private static string ReadMetaGuid(string metaText)
		{
			foreach (string line in metaText.Split('\n'))
			{
				string trimmed = line.Trim();
				if (!trimmed.StartsWith(MetaGuidKey, StringComparison.Ordinal))
				{
					continue;
				}

				string guid = trimmed.Substring(MetaGuidKey.Length).Trim();
				return guid.Length == 32 && guid.All(Uri.IsHexDigit) ? guid : string.Empty;
			}

			return string.Empty;
		}

		private static FileWrite WriteAfter(AidUndoFile file)
		{
			return file.IsDeleted ? FileWrite.Trashed(file.Path) : new FileWrite(file.Path, file.AfterText);
		}

		private bool HoldsSnapshotContent(AidRegistrySnapshot snapshot)
		{
			IAidRegistrySource source = _database.Source;
			return snapshot.Records.All(r => source.Exists(r.AssetPath) && r.HasContent(source.ReadBytes(r.AssetPath)));
		}

		private static bool IsReadOnlyNow(AidRegistrySnapshot snapshot, string path)
		{
			AidRegistryRecord record = FindRecord(snapshot, path);
			return record != null ? record.IsReadOnly : AidRegistryLocation.IsReadOnly(path);
		}

		private bool HoldsText(string path, bool shouldExist, string text)
		{
			IAidRegistrySource source = _database.Source;
			if (!source.Exists(path))
			{
				return !shouldExist;
			}

			return shouldExist && source.ReadBytes(path).SequenceEqual(Utf8WithoutBom.GetBytes(text));
		}

		private static AidCleanupResult Report(AidCleanupResult result)
		{
			AidCleanupConsole.Log(CleanUpLabel, result);
			return result;
		}

		private static IReadOnlyList<CleanupRemovableItem> RemovableOf(CleanupScan scan,
			IEnumerable<CleanupItem> items)
		{
			var removable = new List<CleanupRemovableItem>();
			foreach (CleanupItem item in items)
			{
				removable.Add(scan.TryGetRemovable(item.Key, out CleanupRemovableItem found)
					? found
					: new CleanupRemovableItem(item, Array.Empty<CleanupReference>()));
			}

			return removable;
		}

		private static AidOperationResult CheckRewrite(AidCodeRewrite rewrite)
		{
			if (rewrite.IsCanceled)
			{
				return AidOperationResult.Refused(OperationRefusal.Canceled, OperationTexts.CodeRewriteCanceled);
			}

			if (rewrite.Plan.HasProblems)
			{
				return AidOperationResult.Refused(OperationRefusal.CodeRewriteBlocked,
					OperationTexts.CodeRewriteBlocked(rewrite.Plan.Problems));
			}

			return null;
		}

		private static RegistryOperationContext CreateContext(AidRegistrySnapshot snapshot,
			GenerationEnvironment environment)
		{
			bool hasUnparsedRegistries = snapshot.Records.Any(r => !r.ParseResult.IsValid);
			return new RegistryOperationContext(AidCodeGeneration.CreateRegistries(snapshot), hasUnparsedRegistries,
				GeneratedCategoriesOf(environment));
		}

		private static GeneratedCategories GeneratedCategoriesOf(GenerationEnvironment environment)
		{
			return new GeneratedCategories(environment.ExistingFiles.Select(f => f.Header));
		}

		private static GenerationRegistry CreateRestoredRegistry(FileWrite write, GenerationRegistry existing)
		{
			AidFileParseResult parseResult = AidFileParser.Parse(write.Text);
			if (!parseResult.IsValid)
			{
				throw new InvalidOperationException("A stored registry text does not parse.");
			}

			if (existing != null)
			{
				return existing.WithModel(parseResult.Registry);
			}

			string folderAssembly = AidAssemblyCollector.GetFolderAssembly(AidAssemblyCollector.GetFolder(write.Path));
			return new GenerationRegistry(parseResult.Registry, Path.GetFileNameWithoutExtension(write.Path),
				write.Path, false, folderAssembly);
		}

		private static AidRegistryRecord FindRecord(AidRegistrySnapshot snapshot, string path)
		{
			return snapshot.Records.FirstOrDefault(r => string.Equals(r.AssetPath, path, StringComparison.Ordinal));
		}

		private static AidOperationResult RefuseReadOnly(string path)
		{
			var format = "Registry {0} is read-only: it is inside an immutable package.";
			return AidOperationResult.Refused(OperationRefusal.RegistryReadOnly, Format(format, path));
		}

		private static AidOperationResult RefuseChangedHistory(string action, AidUndoRecord record, string path)
		{
			var format = "Cannot {0} '{1}': {2} changed after the operation.";
			return AidOperationResult.Refused(OperationRefusal.HistoryFilesChanged,
				Format(format, action, record.Label, path));
		}

		private static AidOperationResult RefuseReadOnlyHistory(string action, AidUndoRecord record, string path)
		{
			var format = "Cannot {0} '{1}': registry {2} is read-only now: it is inside an immutable package.";
			return AidOperationResult.Refused(OperationRefusal.HistoryFilesChanged,
				Format(format, action, record.Label, path));
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}

		private sealed class FileWrite
		{
			public string Path { get; }
			public string Text { get; }
			public string MetaText { get; }
			public bool IsTrashed { get; }

			public FileWrite(string path, string text)
				: this(path, text, null, false)
			{
			}

			private FileWrite(string path, string text, string metaText, bool isTrashed)
			{
				Path = path;
				Text = text;
				MetaText = metaText;
				IsTrashed = isTrashed;
			}

			public static FileWrite Restored(string path, string text, string metaText)
			{
				return new FileWrite(path, text, metaText, false);
			}

			public static FileWrite Trashed(string path)
			{
				return new FileWrite(path, null, null, true);
			}
		}
	}
}
