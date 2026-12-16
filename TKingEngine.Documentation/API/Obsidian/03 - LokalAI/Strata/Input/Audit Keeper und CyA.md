# TKE Input System – Architecture & Boundary Audit

Repo root: `C:\Users\OliverTKing\source\repos\The-King-Engine`
Game consumer: `C:\Users\OliverTKing\source\repos\CreateYourAdventure\CyA`
Scope: Keeper boundary rules, their enforcement, the actual input namespace layout, and how CyA consumes the input API.

---

## Inventory

### Keeper (enforcement)

| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `ArchitectureBoundaryAnalyzer` (TKE005/006/007/010/013/014/015/018) | `TKingEngine.Keeper\ArchitectureBoundaryAnalyzer.cs` | Roslyn `DiagnosticAnalyzer` | Facade ownership (TKE005), public-API leak (TKE006), service-contract policy (TKE007), worker scheduling (TKE010), facade-only API implementation (TKE013), game boundary (TKE014), backend isolation (TKE015), foreign disposal (TKE018) |
| `ModuleBoundaryAnalyzer` (TKE001/002/003/004) | `TKingEngine.Keeper\ModuleBoundaryAnalyzer.cs` | Roslyn `DiagnosticAnalyzer` | Cross-module concrete references (TKE001), Root may only touch modules inside `ModuleRegistration` (TKE002), Root may not dispose module resources (TKE003), `*Module` classes must implement `IModule` (TKE004) |
| `ModuleServiceContractAttribute` | `TKingEngine.Internal.Composition` (metadata name, `ArchitectureBoundaryAnalyzer.cs:23`) | Attribute | Declares provider + allowed consumers for a service contract |
| `EngineOwnedResourceAttribute` | `TKingEngine.Internal.Composition` (metadata name, `ArchitectureBoundaryAnalyzer.cs:24`) | Attribute | Exempts a facade from the disposal rule TKE005 |

### Tests

| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `InputPlatformBoundaryTests` | `TKingEngine.Test\Modules\Window\InputPlatformBoundaryTests.cs` | xUnit test | Asserts a native callback inside `ThreadRole.Platform` produces a neutral `PlatformInputEvent` and leaves the role intact |
| `ModuleBoundaryAnalyzerTests` | `TKingEngine.Test\Architecture\ModuleBoundaryAnalyzerTests.cs` | xUnit test | Self-tests TKE001/002/003/004 against synthetic compilations |
| `ArchitectureBoundaryAnalyzerTests` | `TKingEngine.Test\Architecture\ArchitectureBoundaryAnalyzerTests.cs` | xUnit test | Self-tests TKE005/006/007/010/013/014/015/018, including input service contracts `IWindowInputServices` / `ICursorWindowServices` (lines 136-137, 173, 190) |

### Input API (assembly `TKingEngine.API`)

| Type | Path | Namespace | Responsibility |
|---|---|---|---|
| `IInput` | `TKingEngine.API\Module\Input\IInput.cs:40` | `TKingEngine.API.Module.Input` | Composes query/context/mouse/delta/scroll + `Register` |
| `IInputQuery` | `...\IInput.cs` companion `IInputQuery.cs:14` | same | Handle-based `IsActionPressed/Held/Released/DoublePressed/LongPressed`, `GetActionValue` |
| `IInputContext` | `TKingEngine.API\Module\Input\IInputContext.cs:14` | same | `RegisterMapSet`, `SetActionMapSet` |
| `IInputRegisterMap` | `TKingEngine.API\Module\Input\IInputRegisterMap.cs:15` | same | `CreateMap`, `Action(...)` |
| `IInputBindingBuilder` | `TKingEngine.API\Module\Input\IInputBindingBuilder.cs:12` | same | `AddKey/AddMouse/AddGamepad/AddAxis` |
| `IInputMouseState`, `IInputScrollState`, `IMouseDeltaControl` | `TKingEngine.API\Module\Input\*.cs` | same | Position/MouseDelta, ScrollDelta, `MouseDeltaControl()` |
| `InputActionHandle` | `TKingEngine.API\Module\Input\Action\Handle\InputActionHandle.cs:41` | `TKingEngine.API.Module.Input.Action.Handle` | `(Map, Action)` value handle |
| `InputMapSetHandle` | `TKingEngine.API\Module\Input\Context\Handle\InputMapSetHandle.cs:26` | `TKingEngine.API.Module.Input.Map.Handle` | Map-set value handle |
| `InputActionType` | `TKingEngine.API\Module\Input\Action\Type\InputActionType.cs` | `...Action.Type` | Held/Pressed/DoublePress/LongPress |
| `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` | `TKingEngine.API\Module\Input\Mapping\{Keyboard,Mouse,Gamepad,Axis}\*.cs` | `...Mapping.*` | Backend-neutral device vocabularies |
| `IGameContext.Input` | `TKingEngine.API\Core\Game\IGameContext.cs:31` | `TKingEngine.API.Core.Game` | The only game-facing entry to input |

