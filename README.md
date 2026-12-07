# AID

AID gives game entities stable `ulong` IDs paired with generated `const` names (aliases) such as `Items.Sword`.
Serialized data stores only the ID, so an alias can be renamed at any time without breaking scenes, prefabs or saves.
IDs live in `.aid` registry files, are picked by name in the Inspector, and are changed only through AID: the AID window (`Window/AID`) or the commands below.

Requires Unity 6000.6 or newer. Full documentation: [Documentation~/index.md](Documentation~/index.md).

## Types

| Type | Use |
|---|---|
| `Aid` | Any ID. Serializable field type; `Aid.None` is 0. |
| `Aid<TCategory>` | An ID of one category (`Aid<Items>`). The Inspector offers only that category's entries. |
| `AidCategory` | The ID of a category itself (`AidCategory.Of<Items>()`). |
| `[Aid]`, `[Aid(typeof(Items))]` | On a `ulong` field: pick any entry, or an entry of one category. |
| `[AidCategoryField]` | On a `ulong` field: pick a category. |
| `[AidCategoryID]` | Put on generated category classes by AID. Do not write it by hand. |
| `AidMetadata` | Runtime lookup of aliases and categories (`TryGetAlias`, `TryGetID`, `GetEntries`). |

## Generated code

A category `Items` with the entries `Sword` and `Bow` in namespace `Game` generates:

```csharp
namespace Game
{
	[global::LazyRedpaw.AID.AidCategoryID(CategoryID)] public abstract partial class Items
	{
		public const ulong CategoryID = 3576013989731647152ul;
		public const ulong Sword = 10971295294511064221ul;
		public const ulong Bow = 15059666836954593082ul;
	}
}
```

Game code uses the constants, never the numbers:

```csharp
public sealed class Chest : MonoBehaviour
{
	[SerializeField] private Aid<Items> _reward = Items.Sword;

	public bool HoldsBow
	{
		get { return _reward == Items.Bow; }
	}
}
```

Generated files are derived output: never edit them, they are rewritten after every registry change. Add members in your own `partial class Items`.

## Commands

`LazyRedpaw.AID.Editor.AidCommands` changes registries without the window. Each call refreshes the registry database, resolves `class` and `alias` to IDs, runs the same operation as the window, regenerates code and returns one JSON object.

From code in the open Editor:

```csharp
string json = AidCommands.Run("add-entry", new Dictionary<string, string>
{
	{ "path", "Assets/Data/Game.aid" }, { "class", "Items" }, { "alias", "Shield" }
});
```

From batch mode (close the Editor first):

```
Unity -batchmode -projectPath <project> -logFile <file> -executeMethod LazyRedpaw.AID.Editor.AidCommands.RunFromCommandLine -aid add-entry -path Assets/Data/Game.aid -class Items -alias Shield
```

Batch mode writes one line `AID_RESULT <json>` to the log (`-logFile -` prints it to stdout) and exits with the exit code; `-quit` is not needed. Every Unity switch (`-quit`, `-logFile`, `-nographics`) goes before `-aid`; everything after it belongs to the command, and every argument takes a value. Windows PowerShell 5.1 drops empty native arguments, so `-namespace ""` cannot be passed from it; use `cmd`, PowerShell 7.3 or later, or `AidCommands.Run`.

