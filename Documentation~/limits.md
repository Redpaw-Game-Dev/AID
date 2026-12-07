# Limits and known issues

## Requirements and verification

- Minimum Unity version: 6000.6. Development and tests ran on 6000.6.5f1. Older versions are not supported.
- Language: C# 9, Unity's default. The package and the generated code use no later features (for example no file-scoped namespaces), and no records or `init` accessors, which need a type Unity does not provide. Your game code can stay on Unity's default language version.
- IL2CPP was verified with a Development IL2CPP player on Windows with Managed Stripping Level High, on Unity 6000.6: the bootstrap survives stripping (the runtime assembly is marked `[AlwaysLinkAssembly]`), registries are registered before the first scene, `[AidCategoryID]` stays readable and `AidCategory.Of<T>()` works. A Release (non-development) IL2CPP player was not built. Test your Release IL2CPP player: check that `ToString()` of an entry gives `Items.Sword` and that `AidCategory.Of<T>()` works in the first `Awake`.
- AssetBundles (loading, `Unload(true)`, `Unload(false)`) and Addressables (loading, releasing the last handle) were tested in Play Mode and in a Development Mono player, with one registry per bundle. The Play Mode test of Addressables used the "Use Existing Build" play mode script.
- Player builds were tested with Mono, as Development and Release (non-development) builds, and with IL2CPP as a Development build only. Bundles and Addressables were tested in a Development Mono build only.
- "Delete registry…" was not tested on an Editor without a system trash (Linux).
- Code that writes several related `.aid` files and imports them one at a time can make AID briefly see a mixed state of old and new files. AID then logs false errors and may regenerate code transiently. Import them in one batch: call `AssetDatabase.ImportAsset` for each file between `AssetDatabase.StartAssetEditing` and `StopAssetEditing`, or use one `AssetDatabase.Refresh`. AID operations, Undo and Redo, and version control updates picked up by one refresh are not affected.
- The Editor API is main-thread. Only `AidMetadata` reads are safe from any thread.

## What AID does not do

- It does not map IDs to Unity assets. It identifies anything; mapping is game code.
- There are no virtual members on category classes. IDs are keys into definitions or handlers, not `switch` branches.
- There is no public read-only registry API and no extension points for alias rules, generated-code customization or drawer presentation. Embed the package and change it if you need more.
- There is no Play Mode build simulation: in the Editor the metadata holds every registry of the project, so a DLC registry that was not shipped in its bundle is not caught in Play Mode.
- Cleanup does not strip names from tombstones. A deleted entry keeps its last alias for display.

## Type safety

- Constants are `const ulong` and convert implicitly. `Aid<Items> x = Elements.Fire;` compiles. Use the drawer warning, `Aid.TryAs` and the analyzer ([AID001](analyzer.md)).
- Wrappers of two categories do not compare directly: `Aid<Items> == Aid<Elements>` fails with CS0019. Converted to `Aid`, or through `.Value`, they compare raw values whatever the categories, and `Aid<T>.Equals` with any other wrapper type is always false. The analyzer reports none of these ([Fields](fields-and-drawer.md)).
- Overloads on different `Aid<T>` types are ambiguous when called with a constant (CS0121).
- A `switch` on a wrapper must use `.Value`.
- `using static Dlc1Items` does not import constants inherited from `Items`.

## Aliases

- Never persist aliases. Runtime string lookups resolve obsolete aliases until cleanup removes them; this softens, but does not remove, the rule.
- Bare-alias lookup without a category is not provided; use the qualified form `Items.Sword`.
- Runtime string lookups do not resolve old class names that a category rename leaves: `TryGetID("Weapons.Sword", ...)` is false after `Weapons` became `Items`. Only the live class and the contributing classes resolve. The `find` command does not look up old class names either.

## Rename and delete

