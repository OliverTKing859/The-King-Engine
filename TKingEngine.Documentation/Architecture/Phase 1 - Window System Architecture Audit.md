# TKE Window System Reconstruction - Phase 1
## Architecture Audit and Inventory

Status: Ist-Analyse only
Date: 2026-09-20

This report describes the repository state found during the Phase 1 audit. No
production code, project file, interface, class name, test, or dependency was
changed for this audit.

## Scope and Inventory

### Projects

| Area | Project | Window relevance |
|---|---|---|
| Public API | `TKingEngine.API` | `IWindow`, `WindowId`, `WindowMode`, `WindowState` |
| Engine modules | `TKingEngine.Modules` | `WindowRegistry`, `WindowInstance`, `WindowFacade`, `WindowContext` |
| Internal contracts | `TKingEngine.Internal` | `IWindowResource`, `IWindowContext`, platform, handle, input, config and settings contracts |
| Infrastructure | `TKingEngine.Infrastructure` | Backend, resolver, Silk.NET device, native handles, Windows/X11/Wayland adapters |
| Composition root | `TKingEngine.Root` | `WindowModule`, startup registration, module wiring and settings reload routing |
| Runtime | `TKingEngine.Core` | Reads `FramebufferExtent`, publishes `WindowResizedEvent`, drives window callbacks |
| Graphics | `TKingEngine.Graphics` | Graphics presentation and surface implementation; indirectly coupled to Window through Root/Infrastructure |
| Tests | `TKingEngine.Test` | Window mode API tests and Windows native integration tests; settings tests cover the general reload pipeline |

### Window files

Public API:

- `TKingEngine.API/Module/Window/IWindow.cs`
- `TKingEngine.API/Module/Window/WindowId.cs`
- `TKingEngine.API/Module/Window/WindowMode.cs`
- `TKingEngine.API/Module/Window/WindowState.cs`

Module layer:

- `TKingEngine.Modules/Window/Registry/WindowRegistry.cs`
- `TKingEngine.Modules/Window/Instance/WindowInstance.cs`
- `TKingEngine.Modules/Window/Facade/WindowFacade.cs`
- `TKingEngine.Modules/Window/Context/WindowContext.cs`

Internal layer:

- `IWindowResource`, `IWindowContext`
- `IWindowPlatform`, `WindowedWindowState`, `WindowPlatformMonitor`
- `INativeWindowHandle`, `IWindowInputContext`
- `WindowConfig`, `WindowBackendConfig`
- `WindowSettings`, `IWindowSettingsApplier`
- `WindowResizedEvent`

Infrastructure layer:

- `IWindowBackend`, `IWindowBackendResolver`, `WindowBackendResolver`
- `IWindowBackendServices`, `WindowBackendServices`, `WindowBackendContext`
- `SilkNetWindowConfig`, `SilkNetWindowBackend`, `SilkNetWindowDevice`
- `SilkNetWindowPlatform`, `SilkNetNativeWindowHandle`
- `WindowPlatformFactory`
- `WindowsWindowPlatform`
- `LinuxWindowPlatform`, `LinuxX11WindowPlatform`, `LinuxWaylandWindowPlatform`
- `SilkNetWindowInputContext`
- `SilkNetWindowContext` (currently an empty placeholder)

Composition and adjacent runtime:

- `TKingEngine.Root/Engine/Modules/WindowModule.cs`
- `GameCompositionBuilder` creates and registers the module
- `RuntimeSettingsApplyRouter` and `ExternalSettingsReloadPipeline` route live settings
- `GraphicsModule` consumes the window context, native handle and resize event
- `InputModule` consumes the window input context
- `CursorModule` consumes the window instance and size
- `EngineLoop` consumes `FramebufferExtent` and `WindowResizedEvent`

No `WindowModeRegistry` exists. No separate `WindowTransition`, `WindowedWindowState`
engine service, or mode strategy registry exists outside the internal platform
contract and the infrastructure implementations.

## A. Current Architecture

The effective construction path is:

```text
GameCompositionBuilder
  -> WindowModule(logger, SilkNetWindowConfig, RuntimeSettings.Window,
                  GraphicsSettings, RuntimeSettings.Graphics)
  -> WindowBackendServices.CreateResolver(...)
  -> WindowBackendResolver
  -> SilkNetWindowBackend
  -> SilkNetWindowDevice
  -> Silk.NET.Windowing.IWindow
```

The effective ownership path is:

```text
WindowModule
  owns -> WindowRegistry
    owns -> WindowInstance
      owns -> IWindowResource / SilkNetWindowBackend
        owns -> SilkNetWindowDevice
          owns -> Silk.NET window, input context and platform adapter
```

