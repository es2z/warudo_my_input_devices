# CLAUDE.md

Instructions for Claude Code working in this repository.

## What this is

`VmmDevices/` is a set of **Warudo Playground C# scripts**. They reproduce VMagicMirror's floating devices: a translucent keyboard (including Glove80), a touchpad and a gamepad. They drive the character's hand IK: a device pulls the hand to it when used, the hand goes back down after a period with no input, and MediaPipe hand tracking takes priority when a hand is in view.

This is a private repo for one user. The usual request is "set this up on this PC's Warudo". Talk to the user in **Japanese**.

## Setting up on a new machine

1. **Find Warudo.**
   - Default: `C:\Program Files (x86)\Steam\steamapps\common\Warudo`.
   - Otherwise, look through the Steam library folders listed in `C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf`.
2. **Deploy.** Run `pwsh VmmDevices/deploy.ps1` (add `-WarudoDir <path>` if Warudo is somewhere else). The script:
   - refuses forbidden APIs,
   - type-checks with `dotnet build VmmDevices/VmmDevices.csproj` (use `-SkipBuild` if there is no .NET SDK),
   - copies only the changed `*.cs` files to `Warudo_Data/StreamingAssets/Playground/VmmDevices/`,
   - writes `Playground/VmmDevices_Loader.cs`.

   `VmmDevices.csproj` references Warudo's `Warudo_Data/Managed` DLLs (the `WarudoManaged` property). Pass `-p:WarudoManaged=...` when the path differs.
3. **Verify** (with Warudo running) by reading `%USERPROFILE%\AppData\LocalLow\HakuyaLabs\Warudo\Player.log`.
   - Success looks like `Compiled assembly <guid>` followed by `Found asset type Vmm…`.
   - Search for `error CS`, `Exception` and `Error in On` after the last `Compiled assembly` line.
4. **Guide the user through the Warudo UI** (Claude cannot click there). Follow "Warudo 側の設定" in `README.md`:
   - idle animation → standing pose,
   - add **VMM デバイス制御 (Hub)** → 「セットアップ (自動設定)」 → 「デバイスを VMagicMirror の基準位置に並べ直す」,
   - keyboard layout Glove80,
   - gamepad input source Unity Input System.

   If something does not work, have the user add **VMM 動作確認 (Probe)** and send a screenshot of its report.

## The user's environment (as of 2026-12)

- Warudo 0.15.1 (Steam). Character: a VRoid-style VRM0 (normalized bones). MediaPipe tracker with pose and hand tracking.
- Gamepad: DS4 through DS4Windows + HidHide. Warudo sees it as `Xbox Controller (XInputControllerWindows)`, and Unity Input System reads it even while Warudo is unfocused. **No FlameStream FS Input Emitter is needed.**
- Keyboard: **Glove80** (split, key wells, thumb clusters). Before that it was a compact board with no numpad and no nav cluster.
- Touchpad: relative mode, recentring on return.

## Playground constraints and gotchas (learned the hard way)

- Forbidden at runtime: `System.IO`, `System.Reflection`, `System.Runtime.InteropServices`, P/Invoke. Global keyboard/mouse input comes from Warudo's own SharpHook events (`KeystrokePressedEvent`, `MouseMovedEvent`, and so on in `Warudo.Plugins.Core.Events`), which arrive on the main thread.
- Playground cannot load Unity assets (prefabs, materials, textures). Use shaders that already exist in the build (`UniGLTF/UniUnlit`, `VRM/MToon`, `Sprites/Default`, `Standard`) and procedural or embedded meshes.
- Warudo **skips hot-reload unless a file sits directly in `Playground/`**. Sub-folders are compiled but are not counted. That is why the loader file exists.
- Every file write triggers a reload, so deploy only changed files (`deploy.ps1` already does this).
- **The Warudo editor caches enum dropdown options by the enum's full type name**, once per editor session (`getEnumTypes`). If you add members to an existing enum, the user won't see them until the editor is reopened. Either rename the enum type (this happened with `VmmKeyboardLayoutType` / `VmmShaderType`) or tell the user to reopen the editor or restart Warudo. A new enum type is fine.
- Do **not** add assets from inside `OnPreUpdate`/`OnUpdate`, because Warudo is iterating the asset list at that point. Defer with `await UniTask.Yield()`.
- On scene close, the character can be destroyed before the hub. Guard `OnDestroy` code that touches other assets with an `Active` check.
- Hand IK goes through `CharacterAsset.LeftHandIK/RightHandIK` (target = `VmmHandTargetAsset`, weights written every frame). The stock MediaPipe pose blueprint multiplies those weights by `(1 - handTracked)`.
- `MediaPipeTrackerAsset.IsLeft/RightHandTracked` stays true for 0.2 s after the last hand frame, so a one-frame false detection looks like 0.2 s of tracking. Debounce windows must be longer than that. The hub writes its confirm time into the pose blueprint's `SwitchFloatNode.ToTrueTransitionDelay` (a delayed tween is cancelled when the condition flips back). The tracker's own filter is `HandYPosThreshold` (ignore wrists near the top/bottom image edge).
- Blueprints can be edited from code: `Scene.GetGraphs()`, `graph.AddNode<T>()`, `graph.GetInputDataConnections(node)`, `graph.AddDataConnection(...)` (it replaces the input's existing link), `graph.RemoveNode(id)`, then `Context.Service.BroadcastOpenedScene()`. `VmmFaceCorrectionAsset` uses this to insert its node.
- Elbow hints (port of VMM `ElbowMotionModifier`) are written to FBBIK `bendConstraint` in `OnPostUpdate`. That phase runs after all Updates and blueprints, and before the IK solve in LateUpdate.
- Settings that changed defaults are migrated through a hidden `DataVersion` input (`MigrateFrom`). Only change values that still equal the old default.
- Decompiling the Warudo DLLs (for example with `dotnet tool install ilspycmd --tool-path <scratch>`) is the reliable way to check APIs. The docs cover little beyond the basics.

## Gamepad model

`VmmDevices/Gamepad/VmmGamepadModelData.cs` is **generated**. Do not edit it by hand. Regenerate it with:

```
blender --background --factory-startup --python VmmDevices/tools/export_vmm_gamepad.py -- <VMagicMirror>/VMagicMirror/Assets/Dependencies/Negyek/GameControllerModel/GamePad.fbx VmmDevices/Gamepad/VmmGamepadModelData.cs
```

The model is by Negyek, CC BY 4.0. Keep the credit in `VmmDevices/NOTICE.md`. Logic ported from VMagicMirror (MIT) is credited there too.

## Working conventions

- **Commit at the end of every turn, then push to `origin`** (`https://github.com/es2z/warudo_my_input_devices.git`, branch `master`). Write commit messages in Japanese.
- Root `*.png` files are screenshots shared during conversations and are gitignored. Do not commit them.
- After changing code: run `deploy.ps1` (type-check + deploy), check `Player.log`, then commit and push.
