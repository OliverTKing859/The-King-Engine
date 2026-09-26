# TKE Threading Graphics / Platform Boundary - Phase 3.5

**Status:** Verbindliche Analyse und Architekturentscheidung fuer Phase 4

**Stand:** 2026-09-26

**Regel:** Diese Phase implementiert keinen Render Thread und veraendert keine Runtime-Ownership.

## 1. Purpose

Diese Analyse klaert die Grenze zwischen dem nativen Window-/Plattformbesitzer und dem kuenftigen Renderbesitzer. Sie basiert auf dem aktuellen Repository-Code, dem Phase-1-Blueprint und der Phase-3-Game-Thread-Dokumentation.

Die wichtigste Unterscheidung lautet:

```text
CPU-Thread-Ownership != GPU-Queue-Ownership
```

Eine Vulkan Graphics Queue oder Present Queue ist kein eigener Engine-Thread. Im aktuellen TKE werden beide von der physischen Window-Callback-Ausfuehrung verwendet.

## 2. Current Graphics / Platform Architecture

Der aktuelle Aufbau ist:

```text
EngineBootstrap.Build
  -> WindowModule.Wire
     -> WindowInstanceFactory
        -> SilkNetWindowBackend
           -> SilkNetWindowDevice
              -> Silk.NET IWindow

Window Loaded callback
  -> EngineBootstrap loaded handler
     -> Activate / Runtime registration
     -> EngineLoop.OnLoad
        -> EngineLifecycle.InitializeAll
           -> GraphicsManager.Initialize
              -> VulkanBackend.Initialize
                 -> VulkanContext
                    -> Vulkan instance
                    -> Vulkan surface
                    -> physical/logical device
                    -> swapchain
                    -> command/sync/render resources

Window Update callback
  -> EngineLoop.OnUpdate
     -> platform pump/input poll
     -> GameThreadRuntime.PostFrame

Window Render callback
  -> EngineLoop.OnRender
     -> logical ThreadRole.Render
     -> EngineLifecycle.Render
        -> RendererManager.Render
           -> GraphicsManager.CreateCommandEncoder
           -> GraphicsManager.Submit
              -> VulkanPresenter.Present
                 -> VulkanContext.Execute
                    -> Acquire -> Record -> QueueSubmit -> QueuePresent
```

Der aktuelle Renderer ist ein serieller Legacy-Bridge-Adapter. `RendererManager` liest die Game-to-Render-Submission-Queue auf dem Render-Callback und schreibt seine eigene RenderQueue. Die Queue ist bounded und gerichtet, aber der Render-Callback besitzt noch keinen eigenen OS-Thread.

## 3. Current Threading Context

### 3.1 Physischer Kontext

`SilkNetWindowDevice` speichert beim Konstruktor `Thread.CurrentThread` als `ownerThread`. Der Device- und der Silk.NET-Windowzugriff pruefen diesen Thread bei jeder relevanten Operation. `EngineLoop.Run` ruft `window.Run()` innerhalb eines `ThreadRole.Platform`-Scopes auf.

Damit ist der aktuelle physische Runtime-Kontext:

```text
Silk.NET Window owner thread
  = Platform role owner
  = historischer Main / callback thread
  = aktueller physischer Render-Ausfuehrungskontext
```

### 3.2 Logische Rollen

- `ThreadRole.Platform`: native Window-Callbacks, Plattform-Command-Pump und Window-State-Zugriffe
- `ThreadRole.Game`: dedizierter Game OS-Thread aus Phase 3
- `ThreadRole.Render`: aktuell nur ein logischer Scope um `EngineLoop.OnRender`; kein eigener OS-Thread
- `ThreadRole.Worker`: keine produktive Render-/Graphics-Ausfuehrung

`ThreadRole.Render` beweist im aktuellen Zustand daher keine physische Render-Thread-Affinitat. Das ist fuer Phase 4 eine zwingende Migrationsgrenze.

## 4. Actual Operation Inventory