`WindowRegistry` allocates monotonically increasing `WindowId` values and stores
instances in a dictionary. `WindowModule.Wire()` creates one initial instance
and stores its id in `WindowModule.WindowId`. Other root modules use that legacy
single-window id rather than selecting windows through a game-facing service.

The target layering is therefore only partially present. The API and internal
contracts are separated, and platform code is behind `IWindowPlatform`, but
module logic is still assembled in Root and the infrastructure device contains
engine mode, state, settings and graphics-context decisions.

### Lifecycle observed

- `WindowModule.Build()` and `Config()` do not create resources.
- `WindowModule.Wire()` creates the resolver, registry and first backend/device.
- `Validate()` checks that the registry contains the first instance.
- `Activate()` is intentionally empty.
- `SilkNetWindowDevice` registers native callbacks during construction.
- `Loaded` creates the Silk.NET input context, applies the initial non-windowed mode and changes state to `Ready`.
- `Run()` changes state to `Active` and enters the Silk.NET loop.
- Resize can change state to `Suspended` or `Active`.
- Closing changes state through `Closing` to `Closed`.
- Registry disposal disposes all instances; `WindowInstance` delegates to its backend resource.

## B. Dependency Violations

### Project references

Actual project references relevant to Window are:

- `TKingEngine.API` references only `TKingEngine.Mathematics`.
- `TKingEngine.Internal` references `TKingEngine.API` and `TKingEngine.Mathematics`.
- `TKingEngine.Modules` references `TKingEngine.API`, `TKingEngine.Graphics` and `TKingEngine.Internal`.
- `TKingEngine.Infrastructure` references `TKingEngine.Graphics` and `TKingEngine.Internal`.
- `TKingEngine.Root` references API, Composition, Core, Graphics, Infrastructure, Internal, Mathematics and Modules.
- Tests reference API, Composition, Infrastructure, Internal and Root.

The target `API -> Modules.Window -> Internal.Window -> Infrastructure.Window`
is not represented as a project dependency chain. In particular, `Modules`
references `Graphics` directly, and `Infrastructure` references `Graphics`
directly. `Internal.Window` is a folder/namespace inside the broad Internal
project, not an independently enforced project boundary.

### Concrete violations

1. `WindowModule` in `TKingEngine.Root` directly uses `TKingEngine.Internal.Graphics.Config.GraphicsConfig` and `TKingEngine.Internal.Graphics.Settings.GraphicsSettings` in its fields, constructor and resolver setup. The composition root therefore owns a cross-subsystem Window dependency.
2. `WindowBackendServices`, `IWindowBackendServices` and `WindowBackendContext` carry `GraphicsConfig` and `GraphicsSettings` as Window backend construction dependencies.
3. `SilkNetWindowBackend` accepts `GraphicsConfig` and `GraphicsSettings` and forwards both to the Window device.
4. `SilkNetWindowDevice` directly imports `TKingEngine.Graphics.API.SilkNet.OpenGL.Settings.OpenGLSettings` and `TKingEngine.Graphics.API.SilkNet.Vulkan.Settings.VulkanSettings`.
5. `SilkNetWindowDevice` converts those concrete graphics setting types into Silk.NET `GraphicsAPI`, `ContextAPI`, `ContextProfile`, `ContextFlags` and `APIVersion`, and uses `GraphicsConfig.VSync` while constructing the native Window. This is a direct Window-to-Graphics API dependency, not merely a neutral surface exchange.
6. `TKingEngine.Infrastructure` has a project reference to the complete `TKingEngine.Graphics` project. The Window infrastructure consequently has access to the graphics implementation assembly rather than only a neutral presentation contract.
7. `TKingEngine.Modules` has a project reference to `TKingEngine.Graphics`, although the Window module itself does not need to own graphics implementation. This weakens the module boundary for all modules in that project.
8. `GraphicsModule` resolves `WindowModule`, obtains `IWindowContext`, native handles and `Size`, and creates `PresentationDescription`. This is a legitimate composition-side Window-to-Graphics bridge in concept, but it is currently performed in Root and uses a native-handle boundary instead of a clearly defined neutral surface contract.
9. `IWindowContext` is declared `public` inside `TKingEngine.Internal` and exposes `INativeWindowHandle` and input context. This allows an internal boundary to be publicly visible at the language level, even though assembly visibility is restricted by the project conventions.

There is no evidence of a direct `TKE.Graphics -> TKE.Infrastructure.Window`
project reference. The reverse coupling is the dominant problem.

## C. Responsibility Problems

### `WindowModule`