### Input contracts (assembly `TKingEngine.Internal`)

| Type | Path | Namespace | Responsibility |
|---|---|---|---|
| `PlatformInputEvent` / `PlatformInputEventKind` | `TKingEngine.Internal\Input\Sink\PlatformInputEvent.cs:10,20` | `TKingEngine.Internal.Input.Sink` | Neutral Platform→Game event record |
| `IInputSink`, `IKeyboardSink`, `IMouseSink`, `IGamepadSink`, `IAxisSink` | `TKingEngine.Internal\Input\Sink\*.cs` | `TKingEngine.Internal.Input.Sink.*` | Native callback surface |
| `IInputDeviceCycle` | `TKingEngine.Internal\Input\Device\IInputDeviceCycle.cs:3` | `TKingEngine.Internal.Input.Backend.Device` | Device poll cycle |
| `IMouseDeltaReset` | `TKingEngine.Internal\Input\IMouseDeltaReset.cs:1` | `TKingEngine.Internal.Input` | Native delta reset |
| `InputConfig` | `TKingEngine.Internal\Input\Config\InputConfig.cs:1` | `TKingEngine.Internal.Input.Backend.Config` | Enabled device types |
| `InputSettings` | `TKingEngine.Internal\Input\Settings\InputSettings.cs:1` | `TKingEngine.Internal.Input.Backend.Settings` | Backend selection |
| `IEngineThreadingContext` | `TKingEngine.Internal\Core\Threading\IEngineThreadingContext.cs:9-10` | `TKingEngine.Internal.Core.Threading` | Thread-role enforcement; `[ModuleServiceContract("Engine", ..., "Input", ...)]` |

### Input backend (assembly `TKingEngine.Infrastructure`)

| Type | Path | Namespace | Responsibility |
|---|---|---|---|
| `IInputBackend` | `TKingEngine.Infrastructure\Input\Backend\IInputBackend.cs:41` | **`TKingEngine.Internal .Input.Backend`** (line 6) | Backend lifecycle: `Initialize`, `GetDevices`, `GetMouseResetDelta` |
| `IInputBackendServices` / `InputBackendServices` | `...\Input\Backend\Services\*.cs:27` | `TKingEngine.Infrastructure.Input.Backend.Services` | Resolver factory; `[ModuleServiceContract("Engine","Input")]` |
| `IInputBackendResolver` / `InputBackendResolver` | `...\Input\Backend\Resolver\*.cs` | `...Backend.Resolver` | Resolves concrete backend from `InputSettings` |
| `InputBackendContext`, `ConverterBuilder` | `...\Input\Backend\{Context,Converter\Helper}\*.cs` | `...Backend.*` | Backend composition helpers |
| `SilkNetInputBackend`, `SilkNetInputContext`, devices, converters | `TKingEngine.Infrastructure\Input\Integration\SilkNet\**` | `TKingEngine.Infrastructure.Input.Integration.SilkNet.*` | Silk.NET implementation; converters map Silk types to API enums |
| `SilkNetWindowInputContext` | `TKingEngine.Infrastructure\Window\Integration\SilkNet\Input\SilkNetWindowInputContext.cs` | `...Window.Integration.SilkNet.Input` | Native input context provider |

### Input module (assembly `TKingEngine.Modules`)