| Operation | Klasse / Methode | Aufrufer | Current context | Current owner | API / Affinity | Lifecycle |
|---|---|---|---|---|---|---|
| Window create | `SilkNetWindowDevice..ctor` | `WindowInstanceFactory` in `WindowModule.Wire` | Platform scope | Window-/Platform-Owner | Silk.NET `Window.Create`; creating thread stored as owner | Wire |
| Window run | `SilkNetWindowDevice.Run` | `EngineLoop.Run` | Platform owner thread | Window device | explicit owner-thread check; Silk.NET loop | Runtime start |
| Window update | `SilkNetWindowDevice.OnWindowUpdate` -> `EngineLoop.OnUpdate` | Silk.NET | Platform | Window/Platform | synchronous callback | Runtime |
| Input poll | `SilkNetWindowDevice` through adapter -> `InputManager.PollPlatformDevices` | `OnUpdate` | Platform | Input device boundary | platform-affine device access | Runtime |
| Game frame | `GameThreadRuntime.ProcessFrame` | platform message boundary | Game | Game | `EngineLifecycle` requires Game | Runtime |
| Window render callback | `SilkNetWindowDevice.OnWindowRender` -> `EngineLoop.OnRender` | Silk.NET | Platform OS thread plus logical Render scope | current serial render path | no separate OS render owner | Runtime |
| Renderer update/render | `RendererManager.Render` | `EngineLifecycle.Render` | current physical Platform thread, logical Render | Renderer manager / current serial path | `RequireRole(Render)` only | Runtime |
| Native handle read | `SilkNetWindowDevice.GetNativeHandle` -> `SilkNetWindowPlatform.GetNativeHandle` | `GraphicsModule.Activate` | Platform | Window/Platform | explicit owner-thread check | Activate |
| Graphics backend creation | `GraphicsModule.Activate`, resolver | module activation | Platform | Graphics manager/backend during current path | no graphics affinity check in current code | Activate |
| Graphics initialization | `GraphicsManager.Initialize` -> `VulkanBackend.Initialize` | `EngineLifecycle.InitializeAll` | Platform callback | Graphics manager/backend | current implementation has no separate render owner | Loaded |
| Command encoding | `GraphicsManager.CreateCommandEncoder` | `RendererManager.Render` | current Platform thread, logical Render | Graphics device | Vulkan object access, no TKE affinity check | Render |
| Submit/present | `GraphicsManager.Submit` -> `VulkanPresenter.Present` | `RendererManager.Render` | current Platform thread, logical Render | Vulkan presenter / queues | Vulkan `QueueSubmit` and `QueuePresent` | Render |
| Resize notification | `SilkNetWindowDevice.OnWindowResize` -> `EngineLoop.OnResize` | Silk.NET | Platform | Window first, then Graphics callback | synchronous EventBus; no cross-thread queue | Runtime |
| Graphics resize | `GraphicsManager.Resize` -> `VulkanBackend.Resize` | Graphics EventBus handler | Platform in current serial loop | Vulkan presenter/swapchain manager | not safe for concurrent future render use | Runtime |
| Fullscreen | `WindowPlatformCommandQueue` -> `WindowInstance.Transition` -> `SilkNetWindowDevice.SetFullscreen` | Game request or Platform callback | applied on Platform | Window/Platform | explicit platform queue and owner check | Runtime |
| Graphics dispose | `GraphicsManager.Dispose` -> backend/context dispose | reverse lifecycle | Platform close callback | Graphics backend | GPU idle and native destruction | Dispose |
| Window dispose | `SilkNetWindowDevice.Dispose` | `WindowModule.Dispose` | Platform | Window/Platform | explicit owner-thread check | Dispose |

## 5. Silk.NET Windowing Analysis

### Window creation

`WindowModule.Wire` creates exactly one `WindowInstance`. Its `WindowInstanceFactory` resolves `SilkNetWindowBackend`, whose constructor creates `SilkNetWindowDevice`. The device creates `Silk.NET.Windowing.Window` with `GraphicsAPI.None`, so Silk.NET does not create an OpenGL context for this WindowOptions path.

The device captures the creating managed thread before calling `Window.Create`. That thread remains the required owner for Window operations and disposal.

### Callbacks

The device subscribes directly to Silk.NET events:

- `Load` -> refresh size, create `SilkNetWindowInputContext`, invoke `Loaded`
- `Update` -> invoke `Updated`
- `Render` -> invoke `Rendered`
- `Resize` -> update `size` and pending flag, invoke `Resized`
- `FocusChanged` -> update focus state, invoke `FocusChanged`
- `Closing` -> set `isOpen = false`, invoke `CloseRequested`

Every handler calls `RequireOwnerThread`. The repository does not add another callback thread or dispatch layer around Silk.NET. Therefore the callback thread is the Window creating/owner thread unless Silk.NET itself violates its documented object usage, which is not observable from this code.

### Native handle

