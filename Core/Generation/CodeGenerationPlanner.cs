using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeGenerationPlanner
	{
		public const string RuntimeAssemblyName = "LazyRedpaw.AID";
		public const string SettingsPageName = "Project Settings > AID";

		private readonly CodeGenerationInput _input;
		private readonly ValidationContext _index;
		private readonly Dictionary<string, GenerationAssembly> _assemblies = new(StringComparer.Ordinal);
		private readonly List<RegistryState> _states = new();
		private readonly Dictionary<RegistryModel, RegistryState> _statesByModel = new();
		private readonly Dictionary<Guid, List<RegistryState>> _statesByGuid = new();
		private readonly Dictionary<ulong, List<RegistryState>> _statesByCategory = new();
		private readonly Dictionary<ulong, RegistryState> _categoryDefinitions = new();
		private readonly Dictionary<string, ExistingGeneratedFile> _existingFiles =
			new(StringComparer.OrdinalIgnoreCase);
		private readonly HashSet<string> _invalidSettingsPaths = new(StringComparer.Ordinal);
		private readonly List<GenerationDiagnostic> _diagnostics = new();

		private CodeGenerationPlanner(CodeGenerationInput input)
		{
			_input = input;
			foreach (GenerationAssembly assembly in input.Assemblies)
			{
				if (_assemblies.ContainsKey(assembly.Name))
				{
					throw new ArgumentException("The same assembly is passed more than once.", nameof(input));
				}

				_assemblies.Add(assembly.Name, assembly);
			}

			var models = new List<RegistryModel>(input.Registries.Count);
			foreach (GenerationRegistry registry in input.Registries)
			{
				models.Add(registry.Model);
				IndexRegistry(new RegistryState(registry));
			}

			_index = new ValidationContext(models);
			foreach (ExistingGeneratedFile file in input.ExistingFiles)
			{
				IndexExistingFile(file);
			}
		}

		public static CodeGenerationPlan Plan(CodeGenerationInput input)
		{
			if (input == null)
			{
				throw new ArgumentNullException(nameof(input));
			}

			return new CodeGenerationPlanner(input).CreatePlan();
		}

		private CodeGenerationPlan CreatePlan()
		{
			ReportSettingsDiagnostics();
			MarkValidatorErrors();
			foreach (RegistryState state in _states)
			{
				state.Target = ResolveTarget(state.Registry);
			}

			foreach (RegistryState state in _states)
			{
				if (state.IsGenerating)
				{
					CheckRegistry(state);
				}
			}

			CheckDuplicatePaths();
			CheckFileOwnership();
			if (_input.HasUnparsedRegistries)
			{
				CheckUnknownRegistryFiles();
			}

			AssignGroups();
			HashSet<int> stoppedGroups = FindStoppedGroups();
			var filesToMove = new List<PlannedMove>();
			var filesToWrite = new List<PlannedFile>();
			var filesToDelete = new List<string>();
			var generatedHeaders = new List<GeneratedFileHeader>();
			CollectChanges(stoppedGroups, filesToMove, filesToWrite, filesToDelete, generatedHeaders);
			List<string> orphans = _input.HasUnparsedRegistries
				? new List<string>()
				: CollectOrphans(filesToDelete);
			return new CodeGenerationPlan(filesToMove.OrderBy(m => m.ToPath, StringComparer.Ordinal),
				filesToWrite.OrderBy(f => f.Path, StringComparer.Ordinal),
				filesToDelete.OrderBy(p => p, StringComparer.Ordinal), _diagnostics, orphans,
				new GeneratedCategories(generatedHeaders));
		}

		private void IndexRegistry(RegistryState state)
		{
			RegistryModel model = state.Registry.Model;
			_states.Add(state);
			_statesByModel.Add(model, state);
			GetOrAdd(_statesByGuid, model.DataGuid).Add(state);
			foreach (CategoryModel category in model.Categories)
			{
				AddCategoryLink(state, category.ID);
				if (!category.IsExtension && !_categoryDefinitions.ContainsKey(category.ID))
				{
					_categoryDefinitions.Add(category.ID, state);
				}
			}

			foreach (CategoryTombstoneModel tombstone in model.CategoryTombstones)
			{
				AddCategoryLink(state, tombstone.ID);
				if (!_categoryDefinitions.ContainsKey(tombstone.ID))
				{
					_categoryDefinitions.Add(tombstone.ID, state);
				}
			}
		}

		private void AddCategoryLink(RegistryState state, ulong categoryID)
		{
			List<RegistryState> states = GetOrAdd(_statesByCategory, categoryID);
			if (!states.Contains(state))
			{
				states.Add(state);
			}
		}

		private void IndexExistingFile(ExistingGeneratedFile file)
		{
			if (_existingFiles.TryGetValue(file.Path, out ExistingGeneratedFile indexed)
				&& string.Equals(indexed.Path, file.Path, StringComparison.Ordinal))
			{
				throw new ArgumentException("The same generated file is passed more than once.", "input");
			}

			_existingFiles.TryAdd(file.Path, file);

			foreach (Guid guid in file.Header.RegistryGuids)
			{
				if (_statesByGuid.TryGetValue(guid, out List<RegistryState> owners))
				{
					foreach (RegistryState owner in owners)
					{
						owner.OwnedFiles.Add(file);
					}
				}
			}
		}

		private void ReportSettingsDiagnostics()
		{
			foreach (SettingsFileDiagnostic settingsDiagnostic in _input.SettingsDiagnostics)
			{
				AidFileDiagnostic diagnostic = settingsDiagnostic.Diagnostic;
				_invalidSettingsPaths.Add(settingsDiagnostic.FilePath);
				_diagnostics.Add(GenerationDiagnostic.ForFile(DiagnosticSeverity.Error,
					GenerationDiagnosticCode.InvalidSettingsFile, settingsDiagnostic.FilePath, diagnostic.Line,
					diagnostic.Column, diagnostic.Message));
			}
		}

		private void MarkValidatorErrors()
		{
			foreach (Diagnostic diagnostic in _input.ValidatorDiagnostics)
			{
				if (!_statesByModel.TryGetValue(diagnostic.Registry, out RegistryState state))
				{
					var message = "A validator diagnostic refers to a registry that is not in the input.";
					throw new ArgumentException(message, "input");
				}

				if (diagnostic.Severity == DiagnosticSeverity.Error)
				{
					state.HasError = true;
				}
			}
		}

		private GenerationAssembly ResolveTarget(GenerationRegistry registry)
		{
			string name = registry.TargetAssembly;
			return name.Length > 0 && _assemblies.TryGetValue(name, out GenerationAssembly assembly) ? assembly : null;
		}

		private void CheckRegistry(RegistryState state)
		{
			GenerationAssembly target = state.Target;
			if (target == null)
			{
				ReportMissingTarget(state);
				return;
			}

			if (target.IsEditorOnly)
			{
				var format = "Target assembly '{0}' is Editor-only, so game code could not use the generated "
					+ "constants. Move the registry or set a target assembly that is not Editor-only.";
				Report(state, GenerationDiagnosticCode.EditorOnlyTargetAssembly, 0, format, target.Name);
			}

			if (!string.Equals(target.Name, RuntimeAssemblyName, StringComparison.Ordinal)
				&& !target.HasReference(RuntimeAssemblyName))
			{
				var format = "Target assembly '{0}' does not reference {1}, which the generated code needs. Add the "
					+ "reference to its assembly definition.";
				Report(state, GenerationDiagnosticCode.MissingRuntimeReference, 0, format, target.Name,
					RuntimeAssemblyName);
			}

			CheckExtensions(state, target);
			if (CheckOutputFolder(state, target))
			{
				PlanClasses(state, target.OutputFolder);
			}
		}

		private void ReportMissingTarget(RegistryState state)
		{
			GenerationRegistry registry = state.Registry;
			string overrideName = registry.Model.Settings.TargetAssembly;
			if (overrideName.Length > 0)
			{
				var format = "Target assembly '{0}' set in the registry does not exist.";
				Report(state, GenerationDiagnosticCode.TargetAssemblyNotFound, 0, format, overrideName);
				return;
			}

			if (registry.FolderAssembly.Length == 0)
			{
				var format = "The registry folder belongs to no assembly. Add an assembly definition to the folder or "
					+ "set a target assembly in the registry.";
				Report(state, GenerationDiagnosticCode.NoTargetAssembly, 0, format);
				return;
			}

			var folderFormat = "Assembly '{0}' that owns the registry folder does not exist.";
			Report(state, GenerationDiagnosticCode.TargetAssemblyNotFound, 0, folderFormat, registry.FolderAssembly);
		}

		private bool CheckOutputFolder(RegistryState state, GenerationAssembly target)
		{
			if (target.OutputFolder.Length == 0)
			{
				string settingsPath = target.SettingsPath;
				string format = _invalidSettingsPaths.Contains(settingsPath)
					? "Target assembly '{0}' has no valid output folder for generated code: {1} has errors. Fix the "
						+ "file or set the folder on the {2} page."
					: "Target assembly '{0}' has no output folder for generated code. Set it on the {2} page.";
				if (state.OwnedFiles.Count > 0)
				{
					format += " Generated files of this registry stay until then: {3}.";
				}

				Report(state, GenerationDiagnosticCode.MissingOutputFolder, 0, format, target.Name, settingsPath,
					SettingsPageName, JoinPaths(state.OwnedFiles.Select(f => f.Path)));
				return false;
			}

			if (!string.Equals(target.OutputFolderAssembly, target.Name, StringComparison.Ordinal))
			{
				string owner = target.OutputFolderAssembly.Length == 0
					? "no assembly"
					: "assembly '" + target.OutputFolderAssembly + "'";
				var format = "Output folder '{0}' of assembly '{1}' belongs to {2}. Choose a folder that belongs to "
					+ "'{1}' on the {3} page.";
				Report(state, GenerationDiagnosticCode.OutputFolderInOtherAssembly, 0, format, target.OutputFolder,
					target.Name, owner, SettingsPageName);
				return false;
			}

			if (target.IsOutputFolderReadOnly)
			{
				var format = "Output folder '{0}' of assembly '{1}' is inside a read-only package, so AID cannot write "
					+ "generated code there. Set a target assembly whose output folder is writable.";
				Report(state, GenerationDiagnosticCode.OutputFolderNotWritable, 0, format, target.OutputFolder,
					target.Name);
				return false;
			}

			return true;
		}

		private void CheckExtensions(RegistryState state, GenerationAssembly target)
		{
			foreach (CategoryModel category in state.Registry.Model.Categories)
			{
				if (!category.IsExtension
					|| !_categoryDefinitions.TryGetValue(category.ID, out RegistryState baseState))
				{
					continue;
				}

				ExtensionAssemblyCheck check = ExtensionAssemblyRule.Check(category.ClassName,
					BaseClassName(category.ID), _index.IsPartialExtension(category), state.Registry, target,
					baseState.Registry, baseState.Target);
				if (check.HasProblem)
				{
					Report(state, check.Code, category.ID, "{0}", check.Message);
				}
			}
		}

		private void PlanClasses(RegistryState state, string outputFolder)
		{
			GenerationRegistry registry = state.Registry;
			foreach (GeneratedClass generatedClass in GeneratedClassFactory.Create(registry.Model, _index))
			{
				string path = outputFolder + "/" + generatedClass.GetFileName(registry.FileName);
				state.PlannedClasses.Add(new PlannedClass(state, generatedClass, path));
			}
		}

		private void CheckDuplicatePaths()
		{
			var classesByPath = new Dictionary<string, List<PlannedClass>>(StringComparer.OrdinalIgnoreCase);
			var paths = new List<string>();
			foreach (PlannedClass plannedClass in _states.SelectMany(s => s.PlannedClasses))
			{
				if (!classesByPath.ContainsKey(plannedClass.Path))
				{
					paths.Add(plannedClass.Path);
				}

				GetOrAdd(classesByPath, plannedClass.Path).Add(plannedClass);
			}

			foreach (string path in paths)
			{
				List<PlannedClass> plannedClasses = classesByPath[path];
				if (plannedClasses.Count < 2)
				{
					continue;
				}

				foreach (PlannedClass plannedClass in plannedClasses)
				{
					IEnumerable<string> others = plannedClasses
						.Where(c => c != plannedClass)
						.Select(c => c.Class.Namespace + "." + c.Class.ClassName + " of " + c.Owner.Registry.Path);
					var format = "Generated file {0} is also planned for {1}. Rename a registry file or a class so "
						+ "that every generated file has its own path.";
					Report(plannedClass.Owner, GenerationDiagnosticCode.DuplicateFilePath,
						plannedClass.Class.CategoryID, format, plannedClass.Path, string.Join(", ", others));
				}
			}
		}

		private void CheckFileOwnership()
		{
			foreach (PlannedClass plannedClass in _states.SelectMany(s => s.PlannedClasses))
			{
				RegistryModel model = plannedClass.Owner.Registry.Model;
				if (!_existingFiles.TryGetValue(plannedClass.Path, out ExistingGeneratedFile file)
					|| file.Header.IsOwnedBy(model.DataGuid))
				{
					continue;
				}

				string format = file.Header.IsAidFile
					? "File {0} already exists and belongs to another registry. AID does not overwrite it: rename the "
						+ "registry file or the class, or remove the other file."
					: "File {0} already exists and was not generated by AID. AID never overwrites it: move or rename "
						+ "that file, or rename the registry file or the class.";
				Report(plannedClass.Owner, GenerationDiagnosticCode.FileNotOwned, plannedClass.Class.CategoryID, format,
					file.Path);
			}
		}

		private void CheckUnknownRegistryFiles()
		{
			foreach (ExistingGeneratedFile file in _input.ExistingFiles)
			{
				if (!file.Header.IsAidFile || !HasUnknownOwner(file))
				{
					continue;
				}

				foreach (ulong categoryID in file.Header.CategoryIDs)
				{
					if (!_statesByCategory.TryGetValue(categoryID, out List<RegistryState> states))
					{
						continue;
					}

					foreach (RegistryState state in states)
					{
						var format = "Generated file {0} belongs to a registry that failed to parse and generates "
							+ "category {1}. Generation of the linked registries waits until every registry file "
							+ "parses.";
						Report(state, GenerationDiagnosticCode.UnknownRegistryFile, categoryID, format, file.Path,
							categoryID);
					}
				}
			}
		}

		private bool HasUnknownOwner(ExistingGeneratedFile file)
		{
			IReadOnlyList<Guid> guids = file.Header.RegistryGuids;
			return guids.Count == 0 || guids.Any(g => !_statesByGuid.ContainsKey(g));
		}

		private void AssignGroups()
		{
			int group = 0;
			foreach (RegistryState start in _states)
			{
				if (start.Group >= 0)
				{
					continue;
				}

				var pending = new Queue<RegistryState>();
				start.Group = group;
				pending.Enqueue(start);
				while (pending.Count > 0)
				{
					RegistryState state = pending.Dequeue();
					foreach (RegistryState linked in LinkedStates(state))
					{
						if (linked.Group < 0)
						{
							linked.Group = group;
							pending.Enqueue(linked);
						}
					}
				}

				group++;
			}
		}

		private IEnumerable<RegistryState> LinkedStates(RegistryState state)
		{
			RegistryModel model = state.Registry.Model;
			IEnumerable<ulong> categoryIDs = model.Categories.Select(c => c.ID)
				.Concat(model.CategoryTombstones.Select(t => t.ID));
			return categoryIDs.SelectMany(id => _statesByCategory[id]);
		}

		private HashSet<int> FindStoppedGroups()
		{
			var stoppedGroups = new HashSet<int>();
			foreach (RegistryState state in _states)
			{
				if (state.HasError)
				{
					stoppedGroups.Add(state.Group);
				}
			}

			return stoppedGroups;
		}

		private void CollectChanges(HashSet<int> stoppedGroups, List<PlannedMove> filesToMove,
			List<PlannedFile> filesToWrite, List<string> filesToDelete, List<GeneratedFileHeader> generatedHeaders)
		{
			List<RegistryState> writingStates = _states
				.Where(s => !s.Registry.IsReadOnly && !stoppedGroups.Contains(s.Group))
				.ToList();
			var plannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (PlannedClass plannedClass in writingStates.SelectMany(s => s.PlannedClasses))
			{
				plannedPaths.Add(plannedClass.Path);
				generatedHeaders.Add(new GeneratedFileHeader(true, new[] { plannedClass.Owner.Registry.Model.DataGuid },
					new[] { plannedClass.Class.CategoryID }));
				PlannedMove move = CreateCaseMove(plannedClass);
				if (move != null)
				{
					filesToMove.Add(move);
				}

				PlannedFile file = CreateWrite(plannedClass);
				if (file != null)
				{
					filesToWrite.Add(file);
				}
			}

			var deletedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (RegistryState state in writingStates)
			{
				foreach (ExistingGeneratedFile ownedFile in state.OwnedFiles)
				{
					if (!plannedPaths.Contains(ownedFile.Path) && CanDelete(ownedFile, stoppedGroups)
						&& deletedPaths.Add(ownedFile.Path))
					{
						filesToDelete.Add(ownedFile.Path);
					}
				}
			}
		}

		private PlannedMove CreateCaseMove(PlannedClass plannedClass)
		{
			if (!_existingFiles.TryGetValue(plannedClass.Path, out ExistingGeneratedFile existing)
				|| string.Equals(existing.Path, plannedClass.Path, StringComparison.Ordinal))
			{
				return null;
			}

			return new PlannedMove(existing.Path, plannedClass.Path);
		}

		private PlannedFile CreateWrite(PlannedClass plannedClass)
		{
			string text = GeneratedCodeWriter.Write(plannedClass.Class);
			if (!_existingFiles.TryGetValue(plannedClass.Path, out ExistingGeneratedFile existing))
			{
				return new PlannedFile(plannedClass.Path, text);
			}

			if (LineEndings.AreEquivalent(existing.Text, text))
			{
				return null;
			}

			return new PlannedFile(plannedClass.Path, LineEndings.Convert(text, LineEndings.Detect(existing.Text)));
		}

		private bool CanDelete(ExistingGeneratedFile file, HashSet<int> stoppedGroups)
		{
			foreach (Guid guid in file.Header.RegistryGuids)
			{
				if (!_statesByGuid.TryGetValue(guid, out List<RegistryState> owners))
				{
					if (_input.HasUnparsedRegistries)
					{
						return false;
					}

					continue;
				}

				foreach (RegistryState owner in owners)
				{
					if (owner.Registry.IsReadOnly || stoppedGroups.Contains(owner.Group))
					{
						return false;
					}
				}
			}

			return true;
		}

		private List<string> CollectOrphans(List<string> filesToDelete)
		{
			var orphans = new List<string>();
			foreach (ExistingGeneratedFile file in _input.ExistingFiles)
			{
				GeneratedFileHeader header = file.Header;
				if (!header.IsAidFile || header.RegistryGuids.Any(g => _statesByGuid.ContainsKey(g)))
				{
					continue;
				}

				if (IsOwnedByRemovedRegistries(header))
				{
					if (!filesToDelete.Contains(file.Path, StringComparer.OrdinalIgnoreCase))
					{
						filesToDelete.Add(file.Path);
					}

					continue;
				}

				orphans.Add(file.Path);
				var message = "The generated file belongs to no registry in the project. AID keeps it; delete it if "
					+ "its registry was removed.";
				_diagnostics.Add(GenerationDiagnostic.ForFile(DiagnosticSeverity.Warning,
					GenerationDiagnosticCode.OrphanedFile, file.Path, 0, 0, message));
			}

			return orphans;
		}

		private bool IsOwnedByRemovedRegistries(GeneratedFileHeader header)
		{
			IReadOnlyList<Guid> guids = header.RegistryGuids;
			return guids.Count > 0 && guids.All(g => _input.RemovedRegistryGuids.Contains(g));
		}

		private string BaseClassName(ulong categoryID)
		{
			if (_index.TryGetBaseCategory(categoryID, out CategoryModel baseCategory))
			{
				return baseCategory.ClassName;
			}

			return _index.TryGetDeletedCategory(categoryID, out CategoryTombstoneModel tombstone)
				? tombstone.ClassName
				: categoryID.ToString(CultureInfo.InvariantCulture);
		}

		private void Report(RegistryState state, GenerationDiagnosticCode code, ulong categoryID, string format,
			params object[] args)
		{
			state.HasError = true;
			_diagnostics.Add(GenerationDiagnostic.ForRegistry(DiagnosticSeverity.Error, code,
				state.Registry.Model, categoryID, format, args));
		}

		private static string JoinPaths(IEnumerable<string> paths)
		{
			return string.Join(", ", paths.OrderBy(p => p, StringComparer.Ordinal));
		}

		private static List<TValue> GetOrAdd<TKey, TValue>(Dictionary<TKey, List<TValue>> dictionary, TKey key)
		{
			if (!dictionary.TryGetValue(key, out List<TValue> values))
			{
				values = new List<TValue>();
				dictionary.Add(key, values);
			}

			return values;
		}

		private sealed class RegistryState
		{
			public GenerationRegistry Registry { get; }
			public GenerationAssembly Target { get; set; }
			public bool HasError { get; set; }
			public int Group { get; set; } = -1;
			public List<PlannedClass> PlannedClasses { get; } = new();
			public List<ExistingGeneratedFile> OwnedFiles { get; } = new();

			public bool IsGenerating
			{
				get { return !Registry.IsReadOnly && Registry.Model.Settings.IsCodeGenerationEnabled; }
			}

			public RegistryState(GenerationRegistry registry)
			{
				Registry = registry;
			}
		}

		private sealed class PlannedClass
		{
			public RegistryState Owner { get; }
			public GeneratedClass Class { get; }
			public string Path { get; }

			public PlannedClass(RegistryState owner, GeneratedClass generatedClass, string path)
			{
				Owner = owner;
				Class = generatedClass;
				Path = path;
			}
		}
	}
}