| Type | Path | Namespace | Responsibility |
|---|---|---|---|
| `InputModule` | `TKingEngine.Modules\Input\InputModule.cs:125` | `TKingEngine.Modules.Input` | Lifecycle orchestration; implements `IModule` + `IInputPlatformServices`; exposes `IInput Input => Facade` (line 233) |
| `InputFacade` + `IInputFacade` + `BindingBuilder` | `TKingEngine.Modules\Input\Facade\InputFacade.cs:80,360` | `TKingEngine.Modules.Input.Facade` | Implements `IInput`; every entry point calls `RequireGameThread()` (line 136) |
| `InputManager` | `TKingEngine.Modules\Input\Manager\InputManager.cs:142-213` | `...Input.Manager` | Builds sink (line 144-148), `PollPlatformDevices` requires Platform (173), `ApplyPlatformInputEvent` requires Game (179) |
| `PlatformInputEventSink` | `TKingEngine.Modules\Input\Device\PlatformInputEventSink.cs:12` | `TKingEngine.Modules.Input.Device` | Native callbacks → `PlatformInputEvent`, requires `ThreadRole.Platform` (43) |
| `InputDeviceManager` | `...\Input\Device\InputDeviceManager.cs` | `...Input.Device` | Device attach/poll |
| `InputState`, `KeyboardState`, `MouseState`, `GamepadState`, `AxisState` | `...\Input\State\**` | `...Input.State.*` | Current-frame state, implements `IInputSink` |
| `InputAnalyzer` + per-device analyzers | `...\Input\Analyzer\**` | `...Input.Analyzer.*` | Edge/hold/double/long detection |
| `InputRegistry`, `IInputRegistry` | `...\Input\Registry\InputRegistry.cs:136-438` | `...Input.Registry` | Maps, actions, bindings, whitelist (`SetMapWhitelist` 342), priority evaluation (`Process` 388) |
| `InputActionMap`, `IInputActionMap` | `...\Input\ActionMap\*.cs:9,6` | `...Input.Map` / `...Input.ActionMap` | Action map |
| `InputMapSet`, `IInputMapSet` | `...\Input\ActionMap\Set\*.cs:1` | `TKingEngine.Modules.Input.Map.Set` | Named map set |
| `InputMapSetManager`, `IInputMapSetManager` | `...\Input\ActionMap\Set\Manager\*.cs:8` | `TKingEngine.Modules.Input.ActionMap.Set.Manager` | Context registration/activation → registry whitelist |
| `InputConfigurationService`, `InputConfigurationPolicy`, `InputConfigState` | `...\Input\Config\*.cs` | `...Input.Config(.State)` | Config merge from `IConfigurationModuleServices` |
| `InputConfig` (options) | `...\Input\Options\InputConfig.cs:1` | `TKingEngine.Modules.Input.Options` | Module-side config type (name collides with `Internal.Input.Backend.Config.InputConfig`) |
| Bindings | `...\Input\Bindings\**` | `...Input.Bindings.*` | Key/mouse/gamepad/axis bindings |

### Composition contracts

| Type | Path | Policy | Responsibility |
|---|---|---|---|
| `IWindowInputServices` | `TKingEngine.Composition\Modules\Contracts\ModuleServiceContracts.cs:103-109` | provider `Window`, consumers `Window`,`Input` | WindowId, `IWindow`, `GetInputContext()` |
| `IInputPlatformServices` | `...\ModuleServiceContracts.cs:149-156` | provider `Input`, consumers `Input`,`Cursor` | `IInput Input`, `ApplyPlatformInputEvent`, `PollPlatformDevices`, `BindPlatformInputDispatcher` |
| `IEngineGameThreadServices` | `...\ModuleServiceContracts.cs:74-81` | provider `Engine`, consumers `Engine`,`Shader` | `PostInputEvent(PlatformInputEvent)` |
| `IInputBackendServices` | `TKingEngine.Infrastructure\Input\Backend\Services\IInputBackendServices.cs:27` | provider `Engine`, consumers `Engine`,`Input` | Backend resolver factory |
| `IEngineThreadingContext` | `TKingEngine.Internal\Core\Threading\IEngineThreadingContext.cs:9` | provider `Engine`, consumers incl. `Input` | Role enforcement |

### CyA consumers