`GetNativeHandle` is called after Window load from `GraphicsModule.Activate`. It obtains `IWindow.Native` and converts platform-specific fields into the neutral `GraphicsNativeWindowHandle`:

- Win32: `HWND`, `HINSTANCE`
- X11: display and window
- Wayland: display and surface
- Cocoa: `NSWindow`

The native handle wrapper is a value boundary. It does not own or dispose the native Window.

### Focus, resize, close and mode changes

Window state is captured by `WindowInstance` into a volatile `WindowSnapshot` for game-facing reads. Native mode changes are executed by `TechnicalTransitionDriver` through the Window device and therefore remain Platform-affine. Mode changes may cause native resize callbacks, which update Window state and notify Graphics synchronously in the current path.

## 6. OpenGL Analysis

### TKE implementation status

```text
OpenGL implementation status: not active / not implemented in the current TKE graphics backend path
```

Evidence:

- `SilkNetWindowDevice` sets `WindowOptions.API = GraphicsAPI.None`.
- `GraphicsBackendResolver` currently resolves `VulkanSettings` only.
- `OpenGLSettings` exists as a settings container but no active `IGraphicsBackend` OpenGL resolver case exists.
- No TKE OpenGL context creation, `GL.GetApi`, `SwapBuffers`, OpenGL presenter, or active OpenGL resource path was found in `TKingEngine.Graphics`.
- OpenGL references in legacy/old modules and `CyA` are not the current TKE runtime graphics path.

Consequently the following values are `UNKNOWN` for current TKE OpenGL runtime behavior:

| Question | Current result |
|---|---|
| Where is a TKE OpenGL context created? | UNKNOWN; no active path found |
| Where is it made current? | UNKNOWN; no active path found |
| Which thread owns it? | UNKNOWN; no active path found |
| Where are OpenGL calls made? | UNKNOWN; no active path found |
| Where is `SwapBuffers`/Present called? | UNKNOWN; no active path found |
| Where are OpenGL resources created/destroyed? | UNKNOWN; no active path found |

Phase 4 must not infer an OpenGL render-thread contract from the existing Vulkan contract. If OpenGL becomes a supported backend, a backend-specific context creation, make-current, resize and present analysis is required first.

## 7. Vulkan Status / Analysis

### Status

```text
Vulkan implementation status: existing and active backend path
```

The resolver creates `VulkanBackend`. `VulkanBackend.Initialize` creates `VulkanContext`, which constructs the Vulkan device context, `VulkanSurfaceResource`, physical/logical device, presenter, swapchain, command objects, synchronization, pipelines and `VulkanRenderer`.

### Current construction chain

```text
GraphicsModule.Activate
  -> PresentationDescription(native handle, initial extent)
  -> GraphicsBackendResolver.Resolve(VulkanSettings)
  -> VulkanBackend object

EngineLifecycle.InitializeAll on current Platform owner
  -> GraphicsManager.Initialize
  -> VulkanBackend.Initialize
  -> VulkanContext..ctor
     -> VulkanDeviceContext (instance/debug)
     -> VulkanSurfaceResource
        -> VulkanSurface (VkSurfaceKHR)
     -> VulkanPhysicalLogicalDevice
        -> physical device selection
        -> graphics/present queue family selection
        -> logical device and queue handles
     -> VulkanGraphicsDevice
     -> VulkanPresenter
        -> VulkanSwapchainManager
        -> VulkanSynchronization
     -> initial swapchain
     -> shader binaries / descriptor manager / pipelines
     -> VulkanRenderer
```

### Frame execution

`VulkanRenderer.Execute` performs the complete current sequence:

```text
EnsureSwapchain
  -> DeviceWaitIdle / descriptor reset
  -> frame fence wait
  -> AcquireNextImage
  -> fence reset
  -> command buffer reset/begin
  -> render pass and draw recording
  -> command buffer end
  -> QueueSubmit(graphicsQueue)
  -> QueuePresent(presentQueue)
```

The code explicitly documents `Execute` as Main Thread Only. In the actual current runtime this means the Window callback owner, not the future dedicated Render thread.

### Resize and out-of-date handling

`GraphicsManager.Resize` calls `VulkanBackend.Resize`, which marks the swapchain dirty through `VulkanPresenter.Resize`. The manager defers actual recreation until `EnsureSwapchain` at frame entry. Zero extents set `IsMinimized` and skip swapchain recreation/rendering. `VK_ERROR_OUT_OF_DATE_KHR` and `VK_SUBOPTIMAL_KHR` from acquire/present mark the swapchain for a later recreation.

