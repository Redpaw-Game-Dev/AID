# The AID window

Open it with `Window/AID`. A second call focuses the same window. The minimum size is 640 by 400.

The window reads the registry database that AID keeps up to date; it never refreshes it itself. After a domain reload it shows "Loading registries…" until the first refresh, and keeps your selection.

## Layout

- **Tree (left)**: registries in path order. A registry node shows the file name, `(read-only)` for registries in immutable packages, and an error or warning icon with a count. Below it are its category contributions: base categories, and extensions with their base (`Dlc1Items (extends Game.Items)`, `Items (extends Game.Items, partial)`). A registry that fails to parse has no children.
- **Details (right)**: the selected registry or category.
- **Diagnostics (bottom)**: all problems from parsing, validation and code generation.
- **Status line**: what the last operation did, and, after a refused Undo, the "Discard step…" button.

### Registry details

Path, data GUID, the reason a registry is read-only, the editable settings (see [Registries](registries.md)), the generated-code target assembly and output folder with "Open Project Settings > AID", reservations, counts and this registry's diagnostics. Buttons: "Select" (selects the file in the Project window), "Open file" and "Regenerate" (the same as `Tools/AID/Regenerate Code`, for all registries).

### Category details

Class, namespace, category ID, kind (base, `partial` extension, derived extension, deleted), links to extensions in other registries, and a table of entries with the columns Alias, ID, Old names and State. Rows are sorted by alias, tombstones after live entries. The search field filters by alias, old name or a full ID. The row context menu has "Copy ID" and "Copy qualified name" (`Items.Sword`).

"Show deleted" in the toolbar adds deleted extensions, category tombstones and deleted entries, each with a "Deleted" icon and text. Old names of a live entry appear in the "Old names" column; reserved names are marked `(reserved)`.

## Actions

| Action | Where |
|---|---|
| Add category | Toolbar, registry context menu |
| Add extension… | Toolbar, registry context menu, "Extend in" on a category node |
| Add entry | Toolbar, category context menu |
| Rename | Toolbar "Rename", F2, context menu (entry, category, derived extension; a `partial` extension changes form, see [Extensions](extensions.md)) |
| Delete | Toolbar "Delete", Delete key (Cmd+Backspace on macOS), context menu: "Delete entry", "Delete category", "Delete extension", "Delete registry…" |
| New identity… | Registry context menu, `DuplicateRegistryGuid` diagnostic |
| Clean up old names… | Registry, category, extension and entry context menus; `Tools/AID/Clean Up Old Names…` for the whole project |
| Settings | Registry details: toggles apply at once; the namespace applies on Enter or when the field loses focus |

F2 and Delete work while the tree or the entry table has focus. Names are edited in a strip at the top of the details pane: Enter applies, Escape cancels, and a refusal stays next to the field. Unavailable actions are disabled; the toolbar tooltip (or the status line) says why.

Add, rename, delete and settings changes need no confirmation, because AID Undo restores them. Dialogs appear only where Undo cannot restore everything: New identity, Delete registry, form change of an extension, reuse of a reserved name, removal of orphaned files, and the preview of cleanup.

## Undo and Redo

AID keeps its own stack. The toolbar buttons are labelled with the step ("Undo Rename entry"). Shortcuts, while the AID window has focus: `Ctrl+Z` Undo, `Ctrl+Y` or `Ctrl+Shift+Z` Redo (`Cmd` on macOS). They are Shortcuts Manager entries `AID/Undo`, `AID/Redo` and `AID/Redo (Shift+Z)` and can be rebound there. They do nothing while a text field of the window has focus.

- AID steps are not in Unity's Undo History, and Ctrl+Z in the scene or Inspector stays Unity's.
- A step stores the text of the `.aid` files before and after. Undo restores them only if the files still hold the text after the step, then regenerates code and reverses the code rewrite of a rename. A file changed since (by hand, by a pull, by a command) makes Undo refuse. The status line then names the step and the file and offers "Discard step…", which removes that record so older steps become reachable. It changes no file and asks first.
- The stack survives domain reloads (every operation recompiles), but not an Editor restart.
- Commands (`AidCommands`) add no steps. A command that changes a file an earlier window step wrote makes that step refuse.
- Undo and Redo are refused for files in read-only locations.
- Undo of a rename restores code byte for byte in the common cases. When a rewritten reference had to fall back to a fully qualified name, it comes back qualified (`Game.Items`), not as written. The code compiles.

## Diagnostics

One list from three sources: `parse` (the `.aid` file), `registry` (validation across all registries) and `generation` (code generation: settings, assemblies, output folders, foreign files, orphans). Columns: severity, source, location (`path(line,column)`), code, message. Errors come first. Toggles for errors and warnings (with counts) and a search field filter the list.

A click selects the related registry, category or entry (for a deleted target it turns "Show deleted" on). A double-click opens the file at the line. Generation results are not stored: after a domain reload they appear after the next refresh.

"Remove orphaned files…" deletes generated files that belong to no registry in the project, after listing every path. The button is disabled while a registry fails to parse, because orphans cannot be determined then. AID Undo does not restore generated files; they come back from version control or by restoring the registry.

## Importer inspector

Select a `.aid` file in the Project window. The inspector shows the data GUID, read-only status, settings, counts and diagnostics of this registry, and "Open in AID window". It has no Apply or Revert, because everything lives in the file.

## Show in AID window

The context menu of every field drawn by the AID drawer has "Show in AID window". It opens the window and selects the entry or category of the stored ID; for a deleted ID it turns "Show deleted" on and selects the tombstone. It is disabled for None, Unknown and mixed values. It only navigates.