| Command | Arguments | `Run` example (arguments) | Batch example (after `-aid`) |
|---|---|---|---|
| `create-registry` | `path`, `namespace` | `("create-registry", {path: "Assets/Data/Game.aid", namespace: "Game"})` | `create-registry -path Assets/Data/Game.aid -namespace Game` |
| `add-category` | `path`, `class`, optional `namespace` | `("add-category", {path: "Assets/Data/Game.aid", class: "Items"})` | `add-category -path Assets/Data/Game.aid -class Items` |
| `rename-category` | `path`, `class`, `new-class` | `("rename-category", {path: "Assets/Data/Game.aid", class: "Items", new-class: "Gear"})` | `rename-category -path Assets/Data/Game.aid -class Items -new-class Gear` |
| `delete-category` | `path`, `class`, `confirm` | `("delete-category", {path: "Assets/Data/Game.aid", class: "Gear", confirm: "true"})` | `delete-category -path Assets/Data/Game.aid -class Gear -confirm true` |
| `add-entry` | `path`, `class`, `alias` | `("add-entry", {path: "Assets/Data/Game.aid", class: "Items", alias: "Shield"})` | `add-entry -path Assets/Data/Game.aid -class Items -alias Shield` |
| `add-entries` | `path`, `class`, `aliases` | `("add-entries", {path: "Assets/Data/Game.aid", class: "Items", aliases: "Bow,Arrow"})` | `add-entries -path Assets/Data/Game.aid -class Items -aliases Bow,Arrow` |
| `rename-entry` | `path`, `class`, `alias`, `new-alias` | `("rename-entry", {path: "Assets/Data/Game.aid", class: "Items", alias: "Shield", new-alias: "Buckler"})` | `rename-entry -path Assets/Data/Game.aid -class Items -alias Shield -new-alias Buckler` |
| `delete-entry` | `path`, `class`, `alias`, `confirm` | `("delete-entry", {path: "Assets/Data/Game.aid", class: "Items", alias: "Buckler", confirm: "true"})` | `delete-entry -path Assets/Data/Game.aid -class Items -alias Buckler -confirm true` |
| `regenerate` | none | `("regenerate", {})` | `regenerate` |
| `list-registries` | none | `("list-registries", {})` | `list-registries` |
| `list-categories` | optional `path` | `("list-categories", {path: "Assets/Data/Game.aid"})` | `list-categories -path Assets/Data/Game.aid` |
| `list-entries` | `class`, optional `path` | `("list-entries", {class: "Items"})` | `list-entries -class Items` |
| `find` | `name` (`Class.Alias`), optional `path` | `("find", {name: "Items.Sword"})` | `find -name Items.Sword` |
| `validate` | optional `path` | `("validate", {})` | `validate` |

`validate` writes no registry, generated or `.cs` files. Like every command it refreshes the registry database, and that refresh may update the build list (`Assets/Resources/LazyRedpaw.AID/AidBuildRegistries.asset`) when the list is out of date. It reports parse errors of `.aid` files, registry errors and warnings, and code generation problems in `items`, each with `path`, `line` and `column` (0 when unknown), `severity`, `source` (`parse`, `registry`, `generation`), `code`, `message`, `category` and `entry` IDs when known, and `blocksBuild` (an error of a registry in the build list, which fails a player build). With errors it exits with `1` (`ValidationErrors`), so a CI job can run it in batch mode; warnings alone exit with `0`.

- `class` is a class name (`Items`) or a namespace-qualified one (`Game.Items`). A name that matches several categories fails with `AmbiguousName` and lists them in `matches`.
- `add-entries` takes 1 to 100 comma-separated aliases (spaces around them are trimmed; in PowerShell quote the list, `-aliases 'Bow,Arrow'`, because an unquoted comma list is an array there) and adds them as one change with one code generation. It is all or nothing: if any alias is rejected, nothing is added, `code` is `AliasesRejected` and `items` lists every alias in request order with `accepted` and, when rejected, its `errors` (`DuplicateInRequest` for a name repeated in the list, compared ignoring case). On success `items` holds `alias` and `id` in request order.
- `delete-category` and `delete-entry` change nothing without `confirm` set to `true`: they fail and say what would be deleted. Deleted IDs stay reserved forever.
- `rename-entry` and `rename-category` rewrite qualified references in `.cs` files and keep the old name as an `[Obsolete]` constant or class while the category has generated code.
- Commands show no dialogs, open no windows and add no steps to the AID window's Undo. An earlier window step for a file a command changed can no longer be undone; the window offers "Discard step".
- Extensions and registry settings are changed in the AID window.
- `dry-run` set to `true` on a changing command (`create-registry`, the `add-`, `rename-` and `delete-` commands, `regenerate`) returns what the same call would return now, with `dryRun: true` after `code` (after `message` on success) and a message starting with "Dry run:", but writes, imports, logs and records nothing. `changedFiles` lists the files the call would change, including the `.cs` files a rename would rewrite. New IDs are not reported: the real call issues other IDs. A delete still needs `confirm` set to `true`. The read commands reject `dry-run`. Like every command, a dry run refreshes the registry database first, which may update the build list.

### Result

```json
{"ok":true,"command":"add-entry","message":"Added entry Items.Shield (ID 12345678901234567890).","path":"Assets/Data/Game.aid","class":"Items","namespace":"Game","alias":"Shield","id":"12345678901234567890","changedFiles":["Assets/Data/Game.aid","Assets/Data/Generated/Game.Items.g.cs"]}
```

