# TKE Input System Audit — Cross-Module, Threading, Bootstrap

Scope: `TKingEngine.Modules\Window`, `TKingEngine.Modules\Cursor` (+ `TKingEngine.Modules\Curspr`), `TKingEngine.Modules\UserInterface`, `TKingEngine.Modules\Input`, `TKingEngine.Core\Loop`, `TKingEngine.Internal\Core\Threading`, `TKingEngine.Root\Bootstrap`, `TKingEngine.Composition\Game\Context`, `TKingEngine.Composition\Modules\Contracts`, plus the wiring root (`TKingEngine.Root\EngineBootstrap.cs`) and the Silk.NET input/window/cursor infrastructure needed to trace the event path. Repo root: `C:\Users\OliverTKing\source\repos\The-King-Engine`.

## Inventory

### Composition / contracts
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `IModule` | `TKingEngine.Composition\Modules\IModule.cs:16` | interface | Full lifecycle contract: Build, Configure, Wire, Validate, Activate, Runtime, Shutdown, Disposed + `Name`, `DisposalAffinity` (`:27,:29`) |
| `ModuleDisposalAffinity` | `TKingEngine.Composition\Modules\Lifecycle\ModuleDisposalAffinity.cs:5` | enum | `Platform` / `Render` — owner thread for final resource release |
| Lifecycle phase interfaces | `TKingEngine.Composition\Modules\Lifecycle\I*Module.cs` | interfaces | One per phase; `IModule` composes all of them (`IModule.cs:16-25`) |
| `IWindowInputServices` | `TKingEngine.Composition\Modules\Contracts\ModuleServiceContracts.cs:104` | interface | Input-facing window surface: `WindowId`, `Window`, `GetInputContext()` |
| `ICursorWindowServices` | `ModuleServiceContracts.cs:112` | interface | Cursor-facing window surface + `BindCursorPlatformHandlers` / `UnbindCursorPlatformHandlers` |
| `IGraphicsWindowServices` | `ModuleServiceContracts.cs:124` | interface | Graphics-facing window surface (`Context`, `Device`) |
| `IWindowPlatformServices` | `ModuleServiceContracts.cs:131` | interface | Platform command pump, close request, stop-accepting |
| `IWindowConfigurationServices` | `ModuleServiceContracts.cs:142` | interface | Runtime settings apply + game-thread dispatcher binding |
| `IInputPlatformServices` | `ModuleServiceContracts.cs:150` | interface | `Input`, `ApplyPlatformInputEvent`, `PollPlatformDevices`, `BindPlatformInputDispatcher` |
| `ICursorModuleServices` | `ModuleServiceContracts.cs:159` | interface | Exposes `ICursor` |
| `IConfigurationModuleServices` / `IConfigurationRuntimeServices` | `ModuleServiceContracts.cs:84,91` | interfaces | Config access, persistence, runtime binding |
| `IEngineGameThreadServices` | `ModuleServiceContracts.cs:75` | interface | Late-bound PostAction / PostWindowConfiguration / PostInputEvent / Wake |
| `IEngineThreadingContext` | `TKingEngine.Internal\Core\Threading\IEngineThreadingContext.cs:10` | interface | Role scopes (`EnterRole`, `RequireRole`, `RequireRoleOwnerThread`), cancellation token, lifecycle state; `[ModuleServiceContract]` lists Engine/Window/Input/Cursor/Graphics/UI (`:9`) |
| `ThreadRole` | `TKingEngine.Internal\Core\Threading\ThreadRole.cs:4` | enum | Unknown, Platform, Game, Render, Worker |
| `ThreadingLifecycleState` | `TKingEngine.Internal\Core\Threading\ThreadingLifecycleState.cs:4` | enum | Created→Starting→Running→Stopping→Stopped→Disposed |
| `IRuntimeRegistry` / `RuntimeRegistry` | `TKingEngine.Composition\Runtime\Registry\RuntimeRegistry.cs:22` | class | Forwards module registrations to `IEngineLoopRegistry` |
| `GameContext` | `TKingEngine.Composition\Game\Context\GameContext.cs:23` | sealed class | Public game surface: `Input` (`:33`), `Cursor` (`:34`), `Window` (`:35`), `UI` (`:44`); nullable args assigned with `!` (`:73-84`) |

### Core loop / threading
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `EngineLoop` | `TKingEngine.Core\Loop\EngineLoop.cs:73` | sealed class | Platform callbacks OnLoad/OnUpdate/OnRender/OnResize/OnClose; owns lifecycle, game/render/worker runtimes; `PostPlatformInputEvent` (`:164`), `PollPlatformInput` call (`:524`) |
| `GameThreadRuntime` | `TKingEngine.Core\Loop\GameThreadRuntime.cs:22` | sealed class | Game thread; `_messages` bounded Channel 16384 (`:33-40`), `_inputMessages` unbounded Channel (`:41-47`), `PostInputEvent` (`:211`), `DrainInputMessages` (`:431`), frame dispatch (`:461-512`) |
| `RenderThreadRuntime` | `TKingEngine.Core\Loop\RenderThreadRuntime.cs:15` | sealed class | Render thread; `BoundedMessageQueue` (`:23,60-64`), presentation coalescing (`:166-203`), render-thread disposal hook (`:362-382`) |
| `IEngineLoopWindow` | `TKingEngine.Core\Loop\IEngineLoopWindow.cs:6` | interface | Callbacks + `ProcessPlatformCommands`, `PollPlatformInput` (`:19-20`) |
| `WindowLoopAdapter` | `TKingEngine.Root\EngineBootstrap.cs:514` | sealed class | Adapts `IWindowDevice` to `IEngineLoopWindow`; `PollPlatformInput` → `modules.Input.PollPlatformDevices` (`:264,:580`) |
| `EngineLifecycle` | `TKingEngine.Core\Lifecycle\EngineLifecycle.cs:46` | sealed class | Phase lists; role checks `:212,242,260,276,294,315,324,345,376`; disposal reverse order (`:384`) |
| `EngineLoopRegistry` | `TKingEngine.Core\Loop\Registry\EngineLoopRegistry.cs:29` | sealed class | Registration forwarding to `EngineLifecycle` |
| `EngineOrchestrator` | `TKingEngine.Core\Orchestrator\EngineOrchestrator.cs:70` | sealed class | Ordered phases (`RunBuildPhase`…`RunRuntimePhase`), `RunShutdownPhase` (`:341`), `RunDisposedPhase` (`:410`), `RunRenderDisposedPhase` (`:489`), rollback (`:472,554`) |
| `EngineThreadingContext` | `TKingEngine.Core\Threading\EngineThreadingContext.cs:11` | sealed class | ThreadStatic role frames (`:13`), owner-thread affinity (`:106-120`), `RequireRole` (`:131`), cancellation (`:296`) |
| `WorkerPool` | `TKingEngine.Core\Threading\WorkerPool.cs` | class | Worker threads; results drained on Game thread (`GameThreadRuntime.cs:349,359`) |
| `MonotonicTickScheduler` | `TKingEngine.Core\Loop\MonotonicTickScheduler.cs` | class | Fixed-rate tick wait for Game/Render loops |
| `TKingEngine` | `TKingEngine.Root\TKingEngine.cs:36` | sealed class | Outer shell; `Run`, `Shutdown` → `_loop.Close()` (`:146-164`) |
| `EngineBootstrap` | `TKingEngine.Root\EngineBootstrap.cs:84` | sealed class | Composition root: config resolve, module registration, loop construction, shutdown/disposal coordination |
| `GameLifecycleAdapter` | `TKingEngine.Core\Game\Adapter\GameLifecycleAdapter.cs:9` | sealed class | Maps `IGame.Update/FixedUpdate` to Tick/FixedTick |

