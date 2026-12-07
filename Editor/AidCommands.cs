using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	public static class AidCommands
	{
		private const string ResultPrefix = "AID_RESULT ";
		private const string CommandSwitch = "-aid";
		private const string PackagesRoot = "Packages/";
		private const string CreateRegistryCommand = "create-registry";
		private const string AddCategoryCommand = "add-category";
		private const string RenameCategoryCommand = "rename-category";
		private const string DeleteCategoryCommand = "delete-category";
		private const string AddEntryCommand = "add-entry";
		private const string AddEntriesCommand = "add-entries";
		private const string RenameEntryCommand = "rename-entry";
		private const string DeleteEntryCommand = "delete-entry";
		private const string RegenerateCommand = "regenerate";
		private const string ListRegistriesCommand = "list-registries";
		private const string ListCategoriesCommand = "list-categories";
		private const string ListEntriesCommand = "list-entries";
		private const string FindCommand = "find";
		private const string LiveState = "live";
		private const string DeletedState = "deleted";
		private const string ReservedState = "reserved";
		private const string ValidateCommand = "validate";
		private const string PathArgument = "path";
		private const string NamespaceArgument = "namespace";
		private const string ClassArgument = "class";
		private const string NewClassArgument = "new-class";
		private const string AliasArgument = "alias";
		private const string NewAliasArgument = "new-alias";
		private const string AliasesArgument = "aliases";
		private const string NameArgument = "name";
		private const string ConfirmArgument = "confirm";
		private const string TrueValue = "true";
		private const string FalseValue = "false";
		private const string UnknownCommandCode = "UnknownCommand";
		private const string UnknownArgumentCode = "UnknownArgument";
		private const string MissingArgumentCode = "MissingArgument";
		private const string InvalidArgumentCode = "InvalidArgument";
		private const string AmbiguousNameCode = "AmbiguousName";
		private const string ConfirmRequiredCode = "ConfirmRequired";
		private const string FolderNotFoundCode = "FolderNotFound";
		private const string GenerationSuppressedCode = "GenerationSuppressed";
		private const string ValidationErrorsCode = "ValidationErrors";
		private const string AliasesRejectedCode = "AliasesRejected";
		private const string DuplicateInRequestCode = "DuplicateInRequest";
		private const string ExceptionCode = "Exception";
		private const string DryRunArgument = "dry-run";
		private const string DryRunPrefix = "Dry run: ";
		private const int MaxAliasCount = 100;

		private static readonly CommandSyntax[] Syntaxes =
		{
			new CommandSyntax(CreateRegistryCommand, new[] { PathArgument, NamespaceArgument }, DryRunArgument),
			new CommandSyntax(AddCategoryCommand, new[] { PathArgument, ClassArgument }, NamespaceArgument,
				DryRunArgument),
			new CommandSyntax(RenameCategoryCommand, new[] { PathArgument, ClassArgument, NewClassArgument },
				DryRunArgument),
			new CommandSyntax(DeleteCategoryCommand, new[] { PathArgument, ClassArgument }, ConfirmArgument,
				DryRunArgument),
			new CommandSyntax(AddEntryCommand, new[] { PathArgument, ClassArgument, AliasArgument }, DryRunArgument),
			new CommandSyntax(AddEntriesCommand, new[] { PathArgument, ClassArgument, AliasesArgument },
				DryRunArgument),
			new CommandSyntax(RenameEntryCommand,
				new[] { PathArgument, ClassArgument, AliasArgument, NewAliasArgument }, DryRunArgument),
			new CommandSyntax(DeleteEntryCommand, new[] { PathArgument, ClassArgument, AliasArgument },
				ConfirmArgument, DryRunArgument),
			new CommandSyntax(RegenerateCommand, Array.Empty<string>(), DryRunArgument),
			new CommandSyntax(ListRegistriesCommand, Array.Empty<string>()),
			new CommandSyntax(ListCategoriesCommand, Array.Empty<string>(), PathArgument),
			new CommandSyntax(ListEntriesCommand, new[] { ClassArgument }, PathArgument),
			new CommandSyntax(FindCommand, new[] { NameArgument }, PathArgument),
			new CommandSyntax(ValidateCommand, Array.Empty<string>(), PathArgument)
		};

		private static readonly string CommandList = string.Join(", ", Syntaxes.Select(s => s.Name));

		private static readonly string[] UnitySwitches =
		{
			"batchmode", "nographics", "quit", "projectPath", "logFile", "executeMethod", "buildTarget",
			"accept-apiupdate"
		};

		private static readonly string[] RegistryRoots = { "Assets/", PackagesRoot };

		public static string Run(string command, IReadOnlyDictionary<string, string> arguments)
		{
			if (command == null)
			{
				throw new ArgumentNullException(nameof(command));
			}

			if (arguments == null)
			{
				throw new ArgumentNullException(nameof(arguments));
			}

			return Execute(command, arguments, AidCommandServices.CreateShared()).Json;
		}

		public static void RunFromCommandLine()
		{
			AidCommandResult result;
			try
			{
				result = ExecuteCommandLine(Environment.GetCommandLineArgs(), AidCommandServices.CreateShared());
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				result = Failure(string.Empty, exception).ToResult(false);
			}

			Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", ResultPrefix + result.Json);
			if (Application.isBatchMode)
			{
				EditorApplication.Exit(result.ExitCode);
			}
		}

		internal static AidCommandResult ExecuteCommandLine(IReadOnlyList<string> commandLine,
			AidCommandServices services)
		{
			if (services == null)
			{
				throw new ArgumentNullException(nameof(services));
			}

			AidCommandResult failure = ParseCommandLine(commandLine, out string command,
				out Dictionary<string, string> arguments);
			return failure ?? Execute(command, arguments, services);
		}

		internal static AidCommandResult ParseCommandLine(IReadOnlyList<string> commandLine, out string command,
			out Dictionary<string, string> arguments)
		{
			if (commandLine == null)
			{
				throw new ArgumentNullException(nameof(commandLine));
			}

			command = string.Empty;
			arguments = new Dictionary<string, string>(StringComparer.Ordinal);
			int index = IndexOf(commandLine, CommandSwitch);
			if (index < 0 || index + 1 >= commandLine.Count)
			{
				var format = "The command line has no -aid <command>. Commands: {0}.";
				return Invalid(string.Empty, MissingArgumentCode, Format(format, CommandList)).ToResult(false);
			}

			command = commandLine[index + 1];
			for (int i = index + 2; i < commandLine.Count; i += 2)
			{
				string token = commandLine[i];
				if (token.Length < 2 || token[0] != '-')
				{
					var format = "Expected an argument name such as -path, found '{0}'.";
					return Invalid(command, InvalidArgumentCode, Format(format, token)).ToResult(false);
				}

				string name = token.Substring(1);
				if (UnitySwitches.Contains(name, StringComparer.OrdinalIgnoreCase))
				{
					var format = "-{0} is a Unity argument. Unity arguments such as -quit and -logFile go before -aid.";
					return Invalid(command, InvalidArgumentCode, Format(format, name)).ToResult(false);
				}

				if (i + 1 >= commandLine.Count)
				{
					var format = "The argument -{0} has no value.";
					return Invalid(command, InvalidArgumentCode, Format(format, name)).ToResult(false);
				}

				if (arguments.ContainsKey(name))
				{
					var format = "The argument -{0} is given more than once.";
					return Invalid(command, InvalidArgumentCode, Format(format, name)).ToResult(false);
				}

				arguments.Add(name, commandLine[i + 1]);
			}

			return null;
		}

		internal static AidCommandResult Execute(string command, IReadOnlyDictionary<string, string> arguments,
			AidCommandServices services)
		{
			if (command == null)
			{
				throw new ArgumentNullException(nameof(command));
			}

			if (arguments == null)
			{
				throw new ArgumentNullException(nameof(arguments));
			}

			if (services == null)
			{
				throw new ArgumentNullException(nameof(services));
			}

			bool isDryRun = false;
			try
			{
				CommandSyntax syntax = Syntaxes.FirstOrDefault(s => string.Equals(s.Name, command,
					StringComparison.Ordinal));
				if (syntax == null)
				{
					var format = "Unknown command '{0}'. Commands: {1}.";
					return Invalid(command, UnknownCommandCode, Format(format, command, CommandList)).ToResult(false);
				}

				isDryRun = syntax.Accepts(DryRunArgument) && arguments.TryGetValue(DryRunArgument, out string dryRun)
					&& string.Equals(dryRun, TrueValue, StringComparison.OrdinalIgnoreCase);
				Reply reply = CheckArguments(syntax, arguments)
					?? Dispatch(new Invocation(command, arguments, services, isDryRun));
				return reply.ToResult(isDryRun);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return Failure(command, exception).ToResult(isDryRun);
			}
		}

		private static Reply CheckArguments(CommandSyntax syntax,
			IReadOnlyDictionary<string, string> arguments)
		{
			foreach (KeyValuePair<string, string> argument in arguments.OrderBy(a => a.Key, StringComparer.Ordinal))
			{
				string name = argument.Key;
				if (!syntax.Accepts(name))
				{
					var format = "The command {0} does not take the argument '{1}'. {2}";
					string message = Format(format, syntax.Name, name, syntax.Describe());
					return Invalid(syntax.Name, UnknownArgumentCode, message);
				}

				if (argument.Value == null)
				{
					return Invalid(syntax.Name, InvalidArgumentCode, Format("The argument '{0}' has no value.", name));
				}

				if (argument.Value.Length == 0 && !string.Equals(name, NamespaceArgument, StringComparison.Ordinal))
				{
					return Invalid(syntax.Name, InvalidArgumentCode, Format("The argument '{0}' is empty.", name));
				}

				bool isFlag = string.Equals(name, ConfirmArgument, StringComparison.Ordinal)
					|| string.Equals(name, DryRunArgument, StringComparison.Ordinal);
				if (isFlag && !IsBoolean(argument.Value))
				{
					var format = "The argument '{0}' must be true or false.";
					return Invalid(syntax.Name, InvalidArgumentCode, Format(format, name));
				}
			}

			foreach (string name in syntax.Required)
			{
				if (!arguments.ContainsKey(name))
				{
					var format = "The command {0} needs the argument '{1}'. {2}";
					string message = Format(format, syntax.Name, name, syntax.Describe());
					return Invalid(syntax.Name, MissingArgumentCode, message);
				}
			}

			return null;
		}

		private static Reply Dispatch(Invocation invocation)
		{
			switch (invocation.Command)
			{
				case CreateRegistryCommand:
					return CreateRegistry(invocation);
				case AddCategoryCommand:
					return AddCategory(invocation);
				case RenameCategoryCommand:
					return RenameCategory(invocation);
				case DeleteCategoryCommand:
					return DeleteCategory(invocation);
				case AddEntryCommand:
					return AddEntry(invocation);
				case AddEntriesCommand:
					return AddEntries(invocation);
				case RenameEntryCommand:
					return RenameEntry(invocation);
				case DeleteEntryCommand:
					return DeleteEntry(invocation);
				case RegenerateCommand:
					return Regenerate(invocation);
				case ListRegistriesCommand:
					return ListRegistries(invocation);
				case ListCategoriesCommand:
					return ListCategories(invocation);
				case ListEntriesCommand:
					return ListEntries(invocation);
				case FindCommand:
					return Find(invocation);
				case ValidateCommand:
					return Validate(invocation);
				default:
					var message = "The command has a syntax but no handler.";
					throw new InvalidOperationException(message);
			}
		}

		private static Reply CreateRegistry(Invocation invocation)
		{
			string command = invocation.Command;
			string path = invocation.Path;
			if (!AssetDatabaseRegistrySource.IsRegistryPath(path))
			{
				return Invalid(command, InvalidArgumentCode, Format("The path {0} does not end with .aid.", path));
			}

			if (!RegistryRoots.Any(r => path.StartsWith(r, StringComparison.Ordinal)))
			{
				var format = "The path {0} must start with Assets/ or Packages/.";
				return Invalid(command, InvalidArgumentCode, Format(format, path));
			}

			if (path.StartsWith(PackagesRoot, StringComparison.Ordinal)
				&& path.IndexOf('/', PackagesRoot.Length) < 0)
			{
				var format = "The path {0} must be inside a package folder, such as Packages/com.company.game/X.aid.";
				return Invalid(command, InvalidArgumentCode, Format(format, path));
			}

			string folder = AidAssemblyCollector.GetFolder(path);
			if (!AssetDatabase.IsValidFolder(folder))
			{
				var format = "Folder {0} does not exist. Create it first.";
				return Refusal(command, FolderNotFoundCode, Format(format, folder), null);
			}

			AidOperationResult result = invocation.CreateOperations().CreateRegistry(path,
				invocation.Get(NamespaceArgument));
			if (!result.IsAccepted)
			{
				return FromRefusal(command, result);
			}

			return Changed(invocation, Format("Created registry {0}.", path), result, json =>
			{
				json.Write(PathArgument, path);
				WriteChanges(json, result);
			});
		}

		private static Reply AddCategory(Invocation invocation)
		{
			string path = invocation.Path;
			string className = invocation.Get(ClassArgument);
			string namespaceName = invocation.Get(NamespaceArgument);
			AidOperations operations = invocation.CreateOperations();
			AidOperationResult result = namespaceName == null
				? operations.AddCategory(path, className)
				: operations.AddCategory(path, className, namespaceName);
			if (!result.IsAccepted)
			{
				if (result.Refusal != OperationRefusal.NewErrors)
				{
					return FromRefusal(invocation.Command, result);
				}

				HashSet<ulong> existingIDs = ExistingIDs(invocation);
				IReadOnlyList<OperationError> errors = result.NewErrors
					.Where(e => e.CategoryID == 0 || !existingIDs.Contains(e.CategoryID))
					.ToList();
				return RefuseNewErrors(invocation.Command, ReportedErrors(errors, result));
			}

			CategoryModel category = ChangedModel(result, path)?.Categories
				.FirstOrDefault(c => c.ID == result.CreatedID);
			string addedNamespace = category != null ? category.Namespace : namespaceName ?? string.Empty;
			string message = OperationTexts.AddedCategory(addedNamespace, className, result.CreatedID);
			return Changed(invocation, message, result, json =>
			{
				json.Write(PathArgument, path).Write(ClassArgument, className).Write(NamespaceArgument, addedNamespace);
				if (!invocation.IsDryRun)
				{
					json.Write("id", result.CreatedID);
				}

				WriteChanges(json, result);
			});
		}

		private static Reply RenameCategory(Invocation invocation)
		{
			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, false, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			CategoryModel category = contribution.Category;
			string className = invocation.Get(NewClassArgument);
			AidOperationResult result = invocation.CreateOperations().RenameCategory(path, category.ID, className,
				category.Namespace);
			if (!result.IsAccepted)
			{
				return FromRefusal(invocation.Command, result);
			}

			CategoryModel renamed = ChangedModel(result, path)?.Categories.FirstOrDefault(c => c.ID == category.ID);
			bool keepsOldClass = renamed != null && renamed.ObsoleteClasses.Any(o =>
				string.Equals(o.Namespace, category.Namespace, StringComparison.Ordinal)
				&& string.Equals(o.ClassName, category.ClassName, StringComparison.Ordinal));
			int partialCount = result.Changes.Count(c => c.Model != null
				&& !string.Equals(c.Path, path, StringComparison.Ordinal)
				&& c.Model.Categories.Any(e => e.ID == category.ID && e.IsExtension
					&& string.Equals(e.ClassName, className, StringComparison.Ordinal)));
			string text = OperationTexts.RenamedCategory(category.Namespace, category.ClassName, category.Namespace,
				className, keepsOldClass, partialCount);
			return Changed(invocation, WithCodeRewrite(text, result), result, json =>
			{
				json.Write(PathArgument, path).Write(ClassArgument, className)
					.Write(NamespaceArgument, category.Namespace).Write("id", category.ID)
					.Write("oldClass", category.ClassName);
				WriteChanges(json, result);
			});
		}

		private static Reply DeleteCategory(Invocation invocation)
		{
			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, false, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			CategoryModel category = contribution.Category;
			if (!invocation.IsConfirmed)
			{
				string entries = category.Entries.Count == 0
					? string.Empty
					: " and its " + WindowTexts.Count(category.Entries.Count, "entry", "entries");
				var format = "delete-category would delete category {0} (ID {1}){2} from {3}. The IDs stay reserved. "
					+ "Run it again with confirm set to true.";
				string message = Format(format, contribution.QualifiedName, category.ID, entries, path);
				return Refusal(invocation.Command, ConfirmRequiredCode, message,
					json => WriteCategory(json, contribution));
			}

			AidOperationResult result = invocation.CreateOperations().DeleteCategory(path, category.ID);
			if (!result.IsAccepted)
			{
				return FromRefusal(invocation.Command, result);
			}

			CategoryTombstoneModel tombstone = ChangedModel(result, path)?.CategoryTombstones
				.FirstOrDefault(t => t.ID == category.ID);
			bool keepsClass = tombstone != null && tombstone.HasObsoleteClass;
			string text = OperationTexts.DeletedCategory(category.Namespace, category.ClassName, category.Entries.Count,
				keepsClass, true);
			return Changed(invocation, text, result, json =>
			{
				WriteCategory(json, contribution);
				WriteChanges(json, result);
			});
		}

		private static Reply AddEntry(Invocation invocation)
		{
			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, true, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			string alias = invocation.Get(AliasArgument);
			HashSet<ulong> existingIDs = ExistingIDs(invocation);
			AidOperationResult result = invocation.CreateOperations().AddEntry(path, contribution.Category.ID, alias);
			if (!result.IsAccepted)
			{
				if (result.Refusal != OperationRefusal.NewErrors)
				{
					return FromRefusal(invocation.Command, result);
				}

				IReadOnlyList<OperationError> errors = ErrorsOfNewEntries(result, existingIDs);
				return RefuseNewErrors(invocation.Command, ReportedErrors(errors, result));
			}

			string message = OperationTexts.AddedEntry(contribution.Category.ClassName, alias, result.CreatedID);
			return Changed(invocation, message, result, json =>
			{
				WriteContribution(json, contribution);
				json.Write(AliasArgument, alias);
				if (!invocation.IsDryRun)
				{
					json.Write("id", result.CreatedID);
				}

				WriteChanges(json, result);
			});
		}

		private static Reply AddEntries(Invocation invocation)
		{
			string command = invocation.Command;
			Reply invalid = SplitAliases(command, invocation.Get(AliasesArgument), out List<string> aliases);
			if (invalid != null)
			{
				return invalid;
			}

			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, true, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			HashSet<ulong> existingIDs = ExistingIDs(invocation);
			List<AliasRequest> requests = MarkDuplicates(path, aliases);
			List<string> distinct = requests.Where(r => !r.IsDuplicate).Select(r => r.Alias).ToList();
			bool hasDuplicates = distinct.Count < requests.Count;
			ulong categoryID = contribution.Category.ID;
			AidOperations operations = invocation.CreateOperations();
			AidOperationResult result = hasDuplicates
				? operations.PreviewAddEntries(path, categoryID, distinct)
				: operations.AddEntries(path, categoryID, distinct);
			if (!result.IsAccepted && result.Refusal != OperationRefusal.NewErrors)
			{
				return FromRefusal(command, result);
			}

			if (result.IsAccepted && !hasDuplicates)
			{
				return EntriesAdded(invocation, contribution, requests, result);
			}

			foreach (AliasRequest request in requests.Where(r => !r.IsDuplicate))
			{
				AidOperationResult preview = operations.PreviewAddEntry(path, categoryID, request.Alias);
				if (!preview.IsAccepted && preview.Refusal != OperationRefusal.NewErrors)
				{
					return FromRefusal(command, preview);
				}

				request.AddErrors(ReasonsOf(path, request.Alias, preview, existingIDs));
			}

			IReadOnlyList<OperationError> errors = ReportedErrors(ErrorsOfNewEntries(result, existingIDs), result);
			return AliasesRefused(command, contribution, requests, errors);
		}

		private static Reply SplitAliases(string command, string list, out List<string> aliases)
		{
			aliases = new List<string>();
			string[] items = list.Split(',');
			for (int i = 0; i < items.Length; i++)
			{
				string alias = items[i].Trim();
				if (alias.Length == 0)
				{
					var format = "Item {0} of the argument 'aliases' is empty. Separate the aliases with single commas "
						+ "and leave no comma at the end.";
					return Invalid(command, InvalidArgumentCode, Format(format, i + 1));
				}

				aliases.Add(alias);
			}

			if (aliases.Count > MaxAliasCount)
			{
				var format = "The argument 'aliases' has {0} items; at most {1} are allowed. Split the list into "
					+ "several calls.";
				return Invalid(command, InvalidArgumentCode, Format(format, aliases.Count, MaxAliasCount));
			}

			return null;
		}

		private static List<AliasRequest> MarkDuplicates(string path, IEnumerable<string> aliases)
		{
			var requests = new List<AliasRequest>();
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string alias in aliases)
			{
				var request = new AliasRequest(alias, !seen.Add(alias));
				if (request.IsDuplicate)
				{
					var format = "{0} is given more than once in aliases (compared ignoring case).";
					request.AddErrors(new[] { new AliasError(path, DuplicateInRequestCode, Format(format, alias)) });
				}

				requests.Add(request);
			}

			return requests;
		}

		private static IReadOnlyList<AliasError> ReasonsOf(string path, string alias, AidOperationResult preview,
			HashSet<ulong> existingIDs)
		{
			if (preview.IsAccepted)
			{
				return Array.Empty<AliasError>();
			}

			List<AliasError> reasons = ErrorsOfNewEntries(preview, existingIDs)
				.Select(e => new AliasError(e.Path, e.Code ?? string.Empty, e.Message ?? string.Empty))
				.ToList();
			if (reasons.Count > 0)
			{
				return reasons;
			}

			var format = "Adding {0} would add errors to the registry.";
			return new[] { new AliasError(path, nameof(OperationRefusal.NewErrors), Format(format, alias)) };
		}

		private static IReadOnlyList<OperationError> ErrorsOfNewEntries(AidOperationResult result,
			HashSet<ulong> existingIDs)
		{
			if (result.IsAccepted)
			{
				return Array.Empty<OperationError>();
			}

			return result.NewErrors.Where(e => e.EntryID == 0 || !existingIDs.Contains(e.EntryID)).ToList();
		}

		private static IReadOnlyList<OperationError> ReportedErrors(IReadOnlyList<OperationError> errors,
			AidOperationResult result)
		{
			return errors.Count > 0 || result.IsAccepted ? errors : result.NewErrors;
		}

		private static Reply RefuseNewErrors(string command, IReadOnlyList<OperationError> errors)
		{
			string message = OperationAcceptance.NewErrorsPrefix + string.Join("\n", errors.Select(e => e.ToString()));
			return Refusal(command, nameof(OperationRefusal.NewErrors), message, json => WriteErrors(json, errors));
		}

		private static HashSet<ulong> ExistingIDs(Invocation invocation)
		{
			AidRegistrySnapshot snapshot = invocation.Services.Database.Snapshot;
			return IDGenerator.CollectUsedIDs(snapshot.Records.Where(r => r.ParseResult.IsValid)
				.Select(r => r.ParseResult.Registry));
		}

		private static Reply EntriesAdded(Invocation invocation, Contribution contribution,
			IReadOnlyList<AliasRequest> requests, AidOperationResult result)
		{
			CategoryModel category = ChangedModel(result, contribution.Path)?.Categories
				.FirstOrDefault(c => c.ID == contribution.Category.ID && !c.IsDeleted);
			if (category == null)
			{
				var message = "The accepted operation did not change the category.";
				throw new InvalidOperationException(message);
			}

			var format = "Added {0} to {1}.";
			string text = Format(format, WindowTexts.Count(requests.Count, "entry", "entries"),
				contribution.Category.ClassName);
			return Changed(invocation, text, result, json =>
			{
				WriteContribution(json, contribution);
				WriteChanges(json, result);
				json.BeginArray("items");
				foreach (AliasRequest request in requests)
				{
					EntryModel entry = category.Entries.First(e => string.Equals(e.Alias, request.Alias,
						StringComparison.Ordinal));
					json.BeginObject().Write(AliasArgument, request.Alias);
					if (!invocation.IsDryRun)
					{
						json.Write("id", entry.ID);
					}

					json.EndObject();
				}

				json.EndArray();
			});
		}

		private static Reply AliasesRefused(string command, Contribution contribution,
			IReadOnlyList<AliasRequest> requests, IReadOnlyList<OperationError> errors)
		{
			int rejectedCount = requests.Count(r => !r.IsAccepted);
			string code;
			string message;
			if (rejectedCount > 0)
			{
				var format = "No entries were added: {0} of {1} aliases were rejected. See items.";
				code = AliasesRejectedCode;
				message = Format(format, rejectedCount, requests.Count);
			}
			else
			{
				code = nameof(OperationRefusal.NewErrors);
				message = "No entries were added: every alias passes alone, but together they add errors. See errors.";
			}

			return Refusal(command, code, message, json =>
			{
				WriteContribution(json, contribution);
				WriteErrors(json, errors);
				json.BeginArray("items");
				foreach (AliasRequest request in requests)
				{
					json.BeginObject().Write(AliasArgument, request.Alias).Write("accepted", request.IsAccepted);
					if (!request.IsAccepted)
					{
						json.BeginArray("errors");
						foreach (AliasError error in request.Errors)
						{
							WriteError(json, error.Path, error.Code, error.Message);
						}

						json.EndArray();
					}

					json.EndObject();
				}

				json.EndArray();
			});
		}

		private static Reply RenameEntry(Invocation invocation)
		{
			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, true, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			string oldAlias = invocation.Get(AliasArgument);
			failure = ResolveEntry(invocation.Command, contribution, oldAlias, out EntryModel entry);
			if (failure != null)
			{
				return failure;
			}

			string alias = invocation.Get(NewAliasArgument);
			AidOperationResult result = invocation.CreateOperations().RenameEntry(path, entry.ID, alias);
			if (!result.IsAccepted)
			{
				return FromRefusal(invocation.Command, result);
			}

			EntryModel renamed = ChangedModel(result, path)?.Categories.SelectMany(c => c.Entries)
				.FirstOrDefault(e => e.ID == entry.ID);
			bool keepsOldName = renamed != null
				&& renamed.ObsoleteAliases.Contains(entry.Alias, StringComparer.Ordinal);
			string className = contribution.Category.ClassName;
			string text = OperationTexts.RenamedEntry(className, entry.Alias, alias, keepsOldName);
			return Changed(invocation, WithCodeRewrite(text, result), result, json =>
			{
				WriteEntry(json, contribution, alias, entry.ID);
				json.Write("oldAlias", entry.Alias);
				WriteChanges(json, result);
			});
		}

		private static Reply DeleteEntry(Invocation invocation)
		{
			string path = invocation.Path;
			Reply failure = ResolveCategory(invocation, path, true, out Contribution contribution);
			if (failure != null)
			{
				return failure;
			}

			string oldAlias = invocation.Get(AliasArgument);
			failure = ResolveEntry(invocation.Command, contribution, oldAlias, out EntryModel entry);
			if (failure != null)
			{
				return failure;
			}

			string className = contribution.Category.ClassName;
			if (!invocation.IsConfirmed)
			{
				var format = "delete-entry would delete {0}.{1} (ID {2}) from {3}. Its ID stays reserved. Run it "
					+ "again with confirm set to true.";
				string message = Format(format, className, entry.Alias, entry.ID, path);
				return Refusal(invocation.Command, ConfirmRequiredCode, message,
					json => WriteEntry(json, contribution, entry.Alias, entry.ID));
			}

			AidOperationResult result = invocation.CreateOperations().DeleteEntry(path, entry.ID);
			if (!result.IsAccepted)
			{
				return FromRefusal(invocation.Command, result);
			}

			EntryTombstoneModel tombstone = ChangedModel(result, path)?.EntryTombstones
				.FirstOrDefault(t => t.ID == entry.ID);
			bool keepsConstant = tombstone != null && tombstone.HasObsoleteConstant;
			string text = OperationTexts.DeletedEntry(className, entry.Alias, keepsConstant);
			return Changed(invocation, text, result, json =>
			{
				WriteEntry(json, contribution, entry.Alias, entry.ID);
				WriteChanges(json, result);
			});
		}

		private static Reply Regenerate(Invocation invocation)
		{
			CodeGenerationPlan plan = invocation.IsDryRun
				? invocation.Services.PlanRegeneration()
				: invocation.Services.Regenerate();
			if (plan == null)
			{
				var text = "Code generation is suppressed, so nothing was regenerated.";
				return Refusal(invocation.Command, GenerationSuppressedCode, text, null);
			}

			var files = new List<string>();
			AddSorted(files, new HashSet<string>(StringComparer.Ordinal), GeneratedFiles(plan));
			IEnumerable<GenerationDiagnostic> errorDiagnostics = plan.Diagnostics
				.Where(d => d.Severity == DiagnosticSeverity.Error);
			AidRegistrySnapshot snapshot = invocation.Services.Database.Snapshot;
			IReadOnlyList<AidGenerationDiagnostic> errors = AidGenerationDiagnostic.Create(snapshot, errorDiagnostics);
			string message;
			if (invocation.IsDryRun)
			{
				message = DryRunMessage(invocation.Command, files.Count, errors.Count, 0, string.Empty);
			}
			else
			{
				message = Format("Regenerated code: {0} changed.", WindowTexts.Count(files.Count, "file", "files"));
				if (errors.Count > 0)
				{
					message += Format(" {0}; see the Console.", WindowTexts.Count(errors.Count, "generation error",
						"generation errors"));
				}
			}

			return Success(invocation.Command, message, json =>
			{
				json.Write("changedFiles", files);
				if (errors.Count == 0)
				{
					return;
				}

				json.BeginArray("errors");
				foreach (AidGenerationDiagnostic error in errors)
				{
					json.BeginObject().Write(PathArgument, error.AssetPath)
						.Write("code", error.Diagnostic.Code.ToString()).Write("message", error.Diagnostic.Message)
						.EndObject();
				}

				json.EndArray();
			});
		}

		private static Reply ListRegistries(Invocation invocation)
		{
			AidRegistrySnapshot snapshot = invocation.Refresh();
			IReadOnlyList<AidRegistryRecord> records = snapshot.Records;
			string message = Format("{0} in the project.", WindowTexts.Count(records.Count, "registry", "registries"));
			return Success(invocation.Command, message, json =>
			{
				json.BeginArray("items");
				foreach (AidRegistryRecord record in records)
				{
					bool isParsed = record.ParseResult.IsValid;
					RegistrySettings settings = isParsed ? record.ParseResult.Registry.Settings : null;
					json.BeginObject().Write(PathArgument, record.AssetPath)
						.Write(NamespaceArgument, settings != null ? settings.Namespace : string.Empty)
						.Write("parsed", isParsed).Write("readOnly", record.IsReadOnly)
						.Write("generateCode", settings != null && settings.IsCodeGenerationEnabled).EndObject();
				}

				json.EndArray();
			});
		}

		private static Reply ListCategories(Invocation invocation)
		{
			string path = invocation.Path;
			AidRegistrySnapshot snapshot = invocation.Refresh();
			if (path != null)
			{
				Reply failure = FindRegistry(invocation.Command, snapshot, path);
				if (failure != null)
				{
					return failure;
				}
			}

			List<Contribution> contributions = FindContributions(snapshot, path, null, true)
				.OrderBy(c => c.Path, StringComparer.Ordinal)
				.ThenBy(c => c.QualifiedName, StringComparer.Ordinal)
				.ToList();
			string count = WindowTexts.Count(contributions.Count, "category", "categories");
			string message = Format("{0} in {1}.", count, path ?? "the project");
			return Success(invocation.Command, message, json =>
			{
				json.BeginArray("items");
				foreach (Contribution contribution in contributions)
				{
					json.BeginObject();
					WriteCategory(json, contribution);
					json.Write("extension", contribution.Category.IsExtension)
						.Write("entryCount", contribution.Category.Entries.Count).EndObject();
				}

				json.EndArray();
			});
		}

		private static Reply ListEntries(Invocation invocation)
		{
			Reply failure = ResolveContributions(invocation, invocation.Get(ClassArgument),
				out List<Contribution> contributions);
			if (failure != null)
			{
				return failure;
			}

			int count = contributions.Sum(c => c.Category.Entries.Count);
			string entries = WindowTexts.Count(count, "entry", "entries");
			string message = Format("{0} in {1}.", entries, contributions[0].QualifiedName);
			return Success(invocation.Command, message, json =>
			{
				json.BeginArray("items");
				foreach (Contribution contribution in contributions)
				{
					IEnumerable<EntryModel> ordered = contribution.Category.Entries
						.OrderBy(e => e.Alias, StringComparer.Ordinal);
					foreach (EntryModel entry in ordered)
					{
						json.BeginObject();
						WriteEntry(json, contribution, entry.Alias, entry.ID);
						json.Write("obsoleteAliases", entry.ObsoleteAliases).EndObject();
					}
				}

				json.EndArray();
			});
		}

		private static Reply Find(Invocation invocation)
		{
			string name = invocation.Get(NameArgument);
			int separator = name.LastIndexOf('.');
			if (separator <= 0 || separator == name.Length - 1)
			{
				var format = "The name {0} is not Class.Alias, for example Items.Sword.";
				return Invalid(invocation.Command, InvalidArgumentCode, Format(format, name));
			}

			string className = name.Substring(0, separator);
			string alias = name.Substring(separator + 1);
			string path = invocation.Path;
			AidRegistrySnapshot snapshot = invocation.Refresh();
			if (FindContributions(snapshot, path, className, true).Count == 0)
			{
				List<Contribution> deleted = FindDeletedContributions(snapshot, path, className);
				if (deleted.Select(c => c.Category.ID).Distinct().Count() > 1)
				{
					return Ambiguous(invocation.Command, className, deleted);
				}

				if (deleted.Count > 0)
				{
					Reply deletedHistory = FindInHistory(invocation.Command, snapshot, path, className,
						deleted[0].Category.ID, alias);
					if (deletedHistory != null)
					{
						return deletedHistory;
					}
				}
			}

			Reply failure = ResolveContributions(invocation.Command, path, snapshot, className,
				out List<Contribution> contributions);
			if (failure != null)
			{
				return failure;
			}

			foreach (Contribution contribution in contributions)
			{
				EntryModel entry = contribution.Category.Entries.FirstOrDefault(e =>
					string.Equals(e.Alias, alias, StringComparison.Ordinal));
				if (entry != null)
				{
					string message = Format("Found {0}.{1} (ID {2}) in {3}.", contribution.Category.ClassName, alias,
						entry.ID, contribution.Path);
					return Found(invocation.Command, message, contribution, entry, null);
				}
			}

			foreach (Contribution contribution in contributions)
			{
				EntryModel entry = contribution.Category.Entries.FirstOrDefault(e =>
					e.ObsoleteAliases.Contains(alias, StringComparer.Ordinal));
				if (entry != null)
				{
					return FoundOldAlias(invocation.Command, contribution, entry, alias);
				}
			}

			Reply reserved = FindReservedOfLiveEntry(invocation.Command, snapshot, contributions, alias);
			if (reserved != null)
			{
				return reserved;
			}

			Reply history = FindInHistory(invocation.Command, snapshot, path, className,
				contributions[0].Category.ID, alias);
			if (history != null)
			{
				return history;
			}

			string notFound = Format("There is no entry {0}.{1}.", contributions[0].Category.ClassName, alias)
				+ SuggestAlias(contributions, alias);
			return Refusal(invocation.Command, nameof(OperationRefusal.EntryNotFound), notFound, null);
		}

		private static Reply Found(string command, string message, Contribution contribution,
			EntryModel entry, string oldAlias)
		{
			return Success(command, message, json =>
			{
				WriteEntry(json, contribution, entry.Alias, entry.ID);
				if (oldAlias != null)
				{
					json.Write("oldAlias", oldAlias);
				}

				json.Write("state", oldAlias != null ? ReservedState : LiveState).Write("obsolete", oldAlias != null);
			});
		}

		private static Reply FoundOldAlias(string command, Contribution contribution, EntryModel entry,
			string oldAlias)
		{
			var format = "{0}.{1} is an obsolete alias of {0}.{2} (ID {3}) in {4}.";
			string message = Format(format, contribution.Category.ClassName, oldAlias, entry.Alias, entry.ID,
				contribution.Path);
			return Found(command, message, contribution, entry, oldAlias);
		}

		private static Reply FindReservedOfLiveEntry(string command, AidRegistrySnapshot snapshot,
			List<Contribution> contributions, string alias)
		{
			foreach (Contribution contribution in contributions)
			{
				AidRegistryRecord record = snapshot.Records.First(r => string.Equals(r.AssetPath, contribution.Path,
					StringComparison.Ordinal));
				foreach (ReservedAliasModel reserved in record.ParseResult.Registry.ReservedAliases)
				{
					bool isMatch = reserved.CategoryID == contribution.Category.ID
						&& string.Equals(reserved.Alias, alias, StringComparison.Ordinal);
					EntryModel entry = isMatch
						? contribution.Category.Entries.FirstOrDefault(e => e.ID == reserved.EntryID)
						: null;
					if (entry != null)
					{
						return FoundOldAlias(command, contribution, entry, alias);
					}
				}
			}

			return null;
		}

		private static List<Contribution> FindDeletedContributions(AidRegistrySnapshot snapshot, string path,
			string className)
		{
			var matches = new List<Contribution>();
			foreach (AidRegistryRecord record in ScopedRecords(snapshot, path))
			{
				RegistryModel model = record.ParseResult.Registry;
				foreach (CategoryModel category in model.Categories)
				{
					if (category.IsDeleted && IsNamed(category, className))
					{
						matches.Add(new Contribution(record.AssetPath, category));
					}
				}

				foreach (CategoryTombstoneModel tombstone in model.CategoryTombstones)
				{
					if (IsNamed(tombstone.Namespace, tombstone.ClassName, className))
					{
						var category = new CategoryModel(tombstone.ID, tombstone.ClassName, tombstone.Namespace, false,
							true, Array.Empty<ObsoleteClassModel>(), Array.Empty<EntryModel>());
						matches.Add(new Contribution(record.AssetPath, category));
					}
				}
			}

			return matches;
		}

		private static Reply FindInHistory(string command, AidRegistrySnapshot snapshot, string path,
			string className, ulong categoryID, string alias)
		{
			var candidates = new List<HistoryMatch>();
			foreach (AidRegistryRecord record in ScopedRecords(snapshot, path))
			{
				RegistryModel model = record.ParseResult.Registry;
				if (!TryGetContribution(model, categoryID, className, out CategoryModel category))
				{
					continue;
				}

				foreach (EntryTombstoneModel tombstone in model.EntryTombstones)
				{
					if (tombstone.CategoryID == categoryID && string.Equals(tombstone.Alias, alias,
						StringComparison.Ordinal))
					{
						int rank = tombstone.HasObsoleteConstant ? 1 : tombstone.IsAliasReserved ? 2 : 3;
						candidates.Add(new HistoryMatch(record.AssetPath, category, tombstone.ID, DeletedState, rank));
					}
				}

				foreach (ReservedAliasModel reserved in model.ReservedAliases)
				{
					if (reserved.CategoryID == categoryID && string.Equals(reserved.Alias, alias,
						StringComparison.Ordinal))
					{
						candidates.Add(new HistoryMatch(record.AssetPath, category, reserved.EntryID, ReservedState,
							2));
					}
				}
			}

			if (candidates.Count == 0)
			{
				return null;
			}

			int best = candidates.Min(c => c.Rank);
			List<HistoryMatch> top = candidates.Where(c => c.Rank == best).ToList();
			if (top.Select(c => c.ID).Distinct().Count() > 1)
			{
				return AmbiguousHistory(command, className, alias, top);
			}

			HistoryMatch match = top.FirstOrDefault(c => c.State == DeletedState) ?? top[0];
			var format = "{0}.{1} is {2} (ID {3}) in {4}.";
			string kind = match.State == DeletedState ? "deleted" : "a reserved alias of a deleted entry";
			string message = Format(format, match.Category.ClassName, alias, kind, match.ID, match.Path);
			return Success(command, message, json =>
			{
				json.Write(PathArgument, match.Path).Write(ClassArgument, match.Category.ClassName)
					.Write(NamespaceArgument, match.Category.Namespace).Write(AliasArgument, alias)
					.Write("id", match.ID).Write("state", match.State).Write("obsolete", true);
			});
		}

		private static Reply AmbiguousHistory(string command, string className, string alias,
			List<HistoryMatch> matches)
		{
			int count = matches.Select(m => m.ID).Distinct().Count();
			string list = string.Join("; ", matches.Select(m => Format("ID {0} in {1}", m.ID, m.Path)));
			var format = "The name {0}.{1} matches {2}: {3}.";
			string message = Format(format, className, alias, WindowTexts.Count(count, "entry", "entries"), list);
			if (matches.Select(m => m.Path).Distinct(StringComparer.Ordinal).Count() > 1)
			{
				message += " Use a path.";
			}

			return Refusal(command, AmbiguousNameCode, message, json =>
			{
				json.BeginArray("matches");
				foreach (HistoryMatch match in matches)
				{
					json.BeginObject().Write(PathArgument, match.Path).Write(ClassArgument, match.Category.ClassName)
						.Write(NamespaceArgument, match.Category.Namespace).Write(AliasArgument, alias)
						.Write("id", match.ID).Write("state", match.State).EndObject();
				}

				json.EndArray();
			});
		}

		private static bool TryGetContribution(RegistryModel model, ulong categoryID, string className,
			out CategoryModel category)
		{
			category = model.Categories.FirstOrDefault(c => c.ID == categoryID);
			if (category != null)
			{
				return IsNamed(category, className);
			}

			CategoryTombstoneModel tombstone = model.CategoryTombstones.FirstOrDefault(t => t.ID == categoryID);
			if (tombstone == null || !IsNamed(tombstone.Namespace, tombstone.ClassName, className))
			{
				return false;
			}

			category = new CategoryModel(tombstone.ID, tombstone.ClassName, tombstone.Namespace, false, true,
				Array.Empty<ObsoleteClassModel>(), Array.Empty<EntryModel>());
			return true;
		}

		private static IEnumerable<AidRegistryRecord> ScopedRecords(AidRegistrySnapshot snapshot, string path)
		{
			return snapshot.Records.Where(r => r.ParseResult.IsValid
				&& (path == null || string.Equals(r.AssetPath, path, StringComparison.Ordinal)));
		}

		private static bool IsNamed(string namespaceName, string className, string name)
		{
			return string.Equals(className, name, StringComparison.Ordinal)
				|| string.Equals(OperationTexts.QualifiedClass(namespaceName, className), name,
					StringComparison.Ordinal);
		}

		private static Reply Validate(Invocation invocation)
		{
			string command = invocation.Command;
			string path = invocation.Path;
			AidRegistrySnapshot snapshot = invocation.Refresh();
			if (path != null && !snapshot.Records.Any(r => string.Equals(r.AssetPath, path, StringComparison.Ordinal)))
			{
				return RegistryNotFound(command, path);
			}

			AidCommandServices services = invocation.Services;
			IReadOnlyList<string> members = AidBuildListSync.ComputeMembers(snapshot, services.BuildListPath);
			AidValidation validation = AidValidation.Run(snapshot, services.Host.CollectEnvironment(), members,
				path);
			string message = DescribeValidation(validation);
			Action<AidCommandJson> writeFields = json => WriteValidation(json, path, validation);
			return validation.ErrorCount > 0
				? Refusal(command, ValidationErrorsCode, message, writeFields)
				: Success(command, message, writeFields);
		}

		private static string DescribeValidation(AidValidation validation)
		{
			string registries = WindowTexts.Count(validation.RegistryCount, "registry", "registries");
			if (validation.Problems.Count == 0)
			{
				return Format("No problems in {0}.", registries);
			}

			string errors = WindowTexts.Count(validation.ErrorCount, "error", "errors");
			string warnings = WindowTexts.Count(validation.WarningCount, "warning", "warnings");
			return Format("{0} and {1} in {2}.", errors, warnings, registries);
		}

		private static void WriteValidation(AidCommandJson json, string path, AidValidation validation)
		{
			if (path != null)
			{
				json.Write(PathArgument, path);
			}

			json.Write("registryCount", validation.RegistryCount).Write("errorCount", validation.ErrorCount)
				.Write("warningCount", validation.WarningCount).Write("buildBlocked", validation.IsBuildBlocked);
			json.BeginArray("items");
			foreach (AidValidationProblem problem in validation.Problems)
			{
				string severity = problem.Severity == DiagnosticSeverity.Error ? "error" : "warning";
				json.BeginObject().Write(PathArgument, problem.Path).Write("line", problem.Line)
					.Write("column", problem.Column).Write("severity", severity)
					.Write("source", SourceName(problem.Source)).Write("code", problem.Code)
					.Write("message", problem.Message);
				if (problem.CategoryID != 0)
				{
					json.Write("category", problem.CategoryID);
				}

				if (problem.EntryID != 0)
				{
					json.Write("entry", problem.EntryID);
				}

				json.Write("blocksBuild", problem.BlocksBuild).EndObject();
			}

			json.EndArray();
		}

		private static string SourceName(AidValidationSource source)
		{
			switch (source)
			{
				case AidValidationSource.Parse:
					return "parse";
				case AidValidationSource.Registry:
					return "registry";
				case AidValidationSource.Generation:
					return "generation";
				default:
					throw new ArgumentOutOfRangeException(nameof(source));
			}
		}

		private static Reply ResolveCategory(Invocation invocation, string path, bool includesExtensions,
			out Contribution contribution)
		{
			contribution = null;
			string command = invocation.Command;
			string name = invocation.Get(ClassArgument);
			AidRegistrySnapshot snapshot = invocation.Refresh();
			Reply failure = FindRegistry(command, snapshot, path);
			if (failure != null)
			{
				return failure;
			}

			List<Contribution> matches = FindContributions(snapshot, path, name, includesExtensions);
			if (matches.Count == 1)
			{
				contribution = matches[0];
				return null;
			}

			if (matches.Count > 1)
			{
				return Ambiguous(command, name, matches);
			}

			string message;
			if (!includesExtensions && FindContributions(snapshot, path, name, true).Count > 0)
			{
				var format = "{0} in {1} is an extension. Extensions are changed in the AID window.";
				message = Format(format, name, path);
			}
			else
			{
				var format = "Registry {0} has no live category {1}. Use list-categories to see its categories.";
				message = Format(format, path, name);
			}

			return Refusal(command, nameof(OperationRefusal.CategoryNotFound), message, null);
		}

		private static Reply ResolveContributions(Invocation invocation, string name,
			out List<Contribution> contributions)
		{
			return ResolveContributions(invocation.Command, invocation.Path, invocation.Refresh(), name,
				out contributions);
		}

		private static Reply ResolveContributions(string command, string path,
			AidRegistrySnapshot snapshot, string name, out List<Contribution> contributions)
		{
			contributions = null;
			if (path != null)
			{
				Reply failure = FindRegistry(command, snapshot, path);
				if (failure != null)
				{
					return failure;
				}
			}

			List<Contribution> matches = FindContributions(snapshot, path, name, true);
			if (matches.Count == 0)
			{
				string where = path == null ? string.Empty : " in " + path;
				var format = "There is no live category {0}{1}. Use list-categories to see the categories.";
				return Refusal(command, nameof(OperationRefusal.CategoryNotFound), Format(format, name, where), null);
			}

			if (matches.Select(m => m.Category.ID).Distinct().Count() > 1)
			{
				return Ambiguous(command, name, matches);
			}

			contributions = matches;
			return null;
		}

		private static Reply ResolveEntry(string command, Contribution contribution, string alias,
			out EntryModel entry)
		{
			entry = contribution.Category.Entries.FirstOrDefault(e => string.Equals(e.Alias, alias,
				StringComparison.Ordinal));
			if (entry != null)
			{
				return null;
			}

			var format = "Category {0} in {1} has no entry {2}.";
			string message = Format(format, contribution.Category.ClassName, contribution.Path, alias)
				+ SuggestAlias(new[] { contribution }, alias);
			return Refusal(command, nameof(OperationRefusal.EntryNotFound), message, null);
		}

		private static Reply FindRegistry(string command, AidRegistrySnapshot snapshot, string path)
		{
			AidRegistryRecord record = snapshot.Records.FirstOrDefault(r => string.Equals(r.AssetPath, path,
				StringComparison.Ordinal));
			if (record == null)
			{
				return RegistryNotFound(command, path);
			}

			if (!record.ParseResult.IsValid)
			{
				var format = "Registry {0} failed to parse. Fix the file before changing it.";
				return Refusal(command, nameof(OperationRefusal.RegistryNotParsed), Format(format, path), null);
			}

			return null;
		}

		private static Reply RegistryNotFound(string command, string path)
		{
			var format = "There is no registry at {0}. Use list-registries to see the registries.";
			return Refusal(command, nameof(OperationRefusal.RegistryNotFound), Format(format, path), null);
		}

		private static List<Contribution> FindContributions(AidRegistrySnapshot snapshot, string path, string name,
			bool includesExtensions)
		{
			var matches = new List<Contribution>();
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				bool isOtherPath = path != null && !string.Equals(record.AssetPath, path, StringComparison.Ordinal);
				if (isOtherPath || !record.ParseResult.IsValid)
				{
					continue;
				}

				foreach (CategoryModel category in record.ParseResult.Registry.Categories)
				{
					if (category.IsDeleted || (category.IsExtension && !includesExtensions))
					{
						continue;
					}

					if (name == null || IsNamed(category, name))
					{
						matches.Add(new Contribution(record.AssetPath, category));
					}
				}
			}

			return matches;
		}

		private static bool IsNamed(CategoryModel category, string name)
		{
			return IsNamed(category.Namespace, category.ClassName, name);
		}

		private static string SuggestAlias(IEnumerable<Contribution> contributions, string alias)
		{
			foreach (Contribution contribution in contributions)
			{
				EntryModel similar = contribution.Category.Entries.FirstOrDefault(e => string.Equals(e.Alias, alias,
					StringComparison.OrdinalIgnoreCase));
				if (similar != null)
				{
					return Format(" Did you mean {0}.{1}?", contribution.Category.ClassName, similar.Alias);
				}
			}

			return string.Empty;
		}

		private static Reply Ambiguous(string command, string name, IReadOnlyList<Contribution> matches)
		{
			int categoryCount = matches.Select(m => m.Category.ID).Distinct().Count();
			string list = string.Join("; ", matches.Select(m => Format("{0} (ID {1}) in {2}", m.QualifiedName,
				m.Category.ID, m.Path)));
			var format = "The class name {0} matches {1}: {2}. Use the namespace-qualified class name or a path.";
			string message = Format(format, name, WindowTexts.Count(categoryCount, "category", "categories"), list);
			return Refusal(command, AmbiguousNameCode, message, json =>
			{
				json.BeginArray("matches");
				foreach (Contribution match in matches)
				{
					json.BeginObject();
					WriteCategory(json, match);
					json.Write("extension", match.Category.IsExtension).EndObject();
				}

				json.EndArray();
			});
		}

		private static void WriteCategory(AidCommandJson json, Contribution contribution)
		{
			CategoryModel category = contribution.Category;
			json.Write(PathArgument, contribution.Path).Write(ClassArgument, category.ClassName)
				.Write(NamespaceArgument, category.Namespace).Write("id", category.ID);
		}

		private static void WriteContribution(AidCommandJson json, Contribution contribution)
		{
			CategoryModel category = contribution.Category;
			json.Write(PathArgument, contribution.Path).Write(ClassArgument, category.ClassName)
				.Write(NamespaceArgument, category.Namespace);
		}

		private static void WriteEntry(AidCommandJson json, Contribution contribution, string alias, ulong id)
		{
			CategoryModel category = contribution.Category;
			json.Write(PathArgument, contribution.Path).Write(ClassArgument, category.ClassName)
				.Write(NamespaceArgument, category.Namespace).Write(AliasArgument, alias).Write("id", id);
		}

		private static void WriteChanges(AidCommandJson json, AidOperationResult result)
		{
			json.Write("changedFiles", ChangedFiles(result));
			WriteErrors(json, result.NewErrors);
		}

		private static List<string> ChangedFiles(AidOperationResult result)
		{
			var files = new List<string>();
			var seen = new HashSet<string>(StringComparer.Ordinal);
			AddSorted(files, seen, result.WrittenPaths.Concat(result.DeletedPaths));
			AddSorted(files, seen, GeneratedFiles(result.Plan));
			AddSorted(files, seen, result.Rewrite.Files.Select(f => f.Path));
			return files;
		}

		private static void WriteErrors(AidCommandJson json, IReadOnlyList<OperationError> errors)
		{
			if (errors.Count == 0)
			{
				return;
			}

			json.BeginArray("errors");
			foreach (OperationError error in errors)
			{
				WriteError(json, error.Path, error.Code ?? string.Empty, error.Message ?? string.Empty);
			}

			json.EndArray();
		}

		private static void WriteError(AidCommandJson json, string path, string code, string message)
		{
			json.BeginObject().Write(PathArgument, path).Write("code", code).Write("message", message).EndObject();
		}

		private static IEnumerable<string> GeneratedFiles(CodeGenerationPlan plan)
		{
			return plan.FilesToMove.SelectMany(m => new[] { m.FromPath, m.ToPath })
				.Concat(plan.FilesToWrite.Select(f => f.Path))
				.Concat(plan.FilesToDelete);
		}

		private static void AddSorted(List<string> files, HashSet<string> seen, IEnumerable<string> paths)
		{
			foreach (string path in paths.OrderBy(p => p, StringComparer.Ordinal))
			{
				if (seen.Add(path))
				{
					files.Add(path);
				}
			}
		}

		private static RegistryModel ChangedModel(AidOperationResult result, string path)
		{
			RegistryChange change = result.Changes.FirstOrDefault(c => string.Equals(c.Path, path,
				StringComparison.Ordinal));
			return change?.Model;
		}

		private static string WithCodeRewrite(string text, AidOperationResult result)
		{
			string rewrite = OperationTexts.CodeRewrite(result.Rewrite, result.SkippedFiles.Count,
				result.IsCodeRewritten, result.IsCodeRewriteStopped);
			return rewrite.Length == 0 ? text : text + " " + rewrite;
		}

		private static Reply Changed(Invocation invocation, string message, AidOperationResult result,
			Action<AidCommandJson> writeFields)
		{
			if (!invocation.IsDryRun)
			{
				return Success(invocation.Command, message, writeFields);
			}

			string text = DryRunMessage(invocation.Command, ChangedFiles(result).Count, 0, result.SkippedFiles.Count,
				OperationTexts.CodeRewrite(result.Rewrite, 0, false, result.IsCodeRewriteStopped));
			return Success(invocation.Command, text, writeFields);
		}

		private static string DryRunMessage(string command, int fileCount, int errorCount, int skippedFileCount,
			string rewriteNote)
		{
			string message = Format("{0} would change {1}", command, WindowTexts.Count(fileCount, "file", "files"));
			if (errorCount > 0)
			{
				message += Format(" and report {0}", WindowTexts.Count(errorCount, "generation error",
					"generation errors"));
			}

			message += ".";
			if (skippedFileCount > 0)
			{
				string files = WindowTexts.Count(skippedFileCount, "unreadable file", "unreadable files");
				message += Format(" The code rewrite would skip {0}.", files);
			}

			if (rewriteNote.Length > 0)
			{
				message += " " + rewriteNote;
			}

			return message + " Nothing was written.";
		}

		private static Reply Success(string command, string message, Action<AidCommandJson> writeFields)
		{
			return new Reply(AidCommandResult.Succeeded, command, message, null, writeFields);
		}

		private static Reply Refusal(string command, string code, string message,
			Action<AidCommandJson> writeFields)
		{
			return new Reply(AidCommandResult.Refused, command, message, code, writeFields);
		}

		private static Reply FromRefusal(string command, AidOperationResult result)
		{
			return Refusal(command, result.Refusal.ToString(), result.Message, json => WriteErrors(json,
				result.NewErrors));
		}

		private static Reply Invalid(string command, string code, string message)
		{
			return new Reply(AidCommandResult.InvalidArguments, command, message, code, null);
		}

		private static Reply Failure(string command, Exception exception)
		{
			string message = Format("{0}: {1}", exception.GetType().Name, exception.Message ?? string.Empty);
			return new Reply(AidCommandResult.Failed, command, message, ExceptionCode, null);
		}

		private static int IndexOf(IReadOnlyList<string> values, string value)
		{
			for (int i = 0; i < values.Count; i++)
			{
				if (string.Equals(values[i], value, StringComparison.Ordinal))
				{
					return i;
				}
			}

			return -1;
		}

		private static bool IsBoolean(string value)
		{
			return string.Equals(value, TrueValue, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(value, FalseValue, StringComparison.OrdinalIgnoreCase);
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}

		private sealed class Reply
		{
			private readonly int _exitCode;
			private readonly string _command;
			private readonly string _message;
			private readonly string _code;
			private readonly Action<AidCommandJson> _writeFields;

			public Reply(int exitCode, string command, string message, string code,
				Action<AidCommandJson> writeFields)
			{
				_exitCode = exitCode;
				_command = command;
				_message = message;
				_code = code;
				_writeFields = writeFields;
			}

			public AidCommandResult ToResult(bool isDryRun)
			{
				var json = new AidCommandJson();
				json.BeginObject().Write("ok", _exitCode == AidCommandResult.Succeeded).Write("command", _command)
					.Write("message", isDryRun ? DryRunPrefix + _message : _message);
				if (_code != null)
				{
					json.Write("code", _code);
				}

				if (isDryRun)
				{
					json.Write("dryRun", true);
				}

				_writeFields?.Invoke(json);
				json.EndObject();
				return new AidCommandResult(_exitCode, json.ToString());
			}
		}

		private sealed class CommandSyntax
		{
			private const string OptionalSuffix = " (optional)";

			public string Name { get; }
			public IReadOnlyList<string> Required { get; }
			public IReadOnlyList<string> Optional { get; }

			public CommandSyntax(string name, string[] required, params string[] optional)
			{
				Name = name;
				Required = required;
				Optional = optional;
			}

			public bool Accepts(string argument)
			{
				return Required.Contains(argument, StringComparer.Ordinal)
					|| Optional.Contains(argument, StringComparer.Ordinal);
			}

			public string Describe()
			{
				if (Required.Count == 0 && Optional.Count == 0)
				{
					return "It takes no arguments.";
				}

				return "Arguments: " + string.Join(", ", Required.Concat(Optional.Select(o => o + OptionalSuffix)))
					+ ".";
			}
		}

		private sealed class HistoryMatch
		{
			public string Path { get; }
			public CategoryModel Category { get; }
			public ulong ID { get; }
			public string State { get; }
			public int Rank { get; }

			public HistoryMatch(string path, CategoryModel category, ulong id, string state, int rank)
			{
				Path = path;
				Category = category;
				ID = id;
				State = state;
				Rank = rank;
			}
		}

		private sealed class AliasRequest
		{
			private readonly List<AliasError> _errors = new();

			public string Alias { get; }
			public bool IsDuplicate { get; }

			public IReadOnlyList<AliasError> Errors
			{
				get { return _errors; }
			}

			public bool IsAccepted
			{
				get { return _errors.Count == 0; }
			}

			public AliasRequest(string alias, bool isDuplicate)
			{
				Alias = alias;
				IsDuplicate = isDuplicate;
			}

			public void AddErrors(IEnumerable<AliasError> errors)
			{
				_errors.AddRange(errors);
			}
		}

		private sealed class AliasError
		{
			public string Path { get; }
			public string Code { get; }
			public string Message { get; }

			public AliasError(string path, string code, string message)
			{
				Path = path;
				Code = code;
				Message = message;
			}
		}

		private sealed class Contribution
		{
			public string Path { get; }
			public CategoryModel Category { get; }

			public string QualifiedName
			{
				get { return OperationTexts.QualifiedClass(Category.Namespace, Category.ClassName); }
			}

			public Contribution(string path, CategoryModel category)
			{
				Path = path;
				Category = category;
			}
		}

		private sealed class Invocation
		{
			private readonly IReadOnlyDictionary<string, string> _arguments;

			public string Command { get; }
			public AidCommandServices Services { get; }
			public bool IsDryRun { get; }

			public string Path
			{
				get { return Get(PathArgument)?.Replace('\\', '/'); }
			}

			public bool IsConfirmed
			{
				get { return string.Equals(Get(ConfirmArgument), TrueValue, StringComparison.OrdinalIgnoreCase); }
			}

			public Invocation(string command, IReadOnlyDictionary<string, string> arguments,
				AidCommandServices services, bool isDryRun)
			{
				Command = command;
				_arguments = arguments;
				Services = services;
				IsDryRun = isDryRun;
			}

			public string Get(string name)
			{
				return _arguments.TryGetValue(name, out string value) ? value : null;
			}

			public AidRegistrySnapshot Refresh()
			{
				Services.Database.Refresh();
				return Services.Database.Snapshot;
			}

			public AidOperations CreateOperations()
			{
				return Services.CreateOperations(IsDryRun);
			}
		}
	}
}