- Composes backend services and creates the resolver.
- Owns the registry and the primary-window id.
- Exposes the module's primary instance to other Root modules.
- Owns `WindowConfig` and mutable `WindowSettings` copies.
- Serializes settings through `ExportSettings()`.
- Parses settings through `ReloadSettings()`.
- Applies runtime diffs through `ApplyRuntimeSettings()`.
- Decides that `BorderlessWindowed` should be centered after a mode change.
- Knows graphics settings and graphics config solely to create a Window backend.

It is simultaneously a module lifecycle object, registry owner, settings
controller, reload participant and graphics-aware backend composer. Mode
application itself is delegated to the device, but mode policy and settings
policy are split between this class and the device.

### `WindowFacade`

The facade is a thin delegate around `IWindow`. It protects the concrete backend
from the module consumer but adds no domain behavior. It forwards every property,
operation and event, including `State`, `Run()` and `SetMode()`. It is useful as
an access boundary, but currently duplicates the complete public API and does
not hide the lifecycle details that the target model intends to keep internal.

### `WindowRegistry`

Responsibilities are mostly appropriate: id generation, indexing, lookup,
close request, removal and disposal. It does not contain resolver or backend
construction logic. Creation is injected through `Func<WindowId, IWindowResource>`.
However, `Create()` delegates to a factory that was assembled by `WindowModule`
around a resolver, so the registry is structurally capable of multiple windows
but has no typed creation request, per-window configuration or explicit lifecycle
policy. `Remove()` disposes an instance immediately while `Close()` only requests
close, leaving close/removal semantics separate and implicit.

### `WindowContext`

It is a thin wrapper around `IWindowContext` and forwards only native handle and
input access. It is module-layer plumbing rather than a domain context. The
underlying internal interface is public and exposes platform integration details.

### `WindowState`

This is an explicit lifecycle enum in the public API. Its values are used only
by the concrete device and facade consumers. `Created`, `Configured`, `Ready`,
`Active`, `Suspended`, `Closing`, `Closed` and `Disposed` describe engine/native
lifecycle phases rather than game-facing window presentation. This is a strong
candidate for an internal contract or for replacement by a smaller public
capability such as open/closed/minimized state.

### `WindowConfig`

The record is backend-independent in its fields, but is internal and consumed
by both composition and infrastructure. It combines creation geometry, title,
resizability and presentation mode. It is also the runtime settings snapshot
type used by Composition. The separation from `WindowSettings` is shallow:
both contain the same five values, with one immutable and one mutable form.

### `WindowSettings`

This is an internal mutable desired-state copy. It is created and mutated by
`WindowModule`, then passed to `IWindowSettingsApplier` implemented by
`SilkNetWindowDevice`. It is not a backend-specific setting despite being used
as a live-application contract. It duplicates `WindowConfig` and has no
transition result, validation result or baseline/restore model.

### `WindowBackendConfig` and `SilkNetWindowConfig`

`WindowBackendConfig` is a marker base class used only to select a backend by
runtime type. `SilkNetWindowConfig` contains no data. The resolver has a hard-
coded type switch for `SilkNetWindowConfig`; this is backend selection logic,
not Window-domain behavior. The type is infrastructure/composition plumbing,
not a meaningful Window configuration object.

### `SilkNetWindowDevice`

Current responsibilities:

- Creates the Silk.NET native window.
- Converts graphics settings into Silk.NET graphics context settings.
- Applies title, initial size, VSync, border and API options.
- Owns Window identity and public Window state.
- Bridges Silk.NET callbacks to engine events.
- Creates and owns the input context.
- Tracks client and framebuffer extents.
- Tracks focus, pending resize and minimized state.
- Applies live settings.
- Captures windowed geometry and delegates mode application.
- Handles `Run`, `Close`, `Center`, native handle access and disposal.

Window-domain responsibilities are identity, extents, lifecycle events and
desired mode. Infrastructure responsibilities are Silk.NET creation, callback
translation, native input creation and native disposal. Graphics responsibilities
are the concrete API selection and VSync/context construction, which should not
be here. Settings responsibilities are title/size/resizable/mode live apply,
which should be separated from the native device or expressed through a narrow
engine transition/apply contract.

### `SilkNetWindowPlatform`

This adapter maps all five TKE modes to Silk.NET operations and monitor geometry.
It is infrastructure, but it still contains TKE mode semantics in its switch.
The target allows infrastructure to provide native capabilities; it should not
be the owner of the meaning of `BorderlessFullscreen`, `Fullscreen`, or
`ExclusiveFullscreen`.

### `WindowsWindowPlatform`

This class contains Win32 style capture/restoration, `SetWindowPos`, monitor
selection, fullscreen detachment and borderless bounds. It is correctly
platform-specific for the mechanics, but currently decides substantial mode
behavior and stores the native baseline. The target engine transition should
decide the requested transition while this adapter executes a neutral native
operation plan.

