# Category extensions

An extension adds entries to a category that another registry defines, without changing that registry. It is meant for DLC, seasonal updates and packages, including a base category in a read-only package. The extension is a contribution in your registry that refers to the base category by its ID.

## Two forms

The form is decided by the extension's class name and the assembly:

| Form | Class name | Generated | Used as |
|---|---|---|---|
| `partial` part | The base class name (`Items`) | `public abstract partial class Items`, in the same assembly as the base | `Items.Axe` |
| Derived class | Any other name (`Dlc1Items`) | `public abstract partial class Dlc1Items : global::Game.Items` | `Dlc1Items.Axe`, and the inherited `Dlc1Items.Sword` |

A `partial` class cannot span assemblies, so a registry in another assembly always uses a derived class. The extension's assembly must reference the base category's assembly directly (assembly definition references are not transitive). A base category in `Assembly-CSharp` cannot be extended by a derived class in an `.asmdef` assembly, because an assembly definition cannot reference the predefined assembly.

An extension always uses the base category's namespace. There is no namespace field. A registry has at most one contribution per category.

Fields and signatures use the base category (`Aid<Items>`); the Inspector lists the entries of the base and of all extensions. Constants of the extension are available through its own class. `using static Dlc1Items` does not import the constants inherited from `Items`.

## Adding an extension

In the AID window:

1. Select the registry that should contain the extension (it must be writable).
2. Click "Add extension…" in the toolbar, or use the registry context menu, or the "Extend in" submenu on a category node (it lists every writable registry other than the category's own).
3. Choose the base category in the "Base category" picker (live base categories of other registries, read-only ones included), then edit the class name.

The default name is the base class name when the registry targets the base's assembly or has code generation off (a `partial` part). Otherwise it is the registry file name followed by the base class name (`Dlc1.aid` and `Items` give `Dlc1Items`). A line under the field states the form and the assemblies ("Partial part of Game.Items in Game.Data", "Derived class Game.Dlc1Items : Game.Items in Game.Dlc1"). The new extension has no entries; add them as for any category.

An extension is refused when:

- no registry defines the base category (a deleted category is not a base);
- the registry defines the category itself, or already contributes to it (live or deleted; clean up a deleted contribution first);
- the assembly rules fail (see [Code generation](code-generation.md)).

## Renaming and changing the form

- A derived extension is renamed like a category: references are rewritten and the old class stays as an obsolete class that derives from the new one.
- Renaming a `partial` extension to another name makes it a derived class, and naming a derived extension after the base class makes it a `partial` part. That is a form change and always asks for confirmation, because one typed name changes how every reference reads.
  - Derived to `partial` (`Dlc1Items.Axe` becomes `Items.Axe`): references are rewritten, and the old class stays as an obsolete class.
  - `partial` to derived (`Items.Axe` becomes `Dlc1Items.Axe`): references are rewritten, but there is no obsolete fallback. Missed references, bare names under `using static Items` and code in other projects or in immutable packages stop compiling.
- Undo reverses the change but does not rename hand-written `partial` parts back; see [Limits](limits.md).
- Moving a registry to another assembly never changes the form. It can only make a `partial` extension invalid; a form change then fixes it.

When a base category changes its namespace, its extensions in writable registries move with it. It is refused while an extension is in a read-only registry.

## Deleting an extension

"Delete extension" tombstones its entries, keeps their IDs reserved, and, with generated code, keeps the contribution as `[Obsolete("Dlc1Items was deleted", true)]` until cleanup. Without generated code the contribution is removed at once. Deleted extensions do not block deleting the base category, but they block deleting the registry until they are cleaned up.

## Conflicts between a base and an extension

The same alias in the base and in an extension is allowed with a warning; each constant stays reachable through its own class. The drawer shows such entries as `Items.Fire` and `Dlc1Items.Fire`. In a derived extension the generator writes `new` on a constant that hides a base constant. Two constants with the same alias in one generated class (including `partial` parts in one assembly) are an error. Giving an entry of a derived extension an alias that equals an old name of its base class is refused; the base may still rename or delete an entry whose alias a derived entry shares. See [IDs and aliases](ids-and-aliases.md).

## Data-only extensions

A registry with code generation off can extend a category as data: the entries exist in the registry and ship with its data, and game code treats unknown IDs of a known category as valid. With code generation off there are no assembly rules; the form only decides the contributing class that runtime data reports (`Items.Axe` or `Dlc1Items.Axe` in `ToString()`).