### Bootstrap / config-driven backend selection
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `BootstrapConfigService` | `TKingEngine.Root\Bootstrap\BootstrapConfigService.cs:28` | sealed class | Loads/merges `boot/*.toml` (engine defaults then game overrides, `:71-93`) |
| `BootstrapConfigResolver` | `TKingEngine.Root\Bootstrap\BootstrapConfigResolver.cs:34` | sealed class | Maps `[Window]/[Input]/[Cursor] Provider` and `[Graphics] GpuApi` to neutral settings (`:103-150`); cross-provider compatibility check (`:156-179`) |
| `ResolvedBootstrapConfig` | `TKingEngine.Root\Bootstrap\ResolvedBootstrapConfig.cs:16` | record | Immutable provider selection |
| `ModuleRegistration` | `TKingEngine.Root\Composition\Module\ModuleRegistration.cs:37` | sealed class | Creates modules, registers service contracts (`:86-117`), registration order (`:136-149`), `EngineModules` record (`:155`) |
| `ServiceRegistration` | `TKingEngine.Root\Composition\Services\ServiceRegistration.cs:18` | sealed class | Registers threading context, worker pool, diagnostics, backend services, ImGui overlay factory (`:35-45`) |
| `EngineGameThreadServices` | `TKingEngine.Root\Composition\Services\EngineGameThreadServices.cs:9` | sealed class | Late-bound game-thread bridge; throws if unbound (`:28-38`) |
| `InputSettings` | `TKingEngine.Internal\Input\Settings\InputSettings.cs:11` | record | `InputSettings(string Provider)` — no validation |
| `InputConfig` | `TKingEngine.Internal\Input\Config\InputConfig.cs:12` | class | Device enable flags (keyboard/mouse/gamepad) |
| `InputConfigurationService` | `TKingEngine.Modules\Input\Config\InputConfigurationService.cs:10` | sealed class | Reads `[Input] EnableKeyboard/EnableMouse/EnableGamepad` (`:36-41`) |
| `WindowConfigurationService` | `TKingEngine.Modules\Window\Config\WindowConfigurationService.cs:15` | sealed class | Desired window state, mode apply via transition/platform queue (`:91-120,169-274`) |

### Input module
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `InputModule` | `TKingEngine.Modules\Input\InputModule.cs:125` | sealed class | `IModule` + `IInputPlatformServices`; Build (`:285`), Configure (`:334`), Wire (`:365`), Validate (`:398`), Activate (`:463`), Runtime (`:510`), Shutdown (`:560`), Disposed (`:574`) |
| `WindowModeDeltaControl` | `InputModule.cs:528` | private sealed class | `IPreTickable`; compares `IWindow.Mode` to last mode and calls `IMouseDeltaControl.MouseDeltaControl()` (`:541-548`) |
| `InputManager` | `TKingEngine.Modules\Input\Manager\InputManager.cs:59` | sealed class | `Initialize` (`:142`), `PollPlatformDevices` (`:171`), `ApplyPlatformInputEvent` (`:177`), `PreTick` (`:253`), `PostTick` (`:275`), `Dispose` (`:292`) |
| `IInputManager` | `TKingEngine.Modules\Input\Manager\IInputManager.cs:39` | interface | Initializable + PreTickable + PostTickable + Disposable + dispatcher binding |
| `PlatformInputEventSink` | `TKingEngine.Modules\Input\Device\PlatformInputEventSink.cs:12` | sealed class | Native callbacks → immutable `PlatformInputEvent`; `threading.RequireRole(Platform)` (`:43`) |
| `InputDeviceManager` | `TKingEngine.Modules\Input\Device\InputDeviceManager.cs:75` | sealed class | Attach/Initialize/Poll/Dispose devices; auto-detects `IMouseDeltaReset` (`:244`) |
| `InputState` | `TKingEngine.Modules\Input\State\InputState.cs:63` | sealed class | Keyboard/Mouse/Gamepad/Axis state; `CommitFrame`/`EndFrame` (`:122,132`) |
| `MouseState` | `TKingEngine.Modules\Input\State\Mouse\MouseState.cs:33` | sealed class | Position, accumulated delta/scroll, button bitmask; `MouseResetDelta` (`:143`), `EndFrame` zeroes deltas (`:103-106`) |
| `KeyboardState` / `GamepadState` / `AxisState` | `TKingEngine.Modules\Input\State\*` | sealed classes | Per-device state |
| `InputAnalyzer` | `TKingEngine.Modules\Input\Analyzer\InputAnalyzer.cs:100` | sealed class | Delegates to Keyboard/Mouse/Gamepad/Axis analyzers |
| `InputRegistry` / `InputMapSetManager` | `TKingEngine.Modules\Input\Registry\InputRegistry.cs`, `...\ActionMap\Set\Manager\InputMapSetManager.cs` | classes | Action maps/bindings, map-set contexts |
| `InputFacade` | `TKingEngine.Modules\Input\Facade\InputFacade.cs:80` | sealed class | `IInput`/`IInputFacade`/`IInputRegisterMap`; `RequireGameThread()` (`:135`), `MouseDeltaControl` (`:278`), handle cache (`:329`) |
| `BindingBuilder` | `InputFacade.cs:360` | private sealed class | Fluent binding with game-thread role checks (`:402,420,436,454`) |
| `InputDeviceType` | `TKingEngine.Modules\Input\Device\Type\InputDeviceType.cs:9` | enum | Namespace `TKingEngine.Modules.Device.Type` (directory mismatch) |
| `PlatformInputEvent` / `PlatformInputEventKind` | `TKingEngine.Internal\Input\Sink\PlatformInputEvent.cs:10,20` | record/enum | Neutral Platform→Game event payload |
| `IInputSink` | `TKingEngine.Internal\Input\Sink\IInputSink.cs:48` | interface | Keyboard+Mouse+Gamepad+Axis sink surface |
| `IMouseDeltaReset` | `TKingEngine.Internal\Input\IMouseDeltaReset.cs:7` | interface | `MouseResetDelta()` |
| `IInput` | `TKingEngine.API\Module\Input\IInput.cs:40` | interface | Query/context/mouse state/`IMouseDeltaControl`/scroll/register |
| `IMouseDeltaControl` | `TKingEngine.API\Module\Input\IMouseDeltaControl.cs:6` | interface | `MouseDeltaControl()` |

