# Fields, the drawer and the picker

All types are in the namespace `LazyRedpaw.AID` (assembly `LazyRedpaw.AID`).

## Field types

| Type | Holds | The picker offers |
|---|---|---|
| `Aid<TCategory>` | An entry of one category (and of its extensions) | Bare aliases of that category |
| `Aid` | Any entry and any category | `None`, a `Categories` group, then one group per category with its entries (`Items/Sword`) |
| `AidCategory` | A category ID only | The categories of all registries |
| `ulong` with `[Aid]` | Same as `Aid` | Same as `Aid` |
| `ulong` with `[Aid(typeof(Items))]` | Same as `Aid<Items>` | Same as `Aid<Items>` |
| `ulong` with `[AidCategoryField]` | Same as `AidCategory` | Same as `AidCategory` |

`TCategory` is the generated category class (`Items`). Always declare fields with the base category: `Aid<Items>`, not `Aid<Dlc1Items>`. The drawer then lists the entries of the base class and of every extension known in the project.

All three wrappers are `[Serializable]` structs with one serialized `ulong` field named `_value`, so a field can change between `Aid`, `Aid<T>` and `AidCategory` without losing data. Changing between a raw `ulong` and a wrapper loses the serialized value. Raw `ulong` fields with the attributes stay supported.

`[Aid]`, `[Aid(typeof(T))]` and `[AidCategoryField]` are read only by the drawer; they change nothing at runtime. They work on arrays and lists too.

```csharp
[SerializeField] private Aid<Items> _reward;
[SerializeField] private Aid _anything;
[SerializeField] private AidCategory _kind;
[SerializeField, Aid(typeof(Items))] private ulong _rawReward;
[SerializeField, AidCategoryField] private ulong _rawKind;
[SerializeField] private List<Aid<Items>> _loot;
```

An attribute on a field that is not `ulong`, `[Aid(null)]`, or a `TCategory` without `[AidCategoryID]` is an invalid configuration. The control is disabled, shows `Invalid field` with an error icon, and the tooltip explains the problem. The value is never changed.

### Conversions

- `Aid<T>` to `Aid` and `AidCategory` to `Aid`: implicit.
- `Aid` to `Aid<T>` or `AidCategory`: explicit and unchecked.
- `ulong` to any wrapper: implicit and unchecked. Any wrapper to `ulong`: through `.Value`.
- `default`, `0` and `Aid.None` / `AidCategory.None` mean None. `IsNone` tests it.
- Equality compares the value: `_reward == Items.Bow` works through the implicit conversion.
- Two typed wrappers of different categories do not compare: `Aid<Items> == Aid<Elements>` fails with CS0019. Converted to `Aid` (`(Aid)_reward == fire`), or through `.Value`, they compare the raw values, whatever the categories. `Aid<T>.Equals` with any other wrapper type (`Aid<Elements>`, `Aid`, `AidCategory`) compiles, takes the `object` overload and is always false; use `==`. The analyzer reports none of these: AID001 checks constants and number literals only.

For a checked conversion use `Aid.TryAs<TCategory>(out Aid<TCategory>)` (true for an entry of that category, extensions included, and for None) and `Aid.TryAsCategory(out AidCategory)` (true for a registered category and for None).

`AidCategory.Of<Items>()` returns the category of a class. It resolves derived extensions and obsolete rename classes to the base category, and returns None for a type without `[AidCategoryID]`.

### Type safety has limits

The wrappers protect method signatures, fields and the Inspector. They do not protect constants: constants are `const ulong` and convert implicitly, so `Aid<Items> x = Elements.Fire;` compiles. The drawer warns about it ("wrong category"), `TryAs` rejects it at runtime, and the analyzer warns at compile time (AID001, see [The analyzer](analyzer.md)).

Constants stay `const ulong` on purpose, so they work in `switch`, attribute arguments and default parameter values. Two consequences:

- A constant pattern ignores user-defined conversions, so switch on `.Value`: `switch (item.Value) { case Items.Sword: ... }`.
- Overloads `Give(Aid<Items>)` and `Give(Aid<Currencies>)` are ambiguous when called with a constant (CS0121), because `ulong` converts to both. Cast the argument or use different method names.

`Aid<Items>` and `Aid<Dlc1Items>` are different types; use the base category in signatures. `using static Dlc1Items` does not import constants inherited from `Items` (a C# rule).

### Category attribute

`[AidCategoryID(CategoryID)]` is put on generated category classes by AID. Do not write it by hand. It is inherited, so extensions and obsolete classes resolve to their base category.

## The drawer

One drawer serves all of the types above, in the standard (UI Toolkit) Inspector and in IMGUI custom editors. It supports prefab overrides, multi-object editing (mixed values show a dash) and Unity Undo. It never writes on its own: opening an Inspector, changing registries or deleting a registry never marks a scene or prefab as changed. It only warns; a person fixes the value.

The drawer reads the registries of the project (not runtime metadata), so a registry loaded from a bundle in Play Mode does not make its IDs known to it.

### Value states

| State | Text | Cause |
|---|---|---|
| None | `None` | The value is `0`. |
| Entry | `Sword` (entry field), `Items/Sword` (`Aid` field) | An entry the field accepts. |
| Category | `Items` | A category ID in a category or `Aid` field. |
| Wrong category | `Elements/Fire (wrong category)` | An entry of another category in an entry field. |
| Not an entry | `Category Items (not an entry)` | A category ID in an entry field. |
| Not a category | `Items/Sword (not a category)` | An entry ID in a category field. |
| Deleted | `Deleted: Items/Sord`, `Deleted: Spells`, `Deleted (<ID>)` | A tombstone. |
| Unknown | `Unknown (<ID>)` | No parsed registry in the project knows the ID. |

Every state except None, Entry and Category shows a warning icon, not only a colour. The tooltip always shows the decimal ID and the cause. Right after a domain reload a field may briefly show `Unknown` until the first refresh.

A temporarily missing registry (a DLC not yet imported, a file that fails to parse) must not destroy data, so the stored value stays as it is.

If live entries of one category share an alias (an allowed warning between a base and an extension), the labels carry the contributing class (`Items.Fire`, `Dlc1Items.Fire`). If class names repeat across namespaces, category labels are namespace-qualified.

## The picker

Clicking a field opens a dropdown under it with a search field (focused at once) and a virtualized list. Group headers cannot be picked.

- Search is a case-insensitive substring match on the label and the group; a query of digits equal to an ID matches that ID. An entry also matches by its category name.
- Up and Down move over pickable rows, Enter picks, Escape closes without a change, a click picks. Typing always goes to the search field.
- The current value is selected and scrolled into view; for Deleted or Unknown values nothing is selected and Enter writes nothing.
- A second click on the same field closes the picker.
- Obsolete aliases, deleted entries and deleted categories are never offered. Entries of read-only registries and of registries without code generation are offered like any other.
- A field whose category is unknown or deleted offers only None and says why. Empty states say what is missing.
- The picker closes without a change when it loses focus and before a domain reload. A registry change that regenerates code (an operation, Undo, Redo, an `.aid` file changed outside AID) recompiles scripts and so closes an open picker; open it again. A change without code generation updates the open list instead.

A pick is written once, to every selected object, through Unity Undo.
