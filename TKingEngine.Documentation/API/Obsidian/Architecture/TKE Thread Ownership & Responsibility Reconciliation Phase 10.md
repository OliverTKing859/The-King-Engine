# TKE Thread Ownership & Responsibility Reconciliation - Phase 10

**Status:** Architecture reconciliation completed; implementation changes deliberately not performed in this reconciliation step  
**Date:** 2026-09-26  
**Basis:** Phase 9 Complete Runtime Analysis, Phase 10 Problem Resolution, Phase 10A Ownership Analysis, current repository source and existing tests.

## 1. Executive Summary

TKE has four execution mechanisms:

```text
PLATFORM  = host/window-owner execution context
GAME      = dedicated Game OS thread
RENDER    = dedicated Render OS thread
WORKER    = dedicated isolated worker threads
```

The central reconciliation result is:

> **A module owns domain meaning and mutable domain state. A Core Thread Runtime owns execution, affinity, transport mechanics, cancellation and join. A backend owns external API translation. Infrastructure owns native handles and native API constraints.**

The current implementation already follows this rule in many concrete paths, but the rule is not uniformly visible at the class boundary. The most important architectural smells are responsibility ambiguity, not missing locks:

- `GameThreadRuntime` transports Input, Window configuration and Frame messages. It does not semantically own those domains, but its generic callback surface makes that distinction implicit.
- `RenderThreadRuntime` owns Render execution and invokes module disposal callbacks. It does not own Vulkan or Renderer state, but Root composition aggregates several module disposals into one callback.
- `SilkNetWindowDevice` enforces native thread affinity. This is a valid native API guard, but it must not be mistaken for ownership of TKE's complete Platform architecture.
- Configuration is correctly committed on Game and native Window changes are routed to Platform, but `ResourceChangeStabilizer` uses framework-owned `Task.Delay` continuations outside the TKE-owned worker lifetime.
- `WorkerWorkStatus.Dropped` exists without a producer path. Current result overflow drops delivery without publishing a `Dropped` result, so the semantic contract is incomplete.
- Some `TKingEngine.Modules` files directly reference Silk.NET types in legacy/compatibility areas. These are backend-boundary violations or legacy remnants and require classification before migration.

No new thread, queue, lock, async path, EventBus API or runtime abstraction is introduced by this document. This document defines the target responsibility rules and the boundaries that Phase 10B may correct individually.

## 2. Current Thread Inventory

| Execution context | Physical existence | Creator | Name | Logical role | Lifecycle owner |
|---|---|---|---|---|---|
| Host/Main caller | yes when host calls `TKingEngine.Start` | application host | host name or `TKE Platform Thread` if empty | Platform | host/EngineLoop |
| Platform | yes as Window owner context; no separate TKE-created Platform thread | caller of `EngineLoop.Run` | `TKE Platform Thread` only if unnamed | Platform | EngineLoop/Window/Root |
| Game | yes | `GameThreadRuntime.Start` | `TKE Game Thread` | Game | GameThreadRuntime |
| Render | yes | `RenderThreadRuntime.Start` | `TKE Render Thread` | Render | RenderThreadRuntime |
| Worker 01..N | yes | `WorkerPool.Start` | `TKE Worker NN` | Worker | WorkerPool |
| CLR ThreadPool | possible, not TKE-owned | CLR/framework | CLR-defined | no TKE role | CLR/framework |
| File watcher callback | possible, framework-controlled | `FileSystemWatcher` | framework-defined | no TKE role | framework/ResourceWatcher |
| Task continuation | possible, framework-controlled | `Task.Delay` continuation | framework-defined | no TKE role | `ResourceChangeStabilizer` |

The term **Platform Thread** therefore means the physical Window-owner execution context, not a separately created TKE thread. `EngineThreadingContext.Start` changes lifecycle state; it does not create an OS thread.

## 3. Primary Thread Roles

### 3.1 Platform

#### Architecture

Platform owns native Window interaction, native callback execution, Window command application, native handle access, Platform-bound input acquisition and Platform shutdown coordination.

#### Implementation

`EngineLoop.Run` enters `ThreadRole.Platform` around `window.Run`. `SilkNetWindowDevice` captures the creating thread and checks it for native operations. `WindowPlatformCommandQueue` accepts requests from other roles and applies them only from Platform.

#### Runtime

Silk.NET Load, Update, Render callback, Resize, Focus and Closing callbacks run on the Window owner context. Platform polls input and posts immutable input events to Game. Platform posts presentation changes to Render.

#### Forbidden

Platform must not own Game simulation, mutate Game InputState, execute Game lifecycle phases or become the owner of Render/GPU state.

### 3.2 Game

#### Architecture

Game owns simulation, Game state, Input interpretation, Time advancement, Game configuration application, gameplay and frame preparation.

#### Implementation

`GameThreadRuntime` creates one OS thread, calls the configured game initialization callback, dispatches Platform input/config messages, processes frame messages, and invokes Game phases through `EngineLifecycle`.