### Window module
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `WindowModule` | `TKingEngine.Modules\Window\WindowModule.cs:100` | sealed class | `IModule` + five window contracts; Wire creates queue/registry/factory/instance (`:271-329`), `GetInputContext` (`:415`), `RequestCursorMode/Position` (`:424-428`), `ProcessPlatformCommands` (`:445`), Shutdown/Disposed (`:473-500`) |
| `WindowPlatformCommandQueue` | `TKingEngine.Modules\Window\Platform\WindowPlatformCommandQueue.cs:14` | sealed class | Bounded (128) platform-affine commands; direct apply when current role is Platform (`:76-167`), `ProcessPending` requires Platform (`:170-189`) |
| `WindowInstance` | `TKingEngine.Modules\Window\Instance\WindowInstance.cs:15` | sealed class | Owns resource, runtime state, snapshot, transition (`:34-67`), dispose unsubscribes device events (`:75-84`) |
| `WindowInstanceFactory` | `TKingEngine.Modules\Window\Instance\WindowInstanceFactory.cs` | class | Resolves backend per creation |
| `WindowRegistry` | `TKingEngine.Modules\Window\Registry\WindowRegistry.cs:13` | sealed class | Id→instance map, dispose all (`:84-90`) |
| `WindowManager` | `TKingEngine.Modules\Window\Manager\WindowManager.cs:6` | sealed class | Registry lifecycle wrapper |
| `WindowFacade` | `TKingEngine.Modules\Window\Facade\WindowFacade.cs:8` | sealed class | Game-facing read-only snapshot: `Size`, `Mode`, `IsFocused`, `IsMinimized` (`:23-27`) |
| `WindowTransition` | `TKingEngine.Modules\Window\Transition\WindowTransition.cs:14` | sealed class | Deterministic mode transition, commit + baseline restore (`:52-107`) |
| `TechnicalTransitionDriver` | `WindowInstance.cs:128` | private sealed class | Native device calls (decorated/resizable/fullscreen/monitor bounds) |
| `WindowRuntimeState` / `WindowSnapshot` / `WindowBaseline` | `TKingEngine.Modules\Window\State\*` | classes | Volatile snapshot publication (`WindowInstance.cs:119-120`) |
| `SilkNetWindowDevice` | `TKingEngine.Infrastructure\Window\Integration\SilkNet\Device\SilkNetWindowDevice.cs:24` | sealed class | Native window + event adapter; creates input context on Load (`:234`); `GetInput()` throws before load (`:220-223`) |
| `SilkNetWindowInputContext` | `...\SilkNet\Input\SilkNetWindowInputContext.cs:19` | sealed class | Wraps native `IInputContext` |
| `IWindowInputContext` | `TKingEngine.Internal\Window\InputContext\IWindowInputContext.cs:19` | interface | Empty marker; namespace `TKingEngine.Internal.Window.Context.InputContext` |

### Cursor module
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `CursorModule` | `TKingEngine.Modules\Cursor\CursorModule.cs:86` | sealed class | `IModule` + `ICursorModuleServices`; Build (`:191`), Wire (`:239`), Activate (`:344`), Runtime (`:388`), Shutdown (`:409`), Disposed (`:412`) |
| `CursorState` | `TKingEngine.Modules\Curspr\State\CursorState.cs:49` | sealed class | Mode tracking, platform request delegation, delta reset on mode change (`:147-171`), confinement (`:199-223`) |
| `CursorManager` | `TKingEngine.Modules\Curspr\Manager\CursorManager.cs:28` | sealed class | `PreTick` → `ApplyConfinement` (`:75-76`); Dispose → device manager |
| `CursorDeviceManager` | `TKingEngine.Modules\Curspr\Device\CursorDeviceManager.cs:48` | class | Single attached `ICursorDevice`; forwards `SetMode`/`ConstrainPosition` (`:160-168`) |
| `CursorFacade` | `TKingEngine.Modules\Curspr\Facade\CursorFacade.cs:26` | sealed class | `ICursor` surface |
| `ICursorState` | `TKingEngine.Modules\Curspr\State\ICursorState.cs:8` | interface | Mode get/set + confinement + platform apply hooks |
| `ICursorConfinementCapability` | `TKingEngine.Internal\Cursor\State\ICursorConfinementCapability.cs:24` | interface | `SupportsNativeConfinement` |
| `SilkNetCursorBackend` | `TKingEngine.Infrastructure\Cursor\Integration\SilkNet\SilkNetCursorBackend.cs:40` | sealed class | Lazy device; `SupportsNativeConfinement => false` (`:84-85`) |
| `SilkNetCursorDevice` | `...\Device\SilkNetCursorDevice.cs:33` | sealed class | Native cursor mode + position writes |
| `CursorBackendServices` / `CursorBackendContext` | `TKingEngine.Infrastructure\Cursor\Backend\*` | classes | Resolver creation; context carries `DeltaControl` (`CursorBackendContext.cs:39`) |