| Type | Path | Responsibility |
|---|---|---|
| `Program` | `CyA\Program.cs:20` | `Engine.Start(new CyAGame())` – the only allowed Root type |
| `CyAGame` | `CyA\Source\CyAGame.cs` | Registers one map + 18 actions (187-255), map set (256-257), queries in `Update`/`UpdateCamera` (559-778) |
| `InputContexts` | `CyA\Source\Module\Input\Context\InputContexts.cs:7` | `InputMapSetHandle Gameplay` |
| `GameplayHandles` | `CyA\Source\Module\Input\Handle\GameplayHandles.cs:15-55` | Static `InputActionHandle`s for the "Gameplay" map |
| `EngineHandles` / `UIHandles` | `CyA\Source\Module\Input\Handle\{EngineHandles,UIHandles}.cs` | Map-name constants only; no handles, no references anywhere |
| `CyA.csproj` | `CyA\CyA.csproj` | References only Root/API/Mathematics + Keeper as `Analyzer`; `DisableTransitiveProjectReferences=true` |

---

## Flow

1. **Native → sink.** Silk.NET devices (`TKingEngine.Infrastructure\Input\Integration\SilkNet\Devices\**`) convert native events to API enums via converters (`SilkNetKeyConverter.cs:5`, `SilkNetMouseConverter.cs:4`, `SilkNetGamepadConverter.cs:5`) and call `TKingEngine.Internal.Input.Sink` interfaces.
2. **Sink → platform event.** `PlatformInputEventSink` (`TKingEngine.Modules\Input\Device\PlatformInputEventSink.cs:16-40`) wraps each callback into the neutral `PlatformInputEvent` and requires `ThreadRole.Platform` (line 43) before posting. The sink is created in `InputManager.Initialize` (`TKingEngine.Modules\Input\Manager\InputManager.cs:144-148`); without threading/dispatcher wiring the raw `InputState` is used as sink instead.
3. **Platform → Game queue.** Root binds the dispatcher: `modules.Input.BindPlatformInputDispatcher(loop.PostPlatformInputEvent)` (`TKingEngine.Root\EngineBootstrap.cs:216`) and pumps events on the game thread via `modules.Input.ApplyPlatformInputEvent` (`EngineBootstrap.cs:250`). Polling is pumped on the platform thread: `windowAdapter.SetPlatformInputPoller(modules.Input.PollPlatformDevices)` (`EngineBootstrap.cs:264`).
4. **Game thread → state.** `InputManager.ApplyPlatformInputEvent` requires `ThreadRole.Game` (line 179) and applies the event to `InputState` (183-212).
5. **State → analyzer → registry.** `InputManager` is registered `RegisterInitializable/RegisterPreUpdate/RegisterPostUpdate` (`TKingEngine.Modules\Input\InputModule.cs:520-525`); `InputRegistry.Process` evaluates only whitelisted maps in priority order and stops after the first successful map (`InputRegistry.cs:388-405`).
6. **Context switching.** `InputFacade.RegisterMapSet/SetActionMapSet` (197-211) → `InputMapSetManager.SetActiveMapSet` → `InputRegistry.SetMapWhitelist` (`InputMapSetManager.cs:139-161`).
7. **Facade → game.** `InputModule.Input => Facade` (233) is handed to `GameContext` (`EngineBootstrap.cs:229`) and exposed as `IGameContext.Input` (`TKingEngine.API\Core\Game\IGameContext.cs:31`). Every facade call requires the Game role (`InputFacade.cs:136,147,166,199,209,257,271,280,294,331`).
8. **Window-mode coupling.** `InputModule.WindowModeDeltaControl` resets mouse delta on mode change (`InputModule.cs:528-549`); CyA additionally resets delta around window-mode transitions (`CyAGame.cs:577,677,685,699,708`).
9. **CyA usage pattern.** `Initialize`: `CreateMap("Gameplay", 50)` → `Register.Action(...).AddKey/AddMouse/AddGamepad/AddAxis` → `RegisterMapSet(InputContexts.Gameplay, "Gameplay")` → `SetActionMapSet(...)` (`CyAGame.cs:187-257`). `Update`: handle queries `IsActionPressed/IsActionHeld/IsActionDoublePressed/IsActionLongPressed` plus `MouseDelta` for camera look (559-778). No runtime context switching, no `ScrollDelta`, `GetActionValue`, `IsActionReleased` or `Position` usage.

---

## Issues