The dirty flag is atomic, but `pendingWidth`, `pendingHeight`, `IsMinimized` and the swapchain object are not a complete thread-safe state model. This is safe only under the current serialized callback assumption and must not be interpreted as future cross-thread synchronization.

## 8. Surface Analysis

### Current creation and owner

The native Window is Platform-owned. `PresentationDescription` transfers only native handle values and initial extent into the Graphics layer. `VulkanSurfaceResource` then creates and owns the Vulkan `VkSurfaceKHR` wrapper. Its lifetime is tied to the Vulkan instance and the native presentation target.

Current effective owner:

```text
VulkanSurface / VulkanSurfaceResource
  -> owned by VulkanPresenter / VulkanContext
  -> disposed by VulkanPresenter before Vulkan instance disposal
  -> currently executed on the current Platform callback thread
```

The Surface is therefore not the Silk.NET Window and not a Window-module object. It is a Graphics boundary resource created from Platform-provided handle data.

### Future decision

For Phase 4, Surface creation, use and destruction belong to the Render owner. Platform provides a validated native-window identity/handle snapshot and remains responsible for the native Window lifetime. The Render owner must not retain a live mutable Window object or call Window APIs.

The exact API-level requirement that `vkCreateWin32SurfaceKHR` itself execute on the same OS thread as Window creation is **OPEN DECISION**. The repository does not test or enforce such a requirement. A Phase-4 startup prototype or platform documentation check must validate it before moving Surface creation.

## 9. Swapchain Analysis

### Current owner and resources

`VulkanSwapchainManager` owns:

- `VkSwapchainKHR`
- swapchain images and image views through `VulkanSwapchain`
- render pass
- framebuffers
- extent and present mode selection
- dirty/invalidation state
- swapchain recreation and destruction

`VulkanPresenter` delegates `Resize` and `Present` to this manager. `VulkanRenderer` performs image acquisition and consumes the active swapchain during rendering.

### Current lifecycle

```text
VulkanContext construction
  -> VulkanPresenter construction
     -> VulkanSwapchainManager construction
        -> initial surface capability query
        -> initial swapchain creation

Resize / out-of-date
  -> dirty flag / pending extent
  -> next EnsureSwapchain
  -> DeviceWaitIdle
  -> destroy old framebuffer/render pass/image views
  -> create new swapchain and dependent resources
  -> destroy old swapchain handle

Dispose
  -> DeviceWaitIdle
  -> destroy swapchain dependents and handle
```

### Future decision

Swapchain creation, acquire, recreation, image use and destruction belong exclusively to the Render owner. Platform resize/fullscreen callbacks may only produce a neutral presentation-change message. They must not call `GraphicsManager.Resize` once Render is a separate OS thread.

The exact Phase-4 policy for multiple resize messages, zero-size restoration, and whether resize is coalesced or acknowledged is **OPEN DECISION**. The existing dirty flag demonstrates coalescing intent but is not sufficient as a cross-thread protocol.

## 10. Present Analysis

### Current path

```text
RendererManager.Render
  -> GraphicsManager.Submit
  -> GraphicsPresenter.Present
  -> VulkanPresenter.Present
  -> VulkanContext.Execute
  -> VulkanRenderer.Execute
  -> vkApi.QueueSubmit(graphicsQueue)
  -> khrSwapchain.QueuePresent(presentQueue)
```

Current CPU execution context is the Silk.NET Window callback thread under the logical Render role. The GPU queue handles are Vulkan queue objects; they do not create or own a TKE CPU thread.

### Future decision

`Present` is Render-owned and must execute on the future Render thread. The Game thread supplies prepared data or render submissions. The Platform context supplies Window events and native-handle lifetime but does not call `QueuePresent` or `SwapBuffers`.

There is no current OpenGL `SwapBuffers` path to analyze. For future OpenGL support, Present ownership remains a backend-specific open item until an actual context backend exists.

## 11. Resize Analysis

### Actual current path

```text
Silk.NET Resize callback
  -> SilkNetWindowDevice.size = new size
  -> WindowInstance.CaptureWindowedResize
     -> WindowSnapshot publication
     -> optional WindowRuntimeState/baseline update
  -> EngineLoop.OnResize
     -> WindowChangedEvent on synchronous EventBus
        -> GraphicsModule windowChangedHandler
           -> GraphicsManager.Resize
              -> VulkanPresenter.Resize
                 -> VulkanSwapchainManager.OnSwapchainInvalidated
```

