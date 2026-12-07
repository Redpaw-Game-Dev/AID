# Changelog

## [0.1.0] - 2026-12-07

### Added
- Stable `ulong` IDs with generated `const` aliases, stored in `.aid` registry files (JSON, one entry per line, sorted by ID, IDs as decimal strings, registry identity as a GUID in the file) imported by a `ScriptedImporter`. Any number of registries per project, with IDs unique across all of them and issued from a cryptographic random source.
- Registries in read-only packages are never written; copied registries are detected and get a "New identity" action; registries can be created with `Assets/Create/AID/Registry` and deleted with confirmation.
- Field types `Aid`, `Aid<TCategory>` and `AidCategory`, the attributes `[Aid]` and `[AidCategoryField]` for `ulong` fields, and `[AidCategoryID]` on generated category classes.
- The Inspector drawer for UI Toolkit and IMGUI with its own searchable picker, value states (None, Deleted, Unknown, wrong category), prefab overrides, multi-object editing and "Show in AID window".
- Code generation: one `.g.cs` file per category or extension per registry, deterministic, with an ownership header; output folders per target assembly in `.aidgen` files and `ProjectSettings/LazyRedpaw.AID.json`, set on `Edit > Project Settings > AID`; `Tools/AID/Regenerate Code`; diagnostics for assemblies, folders, foreign and orphaned files.
- Category extensions from other registries and assemblies, as `partial` parts or derived classes, with create, rename, form change and delete operations; data-only registries without code generation.
- The AID window (`Window/AID`): registries, categories, extensions and entries, "Show deleted", search, editable registry settings, diagnostics from parsing, validation and generation, orphan removal, an importer inspector, and AID Undo and Redo with shortcuts and "Discard step".
- Rename with automatic rewrite of qualified references in `.cs` files and `[Obsolete]` old names for aliases and classes; deletion with tombstones, reserved names and obsolete constants that fail to compile; `Tools/AID/Clean Up Old Names…` with a reference search and a preview; deliberate reuse of reserved names.
- Runtime metadata (`AidMetadata`: `TryGetAlias`, `TryGetCategory`, `GetEntries`, `TryGetID`, `Registries`, `Changed`) filled from registry data in the Editor and in builds; lock-free reads from any thread; unknown-ID warnings in Play Mode and development builds.
- Build support: a build list asset in `Assets/Resources/LazyRedpaw.AID/`, a bootstrap that registers it before the first scene, and a pre-build check that fails a player build when an included registry fails to parse or has errors.
- Registries in AssetBundles: registered on load, unregistered when destroyed, merged by data GUID with the player's copy; bundle registries are unregistered when Play Mode ends. Addressables use the same registration mechanism: the entries are removed when the bundle is unloaded after the last handle is released.
- `AidCommands`: commands that create registries; add, rename and delete categories and entries; and list, find and validate them, from code in the open Editor (`AidCommands.Run`) or from batch mode (`-executeMethod LazyRedpaw.AID.Editor.AidCommands.RunFromCommandLine -aid <command> ...`), with JSON results and exit codes. Commands show no dialogs and add no AID Undo steps.
- `find` reports a `state` (`live`, `reserved`, `deleted`) with the ID, an `oldAlias` for old names of live entries, and `AmbiguousName` instead of a possibly wrong ID.
- `add-entries` command: adds up to 100 comma-separated aliases to one category as one change with one code generation, all or nothing; a refusal (`AliasesRejected`) lists each rejected alias with its reasons.
- `dry-run` argument for the changing commands: returns what the call would return, with `dryRun: true` and the files it would change, without writing, importing, logging or recording Undo; new IDs are not reported.
- `validate` command: parse, registry and code generation problems of all registries (or one `path`) as JSON with codes, paths, lines and build impact, without changing anything; exits with `1` on errors.
- Roslyn analyzer with the warnings `AID001` (a constant of another category in `Aid<T>`, a category ID used as an entry, an entry used as an `AidCategory`) and `AID002` (a number literal used as an ID); generated files are skipped. Its sources are in `Analyzers~/`, and a Release build there reproduces the shipped DLL byte for byte.
- Claude Code skill file `Skills~/aid/SKILL.md`: when and how an agent uses the AID commands, with the rules for agents; copy it to `.claude/skills/aid/` (see `Documentation~/claude-skill.md`).
- User documentation in `Documentation~/`.