### `LinuxWindowPlatform`, `LinuxX11WindowPlatform`, `LinuxWaylandWindowPlatform`

These select and execute Linux-native capabilities. X11 manipulates Motif
decoration hints and geometry. Wayland rejects `BorderlessFullscreen` because
the compositor controls global geometry. These are valid infrastructure
capability differences, but mode support and policy are encoded directly in
the platform implementations rather than reported through a capability model.

### `WindowModeRegistry`

No such class exists. Mode lookup and semantics are distributed between
`SilkNetWindowDevice`, `SilkNetWindowPlatform`, `WindowsWindowPlatform`,
`LinuxX11WindowPlatform` and `LinuxWaylandWindowPlatform`.

## D. Public API Problems

### `IWindow`

| Member | Actual use | Assessment |
|---|---|---|
| `Id` | Registry, runtime resize event, tests | Neutral identity; useful at engine boundary and potentially game-facing for multi-window selection |
| `ClientExtent` | Device/facade; no observed game use | Neutral measurement, but not consumed by current game code |
| `FramebufferExtent` | `GraphicsModule`, `EngineLoop`, resize event | Engine/graphics boundary data; likely engine-facing rather than game-facing |
| `Size` | Cursor, Graphics activation, tests | Game-relevant logical window size; plausible public API |
| `IsOpen` | Device/facade and runtime control | Simple game-facing status; public exposure is reasonable |
| `IsFocused` | Device/facade; no observed consumer | Potentially game-facing, but currently unused outside the implementation |
| `IsMinimized` | Device, EngineLoop resize event | Runtime/graphics state; may be useful to game but currently primarily engine-internal |
| `HasPendingResize` | Device/facade; no observed consumer | Downstream-consumption bookkeeping; internal lifecycle detail and likely not public |
| `Mode` | Settings apply, tests, persistence | Game-facing desired presentation mode is plausible; native transition details are not public |
| `State` | Device/facade and validation docs | Internal lifecycle state; target principle says public API must not expose it |
| `Run()` | Root/bootstrap execution | Composition/root concern, not a normal game-facing Window operation |
| `Close()` | Registry, bootstrap, tests | Useful request capability, though shutdown ownership should remain engine-defined |
| `Center()` | Settings special case, tests/implementation | Convenience operation; could be public, but monitor semantics are infrastructure-specific |
| `SetMode()` | Runtime settings, tests | Domain operation, plausible game-facing API if transitions are defined by the engine |
| `Loaded` | Root/bootstrap and device initialization | Engine lifecycle hook; should not necessarily be part of the game-facing Window API |
| `Updated` | Engine loop/bootstrap integration | Runtime loop implementation detail; not a stable game Window contract |
| `Rendered` | Engine loop/bootstrap integration | Runtime loop implementation detail; not a stable game Window contract |
| `OnClose` | Shutdown orchestration | Engine lifecycle hook; should be internal or exposed through a higher-level lifecycle service |
| `OnResize` | Graphics resize and runtime event bridge | Engine boundary event; public exposure is questionable without a neutral resize model |

`IWindow` therefore mixes four contracts: game-visible window properties,
engine lifecycle, native loop integration and graphics resize plumbing. The
facade does not reduce that mix; it mirrors it.

### Other public API elements

- `WindowId` is a neutral value identity and is appropriate for registry and future multi-window selection. Its current numeric allocation is engine-owned.
- `WindowMode` is a neutral desired presentation enum and belongs at an engine/game boundary, but `ExclusiveFullscreen` is currently accepted by the API while unsupported by the active backend.
- `WindowState` is not needed by the observed game-facing consumers and exposes internal lifecycle phases. It is a likely public API problem.
- There is no public `WindowConfig` or `WindowSettings` in `TKingEngine.API`; both are internal. This is consistent with the intended public/internal split, although `WindowConfig` currently crosses too many internal layers.

## E. Window Mode Problems

The mode enum currently defines five values:

- `Windowed`
- `BorderlessWindowed`
- `BorderlessFullscreen`
- `Fullscreen`
- `ExclusiveFullscreen`

`WindowModeTests` verifies only enum shape, names and inequality. The actual
semantics are implemented in infrastructure:

| Mode | Current implementation |
|---|---|
| `Windowed` | `SilkNetWindowPlatform.ApplyMode`; Windows adapter leaves fullscreen, restores native styles, applies logical position/size and border; X11 restores hints |
| `BorderlessWindowed` | Silk.NET normal state, hidden border and logical windowed geometry; Windows captures/removes native styles |
| `BorderlessFullscreen` | Silk.NET normal state plus hidden border and monitor bounds; Windows uses Win32 style removal and monitor bounds; X11 uses Motif hints and monitor geometry; Wayland rejects it |
| `Fullscreen` | Silk.NET `WindowState.Fullscreen`; Windows prepares logical geometry and checks fullscreen activation; X11 delegates to Silk.NET |
| `ExclusiveFullscreen` | Rejected by `SilkNetWindowDevice` constructor and platform with `NotSupportedException`; no display mode change exists |

