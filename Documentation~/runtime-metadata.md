# Runtime metadata

Game code normally needs only the constants and the wrappers. For tools, debug consoles and logs, `AidMetadata` (namespace `LazyRedpaw.AID`) tells aliases, categories and entries at runtime. It is filled from registry data, not from generated code, so entries from data-only DLC registries work the same way.

Never use aliases to persist data. A rename would break it. Use the ID.

## API

All members are static and read-only.

| Member | Result |
|---|---|
| `TryGetAlias(Aid id, out string alias)` | The live alias of an entry, or the class name of a category. |
| `TryGetCategory(Aid id, out AidCategory category)` | The category of an entry. False for a category ID, None and unknown IDs. |
| `GetEntries(AidCategory category)` | `IReadOnlyList<Aid>` with the entries of the category and of all registered extensions, ordered by ID. Empty for an unknown category. |
| `TryGetID<TCategory>(string alias, out Aid<TCategory> id)` | Looks up an alias in the category of `TCategory`. |
| `TryGetID(string qualifiedName, out Aid id)` | Looks up `Class.Alias` or `Namespace.Class.Alias`. |
| `Registries` | `IReadOnlyList<AidRegistry>` of every registered registry object. |
| `Changed` | An event raised on the main thread after each new snapshot. |

String lookups compare ignoring case. They resolve live aliases and old aliases that cleanup has not removed yet. They return false when the name matches more than one ID in the category (a base and an extension that share an alias), when the category name exists in several namespaces and you did not give the namespace, and when the name is unknown. A null argument throws `ArgumentNullException`.

The qualified form is the one `ToString()` returns, so it parses back: the last segment is the alias, the one before it the class, the rest the namespace. A contributing class resolves only its own entries (`Dlc1Items.Sword` is false when `Sword` belongs to `Items`); the base class resolves every entry of the category.

Old class names are not looked up. After a category rename from `Weapons` to `Items`, `TryGetID("Weapons.Sword", out Aid id)` returns false, although the obsolete class `Weapons` still compiles. Only the live class and the contributing classes resolve: registry data carries the old aliases of entries, not old class names.

## ToString and checked conversions

`ToString()` of `Aid`, `Aid<T>` and `AidCategory` returns `None` for `0`, the class and alias for an entry (`Items.Sword`, `Dlc1Items.Axe`), the class name for a category, and the decimal number when the ID is unknown. Entry strings are precomputed; unknown IDs are formatted on every call.

`Aid.TryAs<TCategory>(out Aid<TCategory>)` and `Aid.TryAsCategory(out AidCategory)` are checked conversions (see [Fields](fields-and-drawer.md)).

## Unknown-ID warning

In the Editor's Play Mode and in development builds, a typed path that knows the expected category (`Aid<T>.ToString()`, `Aid.TryAs<T>`) logs one warning per ID when the category is registered but the ID is not. The message names both causes: a registry that was not loaded (a DLC bundle), or a deleted entry. Edit Mode and release builds stay silent.

## Threading

Registration happens on the main thread and publishes a new immutable snapshot with one reference assignment. Lookups allocate nothing and are safe from any thread, including during asynchronous DLC loading. An `AidMetadata.Changed` handler runs on the main thread.

## Where the data comes from

- **Player builds**: registries that have "Include in build" on. A bootstrap that runs before the first scene loads them from one list asset, so metadata is ready in the first `Awake`. See [Builds](builds-and-bundles.md).
- **Bundles**: registries you load from an AssetBundle or Addressables register when the load completes and unregister when the bundle is unloaded.
- **Editor**: the Editor fills `AidMetadata` with every registry in the project, in Edit Mode as well as Play Mode. It refills after every registry change, after a domain reload and on entering Play Mode. Registry edits in Play Mode are allowed and the Editor refills.

Entries from all registered registries are merged by ID. Copies of the same registry (the same data GUID) combine, for example the one in the player and a newer one in a content-update bundle: entries added in the newer copy become visible. If one ID carries different data in two objects, the first registered wins and AID logs a message: an error when the two have different data GUIDs (two registries claim one ID), a warning when they share a data GUID (two versions of one registry, for example a renamed alias).

`AidMetadata` holds a strong reference to every registered object, so `Resources.UnloadUnusedAssets` does not silently drop DLC entries.

### Recompile in Play Mode

After a script recompile in Play Mode ("Recompile And Continue Playing") the Editor refills the metadata during the domain reload, before `OnEnable` of scene objects, from the registries that are still loaded. A `.aid` file that is new in the same refresh as a script change joins the metadata only with the next refresh, so a typed lookup of its IDs in `OnEnable` right after the reload can log one unknown-ID warning. Editor code that needs the metadata right after a reload should use `[InitializeOnLoadMethod]` or subscribe to `AidMetadata.Changed`; code in `[InitializeOnLoad]` static constructors of other assemblies must not rely on running after AID.

## The AidRegistry object

`AidRegistry` is a `public sealed` `ScriptableObject` without public members. It exists so game code can load a registry from a bundle with `LoadAsset<AidRegistry>`.

Metadata has no tombstones: at runtime a deleted ID and an unknown ID both mean "not found".