#### Runtime

Game initialization and CyA gameplay updates execute on `TKE Game Thread`. Game creates immutable render submissions and FrameContext snapshots.

#### Forbidden

Game must not call native Window methods, directly mutate Platform state, execute Vulkan calls or mutate Render-owned queues/state except through declared Game-to-Render submission APIs.

### 3.3 Render

#### Architecture

Render owns render lifecycle execution, Renderer state, Graphics execution, command recording/submission/present, swapchain and GPU resource operations.

#### Implementation

`RenderThreadRuntime` creates one OS thread, waits for Platform startup, initializes Render-registered systems, consumes Render messages and invokes `EngineLifecycle.Render`. `GraphicsManager`, `RendererManager`, Mesh/Texture Render operations and Vulkan components enforce Render affinity.

#### Runtime

The Platform Render callback posts a frame snapshot. The physical Render thread consumes it and executes Renderer/Graphics work. This is verified by Phase-10 logs and RenderThreadRuntime tests.

#### Forbidden

Render must not execute Game simulation, mutate InputState, apply native Window mode/title changes or become the owner of the Window domain merely because Vulkan presents to a Window surface.

### 3.4 Worker

#### Architecture

Workers execute isolated CPU/I/O work and return immutable or ownership-transferred results to an explicitly declared owner.

#### Implementation

`WorkerPool` creates dedicated threads, reads work items, executes cancellation-aware delegates and writes `WorkerResult` values to the declared result queue. The active production path is Game -> Worker -> Game for Configuration.

#### Runtime

Workers do not receive a TKE logical domain owner role beyond `ThreadRole.Worker`. Multiple workers share that role. Worker code must not directly mutate Game, Render or Platform state.

## 4. Definitive Thread Ownership Model

```text
Domain Responsibility
        |
        v
Owning Module / Manager
        |
        v
Requested execution role
        |
        v
Core Thread Runtime boundary
        |
        v
Backend / Infrastructure adapter
        |
        v
External or native API
```

The separation is authoritative:

```text
Thread Runtime owns:
    physical thread creation
    thread naming
    role scope and affinity enforcement
    wake/wait mechanics
    cancellation and join
    generic message and worker transport

Module owns:
    domain state
    domain policy
    semantic interpretation of messages
    lifecycle registration
    creation of snapshots, commands and results

Backend owns:
    implementation of neutral contracts
    external API translation
    backend-specific resource policy

Infrastructure owns:
    native resource handles
    native callbacks
    native API access
    technical native thread constraints

API owns:
    public contracts and neutral values
    no concrete thread or backend implementation
```

## 5. Module Ownership Model

| Module | Domain owner | Execution owner | Backend/infrastructure boundary |
|---|---|---|---|
| Window | WindowModule, WindowInstance, WindowConfigurationService | Platform for native apply; Game for desired runtime decisions | Window backend and SilkNet device |
| Input | InputManager, InputState, Analyzer, Registry | Platform capture; Game interpretation/commit | Input backend and native input context |
| Cursor | CursorManager, CursorState, CursorDeviceManager | Game requests; Platform native apply | Cursor backend/device |
| Graphics | GraphicsManager/GraphicsModule | Render | Vulkan backend/context/infrastructure |
| Renderer | RendererManager/RendererFacade/RenderQueue | Game creates submission; Render consumes/executes | Graphics contract, not Window native API |
| Configuration | ConfigModule, ConfigManager, ConfigurationService | External detection, Worker preparation, Game commit | file/TOML infrastructure |
| Assets | AssetModule/AssetManager/AssetLoader | current caller today; Worker only where explicitly introduced | file/image infrastructure |
| Mesh | MeshManager | Game logical state; Render binding/GPU use | Graphics resource factories |
| Texture | TextureManager | Game logical state; Render resource use | image/GPU backend |
| Material | MaterialManager | Game | Shader/Texture contracts |
| Shader | ShaderManager/ShaderLoader | current caller for CPU load; Render for pipeline use | file/compiler/GPU backend |
| Camera | CameraManager | Game | no native backend |
| Time | TimeManager/TimeState | Game | clock implementation |

Module ownership is not the same as physical execution. `GraphicsModule` owns the graphics domain while `RenderThreadRuntime` owns the execution context in which the domain is initialized and used.

## 6. Platform Responsibilities

### Must own

- Silk.NET `Window` event callbacks.
- Window creation owner context.
- Native handle retrieval.
- Window title, fullscreen, decorated, resizable, bounds and close operations.
- Window event pumping and resize/focus/close detection.
- Platform-bound input polling and conversion into neutral `PlatformInputEvent` values.
- Final Platform-side native cleanup.

### Must coordinate

- Game shutdown and Render/Worker joins.
- Platform command processing.
- Publication of native Window observations to explicit boundaries.

### Must not own

- Game simulation or Game lifecycle.
- InputState mutation.
- ConfigManager mutation.
- Renderer state, GraphicsManager state or Vulkan resources.