### UI module
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `UIModule` | `TKingEngine.Modules\UserInterface\UIModule.cs:20` | sealed class | Namespace `TKingEngine.UI`; Build (`:55`), Wire binds threading/diagnostics/overlay factory (`:66-72`), Runtime registers render (`:84-88`), affinity depends on overlay backend (`:33-36`), Disposed (`:95-102`) |
| `UIManager` | `TKingEngine.Modules\UserInterface\Manager\UIManager.cs:13` | sealed class | `IRenderable.Render` requires Render role (`:79-105`); publishes `OverlayFrameSnapshot` (`:104`); `DisposeRenderResources` (`:110-130`) |
| `IUIManager` | `...\Manager\IUIManager.cs:9` | interface | Enable/scale/game panel + bindings + render disposal |
| `UIFacade` | `...\Facade\UIFacade.cs:7` | sealed class | `IUI` delegating to manager |
| `UIConfig` | `...\Config\UIConfig.cs` | class | Enabled, scale, wings, game rows |
| `ImGuiOverlayBackend` | `TKingEngine.Infrastructure\ImGui\ImGuiOverlayBackend.cs:12` | sealed class | ImGui frame → neutral overlay draw data (`:26-59,84-142`) |
| `ImGuiContext` | `TKingEngine.Infrastructure\ImGui\ImGuiContext.cs:8` | sealed class | Owns native context; owner-thread guard (`:106-110`); `BeginFrame` sets DisplaySize/DeltaTime only (`:41-53`) |
| `LeftWing` / `RightWing` | `TKingEngine.Infrastructure\ImGui\Panels\*` | static classes | Diagnostic panels, `NoFocusOnAppearing | NoNav` (`LeftWing.cs:14-17`, `RightWing.cs:16-18`) |

### Input infrastructure (Silk.NET)
| Type | Path | Kind | Responsibility |
|---|---|---|---|
| `SilkNetInputBackend` | `TKingEngine.Infrastructure\Input\Integration\SilkNet\SilkNetInputBackend.cs:48` | sealed class | Deferred context creation (`:98-104`), device creation (`:108-119`), `GetMouseResetDelta() => null` (`:125-126`) |
| `SilkNetInputContext` | `...\SilkNetInputContext.cs:36` | sealed class | Hard cast `IWindowInputContext` → `SilkNetWindowInputContext` (`:63`) |
| `SilkNetInputDevice` | `...\Devices\SilkNetInputDevice.cs:48` | abstract class | Sink registration guards (`:109-159`), Dispose → `UnregisterEvents` (`:187-197`) |
| `SilkNetKeyboardDevice` | `...\Devices\Keyboard\SilkNetKeyboardDevice.cs:48` | sealed class | Event-driven KeyDown/KeyUp; `Poll()` empty (`:168`) |
| `SilkNetMouseDevice` | `...\Devices\Mouse\SilkNetMouseDevice.cs:64` | sealed class | Position + computed delta, `_skipNextDelta` (`:82,276-287`), `MouseResetDelta` (`:323-330`), `Poll()` empty (`:203`) |
| `SilkNetGamepadDevice` | `...\Devices\Gamepad\SilkNetGamepadDevice.cs:63` | sealed class | Buttons via events, axes via `Poll()` |
| `InputBackendServices` / `InputBackendResolver` | `TKingEngine.Infrastructure\Input\Backend\*` | classes | Resolver creation; provider switch on exact string `"SilkNet"` (`InputBackendResolver.cs:100`) |

## Flow

### 1. Composition order (bootstrap)
`EngineBootstrap.Build` (`EngineBootstrap.cs:143`):
1. `EngineThreadingContext` + `WorkerPool` + `EngineDiagnosticsSink` + `EngineGameThreadServices` created (`:152-158`).
2. `ConfigurationRootResolver.ResolveDefault` → `BootstrapConfigService.Load()` → `BootstrapConfigResolver.Resolve()` (`:165-169`) — provider selection happens **before any module is instantiated**.
3. `ModuleRegistration.Register` (`:171`) registers services and modules in order: Configuration, Time, Window, Input, Cursor, Shader, Graphics, Assets, Mesh, Texture, Material, Camera, UI, Renderer (`ModuleRegistration.cs:136-149`).
4. `ServiceRegistration.Register` (`:173-179`) registers `IEngineThreadingContext`, backend services, `IOverlayBackendFactory`.
5. Phases: Build → Configure → Wire → Validate (`:181-185`).
6. `EngineLoop` created (`:200-209`); `gameThreadServices.Bind(loop.PostPlatformInputEvent …)` (`:210-214`); `modules.Input.BindPlatformInputDispatcher(loop.PostPlatformInputEvent)` (`:216`); `modules.WindowConfiguration.BindGameThreadDispatcher(loop.PostWindowConfiguration)` (`:217`).
7. `GameContext` composed from module facades (`:221-240`); `loop.ConfigureGameThread(game.Initialize, modules.Input.ApplyPlatformInputEvent, window-config apply, config boundary)` (`:242-255`); `windowAdapter.SetPlatformInputPoller(modules.Input.PollPlatformDevices)` (`:264`).
8. `loaded` handler (`:389-412`) on Platform thread: WorkerPool.Start → `RunActivatePhase` → `RunRuntimePhase(RuntimeRegistry(EngineLoopRegistry))` → RenderThread.Start → GameThread.Start.
9. Shutdown coordination: `closeRuntime` (`:274-290`), `completeRuntimeShutdown` (`:292-382`), disposal (`:418-464`).

### 2. Runtime start order
`EngineLoop.Run` (`EngineLoop.cs:266`) names the thread "TKE Platform Thread" (`:268-269`), `_threading.Start()` (`:271`), subscribes callbacks (`:289-293`), enters Platform role and calls `_window.Run()` (`:301-312`).
Native Load fires: bootstrap `loaded` first (Activate + Runtime + thread starts), then `EngineLoop.OnLoad` (`:444`) → `ProcessPlatformCommands` (`:453`), `TryCenter`, `Lifecycle.InitializeAll()` (`:465`), `renderThread.StartRuntime()`, `gameThread.StartRuntime(clientExtent)` (`:466-467`).
So device attachment (Activate) precedes sink registration (Initialize), and runtime registration precedes thread start.