The callback and graphics resize are currently serialized on the Platform/Window owner. The Game thread does not own or mutate Graphics state. This is why Phase 3 could leave the current resize path intact without introducing a render-thread race in the present runtime.

### Future rule

After Render becomes a separate OS thread:

```text
Platform Resize / Fullscreen result
  -> immutable WindowPresentationChanged message
  -> Render boundary
  -> Render-owned swapchain invalidation/recreation
```

The synchronous EventBus must not be used as the cross-thread dispatcher. The message must carry enough information to distinguish minimized/zero extent, current extent and generation/order if stale resize events can be observed.

## 12. Fullscreen / Window Mode Analysis

`WindowConfigurationService` and runtime settings produce a `WindowSettingsChange`. If the caller is not the Game thread, the change is posted to the Game boundary. The Game thread applies the logical configuration and requests the Platform-owned `WindowPlatformCommandQueue` for mode changes.

The queue is consumed by the Platform callback. Its `WindowMode` command invokes `WindowInstance.Transition`, whose `TechnicalTransitionDriver` performs:

```text
Reset current native mode
  -> restore baseline where required
  -> apply target resizable/decorated/fullscreen/monitor bounds state
  -> update WindowRuntimeState and publish WindowSnapshot
```

Fullscreen-to-windowed can change native bounds and causes subsequent resize callbacks. Therefore it is not only a Window-State mutation; it is also a presentation-target change that may require Render-side swapchain invalidation.

Current ownership:

- logical request: Game boundary
- native mode application: Platform
- Window snapshot: Window module / Platform callback
- current Graphics resize reaction: synchronous Platform callback path
- future swapchain recreation: Render

The exact ordering and acknowledgement contract between native mode completion, resize events and Render swapchain recreation is **OPEN DECISION** and must be tested during Phase 4.

## 13. Graphics Lifecycle

```text
Build
  -> GraphicsManager and RendererManager objects

Config
  -> graphics configuration values

Wire
  -> GraphicsModule captures WindowContext, WindowDevice, shader source and EventBus
  -> Renderer attaches Graphics and snapshot/binding factories

Validate
  -> managers/facades exist

Activate on current Platform/Loaded callback
  -> read native handle and Window extent
  -> create PresentationDescription
  -> resolve Vulkan backend
  -> attach backend to GraphicsBackendBinding

Runtime registration
  -> GraphicsManager as initializable
  -> RendererManager as renderable

InitializeAll on current Platform/Loaded callback
  -> Vulkan instance/surface/device/presenter/swapchain/resources

Runtime
  -> Game creates immutable render submissions
  -> current Window Render callback consumes and presents

Dispose, reverse module order
  -> RendererManager completes/discards submissions and clears render state
  -> GraphicsManager disposes backend
     -> Vulkan waits idle
     -> pipelines/descriptors
     -> presenter synchronization/swapchain/surface
     -> device and instance
  -> WindowModule disposes native Window after Graphics
```

### Future startup requirement

The Render thread may begin Graphics initialization only after:

1. Platform Window creation and load have completed.
2. A valid native-handle transfer has been captured without retaining a mutable Window API object.
3. Render communication endpoints exist and accept no work before Render activation.
4. The Platform owner cannot dispose or replace the native Window while Render is creating or using Surface/Swapchain.

### Future shutdown requirement

The Render owner must stop accepting new frame work, drain or discard defined submissions, finish or cancel in-flight GPU work, dispose swapchain-dependent resources, dispose Surface/Graphics resources, and signal completion before Window disposal is allowed.

## 14. Thread Affinity Matrix

The matrix distinguishes current execution from future ownership. `UNKNOWN` is retained where the repository does not establish an API guarantee.

