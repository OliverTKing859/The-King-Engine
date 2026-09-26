# TKE Threading - Phase 6: Cross-Thread Communication and Module Migration

**Status:** Analysiert und verifiziert

**Stand:** 2026-09-26

## 1. Communication Architecture

Phase 6 fuehrt keinen globalen Thread-Safety-Layer ein. Die vorherigen Phasen stellen bereits gerichtete Grenzen bereit:

```text
Platform -> Game
  Input events
  Window configuration requests

Platform -> Render
  Frame snapshots
  Presentation changes

Game -> Render
  Render submissions

Game -> Worker
  Worker requests

Worker -> Game
  Worker results
  Configuration candidates
```

Es gibt aktuell keinen produktiven Render-to-Game-Resultatpfad. Ein solcher Pfad muss spaeter ebenfalls ueber eine explizite bounded Boundary eingefuehrt werden.

## 2. Module Ownership Matrix

| Module / State | Current Owner | Thread | Other-thread access | Mechanism |
|---|---|---|---|---|
| Window / native Window | Window module / Platform | Platform | Game reads; Render receives presentation data | Platform commands, `WindowSnapshot`, `RenderPresentationChange` |
| Input device state | Platform boundary | Platform during poll | Game consumes normalized events | `PlatformInputEvent` and Game queue |
| Input state / action maps | Input manager | Game | Platform only produces events | Game-owned `PreTick` processing |
| Game State | Game / game implementation | Game | Worker and Render receive data only | Game ownership, snapshots, submissions |
| Time state | `TimeState` | Game | Render receives frame values | Game affinity, `FrameContextSnapshot` |
| Camera state | Camera manager | Game | Render receives matrices through frame data | `IGameFramePreparable`, `FrameContextSnapshot` |
| Configuration state | Configuration service / `ConfigManager` | Game after apply | File watcher and Worker produce candidates | reload request, Worker result, Game apply |
| Asset path cache | `AssetLoader` | Asset owner; cache is locally concurrent | Asset callers | local `ConcurrentDictionary`; not an ownership substitute |
| Asset CPU data | Asset caller / future Worker result owner | Current synchronous caller | Future Worker/Render boundary | current synchronous API; future immutable result |
| Mesh CPU data | Mesh manager | Game | Render receives `MeshData` snapshot | Game capture, Render GPU creation |
| Mesh GPU resources | Mesh manager as Render-owned resources | Render | No direct foreign access | Render affinity |
| Texture CPU data | Texture manager | Game | Render receives `TextureRenderData` | Game capture, Render upload/create |
| Texture GPU resources | Texture manager as Render-owned resources | Render | No direct foreign access | Render affinity |
| Shader CPU source/compile data | Shader/asset path | Current composition/runtime caller | Future Worker result | current synchronous path; no Worker migration yet |
| Shader/GPU pipeline state | Graphics backend | Render | No direct foreign access | Render initialization and Renderer path |
| Material definitions | Material manager | Game | Renderer receives captured references/data | Game affinity |
| Renderer state / RenderQueue | Renderer manager | Render | Game submits immutable data | `GameRenderSubmissionQueue` |
| Graphics backend/device | Graphics manager | Render | Platform sends presentation messages | Render affinity |
| Surface / Swapchain | Vulkan presenter/manager | Render | Platform sends extent/generation | `RenderPresentationChange` |
| Worker pool | `WorkerPool` | Worker | Game submits and consumes results | bounded Work/Result queues |
| EventBus registry | EventBus | Owner of each dispatch | no cross-thread contract | synchronous owner-local use only |

## 3. Thread Affinity Matrix

| Operation | Platform | Game | Render | Worker | Current contract |
|---|---:|---:|---:|---:|---|
| Native Window API | yes | no | no | no | `SilkNetWindowDevice` owner thread |
| Input polling | yes | no | no | no | Platform device boundary |
| Input State mutation | no | yes | no | no | `InputManager` Game affinity |
| Game update | no | yes | no | no | `EngineLifecycle` Game affinity |
| Time update | no | yes | no | no | `TimeState` Game affinity |
| Camera mutation | no | yes | no | no | Camera manager Game affinity |
| Frame preparation | no | yes | no | no | `IGameFramePreparable` |
| Config detection | callback/Worker request | no direct apply | no | Worker processing | explicit request/result boundary |
| Config application | no | yes | no | no | `ApplyPendingGameChanges` |
| Render submission creation | no | yes | no | no | immutable submission capture |
| Renderer execution | no | no | yes | no | physical `RenderThreadRuntime` |
| Graphics backend/device | no | no | yes | no | `GraphicsManager` Render affinity |
| GPU resource create/destroy | no | no | yes | no | Mesh/Texture/Graphics Render affinity |
| Worker CPU work | no | submission only | no | yes | `WorkerPool` |
| Worker result application | no | yes | no | result delivery only | owner applies result |

## 4. Game Boundary

Game-owned mutable State is accessed directly only on `ThreadRole.Game`.

The relevant transfer paths are:

```text
Platform -> Game
  PlatformInputEvent
  WindowSettingsChange
  ConfigurationReloadCandidate

Game -> Render
  FrameContextSnapshot
  RenderSubmission

Game -> Worker
  Worker request with immutable/stable input
```

Game does not directly call Render-owned APIs. `RendererManager.Enqueue` is Game-affine and only creates an immutable submission.

## 5. Render Boundary

The Render thread owns the full Vulkan path:

```text
Frame snapshot / Render submission / Presentation change
  -> RenderThreadRuntime
  -> RendererManager
  -> GraphicsManager
  -> VulkanPresenter
  -> Acquire / Record / Submit / Present
```

`GraphicsManager.Resize` is only invoked by the Render presentation handler. The former direct EventBus-to-Graphics resize path has been removed.

## 6. Worker Boundary

The Worker Pool exposes two directed queues:

```text
Game -> Worker
  BoundedMessageQueue<WorkItem>

Worker -> Game
  BoundedMessageQueue<WorkerResult>
```

Workers never receive a mutable manager reference as an ownership shortcut. A Worker Result is only data; the owner decides whether it is still valid and how it is applied.

## 7. Platform Boundary

Window remains Platform-owned:

```text
Game -> WindowPlatformCommandQueue -> Platform -> Silk.NET Window
Platform -> WindowSnapshot -> Game
Platform -> RenderPresentationChange -> Render
```

Native Window callbacks do not mutate Game, Render or Worker-owned state directly.

## 8. Event Model

The EventBus remains synchronous and owner-local. It is not thread-safe and is not a dispatcher.

Current production usage:

- `EngineLoop.OnResize` publishes a Platform-local `WindowChangedEvent` for non-Graphics observers.
- Graphics no longer subscribes to that event for Resize; it consumes `RenderPresentationChange` through the Render endpoint.
- Input does not use EventBus for Platform-to-Game delivery.
- Config does not use EventBus for Worker-to-Game delivery.

The EventBus therefore has no defined cross-thread subscription in the active TKE runtime path. A future cross-domain event must first acquire a named producer, consumer, ordering, cancellation and lifetime contract.

## 9. Configuration Model

Configuration is split into four responsibilities:

```text
Storage
  -> ConfigurationService / ConfigManager

Detection
  -> ResourceWatcher

Debounce / retry
  -> ResourceChangeStabilizer

Application
  -> Game Thread
```

Hot Reload uses:

```text
FileSystemWatcher
  -> Stabilizer callback
  -> bounded reload request
  -> Game Thread
  -> Worker TOML load/merge
  -> WorkerResult
  -> Game Thread
  -> ConfigManager update and Applying callbacks
```

No FileSystem callback directly mutates configuration or Window state.

## 10. Input Model

```text
Native input callback / poll
  -> PlatformInputEvent
  -> GameThreadRuntime
  -> InputManager.ApplyPlatformInputEvent
  -> InputState
  -> InputManager.PreTick
  -> Game logic
```

`InputState`, analyzers and action maps are Game-owned. Platform owns only native input collection and event production.

## 11. FrameContext

`GameThreadRuntime` creates and mutates the frame object during Game preparation. `CameraManager.PrepareFrame` updates the Game-owned camera and writes view/projection matrices into that frame.

After preparation:

```text
FrameContext
  -> FrameContextSnapshot
  -> Render endpoint
  -> Render-local FrameContext
```

The Render thread never reads the mutable Camera or Game Time objects directly.

## 12. Camera

Camera ownership is Game-side:

- Game facade mutates active camera data.
- Camera manager requires `ThreadRole.Game`.
- Camera frame preparation requires `ThreadRole.Game`.
- View, Projection and ViewProjection are copied into frame data.
- Render consumes only those copied matrix values.

No Camera lock or concurrent container is required.

## 13. Time

`TimeState` is exclusively Game-owned. Delta time, total time, frame ID, fixed-step accumulation and tick count are updated and read on Game.

Render receives frame-local timing through `FrameContextSnapshot`. Worker timing is local to Work execution and is not written into `TimeState`.

## 14. Assets

The active Asset API remains synchronous. `AssetLoader` has a local concurrent path cache, but this is a cache implementation detail and not a general ownership model.

Not yet migrated:

- asynchronous asset request API
- immutable asset result contract for all asset types
- Worker decode pipeline
- Render upload command for asset results

The existing API is deliberately not changed in Phase 6 without a concrete consumer and lifetime contract.

## 15. Mesh

Mesh state is split:

```text
Mesh definition / CPU data
  -> Game-owned manager

Mesh GPU resource
  -> Render-owned manager resources
```

Game captures `MeshData` for a render submission. Render creates or consumes GPU bindings on the Render thread. Worker Mesh generation is not active yet.

## 16. Texture

Texture CPU data and metadata are Game-side. Texture GPU image, image view and sampler resources are Render-owned.

```text
TextureData / TextureRenderData
  -> Render submission
  -> Render Thread
  -> GraphicsDevice resource creation
```