### 3. Platform → queue → Game → InputState
- Platform Update callback (`EngineLoop.OnUpdate`, `:500`): role scope Platform (`:518`) → `ProcessPlatformCommands()` (`:520`) → `_window.PollPlatformInput()` (`:524`) → `modules.Input.PollPlatformDevices()` → `InputManager.PollPlatformDevices` requires Platform (`InputManager.cs:171-175`) → `InputDeviceManager.Poll()` (`:199-208`) → gamepad axis polling only (keyboard/mouse `Poll()` are no-ops).
- Native Silk.NET events (MouseMove/KeyDown/Scroll) fire on the platform thread inside the outer Platform scope and go through `PlatformInputEventSink.Post` (`PlatformInputEventSink.cs:41-49`), which requires Platform role and calls `EngineLoop.PostPlatformInputEvent` (`EngineLoop.cs:164-165`) → `GameThreadRuntime.PostInputEvent` (`GameThreadRuntime.cs:211-227`) → unbounded `_inputMessages` channel with sequence + timestamp.
- Game thread (`GameThreadRuntime.Run`, `:317`) enters Game role (`:321`), initializes game (`:328`), waits for runtime start (`:337`), then per tick: `_processGameBoundary` → `DrainInputMessages` (`:357-358`) → `workerPool.DispatchResults` → message loop → `ProcessPendingFrame` → `ProcessFrame` (`:461`): `PreTickUpdate` → `TickUpdate` → fixed ticks → `PostTickUpdate` → `PrepareFrame` → snapshot publish (`:508`).
- `DrainInputMessages` (`:431-439`) calls `modules.Input.ApplyPlatformInputEvent` → `InputManager.ApplyPlatformInputEvent` requires Game role (`InputManager.cs:177-213`) and mutates `InputState` (keyboard/mouse/gamepad/axis).
- `InputManager.PreTick` (`:253-266`): accumulate elapsed time → `Analyzer.Update` → `Registry.Process` → `State.CommitFrame`. `PostTick` → `State.EndFrame` (`:275-278`) zeroes mouse/scroll deltas (`MouseState.cs:103-106`).
- Render thread renders from the published frame snapshot; UI renders on the Render thread (`UIManager.cs:79-105`) and publishes an overlay snapshot consumed by the renderer (`IRenderDiagnosticsServices`, `ModuleServiceContracts.cs:287`).

### 4. PreTick registration order
`IRuntimeRegistry` registrations happen per module in registration order:
- Input (`InputModule.cs:520-525`): `RegisterInitializable(Manager)`, `RegisterPreUpdate(Manager)`, `RegisterPreUpdate(new WindowModeDeltaControl(window, Input))`, `RegisterPostUpdate(Manager)`.
- Cursor (`CursorModule.cs:398`): `RegisterPreUpdate(Manager)`.
- UI (`UIModule.cs:87`): `RegisterRender(Manager)`.
Resulting PreTick order per frame: `InputManager` → `WindowModeDeltaControl` → `CursorManager`. Game `Tick` (`GameLifecycleAdapter.Tick`) runs in the separate tick list after all PreTick systems (`EngineLifecycle.cs:240-264`).

### 5. Window mode change and mouse delta
Game-side request path: `IRuntimeSettings.UpdateWindow` (`EngineBootstrap.cs:225-227`) → `WindowModule.ApplyRuntimeSettings` (`WindowModule.cs:436`) → `WindowConfigurationService.ApplyRuntimeSettings` requires Game role (`WindowConfigurationService.cs:213-220`) → `WindowPlatformCommandQueue.RequestWindowMode` (`WindowPlatformCommandQueue.cs:76-94`) → queued (Game thread) → drained on Platform thread in `ProcessPending` (`:170-189`) → `WindowModule` mode handler (`WindowModule.cs:308-320`) → `WindowInstance.Transition.Execute` (`WindowTransition.cs:52`) → native driver (`WindowInstance.cs:137-164`) → runtime state commit + volatile snapshot publish (`WindowInstance.cs:54-63,119-120`) → `WindowFacade.Mode` (`WindowFacade.cs:24`) observed on Game thread → `WindowModeDeltaControl.PreTick` detects change and calls `Input.MouseDeltaControl()` (`InputModule.cs:541-548`) → `InputFacade.MouseDeltaControl` (`InputFacade.cs:278-283`) → `MouseState.MouseResetDelta()` + native reset callback.
Cursor mode path: `CursorState.SetCursorMode` (`CursorState.cs:147-171`) → `ICursorWindowServices.RequestCursorMode` → queue → platform drain → `CursorState.ApplyPlatformMode` → `CursorDeviceManager.SetMode` → `SilkNetCursorDevice.SetMode`; bound in `CursorModule.Activate` (`CursorModule.cs:366-368`).

### 6. Lifecycle / disposal order
- `RunShutdownPhase` reverse order (`EngineOrchestrator.cs:353`): Renderer → UI → Camera → Material → Texture → Mesh → Assets → Graphics → Shader → Cursor → Input → Window → Time → Configuration. Cursor unbinds cursor handlers (`CursorModule.cs:409-410`), Window stops accepting commands (`WindowModule.cs:473-474`).
- Render-affine modules are disposed on the Render thread inside `RenderThreadRuntime.Run` finally (`RenderThreadRuntime.cs:362-382`) via `orchestrator.RunRenderDisposedPhase` (`EngineBootstrap.cs:263`), gated by `DisposalAffinity` (`EngineOrchestrator.cs:489-516`; `UIModule.cs:33-36`).
- `RunDisposedPhase` requires verified runtime shutdown completion (`EngineOrchestrator.cs:415-419`) and Platform role (`:420`); reverse order again. Input disposes manager + backend (`InputModule.cs:574-592`), Cursor disposes manager (`CursorModule.cs:412-440`), Window disposes manager under Platform role (`WindowModule.cs:486-490`).

## Issues