Current native decisions:

- Window styles: `WindowsWindowPlatform` and X11 Motif hints.
- Window bounds: `WindowsWindowPlatform`, `LinuxX11WindowPlatform`, and the generic Silk.NET platform.
- Display mode: no TKE implementation; exclusive fullscreen is unsupported.
- Monitor information: Silk.NET monitor data on generic/X11 paths; Win32 `MonitorFromWindow` and `GetMonitorInfoW` on Windows.
- Fullscreen logic: `SilkNetWindowDevice` initiates mode changes; platform adapters prepare and restore native state.
- Borderless logic: predominantly infrastructure platform adapters.

The engine does not have a mode registry, transition planner, capability query,
or mode policy object. Silk.NET is therefore not merely a native capability
provider; it contains the central mode switch and mode application behavior.

## F. Transition Problems

There is a partial transition mechanism, but no explicit transition model.

Existing baseline/state behavior:

- `WindowedWindowState` stores position and size captured from the native window.
- `SilkNetWindowDevice` captures that state when leaving a windowed mode.
- Windows stores native style and extended style in `NativeWindowedState`.
- X11 stores original Motif decoration hints.
- Platform adapters restore these values when returning to a windowed mode.
- `PrepareSilkFullscreenTransition()` restores logical windowed geometry before entering fullscreen so Silk.NET records a usable windowed baseline.

Existing apply path:

```text
WindowModule.ApplyRuntimeSettings
  -> IWindow.SetMode
  -> SilkNetWindowDevice.SetMode
  -> SilkNetWindowDevice.Apply
  -> IWindowPlatform.ApplyMode
  -> OS/Silk.NET operations
```

Missing or implicit pieces:

- No explicit `Reset`, `Restore`, `Baseline`, `TransitionResult` or failure rollback contract.
- No engine-owned mode transition state machine.
- No distinction between desired state, current state and native-applied state beyond fields in the device/adapters.
- `WindowSettings` and `WindowConfig` duplicate desired values.
- `SetMode()` reconstructs settings using `windowedState.Size` and `Mode != Fullscreen` as the resizable value, rather than using a complete authoritative runtime settings snapshot.
- `WindowModule` special-cases centering for `BorderlessWindowed`.
- Unsupported mode behavior is discovered during native application rather than through a capability contract.
- Resize and monitor changes are handled by callbacks and platform side effects, not a domain transition service.
- On a failed apply, the device does not expose a structured transition result to the module; exceptions are the rollback signal.

The current implementation has useful restore mechanics, especially on Windows,
but they are infrastructure-owned and implicit rather than an engine transition
model.

## G. Graphics Boundary Problems

### Window to Graphics

The strongest coupling is native window creation:

```text
WindowModule
  -> GraphicsSettings / GraphicsConfig
  -> SilkNetWindowBackend
  -> SilkNetWindowDevice
  -> OpenGLSettings / VulkanSettings
  -> Silk.NET GraphicsAPI and WindowOptions.API
```

Exact types and locations:

- `TKingEngine.Root.Engine.Modules.WindowModule`: fields and constructor parameters `GraphicsSettings`, `GraphicsConfig`.
- `TKingEngine.Infrastructure.Window.Backend.Services.IWindowBackendServices`: `CreateResolver` accepts both graphics types.
- `WindowBackendServices` and `WindowBackendContext`: retain both types.
- `WindowBackendResolver`: forwards `context.RendererConfig` and `context.GraphicsSettings`.
- `SilkNetWindowBackend`: constructor accepts both types.
- `SilkNetWindowDevice`: imports `TKingEngine.Graphics.API.SilkNet.OpenGL.Settings` and `...Vulkan.Settings`; switches on concrete settings and constructs Silk.NET `GraphicsAPI`; uses `GraphicsConfig.VSync` in `WindowOptions`.

This means Window chooses the graphics API/context during native window
construction. It is not merely receiving neutral surface requirements.

### Graphics to Window

The current reverse flow is:

- `GraphicsModule.Wire()` resolves `WindowModule`, gets the primary `WindowInstance`, subscribes to `IWindow.OnResize` and calls `Manager.Resize` using `FramebufferExtent`.
- `GraphicsModule.Activate()` obtains `INativeWindowHandle` from `WindowContext`, converts it into `GraphicsNativeWindowHandle`, and builds a `PresentationDescription`.
- `EngineLoop` reads `FramebufferExtent` for frame dimensions and publishes `WindowResizedEvent`.
- `GraphicsModule` therefore depends on Window context and native surface data, while Window independently depends on graphics configuration.