### Major – Keeper does not run where the input system actually lives
- **Title:** Infrastructure/Internal/Core/Graphics/Composition/Test are not analyzer-enforced
- **Detail:** Keeper is attached as `OutputItemType="Analyzer"` only in `TKingEngine.API.csproj`, `TKingEngine.Modules.csproj`, `TKingEngine.Root.csproj` and `CyA.csproj`. `TKingEngine.Infrastructure.csproj`, `TKingEngine.Internal.csproj`, `TKingEngine.Composition.csproj`, `TKingEngine.Core.csproj`, `TKingEngine.Graphics.csproj`, `TKingEngine.Assets.csproj` and `TKingEngine.Test.csproj` reference Keeper as a normal project (Test) or not at all. Consequence: TKE015 (BackendLeak) never runs on the assembly that owns Silk.NET input (`TKingEngine.Infrastructure\Input\Integration\SilkNet\**`), TKE006 never runs on `TKingEngine.Internal.Input` contracts, and the engine test assembly may reference implementation assemblies freely.
- **Location:** `TKingEngine.Keeper\ArchitectureBoundaryAnalyzer.cs:147-191` (assembly allow-list); `TKingEngine.Test\TKingEngine.Test.csproj:31-40`; `TKingEngine.Infrastructure\TKingEngine.Infrastructure.csproj:26-33`

### Major – Input backend contract lives in the wrong assembly, and the analyzers cannot see it
- **Title:** `IInputBackend` is declared in namespace `TKingEngine.Internal…` inside the Infrastructure assembly
- **Detail:** `TKingEngine.Infrastructure\Input\Backend\IInputBackend.cs:6` declares `namespace TKingEngine.Internal .Input.Backend` (literal stray space) while the file compiles into `TKingEngine.Infrastructure`. Both analyzers decide ownership purely from namespace strings (`ModuleBoundaryAnalyzer.cs:282-295`, `ArchitectureBoundaryAnalyzer.cs:602-628`) and never compare namespace prefix with assembly name, so a type can claim any namespace. The same drift exists in `TKingEngine.Modules\Configuration\ConfigurationRoots.cs:1` (`namespace TKingEngine.Composition.Modules.Contracts.Configuration`).
- **Location:** `TKingEngine.Infrastructure\Input\Backend\IInputBackend.cs:6,41`

### Major – Folder/namespace drift across the input stack
- **Title:** Input namespaces do not match their folders or each other
- **Detail:** `TKingEngine.Modules\Input\ActionMap\InputActionMap.cs:9` → `...Modules.Input.Map`, but `...\ActionMap\IInputActionMap.cs:6` → `...Modules.Input.ActionMap`; `...\ActionMap\Set\{InputMapSet,IInputMapSet}.cs:1` → `...Modules.Input.Map.Set`; `...\ActionMap\Set\Manager\InputMapSetManager.cs:8` → `...Modules.Input.ActionMap.Set.Manager`. In Internal: `Input\Device\IInputDeviceCycle.cs:3`, `Input\Config\InputConfig.cs:1`, `Input\Settings\InputSettings.cs:1` all declare `...Internal.Input.Backend.*` although the folders omit `Backend`. In API: `Module\Input\Context\Handle\InputMapSetHandle.cs:1` declares `...API.Module.Input.Map.Handle`. Two different `InputConfig` types exist (`Internal.Input.Backend.Config` and `Modules.Input.Options`, `TKingEngine.Modules\Input\Options\InputConfig.cs:1`), forcing the alias `EngineInputConfig` in `TKingEngine.Root\Composition\Module\ModuleRegistration.cs:30`.
- **Location:** as listed above

### Major – No input-specific boundary rule exists
- **Title:** Keeper has no rule for the Platform→Game input hand-off
- **Detail:** The Keeper source contains no input-specific descriptor; the only input-adjacent coverage is generic (`IWindowInputServices` consumer policy exercised in `ArchitectureBoundaryAnalyzerTests.cs:136-137,173,190`). Nothing enforces that `PlatformInputEvent`/`IInputSink` stay inside `Internal.Input`/`Modules.Input`/`Infrastructure.Input`/`Root`, nothing enforces that a module consumes backend services only through `IInputBackendServices`/`IInputBackendResolver`, and nothing enforces the threading-role contract that the input system actually relies on (`PlatformInputEventSink.cs:43`, `InputManager.cs:173,179`, `InputFacade.cs:136`) — it is runtime-only.
- **Location:** `TKingEngine.Keeper\ArchitectureBoundaryAnalyzer.cs:12-19,108-192`; `TKingEngine.Keeper\ModuleBoundaryAnalyzer.cs:12-15`