### Major
1. **Native mouse-delta reset is never wired**
   Detail: `InputModule.Activate` binds the native reset callback to `_inputBackend.GetMouseResetDelta()?.MouseResetDelta()` (`TKingEngine.Modules\Input\InputModule.cs:487`), but `SilkNetInputBackend.GetMouseResetDelta()` always returns `null` (`TKingEngine.Infrastructure\Input\Integration\SilkNet\SilkNetInputBackend.cs:125-126`). Meanwhile `InputDeviceManager.AttachDevices` auto-detects the `IMouseDeltaReset` device (`TKingEngine.Modules\Input\Device\InputDeviceManager.cs:244`) and exposes `DeltaControl` (`:105`) but nothing ever calls it. Result: `SilkNetMouseDevice._skipNextDelta` (`...Devices\Mouse\SilkNetMouseDevice.cs:82,323-330`) is never set, so after a window/cursor mode change the next native MouseMove still reports a delta computed from the stale `_lastPosition` (`:290-298`) — the spike is only suppressed in the engine accumulator (`MouseState.cs:143`), not at the source.
   Location: `InputModule.cs:487`, `SilkNetInputBackend.cs:125-126`, `InputDeviceManager.cs:244,105`, `SilkNetMouseDevice.cs:323-330`.

2. **PreTick ordering makes the mode-change delta reset arrive too late**
   Detail: `InputManager` is registered for PreTick before `WindowModeDeltaControl` (`TKingEngine.Modules\Input\InputModule.cs:521-524`). `InputManager.PreTick` already runs `Analyzer.Update`, `Registry.Process` and `CommitFrame` (`Manager\InputManager.cs:253-266`) before the delta reset happens (`InputModule.cs:541-548`). Action maps evaluated in the mode-change frame therefore still see the transition spike; only the later game `Tick` sees the zeroed delta.
   Location: `InputModule.cs:521-524,541-548`, `InputManager.cs:253-266`, `EngineLifecycle.cs:240-246`.

3. **Cursor confinement is dead code**
   Detail: `CursorState.AttachConfinementCapability` (`TKingEngine.Modules\Curspr\State\CursorState.cs:128`) is never called anywhere in the repository; `_confinementCapability` stays null, so `ApplyConfinement` returns immediately (`:199-202`). `SilkNetCursorBackend.SupportsNativeConfinement` is hard-coded `false` (`TKingEngine.Infrastructure\Cursor\Integration\SilkNet\SilkNetCursorBackend.cs:84-85`). Consequently `CursorManager.PreTick` (`Curspr\Manager\CursorManager.cs:75-76`) is a no-op every frame.
   Location: `CursorState.cs:73,128,199-223`, `SilkNetCursorBackend.cs:84-85`, `CursorManager.cs:75-76`.

4. **UI has no input path at all**
   Detail: `UIManager.Render` consumes only the diagnostics snapshot (`TKingEngine.Modules\UserInterface\Manager\UIManager.cs:79-105`); `ImGuiContext.BeginFrame` sets only `DisplaySize` and `DeltaTime` (`TKingEngine.Infrastructure\ImGui\ImGuiContext.cs:41-53`) — no mouse/keyboard/scroll events are ever fed into ImGui IO, and both panels are drawn with `NoFocusOnAppearing | NoNav` (`Panels\LeftWing\LeftWing.cs:14-17`, `Panels\RightWing\RightWing.cs:16-18`). `GameContext.UI` (`TKingEngine.Composition\Game\Context\GameContext.cs:44`) therefore cannot react to input; the UI/Input coupling the architecture implies does not exist.
   Location: `UIManager.cs:79-105`, `ImGuiContext.cs:41-53`, `LeftWing.cs:14-17`, `RightWing.cs:16-18`.

5. **Thread-role enforcement is optional everywhere (`_threading` may be null)**
   Detail: role checks are written as `_threading?.RequireRole(...)` in `InputManager.PollPlatformDevices`/`ApplyPlatformInputEvent` (`TKingEngine.Modules\Input\Manager\InputManager.cs:173,179`), `InputFacade.RequireGameThread` (`Facade\InputFacade.cs:135-136`), `UIManager.Render`/`DisposeRenderResources` (`UserInterface\Manager\UIManager.cs:81,116`), `EngineLifecycle` phase dispatch (`Core\Lifecycle\EngineLifecycle.cs:212,242,260,276,294,315,324,345,376`), `WindowConfigurationService` (`Modules\Window\Config\WindowConfigurationService.cs:163,171,215,224`) and `WindowModule.Disposed` (`WindowModule.cs:486`). If the context is missing, the call silently executes on the wrong thread instead of failing. `EngineOrchestrator.RequireRoleIfAvailable` (`Core\Orchestrator\EngineOrchestrator.cs:619-623`) does the same for disposal phases.
   Location: as listed above.

6. **InputManager falls back to a direct state sink**
   Detail: `InputManager.Initialize` chooses `_state` as the sink when threading or the dispatcher is not bound (`TKingEngine.Modules\Input\Manager\InputManager.cs:144-148`). Native device callbacks then mutate `InputState`/`MouseState`/`KeyboardState` directly on the platform thread; those states have no synchronization (`State\Mouse\MouseState.cs:49-58,120-149`, `State\InputState.cs:122-138`) and are otherwise Game-thread-owned. This is a data-race path that only exists because wiring is assumed rather than enforced.
   Location: `InputManager.cs:144-148`, `MouseState.cs:120-149`, `InputState.cs:122-138`.

### Minor
7. **Platform delta time is discarded; dead result branches**
   Detail: `GameThreadRuntime.PostUpdate(double deltaTime, …)` never uses `deltaTime` (`Core\Loop\GameThreadRuntime.cs:188-209`); the game frame delta is recomputed from a stopwatch (`:454-457`). `PostUpdate` only returns `Accepted`/`Stopping` (`:208`), so the `Backpressure` and `Failed` branches in `EngineLoop.OnUpdate` (`Core\Loop\EngineLoop.cs:537-545`) are unreachable.
   Location: `GameThreadRuntime.cs:188-209,454-457`, `EngineLoop.cs:526-545`.

8. **Input transport has no backpressure and drops silently**
   Detail: `_inputMessages` is unbounded (`GameThreadRuntime.cs:41-47`), so a slow game thread grows the queue without bound; `PlatformInputEventSink.Post` ignores the returned `bool` (`PlatformInputEventSink.cs:41-48`) and `PostInputEvent` only logs a warning (`GameThreadRuntime.cs:222-224`).
   Location: `GameThreadRuntime.cs:41-47,211-227`, `PlatformInputEventSink.cs:41-49`.