- `ok`, `command` and `message` are always present. On failure `ok` is `false` and `code` names the reason (`NewErrors`, `CategoryNotFound`, `ConfirmRequired`, `MissingArgument`, ...); `errors` lists the validation errors an operation would add (`path`, `code`, `message`).
- `id` is a decimal string: a `ulong` loses digits in many JSON number parsers.
- List commands return `items`. `find` returns the entry with `state`: `live`; `reserved` (an old alias of a live entry, kept as `[Obsolete]` or only reserved, or a reserved alias of a deleted entry); `deleted` (a tombstone). For an old alias of a live entry `alias` is the current alias and `oldAlias` the name asked; otherwise `alias` is the name asked. `obsolete` is `true` unless `state` is `live`.
- `changedFiles` lists registry files, generated files and rewritten `.cs` files.

| Exit code | Meaning |
|---|---|
| `0` | Success. |
| `1` | Refused: invalid or duplicate name, rejected aliases, not found, ambiguous name, missing `confirm`. Nothing changed. For `validate`: errors found. |
| `2` | Wrong arguments or unknown command. Nothing changed. |
| `3` | Unexpected exception (also logged to the Console). |

## Analyzer

The package ships a Roslyn analyzer (`Runtime/Analyzers/LazyRedpaw.AID.Analyzers.dll`) for code that uses the AID types. It skips generated files.
To rebuild it, use .NET SDK 10.0.401 (pinned in `Analyzers~/global.json` with `rollForward: disable`): in `Analyzers~/`, run `dotnet build LazyRedpaw.AID.Analyzers -c Release`, then compare `LazyRedpaw.AID.Analyzers/bin/Release/netstandard2.0/LazyRedpaw.AID.Analyzers.dll` with the shipped DLL; they are byte-identical. Add `-p:AidCopyToPackage=true` to copy the build to `Runtime/Analyzers/`; that needs an embedded package, because a package installed from a Git URL in `Library/PackageCache` is immutable.

| Rule | Warns about | Example |
|---|---|---|
| `AID001` | A constant of another category in an `Aid<T>`, a category ID used as an entry, or an entry used as an `AidCategory`: in assignments, arguments, returns, `==`, `case` labels and patterns. | `Aid<Items> x = Elements.Fire;` |
| `AID002` | A number literal used as an ID. | `Aid x = 42;`, `case 42:` |

Suppress a deliberate case with `#pragma warning disable AID001` or `[SuppressMessage("AID", "AID002")]`.

## Rules for agents

- Never write an ID value. IDs are issued by AID; read them from `add-entry`, `add-entries`, `find` or `list-entries`, and use the generated constants in code.
- Never edit `.aid` files as text, and never edit generated files. Change registries only through these commands.
- Run `find` (or `list-entries`) before `add-entry`, and reuse an existing entry instead of adding a duplicate.
- Reuse a `find` result only when `state` is `live`, or `reserved` with `oldAlias` (use the current `alias`). `deleted`, or `reserved` without `oldAlias`, means the name is taken: pick another alias and never use that ID.
- Add several names with one `add-entries` call (one code generation). If it is refused with `AliasesRejected`, read `items`, fix only the rejected aliases and send the whole list again.
- Pass `confirm` only after reading what the unconfirmed delete reports.
- Run a rename or delete whose effect is unclear with `dry-run` set to `true` first. A dry run reports no new IDs; never keep or invent one from it.
- After a command in the open Editor, wait for script compilation before using new constants.
- Fix every `AID001` and `AID002` warning in code you write; run `validate` after changing registries.

## Claude Code skill

Claude Code reads skills only from `.claude/skills/`, so the package ships its skill in the folder `Skills~/aid/` (Unity ignores `~` folders) and you copy it. It tells an agent how to use these commands.

- Source: the folder `Skills~/aid/` of the package. Embedded, that is `Packages/com.lazyredpaw.aid/Skills~/aid/`; installed from git, it is `Library/PackageCache/com.lazyredpaw.aid@<hash>/Skills~/aid/`.
- Target: `.claude/skills/aid/SKILL.md` in your project, or `~/.claude/skills/aid/SKILL.md` for all projects. `SKILL.md` must sit directly in `aid/`, not in `aid/aid/`.
- Copy it again after a package update.