### Extents, resize, swapchain and surface

- `ClientExtent` and `FramebufferExtent` are both populated from Silk.NET `window.Size`; no separate framebuffer-size callback or pixel-ratio calculation is present.
- `Size` aliases `ClientExtent`.
- `OnResize` updates both extents, marks `HasPendingResize`, calls the subscriber, then clears the flag.
- `GraphicsModule` converts `FramebufferExtent` to `GraphicsExtent2D` for manager resize.
- `GraphicsModule.Activate()` uses `window.Size`, not `FramebufferExtent`, for initial `PresentationDescription` extent.
- `GraphicsNativeWindowHandle` and `PresentationDescription` form the native-handle surface boundary consumed by Graphics.
- Swapchain/surface implementation belongs to `TKingEngine.Graphics`; Window does not directly create a swapchain, but Window creates the API context and supplies the native handle.
- `GraphicsSettings` and `GraphicsConfig` are passed into Window, violating the desired one-way boundary. `Window` should expose neutral surface/native capability data; Graphics should own API settings, device, surface and swapchain policy.

## H. Configuration / Settings Problems

### Creation and ownership

- TOML is mapped by `EngineSettingsMapper.MapWindow()` into internal `WindowConfig`.
- `RuntimeSettingsState` owns the immutable `WindowConfig` snapshot beside `GraphicsConfig`.
- `GameCompositionBuilder` passes `RuntimeSettings.Window` to `WindowModule`.
- `WindowModule` copies it into mutable internal `WindowSettings` and retains the original `WindowConfig`.
- `WindowModule` also receives backend marker settings and graphics settings from the composition root.

### Export, reload and live apply

`WindowModule.ExportSettings()` creates a `ConfigurationData` tree containing
title, dimensions, resizability and the current mode. The mode is read from the
primary live window when a registry exists, otherwise from `WindowSettings`.

`WindowModule.ReloadSettings()`:

1. Creates a candidate `WindowSettings` with defaults.
2. Reads `Window.*` values from `ConfigurationData`.
3. Validates positive dimensions and parses `WindowMode`.
4. Compares the candidate to the module's mutable settings.
5. Calls `IWindowSettingsApplier.Apply(candidate)` on the primary window.
6. Commits both mutable settings and `WindowConfig` after apply.

The current external reload pipeline is:

```text
Engine.toml watcher
  -> load / parse / map / validate
  -> RuntimeSettingsState candidate
  -> RuntimeSettingsDiffCalculator
  -> SettingsReloadPolicyResolver
  -> RuntimeSettingsApplyRouter
  -> WindowModule.ApplyRuntimeSettings
```

All five Window paths are classified as hot reload. `ApplyRuntimeSettings()`
applies mode with `SetMode()`, centers only `BorderlessWindowed`, applies other
settings through `IWindowSettingsApplier`, then commits the module copies.

### Problems

- `WindowConfig`, `WindowSettings` and `RuntimeSettingsState.Window` overlap.
- `WindowModule` owns file-facing export/reload and native runtime application.
- The live applier contract is internal but implemented by the concrete Silk.NET device.
- Runtime settings are applied only to `WindowModule.WindowId`, not to all registered windows.
- The mode apply order and geometry side effects are split between Root, device and platform.
- A failed native apply is caught by the router, but there is no explicit candidate/native rollback protocol.
- Settings persistence is otherwise centralized in `SettingsWriter`, which is preferable to the module export path, so there are currently two persistence/application concepts.
- `GraphicsConfig` is present in the Window creation and settings composition despite the target boundary requiring Window independence from Graphics settings.

## I. Registry / Resolver Problems

### Who creates Windows?

`WindowModule.Wire()` creates a `WindowBackendResolver` through
`IWindowBackendServices`, creates a `WindowRegistry` with a factory closure, and
calls `Registry.Create()`. `WindowRegistry.Create()` allocates the id and calls
the injected factory. The factory calls `resolver.Resolve(id, backendSettings,
windowConfig)`. The resolver creates `SilkNetWindowBackend`, which creates the
`SilkNetWindowDevice`, which creates the Silk.NET native window.

### Who knows what?

- `WindowRegistry` knows only `WindowId`, `IWindowResource` factory and instances. It does not know the resolver or backend settings directly.
- `WindowModule` knows the resolver, backend marker settings, WindowConfig, WindowSettings, GraphicsConfig, GraphicsSettings and primary WindowId.
- `WindowBackendResolver` knows backend marker settings and the concrete `SilkNetWindowConfig` type. It selects the backend.
- `WindowBackendContext` knows WindowConfig plus GraphicsConfig and GraphicsSettings.
- `SilkNetWindowBackend` knows how to construct the concrete device from all those values.
- `SilkNetWindowDevice` knows the concrete graphics settings types, WindowConfig, GraphicsConfig and native platform adapter.