9. **Game message queue drops window-config/action messages when full**
   Detail: `_messages` is bounded with `FullMode = Wait` (`GameThreadRuntime.cs:33-40`) but producers use `TryWrite`, so a full queue silently drops (`:230-251`); `PostWindowConfiguration` does not `_wake.Set()` (`:230-240`), unlike `Post` (`:243-251`), so a config change waits for the next scheduled tick.
   Location: `GameThreadRuntime.cs:33-40,230-251`.

10. **Provider string matching is inconsistent (case-sensitive vs case-insensitive)**
    Detail: `BootstrapConfigResolver` matches providers with exact `switch` values (`Root\Bootstrap\BootstrapConfigResolver.cs:107,118,129,138`) but validates compatibility with `OrdinalIgnoreCase` (`:164-166`); `InputBackendResolver.Resolve` matches `"SilkNet"` exactly (`Infrastructure\Input\Backend\Resolver\InputBackendResolver.cs:100`) and throws `NotSupportedException` (`:130-145`) while bootstrap throws `InvalidOperationException` (`:110,121,132`). `InputSettings` performs no validation (`Internal\Input\Settings\InputSettings.cs:11`).
    Location: as listed above.

11. **Hard backend coupling at the window/input seam**
    Detail: `IWindowInputContext` is an empty marker (`Internal\Window\InputContext\IWindowInputContext.cs:19`), and `SilkNetInputContext` casts it to `SilkNetWindowInputContext` (`Infrastructure\Input\Integration\SilkNet\SilkNetInputContext.cs:63`). A provider mismatch surfaces as `InvalidCastException`, not a diagnosable error; only bootstrap's compatibility check (`BootstrapConfigResolver.cs:156-179`) prevents it.
    Location: `SilkNetInputContext.cs:63`, `IWindowInputContext.cs:19`, `BootstrapConfigResolver.cs:156-179`.

12. **Cursor device fallback can violate platform affinity**
    Detail: when the platform request delegates are null, `CursorState.SetCursorMode` calls `_deviceControl.SetMode` directly (`Modules\Curspr\State\CursorState.cs:160-161`) and `ApplyConfinement` calls `_deviceControl.ConstrainPosition` (`:220-221`) — both would touch the native Silk.NET cursor from the Game thread. In the current wiring the delegates are always supplied (`CursorModule.cs:269-270`), so the fallback is an unused hazard.
    Location: `CursorState.cs:160-161,220-221`, `CursorModule.cs:263-271`.

13. **Queued platform commands can never be drained during shutdown**
    Detail: `ProcessPending` is only called from platform callbacks (`Core\Loop\EngineLoop.cs:453,520,609`), which stop when the window loop exits; `CursorModule.Shutdown` unbinds cursor handlers (`Modules\Cursor\CursorModule.cs:409-410`) before `WindowModule.Shutdown` stops accepting (`WindowModule.cs:473-474`), so already-queued cursor commands hit the "no active cursor owner" warning path (`WindowPlatformCommandQueue.cs:230-244`).
    Location: `EngineLoop.cs:453,520,609`, `CursorModule.cs:409-410`, `WindowModule.cs:473-474`, `WindowPlatformCommandQueue.cs:170-189,230-244`.

14. **Window module nulls its registry while facades remain reachable**
    Detail: `WindowModule.Disposed` sets `Registry = null!` and `Manager = null!` (`WindowModule.cs:492-493`), but `WindowFacade`/`CursorFacade` handed to the game stay alive (`Composition\Game\Context\GameContext.cs:34-35`); `WindowFacade` reads a delegate over the instance snapshot (`Modules\Window\Facade\WindowFacade.cs:23-27`), and any module-side `Registry.Get(...)` after disposal throws.
    Location: `WindowModule.cs:415-431,492-493`, `GameContext.cs:34-35`.

15. **Dead code / unused API surface**
    Detail: `WindowConfigurationService.ApplyMode` (`Modules\Window\Config\WindowConfigurationService.cs:287-296`) is never called; `RenderThreadRuntime.PostFrame` (`Core\Loop\RenderThreadRuntime.cs:151-164`) is never called by `EngineLoop`; `InputDeviceManager.AttachDeltaControl` (`Modules\Input\Device\InputDeviceManager.cs:290-310`) is never called; `CursorBackendContext.DeltaControl` (`Infrastructure\Cursor\Backend\Context\CursorBackendContext.cs:39`) is never consumed by `SilkNetCursorBackend` (`:77`).
    Location: as listed above.

