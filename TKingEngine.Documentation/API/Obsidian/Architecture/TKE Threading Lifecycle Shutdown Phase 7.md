# TKE Threading - Phase 7: Lifecycle, Shutdown and Resource Lifetime

**Status:** Analysiert und verifiziert

**Stand:** 2026-09-26

## 1. Lifecycle Integration

Der bestehende TKE-Lifecycle bleibt die Composition-Struktur:

```text
Build
-> Config
-> Wire
-> Validate
-> Activate
-> Runtime
-> Dispose
```

Die Thread-Lifetimes werden nicht als zweite Modul-Lifecycle-Struktur eingefuehrt. Sie werden in `EngineLoop`, `EngineBootstrap`, `GameThreadRuntime`, `RenderThreadRuntime` und `WorkerPool` an die bestehenden Phasen angebunden.

## 2. Actual Startup Order

Der tatsaechliche Runtime-Pfad ist:

```text
EngineBootstrap.Build
  -> create EngineThreadingContext
  -> create WorkerPool (not running)
  -> register modules and services
  -> Build
  -> Config
  -> Wire
  -> Validate
  -> create EngineLoop / GameContext
  -> bind Game, Render and Worker boundaries

EngineLoop.Run
  -> threading.Start
  -> enter Platform role
  -> Silk.NET Window.Run

Window Loaded callback order
  -> Bootstrap loaded handler
     -> WorkerPool.Start
     -> Module Activate
     -> Module Runtime registration
     -> RenderThreadRuntime.Start
     -> GameThreadRuntime.Start
  -> EngineLoop.OnLoad
     -> Platform initialization (Input)
     -> RenderThreadRuntime.StartRuntime
        -> Render initialization (Graphics, Mesh, Texture)
     -> GameThreadRuntime.StartRuntime
        -> Game initialization already prepared on Game thread
     -> Runtime becomes active
```

`GraphicsModule.Activate` creates the backend object and captures the immutable `PresentationDescription` from the Platform-owned Window. Vulkan GPU initialization occurs only in `EngineLifecycle.InitializeRenderAll` on the Render thread.

## 3. Startup Dependency Graph

```text
Platform role / Window
  -> valid Silk.NET Window
  -> valid Native Handle
  -> PresentationDescription
       |
       +-> Graphics backend composition object
       |
       +-> RenderThreadRuntime startup
              -> Vulkan Surface
              -> Graphics Device
              -> Swapchain
              -> Renderer

WorkerPool
  -> starts after Window Loaded and before Activate
  -> receives only Game-originated Work Requests

GameThreadRuntime
  -> thread starts after Runtime registration
  -> Game initialization runs on Game role
  -> runtime processing opens after OnLoad startup barrier
```

Workers may start before module `Activate`, but no Work Request is submitted until the Game runtime boundary is active. The Worker Pool receives no Window, Graphics or Module mutable state.

## 4. Lifecycle Ownership Matrix

| Phase | Owner / executor | Resources valid | Allowed work | Not allowed |
|---|---|---|---|---|
| Build | Composition / Platform setup | module objects, registries | construct modules and services | runtime threads, GPU work |
| Config | Composition owner | configuration definitions | prepare startup config | cross-thread runtime apply |
| Wire | Composition owner | module dependencies, Window object | bind services and boundaries | runtime work, GPU initialization |
| Validate | Composition owner | fully wired composition | validate contracts | accepting runtime work |
| Worker start | Platform/runtime orchestrator | threading context | create Worker threads | reading incomplete module state |
| Activate | Platform loaded callback | valid Window/native handle | create backend composition objects, callbacks | Render-owned GPU use |
| Runtime registration | Platform loaded callback | all module objects | register Game/Render/initialization systems | executing registered systems |
| Render start | Render runtime | PresentationDescription | initialize Graphics/Mesh/Texture GPU resources | Window API calls |
| Game start | Game runtime | GameContext and Game callbacks | Game initialization and Game ownership | Render/Graphics mutation |
| Runtime | respective owner threads | all required owners active | owner-local execution and explicit messages | direct foreign-state mutation |
| Dispose | Platform orchestrator plus owner-thread cleanup | only resources not already released | stop, join, dispose in dependency order | dispose while consumer still runs |

## 5. Runtime Entry

Runtime begins only after:

1. Threading context is running.
2. Worker Pool is started.
3. Module `Activate` and `Runtime` registration have completed.
4. Render and Game OS threads have been created.
5. Platform initialization has completed.
6. Render initialization has completed.
7. Game runtime start has completed.

The Game and Render start methods use completion signals. `StartRuntime` does not return before the corresponding owner has passed its startup barrier or reported failure.

## 6. Thread Lifecycle

### Game

```text
Created
-> Starting
-> Running
-> Stopping
-> Stopped
-> Disposed
```

Game initialization and all Game lifecycle dispatch run inside `ThreadRole.Game`.

