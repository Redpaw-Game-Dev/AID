# Commands

`LazyRedpaw.AID.Editor.AidCommands` lets scripts, build pipelines and coding agents create registries; add, rename and delete categories and entries; and list, find and validate them, without the AID window. Each call refreshes the registry database, resolves `class` and `alias` to IDs, runs the same operation as the window, regenerates code and returns one JSON object on one line. It is the only public type of the Editor assembly.

No command shows a dialog, opens a window or shows a progress bar.

## Calling a command

In the open Editor, from any code that runs there:

```csharp
using System.Collections.Generic;
using LazyRedpaw.AID.Editor;

string json = AidCommands.Run("add-entry", new Dictionary<string, string>
{
	{ "path", "Assets/Data/Game.aid" }, { "class", "Items" }, { "alias", "Shield" }
});
```

`Run` throws `ArgumentNullException` for a null command or dictionary and otherwise always returns JSON.

From batch mode (close the Editor first, because Unity does not allow two instances on one project):

```
Unity -batchmode -projectPath <project> -logFile <file> -executeMethod LazyRedpaw.AID.Editor.AidCommands.RunFromCommandLine -aid add-entry -path Assets/Data/Game.aid -class Items -alias Shield
```

- Every Unity switch (`-quit`, `-logFile`, `-nographics`) goes before `-aid`. Everything after it belongs to the command, every argument takes a value, and a known Unity switch after `-aid` fails with a message that says so.
- The result is one log line `AID_RESULT <json>` (`-logFile -` prints it to stdout), and Unity exits with the exit code. `-quit` is not needed. Without `-batchmode` the line is logged and the Editor keeps running.
- Windows PowerShell 5.1 drops empty native arguments, so `-namespace ""` of `create-registry` cannot be passed from it; use `cmd`, PowerShell 7.3 or later, or `AidCommands.Run`. In PowerShell quote a comma list: `-aliases 'Bow,Arrow'`.

## Command reference