### Major – Service-contract layer is not assembly-neutral
- **Title:** Composition contracts expose Internal types, and `IEngineThreadingContext` is not a Composition contract
- **Detail:** `TKingEngine.Composition\Modules\Contracts\ModuleServiceContracts.cs:32` imports `TKingEngine.Internal.Input.Sink` and `PostInputEvent(PlatformInputEvent)` (line 79); `IWindowInputServices.GetInputContext()` returns `IWindowInputContext` from `TKingEngine.Internal.Window.Context.InputContext` (line 108). `IEngineThreadingContext` itself is declared in the Internal assembly (`TKingEngine.Internal\Core\Threading\IEngineThreadingContext.cs:1-10`) although it is the service contract modules resolve via `IServiceContext.Get` (`TKingEngine.Modules\Input\InputModule.cs:376`). TKE006 only runs for assembly `TKingEngine.API` (`ArchitectureBoundaryAnalyzer.cs:113`), so no rule prevents implementation types in Composition contracts.
- **Location:** `TKingEngine.Composition\Modules\Contracts\ModuleServiceContracts.cs:32,74-81,103-109`; `TKingEngine.Internal\Core\Threading\IEngineThreadingContext.cs:1-10`

### Major – Backend isolation is enforced only against `.Integration.` names
- **Title:** `Infrastructure.Input.Backend` types may be referenced by any engine assembly
- **Detail:** `AnalyzeBackendType` treats a namespace as technology-specific only if it starts with Silk.NET/Vulkan/System.Drawing/System.Windows/Windows or contains `.Integration.` (`ArchitectureBoundaryAnalyzer.cs:614-620`). Therefore `TKingEngine.Infrastructure.Input.Backend.Services.IInputBackendServices` and `...Backend.Resolver.IInputBackendResolver` are legal anywhere, and `InputModule` references them directly (`TKingEngine.Modules\Input\InputModule.cs:13,156,382,474`). `ModuleBoundaryAnalyzer` does not flag this because Infrastructure types are not module-owned (`ModuleBoundaryAnalyzer.cs:282-295`).
- **Location:** `TKingEngine.Keeper\ArchitectureBoundaryAnalyzer.cs:614-620`; `TKingEngine.Modules\Input\InputModule.cs:13,382,474`

### Minor – Provider policy is satisfied by namespace inference, not by assembly
- **Title:** `IInputBackendServices` registers as provider "Engine" although implemented in Infrastructure
- **Detail:** `AnalyzeServiceRegistration` derives the provider from module-type namespace prefixes (`ArchitectureBoundaryAnalyzer.cs:449-450,708-721`); `InputBackendServices` has no matching module namespace, so `actualProvider` becomes `"Engine"` and the declared provider `"Engine"` (`TKingEngine.Infrastructure\Input\Backend\Services\IInputBackendServices.cs:27`) always passes. Registration happens in Root (`TKingEngine.Root\Composition\Services\ServiceRegistration.cs:41`). The rule cannot detect a backend implementation being registered under an engine-owned contract.
- **Location:** `TKingEngine.Keeper\ArchitectureBoundaryAnalyzer.cs:449-468`

### Minor – The input platform boundary test does not test the boundary
- **Title:** `InputPlatformBoundaryTests` never asserts rejection outside the Platform role
- **Detail:** The test enters `ThreadRole.Platform`, calls `OnKeyDown(KeyCode.A)` and asserts the captured event kind/key plus role restoration (`TKingEngine.Test\Modules\Window\InputPlatformBoundaryTests.cs:30-39`). It never calls the sink while the role is absent/`Game`, so the enforcement in `PlatformInputEventSink.cs:43` is unverified. It also does not cover the Game-side requirement (`InputManager.cs:179`) or the facade requirement (`InputFacade.cs:136`).
- **Location:** `TKingEngine.Test\Modules\Window\InputPlatformBoundaryTests.cs:14-40`