| Operation | Platform | Game | Render | Worker | Current |
|---|---:|---:|---:|---:|---|
| Window Create | Yes | No | No | No | Platform owner thread |
| Window Resize | Yes | Request only | No | No | Platform callback |
| Fullscreen | Yes | Request only | No | No | Platform command consumer |
| Native Handle read | Yes | No | Transfer only | No | Platform during Activate |
| Surface Create | Current path: Yes | No | Future: Yes | No | Platform callback via Graphics Activate |
| Surface Destroy | Current path: Yes | No | Future: Yes | No | Platform close lifecycle |
| Graphics Init | Current path: Yes | No | Future: Yes | No | Platform Loaded callback |
| Graphics Resource Create | Current path: Yes | No | Future: Yes | No | Platform init or current Render callback |
| Graphics Resource Destroy | Current path: Yes | No | Future: Yes | No | Platform dispose lifecycle |
| Command Recording | Logical Render only | No | Future: Yes | No | Platform OS thread |
| Queue Submit | Logical Render only | No | Future: Yes | No | Platform OS thread |
| Present | Logical Render only | No | Future: Yes | No | Platform OS thread |
| Swapchain Create | Current path: Yes | No | Future: Yes | No | Platform init / deferred current render callback |
| Swapchain Recreation | Current path: Yes | No | Future: Yes | No | Platform callback, serialized today |
| Swapchain Destroy | Current path: Yes | No | Future: Yes | No | Platform dispose lifecycle |
| Renderer Update | No | No | Yes logically | No | Logical Render scope on Platform thread |
| Renderer Dispose | Current path: Yes | No | Future: Yes | No | Reverse lifecycle on Platform |

The current `Yes` values for Graphics operations describe physical execution only. They are not the target ownership model.

## 15. Ownership Matrix

| Resource / State | Current Owner | Future Owner | Lifetime | Cross-Thread Access |
|---|---|---|---|---|
| Window | Window module / Silk.NET device | Platform | Build/Wire through Dispose | Game reads immutable `WindowSnapshot`; no live device access |
| Native Handle | Silk.NET Window / Platform adapter | Platform supplies transfer; Render consumes copied description | Valid while Window exists | Immutable value transfer; no Window object crossing |
| Surface | VulkanPresenter/Context, physically initialized on Platform | Render | After native handle and Vulkan instance; before instance destruction | Render-only handle; Platform sends no direct API calls |
| Graphics Device | GraphicsManager/backend | Render | Activate/Initialize through Graphics dispose | Render-only |
| Graphics Context | VulkanContext | Render | Backend Initialize through backend Dispose | Render-only; OpenGL context UNKNOWN because inactive |
| Swapchain | VulkanSwapchainManager | Render | Surface/device lifetime; recreation on presentation changes | Render-only; messages carry invalidation data |
| Swapchain Images | VulkanSwapchain | Render/GPU | Swapchain lifetime | Render-only |
| Render Targets | Vulkan swapchain/render-pass/framebuffer owners | Render | Swapchain generation | Render-only |
| Renderer State | RendererManager / current serial render path | Render | Runtime registration through Renderer dispose | Game submits immutable snapshots; no direct state access |
| GPU Resources | Graphics backend and concrete Vulkan owners | Render | Backend/device lifetime and resource rules | Worker may provide CPU payload only; no GPU alias |
| Frame Data | Game creates `FrameContextSnapshot`; current render consumes copy | Game creates, Render consumes | Per frame | Immutable snapshot/value transfer |
| Window State | WindowInstance/WindowRuntimeState, Platform callbacks | Platform owns native state; Game receives snapshot | Window lifetime | `WindowSnapshot` read model; mode request through command boundary |

## 16. Platform / Render Boundary Options

### Variant A: Platform owns presentation

```text
Platform
  -> Window
  -> Surface
  -> Resize
  -> Present

Render
  -> Renderer
  -> GPU commands
```

**Advantages:** native Window and presentation stay together; callback-driven APIs may require less adaptation; fullscreen and resize are locally visible.

**Disadvantages:** Render cannot independently own the complete GPU/presentation lifecycle; Platform must execute GPU work or expose a second shared ownership path; shutdown and queue serialization remain coupled.

**Thread affinity:** Platform must own every API requiring the current Window/context; GPU API calls would remain Platform-affine unless a backend-specific transfer exists.

**Resize/fullscreen:** direct local access is simple, but Render state is not isolated.

**Shutdown:** Window/Surface/Swapchain/GPU lifetimes are tightly coupled to the callback loop.

### Variant B: Platform supplies native handle, Render owns presentation

```text
Platform
  -> Window
  -> Native handle snapshot

Render
  -> Surface
  -> Swapchain
  -> Renderer
  -> Present
```

**Advantages:** one owner for Graphics device, Surface, Swapchain, command recording, resources and Present; explicit Game/Render and Platform/Render boundaries; clean Render shutdown drain.

**Disadvantages:** native handle validity must outlive Render resources; platform mode changes require messages and acknowledgements; backend-specific context rules must be verified.

