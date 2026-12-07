# Cleanup of old names

Renames and deletes leave old names in generated code as a safety net: `[Obsolete]` aliases, obsolete classes and deleted constants. Cleanup removes the ones that nothing in the project uses any more.

## Run it

- `Tools/AID/Clean Up Old Names…` for every writable registry in the project.
- "Clean up old names…" in the context menu of a registry, a category or extension, a category tombstone, or an entry row in the AID window, for that scope.

The command is disabled when the scope has nothing to clean, or when the registry is read-only or fails to parse. Read-only registries are never cleaned: they ship their generated code.

A cancelable progress bar shows while AID reads the files. Cancelling changes nothing.

## What is removed

| Old name | After cleanup |
|---|---|
| Obsolete alias of a live entry | Removed from the entry; the name stays reserved |
| Obsolete class of a live category or derived extension | Removed; the class name stays reserved |
| Obsolete constant of a deleted entry | The constant is removed; the tombstone keeps the alias, still reserved |
| Obsolete class of a deleted category | The class is removed; the class name stays reserved |
| Deleted derived extension | The contribution is removed; its class name stays reserved |
| Deleted `partial` extension | The contribution is removed once no obsolete constant is generated into it |

An obsolete alias or deleted constant of a derived extension is not offered while its base class (or a `partial` part of it) has a constant with the same name: removing it would let old code `Dlc1Items.Sword` silently compile against the inherited `Items.Sword`.

At runtime an obsolete alias leaves the registry data, so `AidMetadata.TryGetID` no longer resolves it.

## The preview

A modal window titled "Clean up old names" is both the preview and the confirmation. It lists:

- **Removable items**, each with a checkbox (checked by default), what it becomes, and string warnings;
- **Items that stay**, with the reason: references (`path(line,column)`, the first three in the row and "Show all N places" for the rest), a group stopped by errors, removal that would add errors (see [Limits](limits.md)), a dependency on another item, or a file AID could not read. A double-click on a reference opens the file at the line.

A deleted constant that its class would remove anyway shows as checked and disabled. Uncheck the class to keep the constant, or to remove it alone.

The button "Remove N old names" is disabled at 0; Enter confirms and Escape cancels. The window says the risk plainly: code on other branches, in other projects and in consumers of your package that still uses these names fails to compile once it gets this registry, and the runtime string lookups listed as warnings stop resolving. AID Undo restores the registry in this project, not code elsewhere.

Applying scans again, removes the checked items that are still removable, and writes everything in one batch as one Undo step, "Clean up old names". Items that gained a reference in the meantime stay and are named in the status line. One Console message lists the removed and the kept items.

AID Undo of a cleanup restores the registry files and regenerates the old names. Redo removes them again without a new reference search, because it restores a state that already existed. Code that started to use one of these names in between fails to compile after Redo. Undo the step, then run cleanup again: its preview shows the new references.

## What counts as a reference

AID searches the text of every `.cs` file in `Assets/` and in every package, immutable packages included (they are only read). Files in assemblies that cannot see the generated class are skipped. Generated files of writable registries are skipped. The search is textual, because constants are inlined at compile time and compiled assemblies hold no references to them.

Principle: an occurrence of the name counts as a reference unless the search can prove it means something else. A false find only keeps a name. Examples:

- `Q.Sord`, where `Q` resolves to a generated class (or a class that may derive from one) through which the item is reachable, counts. `gun.Sord` on a value does not.
- A bare `Sord` counts under a `using static` of such a class, or inside a class that derives from or is a part of one.
- A class name counts at any position: `Weapons.Count`, `nameof(Weapons)`, base lists, and hand-written `partial class Weapons`.
- Comments, `cref` and preprocessor directive lines are ignored. Code in inactive `#if` branches counts as code.
- A string literal containing an obsolete alias as a whole word (compared ignoring case, like the runtime lookup) is a warning in the preview. It does not keep the item.

Not searched: precompiled assemblies, other projects, other branches. A precompiled assembly built against a removed obsolete class keeps a type reference to it and breaks; constants are inlined, so they are safe.

## Reuse of a reserved name

A name that is reserved after cleanup (or after a delete) cannot be given to another entry or category of the same class. Taking it is possible but explicit. In the name editor of add and rename, a name that matches only reservations of other owners shows the state "Reserved" with a message naming the owners. Enter then asks "Reuse reserved name?" with the buttons Reuse and Cancel. The dialog warns that:

- old code on other branches, in other projects and in package consumers that still uses `Items.Sord` now compiles against the new owner without a warning;
- data that stored the old owner's ID keeps showing Deleted;
- AID Undo restores the registry here, not code elsewhere.

The new entry gets a new ID; the old owner's ID is never issued again. The reuse and the add or rename are one Undo step.

Reuse is not possible when the name still has obsolete code (clean it up first), when it is a live name, or when the reservation is in a read-only registry. A reserved name of a derived extension that its class keeps as an obsolete constant, because the base class has the same name (see [IDs and aliases](ids-and-aliases.md)), counts as obsolete code: it can be reused once the base class no longer has that name. A reservation that the validator only warns about (a name reserved in another class of the category) is a warning and is not released. An owner may take its own reserved name back without a warning.
