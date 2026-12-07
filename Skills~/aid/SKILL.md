---
name: aid
description: Use in a Unity project with the package com.lazyredpaw.aid to create, rename, delete, find and validate AID IDs and aliases (Items.Sword) in .aid registries through the AID commands; never edit .aid or generated files by hand.
---

# AID commands

AID gives game entities stable `ulong` IDs paired with generated `const` aliases such as `Items.Sword`. IDs live in `.aid` registry files; generated code is derived output. Agents change registries only through `LazyRedpaw.AID.Editor.AidCommands`, which returns one JSON object per call. Extensions and registry settings are changed in the AID window (`Window/AID`); ask the user for those.

## When to use

- A new item, enemy or quest needs an ID.
- Code needs the ID of an existing entry.
- An alias or category is renamed or deleted.
- Registries were changed and must be checked.

## How to call

In the open Editor (any tool that runs Editor code), `Run` returns the JSON; read `ok` and `code`:

```csharp
string json = AidCommands.Run("add-entry", new Dictionary<string, string>
{
	{ "path", "Assets/Data/Game.aid" }, { "class", "Items" }, { "alias", "Shield" }
});
```

Batch mode (close the Editor first). Every Unity switch goes before `-aid`; everything after it belongs to the command, and every argument takes a value:

```
Unity -batchmode -projectPath <project> -logFile <file> -executeMethod LazyRedpaw.AID.Editor.AidCommands.RunFromCommandLine -aid add-entry -path Assets/Data/Game.aid -class Items -alias Shield
```

Batch mode writes one line `AID_RESULT <json>` to the log (`-logFile -` prints it to stdout) and exits with the exit code. In PowerShell quote a comma list: `-aliases 'Bow,Arrow'`. Windows PowerShell 5.1 drops empty arguments, so `-namespace ""` of `create-registry` cannot be passed from it; use `cmd`, PowerShell 7.3 or later, or `AidCommands.Run`.

## Workflow

1. `find` (or `list-entries`) the name first and reuse a live entry instead of adding a duplicate.
2. Add with `add-entry`, or with one `add-entries` call for several names.
3. Run a rename, a delete or any change whose effect is unclear with `dry-run` set to `true` first.
4. In the open Editor, wait for script compilation, then use the generated constants in code.
5. Run `validate` after changing registries.

## Commands

- `create-registry`: create a `.aid` registry. Arguments: `path`, `namespace`.
- `add-category`: add a category class. Arguments: `path`, `class`, optional `namespace`.
- `rename-category`: rename a category class; qualified references in `.cs` files are rewritten. Arguments: `path`, `class`, `new-class`.
- `delete-category`: delete a category. Arguments: `path`, `class`, `confirm` (`true`).
- `add-entry`: add one alias to a category and return its ID. Arguments: `path`, `class`, `alias`.
- `add-entries`: add 1 to 100 comma-separated aliases in one change with one code generation; all or nothing. Arguments: `path`, `class`, `aliases`.
- `rename-entry`: rename an alias; references are rewritten and, while the category has generated code, the old name is kept as `[Obsolete]`. Arguments: `path`, `class`, `alias`, `new-alias`.
- `delete-entry`: delete an alias; deleted IDs stay reserved forever. Arguments: `path`, `class`, `alias`, `confirm` (`true`).
- `regenerate`: rewrite the generated code from the registries. No arguments.
- `list-registries`: list the registries. No arguments.
- `list-categories`: list categories. Arguments: optional `path`.
- `list-entries`: list the entries of a category. Arguments: `class`, optional `path`.
- `find`: look up `Class.Alias`; the result has a `state` of `live`, `reserved` or `deleted`. Arguments: `name`, optional `path`.
- `validate`: report parse, registry and generation problems; writes no registry, generated or `.cs` files. Arguments: optional `path`.

`class` is a class name (`Items`) or a namespace-qualified one (`Game.Items`). `dry-run` (`true` or `false`) is accepted by the commands that change files: `create-registry`, `add-category`, `rename-category`, `delete-category`, `add-entry`, `add-entries`, `rename-entry`, `delete-entry` and `regenerate`. The read commands reject it with exit code `2`.

## Rules

- Never write an ID value. Read IDs from `add-entry`, `add-entries`, `find` or `list-entries` and use the generated constants in code.
- Never edit `.aid` files as text and never edit generated files.
- Reuse a `find` result only when `state` is `live`, or `reserved` with `oldAlias` (use the current `alias`). `deleted`, or `reserved` without `oldAlias`, means the name is taken: pick another alias and never use that ID.
- Prefer one `add-entries` call for several aliases. If it is refused with `AliasesRejected`, read `items`, fix only the rejected aliases and send the whole list again.
- A dry run reports no new IDs; never keep or invent one from it.
- Delete only with `confirm` set to `true`, after reading what the unconfirmed call or a dry run reports.
- `AmbiguousName` lists the matches in `matches`: repeat the call with a qualified class name or a `path`. If `find` stays ambiguous, treat the name as taken.
- `validate` does not report analyzer warnings. `AID001` and `AID002` are compiler warnings of the package analyzer and appear in the Console: fix every one in code you write.

## Exit codes (batch mode)

- `0`: success.
- `1`: refused (invalid or duplicate name, rejected aliases, not found, ambiguous name, missing `confirm`); for `validate`, errors found. Nothing changed.
- `2`: wrong arguments or unknown command. Nothing changed.
- `3`: unexpected exception.
