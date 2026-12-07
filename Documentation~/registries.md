# Registries and the .aid file

A registry is a text file with the extension `.aid`, imported by a `ScriptedImporter`. It is the single source of truth for IDs and aliases. A project can hold any number of registries. IDs are unique across all of them.

Never edit a `.aid` file by hand. Use the AID window or the commands; both keep the file valid and regenerate code. The importer inspector of a `.aid` file (select it in the Project window) shows its data GUID, settings, counts and diagnostics, and has "Open in AID window".

## The file

The file is JSON in a fixed layout: UTF-8 without BOM, tabs, LF line endings, one entry per line, everything sorted by ID. IDs are written as decimal strings, because many JSON tools lose digits above 2^53.

```json
{
	"formatVersion": 1,
	"dataGuid": "6f1c2a9e-4b7d-4e2a-9c3f-0d8e5b1a7c42",
	"settings": {
		"namespace": "Game",
		"targetAssembly": "",
		"generateCode": true,
		"includeInBuild": true
	},
	"categories": [
		{
			"id": "1736592049817364521",
			"class": "Items",
			"namespace": "Game",
			"extension": false,
			"deleted": false,
			"obsoleteClasses": [],
			"entries": [
				{"id": "2290417736410582913", "alias": "Shield", "obsoleteAliases": []},
				{"id": "5523190847712093364", "alias": "Sword", "obsoleteAliases": ["Sord"]}
			]
		}
	],
	"entryTombstones": [],
	"categoryTombstones": [],
	"reservedAliases": [],
	"reservedClassNames": []
}
```

Because every entry is one line and new IDs are random, two branches that add entries usually merge without conflicts.

The importer turns the file into an `AidRegistry` asset that holds only what runtime code needs: live categories and entries. Tombstones, reservations and settings never reach the player.

A file that cannot be parsed (merge conflict markers, a malformed line, a duplicate field, a newer format version) produces diagnostics only. AID then stops code generation for it and for the registries linked to it through categories, deletes nothing, and keeps the previously generated code until the file is fixed.

## Registry settings

Select a registry in the AID window to see and change its settings. Each change is one AID Undo step.

| Setting | Meaning |
|---|---|
| Namespace | The default namespace for new base categories. Existing categories keep theirs. An empty namespace is accepted with a warning, but then adding a category needs an explicit namespace. |
| Target assembly | "Folder assembly (<name>)" generates into the assembly that owns the registry folder. Another entry generates into that assembly instead. The list holds assemblies that reference `LazyRedpaw.AID` and are not Editor-only. A stored assembly that no longer exists shows as `X (not found)`. |
| Code generation | Off for data-only registries: no code is generated and the registry's own generated files are removed. Entries still exist as data. |
| Include in build | Whether the registry's data is in the player (see [Builds](builds-and-bundles.md)). |

A change that would add errors is refused, and the control returns to its old value with the errors next to it. For example, code generation cannot be turned off while other registries extend its categories.

## Read-only registries

Read-only status comes from the file location, not from a flag. Registries in packages installed from a package registry, a Git URL or a tarball are read-only. `Assets/`, embedded packages and local (`file:`) packages are editable. AID never changes a read-only registry or its generated files; such packages ship their generated code. Actions on a read-only registry are disabled, and the tooltip says why.

## Copies and New identity

If you copy a `.aid` file (for example with Ctrl+D), the copy has the same data GUID and the same IDs. AID reports this as the error `DuplicateRegistryGuid` and stops code generation for the group. Fix it with "New identity…": it gives the copy a new GUID and new IDs, and removes the copy's history (obsolete names, tombstones, reservations).

"New identity…" is in the registry's context menu in the AID window, next to the diagnostic, and in the Project window as `Assets > AID > New Identity` (one `.aid` file selected). A dialog first lists what changes and which errors the registry will have afterwards; most often duplicate class names, which you then fix by renaming the categories. Use it on the copy, never on the original: every ID of the registry changes.

Do not use New identity on a registry whose IDs are already stored in data. The player copy and the bundle copies of one registry come from the same `.aid` file and share its data GUID by design; they are not copies in this sense and need no New identity.

## Deleting a registry

"Delete registry…" in the registry context menu shows what will be lost, asks for confirmation, moves the `.aid` file to the system trash (where the OS has one; if the trash is not available, the file is deleted permanently) and deletes its generated files. It is refused while another registry extends one of its categories. The registry's tombstones and reservations are lost with it: data that stored its IDs shows `Unknown`, and the deleted names are no longer protected. AID Undo restores the registry in the same Editor session; after a restart, use version control or the trash.

If you delete a `.aid` file outside AID, its generated files stay as orphans. The diagnostics panel lists them, and "Remove orphaned files…" deletes them after confirmation.

## Version control

- Commit `.aid` files, generated `.g.cs` files, `.aidgen` files, `ProjectSettings/LazyRedpaw.AID.json` and `Assets/Resources/LazyRedpaw.AID/AidBuildRegistries.asset` (the build list).
- Add `*.aid text eol=lf` to `.gitattributes`. With `core.autocrlf=true` Git would check the file out with CRLF. AID reads CRLF, but the file would no longer be byte-identical to what AID writes, and the next write would change every line ending.
- A merge conflict in a `.g.cs` file needs no care: take either side. AID regenerates the file from the merged registry.
- A merge conflict in a `.aid` file is real, and resolving it is the one case where you edit the file as text: resolve it by keeping both lines in ID order when two additions fell in the same gap, then let AID check the result. A clean text merge can still be invalid (the same alias added on two branches with different IDs); the validator reports it and generation stops until you fix it.
- Registries in packages ship with their generated code.

## Safe Mode

In Unity's Safe Mode no project code runs. Exit Safe Mode: the AID Editor assembly does not depend on generated code, so the importer then runs and repairs the generated files.