- The code rewrite handles `.cs` files only: not strings, comments, `cref`, bare names under `using static`, uses of a using alias, code in other projects, other branches or immutable packages. Missed references compile with CS0618 (a warning) while the old name exists. A `.cs` file that is neither valid UTF-8 nor UTF-16 with a byte order mark is not rewritten; the status line counts it and the Console names it (see [IDs and aliases](ids-and-aliases.md)).
- The rewrite does not model members and nested types. A new name that a member or nested type shadows is written anyway and fails to compile; so does a relative qualified form hidden by a member inherited from a base class in a compiled assembly or from a `using static` inside a namespace block.
- Code inside inactive `#if` branches is read like active code. Text there that is not valid C# (for example an apostrophe in prose) can confuse the structure of the rest of the file.
- Undo of a rename restores code byte for byte only when every rewritten reference keeps its form. Where a reference had to fall back to a qualified name, it comes back qualified (`Game.Items`). Undo does not rename hand-written `partial` parts of an extension back after a form change; bare uses of the extension's constants there are qualified so the code compiles, but not restored byte for byte.
- A `partial` extension changed to a derived class has no obsolete fallback: references that were not rewritten stop compiling.
- Cleanup cannot remove a deleted derived extension while a name of one of its deleted entries (its last alias or an old name) equals, ignoring case, a live alias of the same category, in the base class or in another extension. The "Clean up old names" window lists the extension class and its deleted constants under "Will stay": removing them would add a `ReservedAlias` error, reported on the registry that holds the live alias. They are harmless: the class is an `[Obsolete]` error class and its constants keep the IDs of the deleted entries, so no code reaches a wrong ID. While this lasts, a project-wide cleanup also keeps the other old names of the registry that holds the live alias, as stopped by errors; clean that registry up from its own context menu. With a read-only base registry the extension stays until the base package itself renames or deletes that alias.
- A derived extension's live alias that equals an old name of its base class is refused only when an operation gives it. A hand edit or a merge that produces the same state is only a warning, and old code `Dlc1Items.Sord` may then reach the new derived entry.
- An obsolete alias or deleted constant of a derived extension that hides a constant of its base class is not offered by cleanup while the base keeps that constant.
- A read-only derived registry is never regenerated, so its class does not get the constant that keeps an old name of a deleted entry on that entry's ID. AID refuses to give the base such a name, but when the base gets it another way (an updated base package or a hand edit), it is only a warning, and old code `Dlc1Items.Sword` then silently reaches the new base entry `Items.Sword`.
- Hand-written `partial class Items` declarations merge into the obsolete class after a category deletion and keep compiling, except members that use `CategoryID`. Cleanup keeps the class while they exist.
- A base category in `Assembly-CSharp` cannot be extended by a derived class in an `.asmdef` assembly.
- A hand-written `partial` declaration of a category class moves with a namespace change only when it is the only type in its namespace block.

## AID Undo

- AID Undo is separate from Unity's Undo and does not appear in the Undo History. It survives domain reloads but not an Editor restart.
- It does not cover generated files that you delete as orphans.
- Commands add no steps, and a command can make an earlier window step refuse.

## Cleanup

Cleanup cannot see code on other branches, in other projects, in package consumers, or in precompiled assemblies. Its confirmation window names this risk. Reusing a reserved name has the same blind spot.

Redo of a cleanup does not search for references again. Code that started to use a removed name after the cleanup fails to compile after Redo.

## Registries and merging

- Merge conflicts in `.aid` files are real when two branches change the same entry, the same category header or the same tombstone. A text merge that looks clean can still be invalid (the same alias added on both sides with different IDs); AID reports it and stops generation until you fix it.
- Add `*.aid text eol=lf` to `.gitattributes`.
- A registry in a package installed from a registry, Git or a tarball is read-only. If you turn a local package into one of these, the registry becomes read-only at once.
- Registries are discovered through the Asset Database. A registry that fails to parse has unknown IDs until its errors are fixed; deleting its file leaves orphaned generated files.
- "Create > AID > Registry" with no selected folder creates the registry in `Assets/`.

## Builds, bundles and Addressables

- AssetBundle and Addressables builds do not run the pre-build check. Run `validate`.
- A bundle registry is never loaded as a dependency of other assets; load it explicitly.
- `AssetBundle.Unload(false)` keeps the registry registered until the object is destroyed. Use `Unload(true)` or release the Addressables handles.
- Exiting Play Mode unregisters every bundle registry that registered itself through `OnEnable`. An object that your code keeps alive across Play Mode sessions is not registered again; load the bundle again to get a new copy.
- After a script recompile in Play Mode, bundle registries that register again log their version warnings and conflict errors again, once per reload.
- The drawer reads the project's registries, not runtime metadata. A registry loaded from a bundle does not make its IDs known to the drawer.
- Releasing a bundle does not remove IDs from data. IDs that no registry knows show as `Unknown`.

## The window and the drawer

- Right after a domain reload a field can briefly show `Unknown` until the first refresh.
- An open picker closes on a domain reload, so any registry change that regenerates code closes it.
- IMGUI fields do not request a repaint when registries change; the text updates on the next repaint.
- A disabled (invalid) field has no "Show in AID window" item in UI Toolkit, and the item is also missing for fields inside `[SerializeReference]` values and for array headers.
- Context menu items cannot show a tooltip with the reason they are disabled; the toolbar tooltips and the status line do.
- Column widths of the entry table are not persisted.

## Analyzer

The analyzer checks the cases listed in [The analyzer](analyzer.md). It warns; it does not fix. Its rebuilt DLL equals the shipped one only with the pinned .NET SDK.

## Commands and batch mode

- Unity arguments must come before `-aid`; every AID argument takes a value.
- Windows PowerShell 5.1 drops empty native arguments (`-namespace ""`).
- Batch mode needs the Editor closed.
- `find` does not look up old class names.
- Creating, renaming and deleting extensions, registry settings, cleanup and New identity are not commands.