### Minor – Test namespace does not match the tested subsystem
- **Title:** Input test lives in the Window test namespace
- **Detail:** `InputPlatformBoundaryTests` is declared in `namespace TKingEngine.Test.Modules.Window` (`InputPlatformBoundaryTests.cs:12`) while it exercises `TKingEngine.Modules.Input.Device` and `TKingEngine.Internal.Input.Sink` (lines 7, 9). Because `TKingEngine.Test` is outside the analyzer scope (`ArchitectureBoundaryAnalyzer.cs:163`), the assembly-name mismatch is not reported.
- **Location:** `TKingEngine.Test\Modules\Window\InputPlatformBoundaryTests.cs:1-12`

### Minor – Game-boundary enforcement does not cover the game's test project
- **Title:** `CyA.Test` is not Keeper-enforced
- **Detail:** `CyA.Test.csproj` references `CyA`, `TKingEngine.API`, `TKingEngine.Mathematics` but does not attach Keeper as an analyzer, so TKE014/TKE015 never run on game test code. `AnalyzeGameReferences` (`ArchitectureBoundaryAnalyzer.cs:585-600`) would flag any implementation ProjectReference if it ran.
- **Location:** `CreateYourAdventure\CyA.Test\CyA.Test.csproj:14-18`

### Minor – Dead input scaffolding and stale documentation in CyA and API
- **Title:** `EngineHandles`/`UIHandles` are unused and reference a non-existent API
- **Detail:** `CyA\Source\Module\Input\Handle\EngineHandles.cs:8` documents `InputRegistry.RegisterEngineDefault()`, which does not exist in `TKingEngine.Modules\Input\Registry\InputRegistry.cs` (public members: `CreateMap`, `GetMap`, `RegisterAction`, `GetAction`, `AddKey/AddMouse/AddGamepad/AddAxis`, `SetMapWhitelist`, `Process`, `Clear`). Neither `EngineHandles` nor `UIHandles` is referenced anywhere in CyA. API docs also reference non-existent types: `InputMapSetHandle.cs:20-21` uses `InputContextHandle`, `InputActionHandle.cs:38` uses `IInputMaps`, and `IInputBackend.cs:67` uses `IInputMouseReset` while the member returns `IMouseDeltaReset` (line 69).
- **Location:** `CyA\Source\Module\Input\Handle\EngineHandles.cs:6-24`; `TKingEngine.API\Module\Input\Context\Handle\InputMapSetHandle.cs:20`; `TKingEngine.API\Module\Input\Action\Handle\InputActionHandle.cs:38`; `TKingEngine.Infrastructure\Input\Backend\IInputBackend.cs:67-69`

### Minor – CyA registers an action it never queries
- **Title:** `ToggleCursorLock` is registered but unused
- **Detail:** `CyAGame.cs:238-239` registers `ToggleCursorLock` (Held, `KeyCode.Escape`) and `GameplayHandles.cs:46` declares the handle, but no query exists; cursor locking is toggled by `Inventar` instead (`CyAGame.cs:643-657`). Registered-but-unqueried actions are silently evaluated every frame by the whitelist (`InputRegistry.cs:388-405`).
- **Location:** `CyA\Source\CyAGame.cs:238-239,643-657`

### Info – CyA's consumption pattern is API-clean but single-context
- **Title:** Only one map set is ever active
- **Detail:** CyA registers exactly one map ("Gameplay") and one map set (`CyAGame.cs:187,256-257`) and never calls `SetActionMapSet` again at runtime, so the context-switch machinery (`InputMapSetManager.cs:139-161`) is exercised once. All CyA input references stay inside `TKingEngine.API.Module.Input.*` (`CyAGame.cs:6-11`), which satisfies TKE014.
- **Location:** `CyA\Source\CyAGame.cs:187-257`

---

## Recommendations

### Title: Apply Keeper to every engine assembly that participates in the input flow
- **Detail:** Add `ProjectReference … OutputItemType="Analyzer" ReferenceOutputAssembly="false"` for Keeper to `TKingEngine.Infrastructure`, `TKingEngine.Internal`, `TKingEngine.Composition`, `TKingEngine.Core`, `TKingEngine.Graphics` and `TKingEngine.Test` (and `CyA.Test`). Extend the analyzer assembly dispatch (`ArchitectureBoundaryAnalyzer.cs:147-191`) so Internal/Infrastructure/Composition get the PublicApiLeak and BackendLeak passes instead of being silently skipped.