| Command | Arguments | What it does |
|---|---|---|
| `create-registry` | `path`, `namespace` (may be empty) | Creates a `.aid` registry. `path` must start with `Assets/` or `Packages/` and end with `.aid`. |
| `add-category` | `path`, `class`, optional `namespace` | Adds a base category (default namespace: the registry's). |
| `rename-category` | `path`, `class`, `new-class` | Renames a category class; the namespace stays. |
| `delete-category` | `path`, `class`, `confirm` | Deletes a base category. |
| `add-entry` | `path`, `class`, `alias` | Adds one entry and returns its ID. |
| `add-entries` | `path`, `class`, `aliases` | Adds several entries as one change. |
| `rename-entry` | `path`, `class`, `alias`, `new-alias` | Renames an entry. |
| `delete-entry` | `path`, `class`, `alias`, `confirm` | Deletes an entry. |
| `regenerate` | none | Regenerates all code. |
| `list-registries` | none | Lists registries. |
| `list-categories` | optional `path` | Lists categories. |
| `list-entries` | `class`, optional `path` | Lists the entries of a category. |
| `find` | `name` (`Class.Alias`), optional `path` | Looks up a name, including old and deleted names. |
| `validate` | optional `path` | Reports problems. Writes nothing. |

Commands that change files also take the optional argument `dry-run`. Extensions, registry settings, cleanup and New identity are not commands; use the AID window.

`class` is a class name (`Items`) or a namespace-qualified one (`Game.Items`), compared exactly (ordinal) against live categories of parsed registries. `alias` is compared exactly against live entries. Category commands match base categories only; entry commands also match extension contributions. A name with more than one match fails with `AmbiguousName` and lists them in `matches`; repeat the call with a qualified class or a `path`.

`delete-category` and `delete-entry` change nothing without `confirm` set to `true`: they fail with `ConfirmRequired` and say what would be deleted. Deleted IDs stay reserved forever.

`rename-entry` and `rename-category` rewrite qualified references in `.cs` files and keep the old name as an `[Obsolete]` constant or class while the category has generated code.

## Results

Success:

```json
{"ok":true,"command":"add-entry","message":"Added entry Items.Shield (ID 12345678901234567890).","path":"Assets/Data/Game.aid","class":"Items","namespace":"Game","alias":"Shield","id":"12345678901234567890","changedFiles":["Assets/Data/Game.aid","Assets/Data/Generated/Game.Items.g.cs"]}
```

- `ok`, `command` and `message` are always present. On failure `ok` is `false` and `code` names the reason. `dryRun` appears only on dry runs.
- `id` is a decimal string, because many JSON parsers lose digits of a `ulong`.
- `changedFiles` lists registry files, generated files and rewritten `.cs` files, each group sorted.
- `errors` lists the validation errors an operation would add (`path`, `code`, `message`). A refused operation changes nothing.
- List commands return `items`.
- Failure codes: the refusal name of the operation (`NewErrors`, `RegistryReadOnly`, `FileChangedOnDisk`, ...), and `RegistryNotFound`, `RegistryNotParsed`, `CategoryNotFound`, `EntryNotFound`, `AmbiguousName`, `AliasesRejected`, `ConfirmRequired`, `FolderNotFound`, `GenerationSuppressed`, `UnknownCommand`, `UnknownArgument`, `MissingArgument`, `InvalidArgument`, `ValidationErrors`, `Exception`.
- A not-found alias with a case-insensitive match gets a "Did you mean" hint.

| Exit code | Meaning |
|---|---|
| `0` | Success. |
| `1` | Refused: invalid or duplicate name, rejected aliases, not found, ambiguous name, missing `confirm`, missing folder. Nothing changed. For `validate`: errors found. |
| `2` | Wrong arguments: unknown command or argument, missing argument, empty value, `confirm` or `dry-run` other than `true` or `false`, a `find` name without a dot, a bad `create-registry` path, a Unity switch after `-aid`. Nothing changed. |
| `3` | Unexpected exception, also logged to the Console. |

Exit codes matter in batch mode. With `AidCommands.Run`, read `ok` and `code`.

## Undo

Commands add no step to the AID window's Undo stack. An earlier window step for a file that a command changed can then no longer be undone; the window offers "Discard step". To revert an agent's change, run another command or use version control.

## add-entries

`aliases` is one comma-separated string with 1 to 100 aliases; spaces around names are trimmed. It adds them as one change: one registry write, one import, one code generation. It is all or nothing.

- A repeated name in the request (compared ignoring case) is rejected as `DuplicateInRequest`.
- If any alias is rejected, nothing is added and `code` is `AliasesRejected` (exit code `1`). `items` lists every alias in request order with `accepted` and, when rejected, its `errors`. Fix only the rejected aliases and send the whole list again.
- On success `items` holds `alias` and `id` in request order.
- An empty item or more than 100 aliases is `InvalidArgument` (exit code `2`). Refusals that concern the whole request (`RegistryReadOnly`, `FileChangedOnDisk`, resolution failures) have no `items`.

IDs are random, non-zero and unique across all registries and among themselves.

## dry-run

`dry-run` set to `true` on `create-registry`, `add-category`, `rename-category`, `delete-category`, `add-entry`, `add-entries`, `rename-entry`, `delete-entry` or `regenerate` returns what the same call would return now, but writes, imports, logs and records nothing.

- The result has `dryRun: true` after `code` (after `message` on success), and the message starts with "Dry run:". `changedFiles` lists the files the call would change, including the `.cs` files a rename would rewrite. A rename is refused if its code rewrite would be blocked, as in the real call.
- New IDs are not reported (`add-category`, `add-entry` and `add-entries` items have no `id`). The real call issues other IDs, and nobody should keep an ID that AID did not issue.
- A delete still needs `confirm` set to `true`; without it the answer is `ConfirmRequired`.
- The read commands reject `dry-run` as `UnknownArgument`.
- A dry run refreshes the registry database first, like every command; that refresh may update the build list. It does not predict changes made between it and the real call, or IO failures. It reports the change, not the whole state afterwards; for that, run `validate` after the real call.

## find

`find` looks up `Class.Alias`, optionally limited to one `path`, and answers with a `state`:

| `state` | Meaning |
|---|---|
| `live` | A live entry. |
| `reserved` | An old alias of a live entry (its `[Obsolete]` constant, or only a reservation left by cleanup), or a reserved alias of a deleted entry. |
| `deleted` | A tombstone of a deleted entry, also of a deleted category or extension. |

For a live entry, `alias` is the entry's alias. For an old alias of a live entry, `alias` is the current alias and `oldAlias` the name you asked. For `deleted` and for a reserved alias of a deleted entry, `alias` is the name you asked. `obsolete` is `true` unless `state` is `live`.

Reuse a result only when `state` is `live`, or `reserved` with `oldAlias` (use the current `alias`). Otherwise the name is taken: pick another alias and never use that ID. History is read only from registries whose contribution to the category has the asked class name. If several candidates of equal rank carry different IDs, `find` answers `AmbiguousName` (exit code `1`) instead of returning a possibly wrong ID. An old class name is not looked up: `Old.Alias` stays `CategoryNotFound`.

## validate

`validate` reports problems without changing anything: no registry, generated or `.cs` file is written, nothing is logged, no Undo step is added. Like every command it refreshes the database, which may update the build list.

- Sources: parse diagnostics of `.aid` files (`parse`), registry validation (`registry`) and code generation diagnostics from a plan that is computed but never applied, including orphaned and foreign generated files and invalid settings files (`generation`).
- Result members: `registryCount`, `errorCount`, `warningCount`, `buildBlocked` and `items`. Each item has `path`, `line` and `column` (0 when unknown), `severity`, `source`, `code`, `message`, `category` and `entry` IDs when known, and `blocksBuild`. Items are ordered by path, line, column, source, severity (errors first) and code.
- `blocksBuild` is true for an error of a registry that is in the build list: it fails a player build (see [Builds](builds-and-bundles.md)).
- With `path`, only that registry's parse, validation and registry-level generation problems are reported. An unknown path fails with `RegistryNotFound`.
- Exit code `1` (`ValidationErrors`, `ok: false`) when there are errors; warnings alone exit with `0`. A CI job can run it in batch mode.
- Not reported: out-of-date generated code, and analyzer warnings (AID001, AID002 are compiler warnings, see [The analyzer](analyzer.md)).