### Current result

The active Window path mostly conforms. The architecture smell is that the Infrastructure Device contains native callbacks, native execution and thread capture in one type. That is valid as a technical adapter, but the TKE ownership decision must remain in WindowModule/Core boundary contracts rather than being inferred solely from Device internals.

## 7. Game Responsibilities

### Must own

- Game initialization and game callbacks.
- PreTick, Tick, FixedTick and PostTick execution.
- Time advancement and fixed-step state.
- Input event interpretation and InputState mutation.
- Game-owned configuration application.
- Simulation, World, Physics, AI and gameplay state when those systems are active.
- FrameContext preparation and immutable FrameContextSnapshot publication.
- Creation of render-safe submission data.

### Must request

- Platform Window operations through Window commands.
- Worker CPU/I/O operations through WorkerPool.
- Render work through Render submission boundaries.

### Current result

Game ownership is clear for active Time/Input/Camera/Game/Renderer enqueue paths. World/Physics/AI are not active full runtime systems and therefore remain architecture-only responsibilities.

## 8. Render Responsibilities

### Must own

- Render lifecycle initialization and execution.
- Renderer manager state and RenderQueue.
- GraphicsManager, backend execution and presenter use.
- Acquire, command recording, submit and present.
- Swapchain invalidation/recreation.
- GPU resource creation and disposal.
- Consumption of immutable FrameContextSnapshot and RenderSubmission data.

### Must receive

- Frame snapshots from Game through a Render boundary.
- Presentation changes from Platform through a Render boundary.
- CPU-prepared asset data through an explicit upload boundary if introduced.

### Must not own

- Native Window mode/title/focus/fullscreen policy.
- Game State or InputState.
- ConfigManager direct mutation.
- Worker lifetime.

### Current result

Render ownership is technically enforced in GraphicsManager and RendererManager. The remaining architectural issue is that frame publication currently travels Game -> latest snapshot -> Platform callback -> Render rather than through a direct Game-owned frame publication path. That is a boundary design issue, not proof that Platform owns Render work.

## 9. Worker Responsibilities

Workers may perform:

- file and I/O work,
- CPU decoding,
- mesh/world generation,
- shader CPU preparation,
- configuration load/merge,
- independent calculations.

Workers must return:

```text
immutable data
or
explicit ownership-transferred result
```

Workers must never directly mutate:

- Game State,
- InputState,
- ConfigManager,
- Renderer state,
- Graphics/Vulkan state,
- Window state,
- EventBus subscriptions or arbitrary cross-thread handlers.

## 10. Window Architecture Audit

### 10.1 Current control flow

```text
WindowModule.Wire
  -> WindowInstanceFactory
  -> SilkNetWindowBackend
  -> SilkNetWindowDevice
  -> Silk.NET Window.Create
  -> ownerThread = Thread.CurrentThread

EngineLoop.Run
  -> ThreadRole.Platform
  -> SilkNetWindowDevice.Run
  -> Silk.NET callbacks
```

### 10.2 Architecture

```text
WindowModule
  owns Window domain state, policy and desired state
        |
        | neutral commands / snapshots
        v
Platform execution boundary
  owns execution of native Window operations
        |
        v
Window backend
  resolves implementation
        |
        v
SilkNetWindowDevice
  owns native Silk.NET resource and API translation
        |
        v
Silk.NET / OS
```

### 10.3 Implementation

`SilkNetWindowDevice` directly contains:

- Silk.NET Window,
- native platform adapter,
- owner thread capture,
- callbacks,
- native operation methods,
- native dispose.

`WindowModule` contains:

- Window registry/manager,
- configuration service,
- platform command queue,
- transition policy,
- binding of native handlers.

### 10.4 Runtime

Native access executes on Platform. Game requests Window mode/title through `WindowPlatformCommandQueue`. Resize is detected Platform-side and sent to Render as immutable presentation data.

### 10.5 Reconciliation

`ownerThread = Thread.CurrentThread` is not by itself an architectural violation. It protects a Silk.NET constraint. The current smell is that the technical Device is the most visible owner of affinity, while the architectural Platform boundary is expressed in callers and command queues.

Target rule:

```text
WindowModule decides what a Window operation means.
Platform Runtime decides when it may execute.
Window Backend chooses the implementation.
SilkNet Device performs native work and guards native affinity.
```

No separate `WindowModule.Threads` type is required solely to express this rule. A new layer would be justified only if existing Core Platform execution cannot express the boundary.

## 11. GameThreadRuntime Audit

