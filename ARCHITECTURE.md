# Project architecture

Open the project in Unity 6000.3.11f1 and press Play in SampleScene.
Unity calls `Project.Core.GameBootstrap.Initialize` before the first scene loads.
Look for `GameBootstrap initialized.` once per Play session. The hook requires
no scene object and runs from any starting scene.

## Asset layout

Keep new project work in `Assets/_Project/`. Keep vendor assets outside that
folder and manage package dependencies through Unity Package Manager.

- `Art/` holds Materials, Models, Textures, Animations and Sprites.
- `Audio/` holds Music and SFX.
- `Prefabs/` holds reusable objects and `Scenes/` holds project scenes.
- `ScriptableObjects/` holds data assets. Put their C# types under `Scripts/`.
- `Settings/` holds project-specific configuration assets.
- `Scripts/` groups code by assembly, then by feature.

## Assemblies

Each folder under `Scripts/` has a matching assembly name and root namespace.

| Folder | Assembly | Project references | Purpose |
| --- | --- | --- | --- |
| Core | Project.Core | None | Startup and shared runtime code |
| Gameplay | Project.Gameplay | Project.Core | Game rules and behaviours |
| UI | Project.UI | Project.Core, Project.Gameplay | Player-facing views |
| Editor | Project.Editor | None | Tools compiled only in the Editor |

Keep dependencies one-way. Add a reference to the consuming assembly when
a feature uses another assembly, including packages such as Unity.InputSystem.
Runtime assemblies must never reference Project.Editor.

## Adding a feature

1. Pick the owning assembly and create a PascalCase feature folder.
   For example, `Scripts/Gameplay/Racing/Checkpoint.cs` defines
   `Checkpoint` in `Project.Gameplay.Racing`.
2. Match file and type names. Use PascalCase for public members and camelCase
   for private fields and parameters. Put presentation code in the matching
   UI feature folder.
3. Create assets in Unity and commit them with their Unity-generated `.meta`
   files. Hidden `.gitkeep` files preserve empty folders in Git.

## Merging assets

Keep Asset Serialization set to Force Text. The repository selects the
`unityyamlmerge` Git driver for common Unity YAML files. To enable Smart
Merge on this Windows checkout, run this once from the root in PowerShell
if Unity is installed in the default Hub location.

```powershell
git config --local merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
```
