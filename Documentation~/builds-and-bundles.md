# Builds, asset bundles and Addressables

## Registries in a player

Whether a registry is in the player is the registry setting "Include in build" (on by default). AID keeps one list asset for it:

`Assets/Resources/LazyRedpaw.AID/AidBuildRegistries.asset`

- The list references the runtime object of every registry that has "Include in build" on, in any location, read-only packages included. A registry that fails to parse keeps its current membership, so a merge conflict cannot silently drop it from the build.
- AID updates it after every registry refresh. It is created when the first registry is included, rewritten only when its member set changes, and never deleted automatically (an empty list stays). Manual edits are overwritten; change the setting instead.
- Commit it to version control.
- A bootstrap that runs before the first scene loads it with `Resources.Load` and registers its registries, so metadata is ready in the first `Awake`. A missing list is not an error: a project may include no registries.
- This does not depend on Preloaded Assets, on Player Settings overridden by Unity 6 Build Profiles, or on build callbacks.

The runtime assembly is marked `[AlwaysLinkAssembly]`, so the bootstrap survives managed code stripping even if no scene references AID types. This was verified with a Development IL2CPP player on Windows with Managed Stripping Level High, on Unity 6000.6. A Release IL2CPP player was not built (see [Limits](limits.md)).

Registries with "Include in build" off are not in the player: their IDs are unknown to `AidMetadata` there, unless you load them from a bundle.

## The pre-build check

Before every player build AID refreshes its database, syncs the list, and fails the build with a `BuildFailedException` that lists every problem when an included registry:

- failed to parse (it would ship empty), or
- has validator errors (duplicate IDs and alias conflicts break runtime lookups).

The message says to fix the registries or set `includeInBuild` to false in their files (the setting in the AID window does the same). Warnings and code generation errors do not block a build.

The check is only run for player builds. AssetBundle and Addressables builds do not call it, so registries that you ship in bundles are not checked. Run the `validate` command in your build pipeline (see [Commands](commands.md)): it reports `blocksBuild` for each problem and `buildBlocked` for the project, writes nothing, and exits with `1` on errors.

## Registries in AssetBundles and Addressables

A registry shipped in a bundle (DLC, content updates) is an `.aid` asset that you assign to a bundle or an Addressables group like any other asset. Turn "Include in build" off if it should not also be in the player.

Fields store `ulong` values, not references to the registry, so a registry is **not** loaded as a dependency of other assets. Load it explicitly, with the bundle or with the DLC code, for example:

```csharp
AidRegistry[] registries = bundle.LoadAllAssets<AidRegistry>();
```

With Addressables, load the `AidRegistry` asset through its address and keep the handle for as long as the DLC lives. Loading and releasing the handles were tested in Play Mode and in a Development Mono player.

Registration and unregistration:

- A bundle registry registers when the load completes, before your code receives the result.
- It unregisters when the object is destroyed: `AssetBundle.Unload(true)`, or with Addressables when the bundle that holds it is unloaded, that is, after the last handle to any asset of that bundle is released.
- `AssetBundle.Unload(false)` leaves the object alive. `AidMetadata` holds a reference to it, so its entries stay registered after the bundle is gone. Use `Unload(true)` (or release the Addressables handles of the bundle) to remove them.
- Registration is reference-counted per object, and entries of all registered registries are merged by ID, so the registry in the player and a newer copy in a content-update bundle combine: entries added in the newer copy become visible. When one ID carries different data in two objects, the first registered wins and AID logs a message: an error if the two have different data GUIDs, a warning if they share a data GUID (two versions of one registry).

In Play Mode and in development builds, a typed lookup (`Aid<T>.ToString()`, `TryAs<T>`) of an unknown ID of a known category logs a warning, once per ID, that hints at a registry that was not loaded.

### Play Mode

- In Play Mode the Editor registers bundle registries like a player. The registry objects of your project are never registered twice.
- When Play Mode ends, the Editor removes every registration that `OnEnable` made, so a bundle registry that is still alive (for example after `Unload(false)`) is not registered in Edit Mode.
- An object that survives into the next Play Mode session (for example kept in a static field) is not registered again. Load the bundle again: the new copy registers as usual.
- A bundle registry made in this project is a separate object with the same data GUID as the project registry, and merges with it by the same-GUID rules.

### Data-only DLC

A DLC registry without code generation adds entries that the base game knows only as data. Treat unknown IDs of a known category as valid values in game code. The metadata for them comes with the registry in the bundle.

## Checklist for a release

1. Fix every error in the diagnostics panel, or run `validate`.
2. Check "Include in build" for each registry. Commit the build list asset.
3. For DLC: load registries explicitly and unload with `Unload(true)` or by releasing handles.
4. Test a player build: `ToString()` of an entry should read `Items.Sword`, and `TryGetID` should work in the first `Awake`.