| Responsibility | Current implementation | Correct responsibility |
|---|---|---|
| physical Game thread | `GameThreadRuntime.Start` | Game runtime |
| Game initialization | callback from Root/Game | Game/Runtime boundary |
| Input dispatch | message transport to InputModule | InputModule owns meaning; Runtime transports |
| Window config dispatch | message transport to Window/Config | Window/Config owns meaning; Runtime transports |
| Frame messages | Platform transport | Game runtime consumes; Time/Game process |
| Time advancement | `ProcessFrame` calls TimeUpdater | Time module owns semantics, Game Runtime sequences |
| Game lifecycle | `EngineLifecycle` | EngineLifecycle owns ordered dispatch |
| Frame preparation | `EngineLifecycle.PrepareFrame` | Game/Frame system owns data; Runtime executes |
| Game boundary callback | Configuration callback today | Config owns application; Runtime schedules |
| message queue/wake | Game runtime | Core Runtime |
| Thread creation/ownership | Game runtime | Core Runtime |

### Finding

`GameThreadRuntime` is a generic Game execution boundary with too many untyped callbacks, but it is not currently a second owner of Input, Window or Configuration domains. Refactoring must preserve semantic ownership in modules while potentially making adapters more explicit.

## 12. RenderThreadRuntime Audit

| Responsibility | Current implementation | Correct responsibility |
|---|---|---|
| Render thread creation | Runtime | Core Runtime |
| Render role scope | Runtime/context | Core Runtime |
| Render initialization dispatch | `lifecycle.InitializeRenderAll` | Runtime executes; lifecycle owns ordering |
| Frame message transport | Runtime queue | Core Render boundary |
| Presentation message transport | Runtime queue | Platform-to-Render boundary |
| presentation generation check | Runtime | generic stale-message policy; domain meaning remains Graphics/Window |
| Renderer invocation | `lifecycle.Render` | EngineLifecycle dispatches; Renderer module owns domain |
| resource disposal callback | Root-provided callback on Render | modules own resources; Runtime executes callback |
| Vulkan work | indirect through GraphicsManager | Graphics/Vulkan owns semantics and execution |

### Presentation responsibility

Resize/fullscreen detection is Platform-owned. Surface/swapchain recreation and presentation execution are Render-owned. `RenderPresentationChange` is therefore a shared boundary value, not shared mutable state:

```text
Platform owns observation and native Window transition.
Render owns interpretation for Surface/Swapchain/Graphics state.
```

## 13. WorkerPool Audit

### Current queues

```text
Game -> work queue -> Worker
Worker -> result queue -> Game
```

`BoundedMessageQueue<WorkItem>` declares Game producer and Worker consumer. `BoundedMessageQueue<WorkerResult>` declares Worker producer and Game consumer. `ConcurrentDictionary<ulong, WorkerJob>` is Pool-internal bookkeeping.

### `Dropped` semantics

Current code creates:

```text
Completed
Cancelled
Failed
```

Current code does not create `Dropped`. When result delivery fails because the result queue is full, the completed result is discarded without publishing a status to the owner.

### Required semantic decision before code change

```text
Dropped-before-execution:
    request accepted? no or explicit rejected/dropped result

Dropped-on-work-queue-insertion:
    job was never accepted; Submit return value is the observable result

Dropped-on-result-delivery:
    work completed, owner did not receive result; this is delivery loss

Dropped-on-shutdown:
    accepted work cancelled or abandoned by lifecycle policy
```

These are different states and must not be collapsed under one enum value without an owner-visible contract.

### Current owner consequence

From the owner's perspective, a full result queue currently produces no result at all. The owner cannot distinguish result delivery loss from a still-running job using only `TryReadResult`. This is a contract/lifetime gap, not an excuse to add an arbitrary result.

## 14. Worker Lifetime and Ownership

| Stage | Owner | Producer | Consumer | Thread | Queue/lifetime |
|---|---|---|---|---|---|
| Submit request | Game/requesting module | Game | WorkerPool | Game | Work queue admission |
| Job accepted | WorkerPool/Job | WorkerPool | Worker | Game -> Worker | `WorkerJob` + jobs dictionary |
| Queued | WorkerPool | Game | Worker | Worker | bounded work channel |
| Executing | WorkerPool | Worker | Work delegate | Worker | Job token active |
| Completed | Worker | Worker | Game | Worker | immutable `WorkerResult` |
| Cancelled | Worker/Pool | cancellation source | Game/owner | Worker or shutdown | result queue if delivered |
| Failed | Worker | Worker | Game/owner | Worker | result queue |
| Result delivery | WorkerPool | Worker | Game | Worker -> Game | bounded result channel |
| Result consumed | Owner | Game | domain subsystem | Game | owner applies and discards result |
| Job disposed | WorkerPool | Pool/Worker | none | Worker/Pool | CTS lifetime ends |
| Pool shutdown | WorkerPool | Platform coordinator | Workers | Platform joins Worker | Pool lifetime |

Generation is owned by the requesting domain and interpreted by the result owner. Cancellation belongs to the Job/Pool execution contract. Domain state remains with the owner.

## 15. EngineThreadingContext Audit

`EngineThreadingContext` is a logical execution-context registry, not a physical thread factory.

### `EnterRole`

Creates a `[ThreadStatic]` role frame, registers the current `Thread` as owner for exclusive roles, increments active scope count and returns a reverse-order scope.