### Ownership

- `WindowModule` owns the registry.
- `WindowRegistry` owns `WindowInstance` wrappers.
- `WindowInstance` owns/disposes the `IWindowResource` backend.
- `SilkNetWindowBackend` owns the `SilkNetWindowDevice` through the returned interface and disposes it.
- `SilkNetWindowDevice` owns the Silk.NET window, native input context and platform adapter reference.
- `WindowId` is allocated and owned logically by the registry; the backend/device stores the value.
- No module disposes another module's registry, although Root modules access its window context.

The registry is not itself a resolver. The actual architectural issue is that
the module assembles a resolver-based factory and has to retain backend and
graphics construction concerns in order to create the registry.

### Multiple windows and startup window

The data structures support multiple independent windows: `WindowRegistry` can
create, find, close and remove multiple ids, and the native integration test
creates two devices with independent HWNDs. The current composition path creates
one window only and all Root consumers use `WindowModule.WindowId`.

There is no startup/splash-window type, policy or dedicated creation path. A
startup window would currently be another registry instance, but Root modules,
Graphics activation, Input and Cursor are hard-wired to the primary id. A proper
startup window therefore requires an explicit role/ownership model and a
transition from startup to game window; that model does not exist in Phase 1.

## J. Test Inventory

### `WindowModeTests.cs`

Category: API / Mode contract.

- `DefinesTheFiveIndependentModes`: checks there are exactly five enum values and all expected values exist.
- `BorderlessFullscreenIsNotAnAliasForFullscreen`: checks enum value identity only.
- `UsesTheCurrentBorderlessFullscreenName`: checks enum naming and rejects `Borderless`.

These tests validate public enum shape, not mode behavior, native styles,
monitor bounds, transitions, capabilities or settings.

### `WindowsWindowIntegrationTests.cs`

Categories: Infrastructure / Silk.NET / Mode / Transition / multi-window /
Windows native integration.

- `NativeBorderlessWindowedAndBorderlessFullscreenKeepTheSameHwnd`: concrete `SilkNetWindowDevice`, Win32 styles, HWND identity, monitor bounds and restoration.
- `TwoNativeWindowsKeepIndependentHandles`: two concrete devices, independent HWNDs, independent modes and nested execution.
- `NativeFullscreenRestoresWindowedModeAndHandle`: native fullscreen transition, restoration and handle identity.
- `BorderlessFullscreenAndFullscreenRemainDistinctModes`: repeated concrete transitions among all supported non-exclusive modes.
- `ExclusiveFullscreenIsNotReportedAsSupportedByCurrentBackend`: current backend rejection and unchanged mode.
- `BorderlessFullscreenFollowsTheSecondPhysicalMonitor`: Win32 monitor movement, resize callback polling, borderless bounds and DPI-observable behavior.

These tests are tightly coupled to `SilkNetWindowDevice`, Vulkan graphics
settings, internal `WindowConfig`, Win32 P/Invoke constants, HWND/style details
and the current infrastructure implementation. They test valuable observable
native behavior, but several assertions encode the current Windows/Silk.NET
implementation rather than a backend-neutral Window contract.

### Settings tests

The `TKingEngine.Test/Infrastructure/Config` suite contains tests for the
general settings loader, parser, mapping, validation, diff, policy, watcher,
writer, runtime snapshot, apply routing, recreation and external reload flow.
They are not Window-specific by filename, but the mapping/diff/policy/writer
paths contain Window fields and mode serialization. Their architectural value
is split:

- API/data contract: settings mapping, validation and diff tests.
- Configuration infrastructure: loader, parser, watcher, debounce, writer and file tests.
- Runtime settings: snapshot, policy, apply-routing and external-pipeline tests.
- Window integration relevance: only where the test injects or asserts `WindowModule` application.

No dedicated tests were found for `WindowModule.ExportSettings`,
`WindowModule.ReloadSettings`, `WindowModule.ApplyRuntimeSettings`,
`IWindowSettingsApplier` behavior, registry lifecycle, `WindowFacade` delegation,
public `IWindow` semantics, Linux/X11/Wayland behavior, or a backend-neutral
transition planner.

### Test architecture assessment

- There are no redundant Window tests at the public API level beyond enum-shape checks.
- The native integration tests are implementation-detail-heavy but currently provide the only meaningful mode/transition coverage.
- The tests assume concrete Silk.NET creation and graphics settings, so a later boundary reconstruction must preserve their observable behavior while moving most assertions toward fake platform capabilities and neutral engine contracts.
- `ExclusiveFullscreen` is tested as unsupported behavior, not as an engine mode transition or capability negotiation.