**Thread affinity:** Window APIs remain Platform-affine; Vulkan object usage becomes Render-affine. The actual thread requirement of Vulkan surface creation from a Window handle remains an implementation validation item.

**Resize/fullscreen:** Platform emits immutable presentation changes; Render coalesces and recreates its own swapchain.

**Shutdown:** Render completion is required before Window disposal.

### Variant C: Split presentation boundary

```text
Platform
  -> Window
  -> native mode and resize

Render
  -> Graphics Device
  -> Surface
  -> Swapchain
  -> command recording

Platform or Render backend adapter
  -> backend-specific Present bridge
```

**Advantages:** can accommodate APIs where native presentation must remain callback-affine while keeping most GPU ownership on Render; allows backend-specific adapters.

**Disadvantages:** Present becomes a second ownership boundary; acquire/submit/present synchronization and error reporting become more complex; the abstraction can conceal unsafe shared handles.

**Thread affinity:** backend-specific and therefore partially `UNKNOWN` until each active backend defines its context/present contract.

**Resize/fullscreen:** requires explicit generation/acknowledgement sequencing across both owners.

**Shutdown:** both Platform and Render must coordinate presentation completion before either destroys dependent resources.

These variants are recorded as alternatives. The Phase-4 decision below follows the Phase-1 ownership rule and does not claim that all backend APIs have identical thread requirements.

## 17. Synchronization Points

| Trigger | Current Owner | Future Owner | Communication | Required synchronization | Lifetime risk |
|---|---|---|---|---|---|
| Window Resize | Platform callback | Render applies Graphics change | immutable resize/presentation message | Render generation/coalescing; no direct EventBus call | stale extent or swapchain recreation during use |
| Fullscreen transition | Platform command consumer | Platform applies; Render reacts | command request plus presentation-change result | order mode result before matching swapchain generation | Window extent changes while old surface target is active |
| Surface recreation | Graphics current path | Render | Render-owned command/state transition | all dependent GPU work complete first | native handle/window must remain valid |
| Swapchain recreation | current callback render path | Render | Render-local invalidation from Platform message or acquire result | `DeviceWaitIdle`/proper in-flight frame protocol | old image views/framebuffers still referenced |
| Window close | Platform callback | Platform triggers Render stop | stop message/cancellation and completion signal | no new submissions; await Render completion | Window destroyed while Render uses Surface |
| Graphics shutdown | current Platform lifecycle | Render | Render shutdown request | completion/join before Graphics/Window dispose | disposal order and duplicate close paths |
| Native mode change | Platform | Platform | existing bounded Window command queue | command serialization on Platform | resize callback may arrive after request |

No global lock is implied. Ownership transfer, bounded messages, generation IDs and explicit completion are the intended mechanisms.

## 18. Shutdown Analysis

The future order derived from current resource dependencies is:

```text
1. Stop accepting Game-to-Render submissions and new presentation commands.
2. Stop Window callbacks / watcher input that can create new runtime work.
3. Signal engine cancellation.
4. Stop Game runtime and join it.
5. Send Render shutdown and drain or discard defined pending submissions.
6. Render finishes/cancels in-flight CPU and GPU work.
7. Render disposes Renderer state, command resources, swapchain dependents,
   swapchain, presenter synchronization, Surface, Device and Vulkan instance.
8. Render signals completion and terminates.
9. Platform disposes native Window and input context.
10. Composition/module disposal completes without live Render access.
```

The exact placement of Window callback deactivation depends on the Silk.NET loop contract and is an Open Decision for Phase 4. The invariant is not open:

```text
Window Dispose is forbidden while Render can access Native Handle,
Surface, Swapchain, Presenter, Device or GPU resources.
```

The current code already disposes Renderer before Graphics and Window after Graphics. It does not yet have a Render join because there is no physical Render thread.

## 19. Architecture Decision

### RENDER THREAD BOUNDARY

**Platform owns:**

- Silk.NET `IWindow` and native Window callbacks
- Window creation, `Run`, close, focus and native mode operations
- native Window state and `WindowSnapshot` publication
- native handle retrieval and validity until Render confirms resource shutdown
- Platform command queue and native fullscreen/windowed transitions
- conversion of native resize/focus/close information into neutral messages

**Render owns:**

- Renderer state and RenderQueue
- Graphics backend instance
- Graphics device and API context
- Vulkan Surface after creation handoff
- Swapchain, images, image views, render pass and framebuffers
- command recording, acquire, queue submission and Present
- GPU resource creation/destruction and GPU synchronization
- Graphics resize application and swapchain recreation