### `RequireRole`

Checks the current logical role frame and physical `Thread` identity. It proves that the caller is in the required TKE role for this context.

### `RequireRoleOwnerThread`

Checks the exclusive owner `Thread` for Platform/Game/Render-style roles. It cannot be used for Worker because Worker is intentionally multi-threaded.

### `ReleaseRoleOwner`

Supports explicit owner transfer only when no role scopes are active. It is a role registry operation, not a physical thread migration.

### `BeginShutdown` / `CompleteShutdown`

They transition the shared lifecycle state and signal root cancellation. They do not join any physical thread. Runtime classes own actual stop/join.

### `CanEnterRole`

Allows Platform during early startup, all roles during Running, and limited Platform/Render scopes during stop. This is a lifecycle gate, not a scheduler.

### Final classification

```text
ThreadRole = logical execution context plus affinity contract.
Role owner = physical Thread identity for exclusive roles.
EngineThreadingContext = registry/guard/cancellation authority.
GameThreadRuntime/RenderThreadRuntime/WorkerPool = physical thread owners.
```

The context does neither too much nor too little for its current design. The main risk is conceptual misuse: a Role check passing does not by itself prove that the correct module owns the responsibility.

## 16. EventBus Audit

### Current behavior

- `Publish` is synchronous.
- Handlers run on the publisher's current thread.
- The handler list is snapshotted before invocation.
- Registry mutation is not synchronized.
- EventBus has no queue, no owner routing and no TKE Role enforcement.

### Ownership model

Normal event dispatch is publisher-context dispatch:

```text
Platform publishes -> handlers execute on Platform.
Game publishes -> handlers execute on Game.
Render publishes -> handlers execute on Render.
```

Cross-thread delivery must not be silently inferred from `Publish`. Existing specialized boundaries are the current correct mechanism for Input, Config, Render and Window operations.

### API decision

No second EventBus API is justified by the current evidence. A `PublishThreadSafe` name would not identify the destination owner or queue. If future events need automatic routing, the event contract must include an owner/domain route and use an explicit owner boundary; this is a separate architecture feature.

## 17. Backend Boundary Audit

### Valid boundaries

- Silk.NET Window types are confined to `TKingEngine.Infrastructure.Window` and native platform adapters.
- Silk.NET Input types are confined to Infrastructure Input and conversion boundaries.
- Vulkan types are confined to Graphics backend/API infrastructure.
- Native Window handles cross as neutral `INativeWindowHandle`/`GraphicsNativeWindowHandle` values, not raw Silk.NET types.
- Graphics abstractions expose neutral `GraphicsDevice`, `GraphicsPresenter`, commands and submissions.

### Suspected leaks

The repository search found direct Silk.NET references in `TKingEngine.Modules` legacy/compatibility code, including:

- `TKingEngine.Modules.World.Raycast` using `Silk.NET.Maths`.
- `TKingEngine.Modules.Camera.Old` using `Silk.NET.Maths`.
- `TKingEngine.Modules.Texture.TextureManager` referencing legacy OpenGL compatibility types.

These are not part of the active Phase-10 Vulkan runtime path based on current module wiring, but they are architectural leaks or legacy remnants. They must be classified before any refactor:

```text
VALID BACKEND BOUNDARY:
    Infrastructure/Graphics backend, native adapter, converter.

ARCHITECTURAL LEAK:
    active Module/Core/API type exposes Silk.NET/Vulkan/OpenGL-specific state.

LEGACY/UNUSED:
    old code not registered in active composition, but still dependency-visible.
```

No backend migration is performed in this reconciliation.

## 18. Hidden Thread Ownership Audit

| Hidden ownership mechanism | Location | Meaning | Assessment |
|---|---|---|---|
| `ownerThread = Thread.CurrentThread` | SilkNetWindowDevice constructor | native Window creating-thread constraint | valid technical guard; architecture must remain outside Device |
| `Thread.CurrentThread.Name` | EngineLoop/Runtime classes | diagnostic identity | valid diagnostics, not ownership source |
| `ManagedThreadId` | exceptions/tests/cancellation | evidence and diagnostics | not an owner contract by itself |
| callback thread assumption | Silk.NET callbacks | native callback context | valid if backend contract guarantees owner; must be adapted to Platform boundary |
| `[ThreadStatic] currentFrame` | EngineThreadingContext | logical TKE role scope | valid Role implementation |
| `roleOwners` Thread references | EngineThreadingContext | exclusive role ownership | valid affinity registry |

The only hidden ownership that requires architectural caution is native Device constructor capture. It should remain a safety assertion but not be the sole declaration of Platform ownership.

## 19. Queue Ownership Matrix