## K. Reconstruction Plan

The following is a recommended order for later phases. It is not implemented by
this audit.

### Phase 2: Freeze and clarify contracts

1. Decide which `IWindow` members are genuinely game-facing and which belong to internal lifecycle/runtime contracts.
2. Keep `WindowId`, logical size, open/focus/minimized status and desired `WindowMode` only if consumers require them.
3. Move `WindowState`, loop callbacks, `HasPendingResize`, native handle and input access behind internal contracts or dedicated runtime services.
4. Define a neutral surface/extent handoff for Graphics without passing `GraphicsConfig`, `GraphicsSettings` or concrete graphics API settings into Window.
5. Decide whether `WindowConfig` is an internal engine configuration, a composition DTO, or both, and eliminate the current duplicate with `WindowSettings` in a later phase.

### Phase 3: Separate engine mode and transition semantics

1. Introduce an engine-owned mode model/registry or equivalent explicit policy for the five modes.
2. Introduce an engine-owned transition coordinator with desired mode, current mode, windowed baseline and structured apply result.
3. Define native capability operations such as apply decoration, apply bounds, enter/leave fullscreen, capture/restore baseline and query monitor data.
4. Keep Win32/X11/Wayland P/Invoke and Silk.NET calls in infrastructure adapters.
5. Make unsupported Wayland and exclusive fullscreen behavior explicit capabilities rather than scattered exceptions.
6. Preserve the existing Windows baseline restoration behavior as behavioral acceptance criteria.

### Phase 4: Rebuild backend composition without Graphics coupling

1. Replace `WindowBackendConfig` marker selection with a narrow backend factory/registration boundary owned by composition/infrastructure.
2. Remove Graphics settings from `WindowBackendContext`, `IWindowBackendServices`, `WindowBackendResolver`, `SilkNetWindowBackend` and `SilkNetWindowDevice`.
3. Move graphics API/context creation to the Graphics module/backend. Window should provide a native surface handle or neutral surface descriptor after initialization.
4. Keep `GraphicsModule` as the adapter from Window surface data to Graphics presentation data.
5. Enforce dependency direction with project references after code boundaries are stable.

### Phase 5: Clarify registry and ownership

1. Keep `WindowRegistry` as an index/owner, not a resolver.
2. Give creation a typed per-window request/configuration and explicit role if startup/splash windows are required.
3. Remove the Root-wide `WindowId` singleton assumption from Input, Cursor, Graphics and loop composition where multi-window behavior is intended.
4. Define close versus remove versus dispose semantics.
5. Add registry and multi-window tests at the neutral engine boundary.

### Phase 6: Rework settings and reload

1. Establish one authoritative desired Window settings model.
2. Keep mapping, validation, diff and persistence in configuration/composition infrastructure.
3. Route a validated Window settings change to the engine transition/settings service, not directly to the Silk.NET device.
4. Apply title, dimensions, resizability and mode through separate capabilities or one explicit atomic operation with rollback semantics.
5. Define behavior for multiple windows and startup windows during reload.
6. Add tests for export, reload, apply failure, rollback, mode changes and settings commit ordering.

### Phase 7: Reclassify tests

1. Preserve native Windows tests as backend acceptance tests.
2. Add engine-level fake-platform tests for every mode and transition pair that the engine promises.
3. Add public API tests for only the retained game-facing contract.
4. Add Linux capability tests where feasible without requiring a live desktop session.
5. Remove or rewrite tests only after replacement behavior is defined; Phase 1 intentionally makes no test changes.

## Summary of Required Future Changes

The current system already has useful building blocks: a neutral `WindowId`, a
registry capable of multiple resources, backend-neutral handle contracts,
platform-specific adapters, baseline restoration mechanics and a typed settings
reload pipeline. The main reconstruction need is ownership, not a wholesale
loss of behavior.

The concrete future corrections are:

- Move Window mode meaning and transition orchestration into the engine module layer.
- Keep native styles, monitor APIs, X11 hints, Wayland restrictions and Silk.NET calls in infrastructure capability adapters.
- Remove Window's direct dependency on Graphics API settings and the Graphics project where possible.
- Reduce the public API so internal lifecycle and loop details are not exposed as game-facing Window behavior.
- Make one component own desired Window settings and one component own live transition/application.
- Keep the registry an index/owner and keep resolver/factory composition outside it.
- Replace the primary-window-only assumption before introducing startup/splash or real multi-window composition.
- Preserve current native behavior with backend acceptance tests while adding backend-neutral engine tests.