16. **Namespace / directory inconsistencies**
    Detail: cursor implementation files live in `TKingEngine.Modules\Curspr\` but declare `TKingEngine.Modules.Cursor.*` (`CursorModule.cs:19-22`, `Curspr\State\CursorState.cs:12`, `Curspr\Device\CursorDeviceManager.cs:9`, `Curspr\Facade\CursorFacade.cs:7`, `Curspr\Manager\CursorManager.cs:4`); UI files live in `TKingEngine.Modules\UserInterface\` but declare `TKingEngine.UI` / `TKingEngine.UI.Manager` / `TKingEngine.UI.Facade` (`UIModule.cs:17`, `Manager\UIManager.cs:6`, `Facade\UIFacade.cs:4`); `InputDeviceType` lives in `Modules\Input\Device\Type\` but declares `TKingEngine.Modules.Device.Type` (`InputDeviceType.cs:1`); `IWindowInputContext` lives in `Internal\Window\InputContext\` but declares `TKingEngine.Internal.Window.Context.InputContext` (`IWindowInputContext.cs:1`); `InputConfig`/`InputSettings` live in `Internal\Input\Config|Settings` but declare `...Internal.Input.Backend.Config|Settings` (`InputConfig.cs:1`, `InputSettings.cs:1`); the threading contract is `TKingEngine.Internal.Core.Threading` (`IEngineThreadingContext.cs:1`) while its implementation is `TKingEngine.Core.Threading` (`EngineThreadingContext.cs:5`).
    Location: as listed above.

17. **Documentation drift in lifecycle comments**
    Detail: `WindowModule` XML says Config does nothing (`WindowModule.cs:58-61`) although `Configure` prepares configuration and binds services (`:232-248`); `CursorModule` says no configuration is performed (`CursorModule.cs:46-48`) although `Configure` stores the engine configuration (`:213-222`); `InputModule` says Config is skipped (`InputModule.cs:63-67`) although `Configure` builds `InputConfigurationService` (`:334-348`); `InputManager` PreTick docs claim "Device polling" (`Manager\InputManager.cs:229-231`) but polling happens on the platform thread (`InputModule.cs:568-569`, `EngineLoop.cs:524`).
    Location: as listed above.

### Info
18. **Runtime resources stay undisposed on failure paths**
    Detail: `EngineLoop.Run` disposes game/render/worker/threading only when `runtimeShutdownComplete` is true (`Core\Loop\EngineLoop.cs:386-406`); otherwise it logs that synchronization resources remain undisposed (`:402-406`). This is deliberate but leaves a leak on abnormal shutdown.
    Location: `EngineLoop.cs:369-406`.

19. **InputModule.Shutdown is empty**
    Detail: `Shutdown` performs nothing (`InputModule.cs:560-563`) and `InputManager.Dispose` does not clear the bound dispatcher or threading context (`Manager\InputManager.cs:292-305`); the platform dispatcher remains callable until `Disposed`, which relies on the queue write guard (`GameThreadRuntime.cs:216`).
    Location: `InputModule.cs:560-563`, `InputManager.cs:292-305`.

20. **Degenerate no-window path**
    Detail: when `IEngineLoopWindow` is null, `EngineLoop.Run` initializes lifecycle systems and returns (`EngineLoop.cs:280-285`) without Activate/Runtime registration — input devices would never be attached in that configuration.
    Location: `EngineLoop.cs:280-285`.

## Recommendations

1. **Wire the native mouse delta reset** — Return the actual `IMouseDeltaReset` from `SilkNetInputBackend.GetMouseResetDelta()` (the mouse device already implements it) or route `InputFacade.MouseDeltaControl` through `InputDeviceManager.DeltaControl`, so `_skipNextDelta` suppresses the first post-transition delta at the source.
2. **Reset mouse delta before input analysis** — Register `WindowModeDeltaControl` before `InputManager` in PreTick, or move the mode-change check to the head of `InputManager.PreTick`, so action maps never evaluate a transition spike.
3. **Make cursor confinement real or remove it** — Attach the backend capability in `CursorModule.Activate` and implement native confinement in `SilkNetCursorBackend`; otherwise delete `ICursorConfinementCapability`, `AttachConfinementCapability` and the confinement branch so the module's responsibility is honest.
4. **Define the UI input contract explicitly** — Either feed engine input into ImGui IO (mouse position, buttons, scroll, key events via a Game→Render input snapshot) through a dedicated contract, or document `IUI` as a read-only diagnostic overlay and remove the implied coupling from `GameContext`.
5. **Make the threading context mandatory** — Replace `_threading?.RequireRole(...)` with non-null fields plus `ArgumentNullException`/fail-fast binding in `InputManager`, `InputFacade`, `UIManager`, `EngineLifecycle`, `WindowConfigurationService`, `WindowModule` and `EngineOrchestrator`, so a missing context is a composition error rather than silent affinity loss.
6. **Remove the direct-state sink fallback** — `InputManager.Initialize` should throw when the platform dispatcher is unbound; the queue is the only legal sink, keeping `InputState` single-owner (Game thread).
7. **Give the input transport a policy** — Use a bounded channel with an explicit drop/coalesce policy and propagate the write result (or wake the game thread) so saturation is observable instead of silently growing memory.
8. **Normalize provider selection** — Use one case-insensitive comparison in bootstrap and resolvers, validate `InputSettings`/`WindowBackendSettings`/`CursorSettings` at construction, and throw one consistent exception type for unsupported providers.
9. **Replace the hard cast at the window/input seam** — Resolve the concrete input context through the provider's own service/factory (or extend `IWindowInputContext` with a typed accessor) so a mismatched provider produces a diagnosable error instead of `InvalidCastException`.
10. **Drain platform commands before unbinding owners** — Perform a final `ProcessPending()` drain in `WindowModule.Shutdown` before `CursorModule.Shutdown` unbinds handlers, and reject rather than warn on orphaned queued commands.
11. **Delete dead code and unused parameters** — Remove `WindowConfigurationService.ApplyMode`, `RenderThreadRuntime.PostFrame`, `InputDeviceManager.AttachDeltaControl` (or use it), `CursorBackendContext.DeltaControl`, and either use or drop `GameThreadRuntime.PostUpdate(deltaTime)` plus the unreachable `Backpressure`/`Failed` branches.
12. **Align namespaces with directories** — Rename `TKingEngine.Modules\Curspr` → `Cursor`, move UI namespaces to `TKingEngine.Modules.UserInterface`, `TKingEngine.Modules.Device.Type` → `TKingEngine.Modules.Input.Device.Type`, and reconcile `Internal.Window.Context.InputContext`, `Internal.Input.Backend.Config|Settings` and `Core.Threading` vs `Internal.Core.Threading`.
13. **Update lifecycle documentation** — Correct the Build/Config/Runtime doc comments in `WindowModule`, `CursorModule`, `InputModule` and `InputManager` to match the actual phase behavior and the platform-side polling location.
14. **Keep disposal ordering explicit** — Document and assert the dependency order (Cursor before Input before Window) in the disposal phases, and avoid nulling `Registry`/`Manager` while game-facing facades remain reachable.

## Summary

The input path is architecturally sound: Silk.NET events fire on the platform thread inside a Platform role scope, are converted to immutable `PlatformInputEvent`s by `PlatformInputEventSink`, queued through `GameThreadRuntime._inputMessages`, drained on the Game thread, applied to `InputState`, then analyzed/committed in `InputManager.PreTick`. Thread roles, provider selection from `boot/*.toml`, and module lifecycle ordering (Activate after window Load, disposal reverse order, Render-affine UI disposal on the render thread) are implemented consistently.

The real defects are at the edges: the native mouse-delta reset is never wired (`GetMouseResetDelta()` returns null and the auto-detected device reset is unused), the mode-change delta reset runs after input analysis, cursor confinement is dead code, and UI has no input path at all. Role enforcement is optional (`_threading?.RequireRole`), and `InputManager.Initialize` can fall back to mutating Game-owned state directly from the platform thread. Remaining items are transport/backpressure gaps, provider-casing inconsistency, a hard Silk.NET cast at the window/input seam, dead code, and namespace/directory drift.