### Title: Add an assembly/namespace concordance rule (new TKE id)
- **Detail:** Report when a type's namespace does not start with its assembly name (e.g. `TKingEngine.Infrastructure` type in `TKingEngine.Internal.*`). This catches `IInputBackend.cs:6` and `ConfigurationRoots.cs:1` and prevents the analyzers' namespace-based ownership inference from being spoofed. Also fix the literal `TKingEngine.Internal .Input.Backend` declaration and move `IInputBackend` to `TKingEngine.Infrastructure.Input.Backend`.

### Title: Add input-specific boundary rules
- **Detail:** Introduce rules that (a) keep `PlatformInputEvent`, `PlatformInputEventKind` and `IInputSink` inside `TKingEngine.Internal.Input` / `TKingEngine.Modules.Input` / `TKingEngine.Infrastructure.Input` / `TKingEngine.Root`; (b) forbid `TKingEngine.Modules.*` from referencing `TKingEngine.Infrastructure.Input.*` except the declared service contracts `IInputBackendServices`/`IInputBackendResolver`; (c) require every public input entry point that mutates state to perform a role check (`RequireGameThread`/`RequireRole`) — detectable as "facade/sink method that touches state without a threading-context call".

### Title: Make the service-contract layer assembly-neutral for input
- **Detail:** Move `IEngineThreadingContext` into `TKingEngine.Composition` (or declare a rule that `[ModuleServiceContract]` types may only reference Composition/API/Mathematics types) and relocate `PlatformInputEvent`/`IWindowInputContext` behind Composition contracts so `ModuleServiceContracts.cs:32,79,108` no longer import Internal namespaces.

### Title: Derive service provider identity from assembly, not namespace prefix
- **Detail:** Change `FindOwningModule`/`AnalyzeServiceRegistration` (`ArchitectureBoundaryAnalyzer.cs:449-468,708-721`) to treat Infrastructure/Internal implementations explicitly, so `IInputBackendServices` registered in `TKingEngine.Root\Composition\Services\ServiceRegistration.cs:41` is validated against its real owner instead of defaulting to `"Engine"`.

### Title: Strengthen the input boundary tests
- **Detail:** Move `InputPlatformBoundaryTests` to `TKingEngine.Test.Modules.Input`, add negative assertions that `PlatformInputEventSink` throws outside `ThreadRole.Platform`, that `InputManager.ApplyPlatformInputEvent` throws outside `ThreadRole.Game`, and that facade queries throw outside `ThreadRole.Game`. Add analyzer self-tests for the new input rules in `ArchitectureBoundaryAnalyzerTests.cs`.

### Title: Align input namespaces with folders and remove duplicate config types
- **Detail:** Pick one naming scheme for the input stack: `Modules.Input.ActionMap(.Set)(.Manager)` vs `Modules.Input.Map(.Set)(.Manager)`, and drop the `Backend` segment drift in `Internal\Input\{Device,Config,Settings}`. Rename `TKingEngine.Modules.Input.Options.InputConfig` or merge it with `Internal.Input.Backend.Config.InputConfig` so `ModuleRegistration.cs:30` no longer needs an alias.

### Title: Clean up CyA input scaffolding
- **Detail:** Delete `EngineHandles`/`UIHandles` or implement the engine-default map they describe; fix the stale doc comments in `InputMapSetHandle.cs`, `InputActionHandle.cs` and `IInputBackend.cs`; either query `ToggleCursorLock` or remove it, and move cursor toggling out of the `Inventar` action (`CyAGame.cs:643-657`).

---

## Summary

The Keeper rule set is generic: module boundaries (TKE001-004) and composition/facade/backend rules (TKE005-018). Nothing in it is input-specific; the only input coverage is the consumer policy of `IWindowInputServices`/`IInputPlatformServices` and a runtime threading test. Enforcement is partial: Keeper runs only on API, Modules, Root and CyA, so the assemblies that actually own the input implementation (`Internal.Input`, `Infrastructure.Input`) are unchecked, and ownership is inferred from namespace strings rather than assembly identity — which is exactly where the real drift lives (`IInputBackend` declared in `TKingEngine.Internal .Input.Backend` inside Infrastructure, `ActionMap` folders declaring `Map` namespaces). The runtime architecture itself is sound and CyA consumes it cleanly through `TKingEngine.API.Module.Input` only, but the enforced rules do not yet describe the Platform→Game hand-off, the backend-service contract, or the threading-role contract that the input system depends on.