| Queue | Producer | Consumer | Domain owner | Runtime executor | Full/shutdown semantics |
|---|---|---|---|---|---|
| Game messages | Platform/non-Game config producer | Game | Game/Input/Window/Config | GameThreadRuntime | bounded `TryWrite`, reject on full/stop |
| Render messages | Platform | Render | Graphics/Window boundary | RenderThreadRuntime | bounded `TryWrite`, reject on full/stop |
| Game Render submissions | Game | Render | Renderer | Game/Render managers | bounded; current Phase-10 drop policy for ephemeral submissions |
| Worker work | Game | Worker(s) | requesting module | WorkerPool | bounded; Submit may return null |
| Worker results | Worker(s) | Game | requesting module | WorkerPool | bounded; current overflow loses delivery |
| Window Platform commands | non-Platform | Platform | WindowModule | WindowPlatformCommandQueue | bounded, final drain on shutdown |
| Config reload requests | watcher/stabilizer | Game | Configuration | ConfigurationService/Game wake | DropOldest request policy |
| Config applications | Worker | Game | Configuration | ConfigurationService | bounded; candidate apply Game-affine |

Queues are transport boundaries, not domain owners. A queue must not decide domain meaning beyond its documented admission/order/drop policy.

## 20. Read/Write Ownership Matrix

| State | Owner | Platform | Game | Render | Worker | Transfer |
|---|---|---|---|---|---|---|
| Native Window | Platform/Device | R/W | X | X | X | commands/observations |
| Window desired state | Window Config module | R apply | O/W runtime decision | R presentation only | candidate read | Game -> Platform command |
| InputState | Input/Game | native capture only | O/W | X | X | immutable input events |
| Game State | Game | X | O/W | R snapshot only | immutable input only | snapshots/results |
| TimeState | Time module/Game | X | O/W | R frame values | X | Frame snapshot |
| FrameContext | Game | X | O/W before capture | R snapshot | X | immutable snapshot |
| Renderer state | Renderer/Render | X | W submission only | O/R/W | X | RenderSubmission |
| Graphics state | Graphics/Render | presentation value only | X | O/R/W | X | PresentationChange |
| ConfigManager | Configuration/Game | startup/observation only | O/R/W | subset request only | candidate only | WorkerResult |
| CPU asset data | requesting owner/Worker | X | R/W where current API | R immutable | O during preparation | immutable result |
| GPU resources | Graphics/Render | X | X | O/R/W | X | upload command/data |
| Worker job book | WorkerPool | X | submit/read result | submit/read result if future | O/W internal | job/result values |

## 21. Thread Responsibility Matrix

| Responsibility | Platform | Game | Render | Worker |
|---|---|---|---|---|
| Native Window | OWNER | X | X | X |
| Window Commands | OWNER/EXECUTOR | REQUEST | X | REQUEST only through owner |
| Window Events | PRODUCER | CONSUMER | X | X |
| Game Simulation | X | OWNER/EXECUTOR | X | X |
| Input Acquisition | OWNER/EXECUTOR | X | X | X |
| Input Interpretation | X | OWNER/EXECUTOR | X | X |
| Frame Preparation | X | OWNER/EXECUTOR | CONSUMER | X |
| Render Submission Creation | X | PRODUCER | CONSUMER | PRODUCER only via explicit owner contract |
| Rendering | X | X | OWNER/EXECUTOR | X |
| GPU Resource Execution | X | X | OWNER/EXECUTOR | X |
| Background CPU/I/O | X | REQUESTER | REQUESTER | OWNER/EXECUTOR |
| Worker Results | X | OWNER* | OWNER* | PRODUCER |
| Engine Shutdown | COORDINATOR | PARTICIPANT | PARTICIPANT | PARTICIPANT |

`OWNER*` means the owner is the requesting domain. The current production Worker result consumer is Game; a future Render-owned job must declare Render as result owner explicitly.

## 22. Architecture vs Implementation vs Runtime

| Responsibility | Architecture | Implementation | Runtime | Reconciliation |
|---|---|---|---|---|
| `Window.SetTitle` | Platform-owned execution, Window-module policy | Window command -> Device -> Silk.NET | Platform thread | execution correct; policy/technical layers explicitly separated after Phase 10 |
| Input mutation | Game-owned | InputManager applies PlatformInputEvent | Game thread | aligned |
| Game lifecycle | Game execution, EngineLifecycle dispatch | GameThreadRuntime -> EngineLifecycle | Game thread | aligned |
| Frame construction | Game-owned | GameThreadRuntime.ProcessFrame | Game thread | aligned |
| Frame delivery | Game -> Render boundary | latest snapshot read by Platform then Render queue | Platform mediates transport | functional but indirect boundary |
| Renderer execution | Render-owned | RendererManager.Render | Render thread | aligned |
| Graphics init | Render-owned | GraphicsManager render initializable | Render thread | aligned |
| Resize detection | Platform-owned | Window callback/EngineLoop.OnResize | Platform | aligned |
| Resize apply | Render-owned Graphics state | RenderPresentationChange -> GraphicsManager.Resize | Render | aligned |
| Config detection | external | FileSystemWatcher/Stabilizer | framework callback/Task continuation | outside TKE role; explicit boundary needed |
| Config apply | owner-specific, Game subset | ConfigurationService Game apply | Game | aligned for active path |
| Worker result delivery | requesting owner | WorkerResult queue to Game | Worker -> Game | aligned for active path |
| Worker result drop | explicit contract required | result silently discarded on full result queue | no owner-visible status | unresolved contract |
| Native affinity | Platform/Infrastructure boundary | Device captures constructor thread | Platform | technical guard correct; architecture declaration indirect |

