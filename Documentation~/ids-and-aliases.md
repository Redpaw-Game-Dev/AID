# IDs and aliases

## The two promises

- **An ID never changes.** It is issued once and stays the same through every rename, move and merge. Serialized data may therefore hold it forever.
- **A deleted ID is never issued again.** Data that still holds it shows as deleted instead of silently pointing at a new entry.

Aliases are the opposite: they live in code, where the compiler finds every use, so they can be renamed. **Never persist an alias as a string** in saves, JSON configs, network messages or mods. A rename would break them. Runtime string lookups exist for tools, debug consoles and logs (see [Runtime metadata](runtime-metadata.md)).

## How IDs are issued

An ID is eight random bytes from a cryptographic random number generator. Zero is never issued; it means None. AID draws again if a number is already used by any category, entry or tombstone of any registry in the project. You cannot choose an ID, and nothing should write one by hand. Categories get IDs from the same generator, so a category has its own immutable ID.

## Names

An alias:

- is a valid C# identifier, not a keyword, without `@` and without invisible formatting characters;
- is unique within its category, ignoring case: `Items.Sword` and `Items.sword` cannot both exist, but `Items.Fire` and `Elements.Fire` can;
- is not equal to the name of the class it is generated into;
- is not `CategoryID` (reserved, ignoring case);
- is not a member name of `object` (`Equals`, `GetHashCode`, `ToString`, `GetType`, `ReferenceEquals`, `MemberwiseClone`, `Finalize`).

A category class name follows the identifier rules, may not be `CategoryID`, and is unique within its namespace across all registries, ignoring case.

The name fields in the window check these rules as you type, next to the field. Enter applies the change after a second check against all registries; a refusal appears next to the field and the edit stays open.

When two classes of one category (a base and an extension, or two extensions) use the same alias, that is a warning, not an error: each constant stays reachable through its own class. Inside one generated class it is an error.

## Rename

Rename an entry or a category in the AID window (F2, the toolbar "Rename" button, or the context menu), or with the `rename-entry` and `rename-category` commands. AID then:

1. Rewrites qualified references in `.cs` files under `Assets/`, in embedded packages and in local (`file:`) packages (`Items.Sord` becomes `Items.Sword`). Generated files are regenerated instead. Files in immutable packages are never written.
2. Regenerates the code.
3. Keeps the old name, so anything missed still compiles. An old entry alias stays as `[Obsolete("Use Items.Sword")] public const ulong Sord` with the same ID. An old category class stays as an obsolete class that derives from the new one and re-declares every constant (`Weapons : Items`), so `using static` imports and subclasses in other projects keep working.

Steps 1 to 3 run in one batch, so Unity compiles once. The old name is kept only while the category has generated code; without it nothing can reference the old name.

The status line reports the result (for example "Rewrote 12 references in 5 files."), and one Console message lists every file and line. Hand-written `partial class Items` declarations in the category's assembly are renamed with the category. Renaming a base category also renames its `partial` extensions in writable registries, in the same operation. The rename is refused while a read-only registry extends the category as a `partial` part, because that part could not be renamed with it.

AID Undo reverses both the registry and the rewrite. See [The AID window](window.md) for the limits of Undo.

### What the rewrite does not touch

Missed references compile with the obsolete warning CS0618, which names the new alias. The rewrite leaves alone:

- bare names imported by `using static`, and uses through a using alias (the alias target itself is rewritten);
- string literals (`"Items.Sord"` still resolves at runtime until cleanup removes the old alias, but `"Weapons.Sword"` stops resolving as soon as the class `Weapons` is renamed; see [Runtime metadata](runtime-metadata.md)), comments and `cref`;
- names shadowed by a member or nested type, and code in other projects, other branches and immutable packages;
- a reference that would resolve to another constant after the rename (it is skipped and reported);
- a `.cs` file that is neither valid UTF-8 (with or without a byte order mark) nor UTF-16 with a byte order mark. When it may contain a renamed name, the status line adds "Skipped 1 file; see the Console." (a rename command's `message` ends the same way), and the Console message lists it as `path: skipped file:` with the reason. A damaged file with a UTF-16 byte order mark can be skipped without a report.

Names it cannot classify are reported as skipped places; check them.

### Namespace changes

Renaming a category with a new namespace moves it and rewrites references so they keep their form: a qualified name stays qualified, a simple name stays simple when the new namespace is visible there, otherwise it is qualified. AID never adds `using` directives. Extensions in writable registries move with the base. A hand-written `partial` declaration moves only if it is the only type in its namespace block; otherwise the operation is refused and names the file.

## Delete

Delete an entry, a category or an extension from the window (Delete key, toolbar, context menu) or with the delete commands. There is no confirmation for entries and categories, because AID Undo restores them. A deletion:

- tombstones the ID: it stays reserved forever;
- keeps the last alias in the tombstone for display (`Deleted: Items/Sord` in the drawer);
- with generated code, keeps the constant as `[Obsolete("... was deleted", true)]`, so every use is a compile error with a clear message instead of a confusing "does not exist";
- turns the entry's old names (obsolete aliases from earlier renames) into reservations; their constants are removed at once and old code using them fails to compile.

Deleting a category tombstones all its entries and keeps the class as `[Obsolete("Items was deleted", true)]` until cleanup. It is refused while another registry has a live extension of the category. Hand-written `partial class Items` declarations merge into the obsolete class and keep compiling, except members that use `CategoryID`.

Turn on "Show deleted" in the toolbar to see deleted extensions, categories and entries.

## Reservations

A name stays reserved after its constant is gone (after cleanup, or after a delete or rename in a category without generated code). Another entry of the same class cannot take it: old code on other branches, in other projects or in package consumers could silently start pointing at the new entry. See [Cleanup of old names](cleanup.md) for how to reuse a reserved name deliberately.

Registries that have no generated code for a category (data-only registries) keep tombstone names for display only.

## Rules that can surprise you

- Adding or renaming an entry of a derived extension to a name that is an old name of its base class (obsolete alias, deleted constant or reservation) is refused, because the generated `new const` would silently move old code `Dlc1Items.Sword` from the old base constant to the new entry. A base reservation can be released with reuse (see [Cleanup of old names](cleanup.md)). An entry can still take back one of its own old names.
- A base entry whose alias a live entry of a derived extension also uses can be renamed or deleted, also when the derived registry is read-only. The state is a warning: the derived class keeps its own `new const`, so no code moves.
- When a derived extension deletes an entry whose name (its last alias or an old name) its class would otherwise inherit from the base, the derived class keeps `[Obsolete("Dlc1Items.Sword was deleted", true)] new const Sword` with the deleted entry's ID. Old code `Dlc1Items.Sword` then fails to compile instead of silently reaching `Items.Sword`, also when the base adds that name later in this project. If the derived registry is read-only, its code is not regenerated, so giving that name to a base entry is refused instead, also when it is the base entry's own reserved old name (only its own obsolete alias can be taken back, because that base constant already exists). A name whose kept constant would equal the derived class name is refused too. A reserved old name of a live derived entry that equals an old base name is kept the same way, as `[Obsolete("Use Dlc1Items.Flame")] new const Fire` with that entry's ID.
- A rename of only the case of a category class name is refused while the category has generated code.

See [Limits and known issues](limits.md) for the accepted limits of rename and delete.