### Render

```text
Created
-> Starting
-> Running
-> Stopping
-> Stopped
-> Disposed
```

Render initialization and Render resource disposal run inside `ThreadRole.Render`.

### Worker Pool

```text
Created
-> Starting
-> Running
-> Stopping
-> Stopped
-> Disposed
```

The Worker Pool uses the existing engine cancellation token and joins every created Worker thread before reaching `Stopped`.

## 7. Cancellation Model

`EngineThreadingContext.CancellationToken` is the engine-lifetime cancellation source. Game, Render and Worker infrastructure observe the same token.

```text
BeginShutdown
  -> cancellation.Cancel
  -> Game wake / exit
  -> Render wake / exit
  -> Worker wake / exit
  -> owner-specific completion/join
```

Cancellation is not treated as completion. Each owner must be joined or signaled as stopped before dependent resources are released.

## 8. Shutdown Order

The actual normal shutdown path is:

```text
Platform close callback
  -> stop accepting Window platform commands
  -> BeginShutdown / signal engine cancellation
  -> StopAndJoin Game thread
  -> StopAndJoin Worker Pool
  -> StopAndJoin Render thread
       -> Renderer cleanup
       -> Texture GPU cleanup
       -> Mesh GPU cleanup
       -> Graphics backend cleanup
       -> Vulkan GPU/swapchain/surface cleanup
  -> process remaining safe Platform commands
  -> orchestrator.RunDisposePhase
  -> EngineLifecycle.DisposeAll
  -> CompleteShutdown
  -> Window/platform disposal
```

The Module Dispose phase is idempotent after owner-thread cleanup. GPU-affine cleanup is not deferred to the later Platform module disposal call.

## 9. Shutdown Dependency Graph

```text
Game frame production
  -> Game stop/join

Worker requests/results
  -> Worker Pool stop/join

Render submissions/presentation messages
  -> Render stop/join

Renderer
  -> Mesh/Texture GPU resources
  -> command resources
  -> Swapchain dependents
  -> Swapchain
  -> Presenter synchronization
  -> Vulkan Surface
  -> Device / Instance

Window native handle
  -> remains valid until Render join and Surface cleanup complete
  -> Window disposal
```

Window disposal is not allowed while Render can access Surface, Swapchain, Presenter, Device or Native Handle data.

## 10. Stop Accepting Work

Shutdown closes acceptance at each boundary:

- Window platform commands: `StopAcceptingPlatformCommands`
- Game frame/input/config queues: engine cancellation and queue completion behavior
- Worker Work Queue: `WorkerPool.StopAndJoin` completes the queue
- Render endpoint: `RenderThreadRuntime.StopAndJoin` completes the message queue
- Game-to-Render submission queue: Renderer disposal completes it

Messages already accepted are either processed before owner termination or rejected/discarded according to the owner-specific shutdown path. No new work is intentionally submitted after `BeginShutdown`.

## 11. Worker Lifetime

Worker shutdown is ordered before Module disposal:

```text
Engine cancellation
  -> Worker requests stop
  -> queued/running cooperative work is cancelled
  -> Worker threads exit
  -> all Worker threads join
  -> Worker Pool stopped
```

Worker Results cannot be delivered after engine cancellation because the Result queue checks the shared cancellation token. Config reload requests after Config disposal are rejected by the completed bounded request queue.

## 12. Render Lifetime

Render shutdown is owner-local:

```text
Render endpoint stops accepting
  -> Render loop exits
  -> Render-owned disposal callback executes under ThreadRole.Render
  -> Render thread stops
  -> Window may be disposed
```

The Render thread is never disposed by a foreign thread while Render-owned GPU operations are still running.

## 13. Graphics and GPU Lifetime

| Resource | Created | Used | Destroyed | Dependency |
|---|---|---|---|---|
| Vulkan Surface | Render | Render | Render | Vulkan instance and valid native Window target |
| Device | Render | Render | Render | Instance and selected physical device |
| Swapchain | Render | Render | Render | Surface, Device |
| Images / Image Views | Render | Render | Render | Swapchain |
| Framebuffers / Render Pass | Render | Render | Render | Swapchain images/views |
| Command Pool/Buffer | Render | Render | Render | Device |
| Fences / Semaphores | Render | Render/GPU | Render | Device and in-flight work |
| Mesh GPU buffers | Render | Render | Render | Device |
| Texture images/views/samplers | Render | Render | Render | Device |
| Pipelines / shader GPU state | Render | Render | Render | Device, render pass |

`DeviceWaitIdle` remains a backend-level synchronization point during Vulkan recreation and disposal. It is not used as a global engine lock or as a substitute for thread ownership.

## 14. Queue Shutdown

Queues use explicit endpoint states conceptually:

```text
Accepting
-> Stopping
-> Draining or Cancelling
-> Completed
```