## 23. Architectural Violations

### 23.1 Confirmed or strongly evidenced

1. `WorkerWorkStatus.Dropped` has no complete semantic producer or owner-visible delivery path.
2. Worker result overflow can discard completed work without an owner-visible status.
3. `ResourceChangeStabilizer` task lifetime is not fully part of TKE shutdown/join semantics.
4. Active/legacy module code contains direct Silk.NET references outside Infrastructure boundary candidates.

### 23.2 Responsibility clarity smells

1. Generic `Action` callbacks in Game/Render Runtime obscure the owning module.
2. Root aggregates Render resource disposal, which can be misread as Root owning module resources.
3. Window domain, Window instance, transition policy, command queue and native Device form a distributed responsibility chain without one concise contract document.
4. Platform mediates the current FrameSnapshot path even though Game produces the frame and Render consumes it.

### 23.3 Not confirmed as violations

- `SilkNetWindowDevice` capturing its owner thread is not itself wrong; it is a native technical guard.
- Game/Render/Platform physical thread existence is confirmed.
- GraphicsManager Render affinity is confirmed.
- EventBus has no automatic routing, but no active cross-thread EventBus requirement was established.
- The current Game-to-Render drop policy is a deliberate Phase-10 resolution for ephemeral submissions, not a thread ownership violation.

## 24. Root Causes

### Root cause A: Execution and domain ownership are expressed in different places

Core Runtime classes define execution. Modules define domain state. Backend/Infrastructure define technical access. The implementation works, but generic callbacks and Root composition hide the relationship.

### Root cause B: Transport abstractions do not always expose result semantics

Channels enforce producer/consumer roles, but queue overflow policy can be semantically different from job state. `Dropped` exposes this unresolved distinction.

### Root cause C: External async work has no TKE Role

File watcher callbacks and `Task.Delay` continuations are external execution contexts. They need an explicit boundary contract but should not be mislabeled as Game/Worker threads.

### Root cause D: Native boundary and architecture boundary overlap in Device types

The Device must guard native affinity, while TKE must decide Platform ownership. Both concerns are present in one class, making the architectural owner less obvious.

## 25. Required Refactoring Boundaries

No refactoring is performed here. The following are the permitted conceptual boundaries for a later implementation phase.

### Boundary A: Runtime transport vs domain adapter

```text
Current
  -> GameThreadRuntime receives generic callbacks

Problem
  -> semantic owner is hidden in Configure arguments

Target
  -> Runtime remains transport/executor; named module adapters retain policy

Why
  -> prevents Game runtime becoming Input/Window/Config owner

Affected components
  -> GameThreadRuntime, EngineLoop, InputModule, WindowConfigurationService,
     ConfigurationService, EngineBootstrap

Thread boundary
  -> Platform -> Game

Ownership change
  -> none in domain; only explicit declaration

Lifetime consequence
  -> adapters must stop accepting messages before Game join/Dispose
```

### Boundary B: Render execution vs module resource lifetime

```text
Current
  -> Root supplies aggregate disposeRenderResources callback

Problem
  -> Runtime callback can appear to own module resources

Target
  -> Render Runtime executes module-owned disposal plan on Render

Why
  -> preserves module ownership while guaranteeing Render affinity

Affected components
  -> RenderThreadRuntime, EngineBootstrap, Renderer/Texture/Mesh/Graphics modules

Thread boundary
  -> Platform shutdown -> Render join/resource execution

Ownership change
  -> modules remain resource owners; Runtime remains executor

Lifetime consequence
  -> module disposal must be ordered after Render execution completion
```

### Boundary C: Window domain vs native Device

```text
Current
  -> Device contains native callbacks, operations and owner capture

Problem
  -> technical native guard is easily mistaken for TKE ownership policy

Target
  -> Window module defines command/snapshot contract; Device remains native adapter

Why
  -> preserves replaceable backend and explicit Platform execution

Affected components
  -> WindowModule, WindowPlatformCommandQueue, WindowInstance, WindowBackend,
     SilkNetWindowDevice, EngineLoop

Thread boundary
  -> Game/other producer -> Platform -> native Window

Ownership change
  -> no native ownership move; architectural responsibility becomes explicit

Lifetime consequence
  -> command queue must drain/stop before Device disposal
```

### Boundary D: Worker result delivery