**Shared through explicit boundary:**

- immutable native-handle/presentation-target description at startup
- immutable Game frame snapshots and render submissions
- resize/fullscreen presentation-change messages
- close/shutdown request and Render completion acknowledgement
- optional Render error/state result for Platform/Game observation

**Resize handled by:**

- Platform detects and records native Window extent changes.
- Render consumes an explicit presentation-change message and owns swapchain invalidation/recreation.
- Platform does not call `GraphicsManager.Resize` after Phase 4 migration.

**Surface owned by:**

- Render after explicit startup handoff.
- Current implementation ownership is VulkanContext/Presenter, but physical execution is still the Platform callback thread.

**Swapchain owned by:**

- Render exclusively.

**Present executed by:**

- Render exclusively for the active Vulkan backend.
- OpenGL Present remains `OPEN DECISION` because no active TKE OpenGL backend exists.

**Graphics resource lifetime owned by:**

- Render exclusively after Render activation.
- CPU asset preparation may occur elsewhere later, but GPU creation and destruction remain Render operations.

## 20. Rules for Phase 4

The following rules refine the existing Phase-1 rules without contradicting Game ownership:

**RULE-T16**

The Platform owner is the only owner of the Silk.NET Window object and native Window operations. Render must not call Window APIs or retain a mutable Window object.

**RULE-T17**

The Render owner is the only owner of Graphics backend state, Vulkan Surface, device, swapchain, command recording, queue submission, Present and GPU resource lifetime after activation.

**RULE-T18**

Platform resize and fullscreen callbacks transfer immutable presentation data. They must not directly mutate Render-owned Graphics state or invoke the synchronous EventBus as a cross-thread dispatcher.

**RULE-T19**

Window disposal requires a completed Render shutdown acknowledgement. Surface, Swapchain, Presenter and GPU resources must not outlive the native Window validity they depend on.

**RULE-T20**

`ThreadRole.Render` is not considered established until a physical Render owner thread or an equivalent single-owner execution context is created and all Render-owned calls are routed through it.

**RULE-T21**

Vulkan queue ownership does not define CPU-thread ownership. All Vulkan calls that access Render-owned mutable objects must execute through the Render owner, regardless of whether graphics and present queues are the same family.

**RULE-T22**

Swapchain invalidation messages must define zero-extent/minimized behavior, ordering or generation semantics, stale-message handling, and shutdown rejection before Phase 4 enables concurrent Platform and Render execution.

**RULE-T23**

No OpenGL thread-affinity or Present rule may be inferred from this Vulkan analysis. An OpenGL backend requires its own context/current-thread contract before activation.

## 21. Open Questions

1. Does the target Silk.NET/Vulkan platform require `vkCreate*SurfaceKHR` to execute on the Window creating thread, or can it safely execute on the future Render thread using copied handles?
2. What exact Silk.NET `Window.Run` shutdown behavior is required to stop callbacks before Render/Window disposal?
3. Should fullscreen/mode changes wait for a platform acknowledgement before Render receives the new presentation generation?
4. Should resize messages use a monotonic generation, latest-value coalescing, or both?
5. What is the backend-neutral Present contract when an eventual OpenGL backend is added?
6. Which Vulkan in-flight frame protocol replaces the current broad `DeviceWaitIdle` calls for normal resize/recreation, if required by Phase 4 performance goals?
7. Which Renderer/GPU resources are actually created during `RendererManager.Render` versus backend initialization, and which must be represented as Render commands?

These are not hidden assumptions. Phase 4 must either answer them through code/API validation or retain them explicitly as backend-specific constraints.

## 22. Phase 4 Implementation Requirements

Before implementation, Phase 4 must provide:

- a physical Render execution context with `ThreadRole.Render` ownership
- a startup handoff for native presentation target data
- explicit Render endpoint states: accepting, stopping, stopped
- a Game-to-Render frame/submission transfer that does not expose mutable Game state
- a Platform-to-Render presentation-change message
- Render-owned Surface/Device/Swapchain initialization and disposal
- Render-only acquire, command recording, submit and Present
- resize generation/minimized handling
- Render shutdown completion/join before Window disposal
- tests for Render affinity, startup ordering, resize ordering, fullscreen transition ordering and shutdown lifetime

No Phase-4 implementation may silently move native Window operations to Render or use a global lock to bridge the two ownership domains.
