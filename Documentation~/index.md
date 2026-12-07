# AID documentation

AID gives game entities stable `ulong` IDs paired with generated `const` names (aliases) such as `Items.Sword`. Serialized data (scenes, prefabs, ScriptableObjects, saves, network messages) stores only the ID, so an alias can be renamed at any time without breaking data. In the Inspector you pick an entry by name from a searchable dropdown.

Requires Unity 6000.6 or newer. Generated code and the package itself use C# 9 only.

## How the pieces fit

- A **registry** is a `.aid` text file. It holds categories, entries, their IDs and the history of deleted and renamed names. It is the single source of truth.
- A **category** is a generated class (`Items`). An **entry** is a constant in it (`Items.Sword`). Its name is the **alias**; its number is the **ID**.
- Generated `.g.cs` files are derived output. AID rewrites them after every registry change. Never edit them.
- You change registries through the AID window (`Window/AID`) or through commands (`AidCommands`). You do not edit `.aid` files by hand.

## Pages

| Page | Read it to |
|---|---|
| [Getting started](getting-started.md) | Create a registry, set an output folder, add entries, use them in code and in the Inspector. |
| [Registries and the .aid file](registries.md) | Understand the file, its settings, read-only registries, copies, and what to put in version control. |
| [IDs and aliases](ids-and-aliases.md) | Know the naming rules, what rename and delete do, and what tombstones and reservations are. |
| [The AID window](window.md) | Find every action of the window, Undo and Redo, diagnostics, and the importer inspector. |
| [Fields, the drawer and the picker](fields-and-drawer.md) | Use `Aid<T>`, `Aid`, `AidCategory`, `[Aid]` and `[AidCategoryField]`, and read the value states. |
| [Code generation and settings](code-generation.md) | Set output folders, target assemblies and namespaces, and read the generated code. |
| [Category extensions](extensions.md) | Add entries to a category from another registry or assembly (DLC, packages). |
| [Cleanup of old names](cleanup.md) | Remove obsolete aliases and classes, and reuse a reserved name. |
| [Runtime metadata](runtime-metadata.md) | Look up aliases, categories and entries in game code with `AidMetadata`. |
| [Builds, asset bundles and Addressables](builds-and-bundles.md) | Ship registries in a player and in bundles, and know what the pre-build check does. |
| [Commands](commands.md) | Change registries from code or batch mode, with JSON results, `dry-run`, `add-entries`, `find` and `validate`. |
| [The analyzer](analyzer.md) | Understand the warnings AID001 and AID002 and rebuild the analyzer. |
| [The Claude Code skill](claude-skill.md) | Teach a coding agent to use the commands. |
| [Limits and known issues](limits.md) | Check what AID does not do, what is not verified, and accepted limits. |

## Terms

- **Registry**: a `.aid` file.
- **Category**: a generated abstract class that groups entries; identified by its own immutable ID.
- **Entry**: one ID with one live alias.
- **Alias**: the C# name of an entry. It can change. It is never stored in serialized data.
- **Extension**: a contribution to a category of another registry.
- **Tombstone**: the record of a deleted entry or category. Its ID is never issued again.
- **Reservation**: a name that stays blocked after its constant is gone.
- **Old name**: an `[Obsolete]` alias or class kept after a rename.