```text
Current
  -> Worker result write can fail and silently dispose completed job

Problem
  -> owner cannot distinguish result loss from cancellation or in-flight work

Target
  -> explicit admission, execution and delivery semantics per job owner

Why
  -> a worker result is an ownership transfer, not only a queue item

Affected components
  -> WorkerPool, WorkerJob, WorkerResult, WorkerWorkStatus, ConfigurationService

Thread boundary
  -> Worker -> declared owner

Ownership change
  -> result state must have explicit delivery owner

Lifetime consequence
  -> Job/Result lifetime must remain valid until accepted or explicitly abandoned
```

### Boundary E: External async detection

```text
Current
  -> FileSystemWatcher/Task.Delay outside TKE Role lifecycle

Problem
  -> shutdown cannot prove callback/task quiescence

Target
  -> external detector only produces a TKE-boundary notification with explicit lifetime

Why
  -> external async context must not become an implicit domain owner

Affected components
  -> ResourceWatcher, ResourceChangeStabilizer, ConfigurationService, WorkerPool

Thread boundary
  -> external callback -> Configuration boundary

Ownership change
  -> Config remains owner; detector remains observer

Lifetime consequence
  -> detector/task completion must be part of Config shutdown contract
```

## 26. Migration Order

The following is an analysis-derived order, not an instruction to implement all items now:

1. Freeze and publish the ownership rules from this document.
2. Classify backend leaks and legacy code, especially Module-level Silk.NET/OpenGL references.
3. Make Runtime callback names/adapter ownership explicit without changing thread behavior.
4. Clarify Window domain/native Device contracts while preserving Platform execution.
5. Specify Worker job/result state machine and `Dropped` semantics.
6. Specify external async Config detector lifetime and shutdown boundary.
7. Audit FrameSnapshot transport and decide whether the current Platform mediation is intentional.
8. Audit CPU asset data vs Render GPU resource ownership.
9. Only then alter queues or synchronization where the ownership contract requires it.
10. Verify Thread IDs, roles, module owners, callbacks, queue state and shutdown order in a live runtime.

No item should begin by adding a lock or moving an operation to a different thread solely because an affinity exception currently occurs.

## 27. Final Target Architecture

```text
                             TKingEngine Root
                                  |
              +-------------------+-------------------+
              |                   |                   |
       Platform execution   Game execution       Render execution
       host Window owner    TKE Game Thread       TKE Render Thread
              |                   |                   |
       Window Module       Game/Time/Input/      Renderer/Graphics
       Platform commands   Config/Camera         Render lifecycle
              |                   |                   |
       Window Backend      Game state and       Render state and
       Silk.NET Device     Frame Snapshot       GPU state
              |                   |                   |
              +--------- explicit boundaries ------+
                                  |
                            WorkerPool
                       CPU/I/O -> owner result
```

Authoritative data flow:

```text
Platform
  -> native observations / immutable commands
  -> Game or Render boundary

Game
  -> simulation/input/config/frame state
  -> Render snapshots/submissions
  -> Worker requests

Render
  -> Graphics/Vulkan execution
  -> GPU resources and presentation execution

Worker
  -> isolated data/result
  -> declared owner only
```

Platform and Render both interact with presentation, but they do different things:

```text
Platform = observes and changes native Window presentation state.
Render   = operates Surface/Swapchain/GPU presentation state.
Boundary = immutable presentation change/generation.
```

## 28. Explicitly Deferred Problems

- No code refactoring of `GameThreadRuntime` or `RenderThreadRuntime` in this reconciliation.
- No new `WindowModule.Threads` layer.
- No EventBus automatic routing API.
- No global EventBus lock.
- No Worker `Dropped` implementation before semantics are specified.
- No Worker result overflow policy change.
- No Stabilizer task tracking or async shutdown implementation.
- No direct Game-to-Render frame transport rewrite.
- No Asset Worker pipeline.
- No backend leak cleanup in legacy/unused module code.
- No Vulkan/GPU pacing correction.
- No changes to physical thread creation or Platform model.

## 29. Final Architecture Rule

For every new TKE feature, answer in this order:

```text
1. Which domain owns the mutable state?
2. Which module owns the domain meaning?
3. Which thread may execute the operation?
4. Which Core Runtime owns that execution context?
5. Which boundary carries the request or snapshot?
6. Which backend/infrastructure type performs external work?
7. Which owner consumes the result?
8. Which component ends the lifetime during shutdown?
```

The result must be expressible as:

```text
Domain Owner
    -> Execution Role
        -> Runtime Boundary
            -> Backend / Infrastructure
                -> External operation
                    -> Owner-bound result
```

The following statements are not sufficient architectural decisions:

```text
"It runs on the Platform Thread."
"The backend owns it."
"GameThreadRuntime already handles it."
"A Worker can do it."
```

They must be replaced by an explicit domain owner, execution owner, boundary and lifetime owner.

Phase 10 reconciliation is complete when this rule is accepted as the prerequisite for Phase 10B. Implementation corrections must follow the migration order and must document ownership changes before modifying runtime code.
