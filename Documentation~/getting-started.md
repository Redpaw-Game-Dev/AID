# Getting started

This page takes you from an empty project to a field in the Inspector that holds an AID entry.

## 1. Install the package

Add `com.lazyredpaw.aid` to the project with the Package Manager (a Git URL, a tarball or a local folder). AID requires Unity 6000.6 or newer.

Registries inside a package installed from a package registry, a Git URL or a tarball are read-only. Registries in your own `Assets/`, in embedded packages and in local (`file:`) packages are editable.

## 2. Choose the assembly that gets the generated code

AID generates the constants into the assembly that owns the folder of the `.aid` file. That assembly:

- must reference `LazyRedpaw.AID` (add it to the `.asmdef` references; the predefined assemblies such as `Assembly-CSharp` already see it);
- must not be Editor-only, because game code has to see the constants.

If the folder belongs to no assembly (a package folder without an `.asmdef`), add an `.asmdef` there or choose another assembly in the registry settings.

## 3. Create a registry

1. Select a folder in the Project window.
2. Choose `Assets > Create > AID > Registry` and type a name. The file is `<name>.aid`.

The registry namespace is taken from the target assembly's root namespace: the `rootNamespace` of its `.asmdef`, or, for `Assembly-CSharp` and other predefined assemblies, the Root namespace in `Project Settings > Editor`. If that is empty, the namespace stays empty, and the first category you add needs an explicit namespace. Without a selected folder the registry is created in `Assets/`.

Code generation and "Include in build" are on for a new registry.

## 4. Set the output folder

There is no default output folder. Open `Edit > Project Settings > AID`, find the target assembly and choose a folder for it with Browse. Until then AID generates nothing and reports a diagnostic that names this page.

- For an assembly with an `.asmdef`, the folder is stored in a small file next to it (`Game.Data.asmdef` gets `Game.Data.aidgen`), so it travels with the assembly and with packages.
- For predefined assemblies (`Assembly-CSharp` and similar), it is stored in `ProjectSettings/LazyRedpaw.AID.json`, and the folder must be under `Assets/`.

The folder must belong to the target assembly: a nested `.asmdef` or an `Editor` folder would make it belong to another one.

## 5. Add a category and entries

1. Open `Window/AID` and select the registry in the tree.
2. Click "Add category", type the class name (`Items`), enter a namespace if the field is empty (for example `Game`, as in the code below) and press Enter. An empty namespace is refused with "Enter a namespace."
3. Select the category and click "Add entry", type an alias (`Sword`) and press Enter.

The name field checks the rules while you type. After Enter, AID writes the registry, regenerates code in one batch and Unity recompiles once. The generated file is `<Registry>.<Class>.g.cs` in the output folder, for example `Game.Items.g.cs`. Wait for the compilation to finish before you use the new constants.

## 6. Use the constants in code

```csharp
using LazyRedpaw.AID;

namespace Game
{
	public sealed class Chest : UnityEngine.MonoBehaviour
	{
		[UnityEngine.SerializeField] private Aid<Items> _reward = Items.Sword;

		public bool HoldsBow
		{
			get { return _reward == Items.Bow; }
		}
	}
}
```

`Aid<Items>` serializes as a single `ulong`. The Inspector shows a dropdown with the entries of `Items`.

## 7. Next steps

- Commit the `.aid` file, the generated `.g.cs` files, the `.aidgen` file or `ProjectSettings/LazyRedpaw.AID.json`, and the build list asset (see [Registries](registries.md)).
- Add `*.aid text eol=lf` to `.gitattributes`.
- Read [IDs and aliases](ids-and-aliases.md) before renaming or deleting entries.
- Read [Builds, asset bundles and Addressables](builds-and-bundles.md) before shipping.