No Worker directly accesses the Graphics Device.

## 17. Shader

The active Shader path still performs source/binary lookup and CPU compilation synchronously during the current initialization flow. GPU pipeline creation remains Render-owned.

Worker shader compilation is a documented future migration, not a hidden background operation.

## 18. Material

Material definitions are Game-owned and guarded by Game affinity. Renderer submission captures the material's shader path and texture render data. Render consumes the resulting immutable submission and builds the Graphics binding on Render.

Material GPU resources are not directly exposed to Game or Worker.

## 19. Renderer

Renderer state and its internal RenderQueue are Render-owned. Game uses only the Game-to-Render submission endpoint.

The RenderQueue is not a global `ConcurrentQueue`; its consumer is the Render thread and its lifetime ends with Renderer disposal.

## 20. Graphics

Graphics ownership is fully Render-side:

- Graphics backend
- Graphics device
- Vulkan context
- Surface
- Swapchain
- GPU resources
- Present
- Resize application

Graphics configuration is composition-time input. It is not a mutable runtime Graphics State shared with Game or Platform.

## 21. API

Public Game-facing facades are owner adapters, not cross-thread-safe handles:

- Window facade exposes snapshots and runtime requests.
- Input facade requires Game usage.
- Camera facade requires Game through its manager.
- Material, Mesh and Texture creation APIs are Game-side.
- Renderer facade creates Game-to-Render submissions.

No API facade exposes direct Render-thread Graphics mutation to Game.

## 22. Composition

Composition creates and wires owners and boundaries. Runtime objects are registered before execution, and thread creation remains in runtime orchestration:

- GameThreadRuntime
- RenderThreadRuntime
- WorkerPool

Modules own their managers and resources but do not own foreign thread lifetimes.

## 23. Lock Audit

### Required local synchronization

- Thread role ownership gates in `EngineThreadingContext`.
- `ResourceChangeStabilizer` pending-change map.
- `WindowTransition` transition serialization.
- Worker Pool job bookkeeping.
- AssetLoader path cache implementation.

### Not introduced

- no global Engine lock
- no Game State lock
- no Graphics lock
- no Renderer lock
- no EventBus lock
- no World lock

The remaining local synchronization protects narrowly scoped coordination data, not foreign runtime State.

## 24. Race Audit

Covered by ownership and boundaries:

- Platform input to Game State
- Platform resize to Swapchain
- Game frame data to Render
- Game render submissions to Render
- Worker config result to Game config application
- Render shutdown before Window disposal
- Worker shutdown before Module disposal

Remaining risks:

- ResourceChangeStabilizer callback quiescence is not a complete join protocol.
- Synchronous Asset/Shader APIs still perform I/O on their calling owner.
- EventBus would race if future code publishes/subscribes from multiple domains without a new boundary.
- Worker result overflow can intentionally drop a result.

## 25. Deadlock Audit

The normal runtime path contains no Game-to-Worker, Game-to-Render or Render-to-Game synchronous wait cycle.

Allowed waits are limited to lifecycle startup/shutdown and required GPU synchronization. Worker Result delivery is polled by Game and does not synchronously invoke Game callbacks.

## 26. Shutdown

The current dependency order is:

```text
Stop Platform commands
  -> Engine cancellation
  -> Game join
  -> Worker Pool join
  -> Render join and Render-owned disposal
  -> Module disposal
  -> Window disposal
```

No Worker Result or Render command may be applied after its owner has stopped accepting work.

## 27. Remaining Risks

- Full Asset/Shader/CPU processing migration is not complete.
- World/Chunk systems are not active Worker consumers.
- Render-to-Game error/result communication is not yet required by current runtime modules.
- EventBus domain typing is documented but not encoded as separate event-bus instances.
- The current synchronous APIs can still make file I/O occur on Game or composition owners when explicitly called there.

## 28. What Was Actually Migrated

- Input Platform-to-Game boundary
- Window command boundary
- Config Hot Reload detection-to-Worker-to-Game application
- Game-to-Render frame and submission boundaries
- Platform-to-Render presentation boundary
- Camera-to-Frame snapshot boundary
- Mesh/Texture CPU-to-GPU ownership split
- Worker Pool lifecycle and cancellation
- Render and Worker shutdown ordering

## 29. Intentionally Not Migrated

- Global EventBus thread safety
- Full async Asset API
- Worker Mesh generation
- Worker Chunk/World generation
- Worker Shader compilation pipeline
- Worker-to-Render upload command family
- Physics/ECS parallelization
- General API-wide thread safety

These systems lack a concrete active workload or require a separate data/lifetime contract. They are documented rather than hidden behind locks.

## 30. Phase 7 Readiness

The modules now have explicit ownership and communication contracts for the active runtime paths:

```text
Platform owns Window
Game owns Game / Input / Time / Camera / Config application
Render owns Renderer / Graphics / GPU
Worker owns execution only
```

Further async systems can be added by defining their request, result, snapshot, generation and shutdown contracts before implementation.