The current implementation maps this to queue completion, engine cancellation and owner joins. A queue is not considered safe merely because cancellation was signaled; its consumer thread must have stopped or its accepted contents must have been safely rejected/drained.

## 15. Event Shutdown

The synchronous EventBus has no queued cross-thread event lifetime. Platform-local resize publication executes synchronously on the Platform callback and Graphics no longer subscribes to it.

Window and FileSystem subscriptions are removed or stopped during module disposal. Resource watcher/stabilizer callbacks after disposal are rejected by lifecycle checks and completed request boundaries.

## 16. Stale Work

Relevant stale-work mechanisms:

- Render presentation generations reject old Resize messages.
- Worker Results carry `JobId` and `Generation`.
- Engine cancellation invalidates new Worker and Render submissions.
- Configuration application is serialized through Game ownership.

Chunk and asset generations are not yet consumed because those pipelines are not active Worker workloads.

## 17. Failure During Startup

If Activate, Runtime registration, Render start or Game start fails after Worker creation:

```text
Window loop exception
  -> runtimeShutdown
  -> engine cancellation
  -> stop/join Game if created
  -> stop/join Worker Pool if running
  -> stop/join Render if created
  -> Dispose initialized modules
  -> CompleteShutdown
```

If a Render or Game thread fails during its startup barrier, it signals the shared engine cancellation and exposes the captured failure to the Platform callback. The corresponding `StartRuntime` reports that failure instead of opening Runtime.

## 18. Failure During Runtime

### Game failure

- Game captures the exception.
- Engine cancellation is signaled.
- Platform observes failure on the next callback or shutdown path.
- Worker and Render boundaries reject new work.

### Render failure

- Render captures the exception.
- Engine cancellation is signaled.
- Render-owned cleanup runs on the Render role.
- Platform shutdown stops Game and Worker before module disposal.

### Worker work failure

- Work item failure becomes a `WorkerResult`.
- Other Worker threads remain available.
- Owner decides whether the individual failure is recoverable.

### Platform failure

- `EngineLoop.Run` catch path invokes the bound runtime shutdown when the Platform owner is still valid.
- Original Platform exception is preserved.

## 19. Deadlock Analysis

The normal shutdown wait graph is directed:

```text
Platform shutdown initiator
  -> Game join
  -> Worker join
  -> Render join
  -> Module disposal
```

No normal path requires:

```text
Game waits Render while Render waits Game
Game waits Worker while Worker waits Game
Render waits Worker while Worker waits Render
```

The Render thread may block for required Vulkan fence/present semantics. It does not synchronously wait for Game or Worker completion during normal frame processing.

## 20. Dispose Ownership

| Resource | Disposal owner |
|---|---|
| Game state | Game/module shutdown after Game join |
| Worker threads | Worker Pool runtime owner |
| Renderer state | Render thread |
| Mesh/Texture GPU resources | Render thread |
| Graphics backend/device | Render thread |
| Surface/Swapchain | Render thread |
| Window/native input | Platform/module disposal after Render join |
| Composition registries | Composition/Platform shutdown after all runtime owners stopped |

Module `Dispose` remains the composition-level contract. Where a resource requires a specific owner thread, owner-thread cleanup occurs before the later idempotent module disposal pass.

## 21. Remaining Risks

- `ResourceChangeStabilizer` still uses internally scheduled `Task.Delay` continuations and does not expose a complete task join protocol.
- The actual external OS guarantee for Vulkan Surface creation remains backend/platform-specific.
- Platform callback failure handling depends on the callback still executing on the registered Platform owner.
- Some synchronous Asset/Shader APIs can still perform file I/O on their caller and are not yet Worker-result APIs.
- A full runtime integration test with a live Silk.NET/Vulkan Window is not part of the repository test suite.

## 22. Verification

The lifecycle and thread contracts are covered by the existing runtime tests:

- Game startup, cancellation and join
- Render startup, physical Render role and owner-thread disposal
- Worker startup, work completion, cancellation and join
- Render presentation generation handling
- bounded queue completion and cancellation
- Game-to-Render submission

Phase-7-specific runtime scenarios that require a live Window/GPU remain manual/integration-test work:

- Resize during shutdown
- Fullscreen transition during shutdown
- Vulkan startup failure after Surface creation
- Swapchain recreation failure during shutdown
- Platform callback failure after partial startup

## 23. Phase 8 Readiness

The active lifecycle now has explicit owner ordering:

```text
Composition
  -> Platform Window
  -> Worker Pool
  -> Activate / Runtime registration
  -> Render thread
  -> Game thread
  -> Runtime

Shutdown
  -> Stop accepting work
  -> Engine cancellation
  -> Game join
  -> Worker join
  -> Render join and GPU cleanup
  -> Module disposal
  -> Window/platform disposal
```

Further work can focus on runtime stress testing, failure injection and complete async stabilization rather than redefining the ownership architecture.
