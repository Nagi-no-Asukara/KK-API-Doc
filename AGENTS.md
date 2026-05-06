# KKS-API-DOC Agent Guidelines

## Architecture Overview
This is a BepInEx plugin project for Koikatsu Sunshine (KKS) focused on testing and documenting the KKSAPI, particularly maker mode accessories functionality. The project consists of:
- `KKAPITest.cs`: Main plugin class inheriting `BaseUnityPlugin`, registering event handlers for accessories API events and patching MaterialEditorCharaController.LoadData
- `MakerDemo.cs`: Demo class showcasing API usage patterns like object references and event callbacks
- Dependencies on IllusionLibs packages providing Unity and KKS-specific assemblies, IllusionModdingAPI.KKSAPI for maker API access, ExtensibleSaveFormat.KoikatsuSunshine for save data extensions

## Key Patterns
- **Plugin Structure**: Use `[BepInPlugin]` and `[BepInDependency]` attributes. Inherit from `BaseUnityPlugin` for Unity integration.
- **Event Handling**: Register KKAPI events in `OnEnable()` (e.g., `AccessoriesApi.AccessoryKindChanged += OnAccessoryKindChanged`).
- **Logging**: Use `ManualLogSource Logger` for warnings and debug info, initialized via base class.
- **Harmony Patching**: Use transpilers to modify external methods, e.g., patching `MaterialEditorCharaController.LoadData` to insert calls before `CorrectTongue()`.
- **API Access**: Reference game objects via `KKAPI.UniversalRefObjKey` enums (e.g., `S_UWB_T_NUGE`). Use `KKAPI.Chara.CharaCustomFunctionController.ChaControl` for character control access.
- **Transpiler Insertion**: Use CodeMatcher to find insertion points, insert Ldarg_0, property getters, and custom method calls.

## Dependencies & Integration
- Relies on `IllusionModdingAPI.KKSAPI` for maker API access (events like AccessoriesApi.AccessoryKindChanged).
- Uses `ExtensibleSaveFormat.KoikatsuSunshine` for save data extensions.
- Unity modules (CoreModule, UIModule, etc.) via IllusionLibs packages.
- Reactive programming with UniRx/UniTask for async operations (though not heavily used here).
- Patches external plugins like KK_Plugins.MaterialEditor for integration.

## Development Workflow
- **Build**: Use `msbuild KKS-API-DOC.sln` (packages.config-based NuGet restore required).
- **Debug**: Load as BepInEx plugin in KKS game directory; attach debugger to Unity process for maker mode testing.
- **Testing**: Run game with plugin enabled; monitor BepInEx console logs for event outputs and patch insertions.
- **Packaging**: Output DLL to game's `BepInEx/plugins` folder for integration testing.
- **Decompiled Code**: Read `decompiled/KKSAPI.decompiled.cs` for API internals and `MaterialEditorCharaController.cs` (from attached context) for patched method details.

## Conventions
- Namespace: `KKS_API_DOC` with subnamespaces like `KKAPIDemo`.
- Event args: Use provided `AccessorySlotEventArgs`, `AccessoryCopyEventArgs` for type safety.
- No unit tests; validation via in-game behavior and logs.
- Target .NET Framework 4.6 for compatibility with Unity 2019.4.9.
- Define missing classes like `Hooks` with static methods for transpiler continuations (e.g., `MaterialEditorLoadDataTranspilerContinuer`).

Reference files: `KKAPITest.cs` for plugin lifecycle and patching, `MakerDemo.cs` for API examples.
