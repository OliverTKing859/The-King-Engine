# TKE Thread Runtime Architecture Implementation - Phase 10

**Status:** Core Platform Runtime implemented; Game/Render/Worker ownership preserved; remaining backend/runtime issues explicitly documented  
**Date:** 2026-09-26  
**Verification:** Solution build successful, 76 tests successful, native CyA runtime reached Platform/Game/Render startup.

## 1. Implementation Objective

Phase 10 implements the execution-side ownership correction derived from Phase 9 and the Ownership Reconciliation:

```text
Core Runtime
    owns physical execution contexts and lifecycle mechanics

Module
    owns domain state and domain responsibility

Backend
    owns concrete external API implementation

Infrastructure
    owns native resources and native API adapters

WorkerPool
    owns isolated background execution and result transport
```

The implementation does not add a global synchronization mechanism. It adds one missing physical execution context: `PlatformThreadRuntime`.

## 2. Implemented Changes

### 2.1 `PlatformThreadRuntime`

Added:

```text
TKingEngine.Core.Loop.PlatformThreadRuntime
```

Responsibilities:

- creates a physical OS thread,
- names it `TKE Platform Thread`,
- enters `ThreadRole.Platform`,
- executes the Platform callback/window loop,
- captures and logs Platform exceptions,
- signals engine cancellation on failure,
- joins before returning to the caller.

The runtime does not own Window domain state, Game state, Render state or module policy.

### 2.2 `EngineLoop`

`EngineLoop.Run` now starts the `PlatformThreadRuntime` instead of executing `Window.Run` on the caller thread. Window callbacks, Platform command processing, input polling, resize handling and close handling therefore execute on the physical Platform runtime thread.

`EngineLoop` remains an orchestrator. It binds callbacks and routes data to Game/Render boundaries; it does not become the Window or Graphics domain owner.

### 2.3 Window composition boundary

The early `WindowModule.Wire` path no longer enters a persistent `ThreadRole.Platform` scope on the host thread. This prevents the host thread from being registered as the exclusive Platform Role owner before the dedicated Platform runtime starts.

The Window module still owns Window domain composition and command policy. The Platform runtime owns callback execution.

### 2.4 Native Device ownership

`SilkNetWindowDevice` no longer establishes TKE's Platform architecture through:

```csharp
ownerThread = Thread.CurrentThread;
```

and no longer uses that captured constructor thread as the primary TKE ownership source. Native Window operations are now reached through the Platform runtime and Window Platform command boundary.

The Device remains the Infrastructure owner of the Silk.NET resource and native adapter implementation.

### 2.5 Failure-path ownership

If the Platform loop fails, `EngineLoop.RunPlatformLoop` invokes the existing runtime shutdown action while still executing on the Platform runtime thread, then preserves the original exception. This prevents the host thread from attempting Platform-affine Worker/Window cleanup after the Platform context has already exited.

### 2.6 Shutdown order

The bound shutdown sequence now stops runtime resources in this order:

```text
Stop accepting Platform commands
    -> BeginShutdown
    -> Game join
    -> Render join
    -> Worker join
    -> final Platform command drain
    -> module disposal
```

The Platform runtime remains the coordinator and executes the shutdown action.

### 2.7 Platform runtime test

Added `PlatformThreadRuntimeTests.PlatformRuntimeCreatesNamedPhysicalPlatformThread`, verifying:

- Platform thread ID differs from the caller,
- current role is `ThreadRole.Platform`,
- physical name is `TKE Platform Thread`.

## 3. Runtime Ownership Model

```text
Host / caller
    |
    +-- starts PlatformThreadRuntime and waits
             |
             +-- TKE Platform Thread
                    |
                    +-- Silk.NET Window.Run
                    +-- Window callbacks
                    +-- Platform commands
                    +-- native input acquisition
                    +-- resize/close handling
                    |
                    +-- GameThreadRuntime -> TKE Game Thread
                    +-- RenderThreadRuntime -> TKE Render Thread
                    +-- WorkerPool -> TKE Worker NN
```

The `EngineThreadingContext` still describes and enforces logical role identity. It does not create any of these physical threads.

## 4. Platform Responsibility

### Platform runtime owns

- physical Platform OS thread,
- Platform role scope,
- Window callback execution,
- Platform command pumping,
- native input acquisition,
- native Window command execution,
- Platform-side shutdown coordination.

### Window module owns

- Window domain state,
- Window configuration interpretation,
- Window transition policy,
- Window-facing abstractions,
- Platform command meaning.

### Window backend owns

- mapping the Window backend contract to Silk.NET,
- native Window resource construction,
- native platform adapter selection.

### Silk.NET Device owns

- concrete Silk.NET Window object,
- native callback registration,
- native handle access,
- concrete native operations.

No backend class creates a TKE Game, Render or Worker thread.

## 5. Game Responsibility

`GameThreadRuntime` remains the execution owner for:

- Game initialization,
- Game lifecycle dispatch through `EngineLifecycle`,
- input event delivery to `InputManager`,
- Game-side Configuration application,
- Time advancement,
- simulation and gameplay,
- FrameContext preparation,
- immutable render data production.

It does not own Input, Window, Config or Renderer domain policy. Those callbacks remain supplied by their owning modules.

## 6. Render Responsibility

`RenderThreadRuntime` remains the execution owner for:

- Render thread creation,
- Render startup barrier,
- Render lifecycle initialization,
- Render message consumption,
- Render lifecycle execution,
- Render stop/join,
- Render-affine resource disposal callback execution.

It does not own:

- Vulkan domain policy,
- Renderer domain state,
- Window mode/title/fullscreen policy,
- Game state,
- Input state.

GraphicsManager, RendererManager and Vulkan implementation remain the domain/technical owners of their respective state.

## 7. Worker Responsibility

The existing WorkerPool remains under `TKingEngine.Core.Threading`.

```text
Owner
  -> WorkerPool.Submit
  -> WorkItem
  -> Worker thread
  -> WorkerResult
  -> declared owner
```

Workers do not receive arbitrary module references for mutation. Configuration is the active production path using Game -> Worker -> Game.

`WorkerWorkStatus.Dropped` remains an unresolved semantic contract. The current implementation can lose a result if the result queue is full, but it does not publish a `Dropped` result. This was not changed by Platform runtime implementation.

## 8. Queue Ownership

| Queue | Producer | Consumer | Owner | Purpose | Capacity/overflow | Shutdown |
|---|---|---|---|---|---|---|
| Game messages | Platform/config boundary | Game | Game/Input/Window/Config domains | input, frame, config transfer | bounded, non-blocking write/reject | Game stops and drains/disposes |
| Render messages | Platform | Render | Graphics/Window boundary | FrameContext snapshot/presentation change | bounded, non-blocking write/reject | Render queue completes on stop |
| Game Render submissions | Game | Render | Renderer | immutable draw submissions | bounded; ephemeral submissions can drop | Renderer completes/discards |
| Worker work | Game/request owner | Worker | requesting module | isolated CPU/I/O work | bounded; Submit may reject | complete/cancel/join |
| Worker results | Worker | Game | requesting module | result delivery | bounded; overflow currently loses result | pool stop/cancel |
| Window Platform commands | non-Platform callers | Platform | WindowModule | native Window commands | bounded; reject after stop | final Platform drain |
| Config reload | external callback | Game/Worker | Configuration | reload candidate flow | bounded request/application queues | channels complete on Config dispose |

## 9. Architecture vs Implementation vs Runtime

| Responsibility | Architecture | Implementation | Runtime result |
|---|---|---|---|
| Platform execution | dedicated Platform runtime | `PlatformThreadRuntime` creates OS thread | `TKE Platform Thread` observed in call stack/runtime path |
| Window callback | Platform-owned execution | `EngineLoop.RunPlatformLoop` calls `Window.Run` inside Platform runtime | Silk.NET callbacks execute from Platform runtime stack |
| Game execution | Game-owned | `GameThreadRuntime` | `TKE Game Thread` remains dedicated |
| Render execution | Render-owned | `RenderThreadRuntime` | `TKE Render Thread` initializes/render-dispatches |
| Worker execution | isolated WorkerPool | `WorkerPool` dedicated threads | `TKE Worker NN` |
| Native Window ownership | Platform execution + Infrastructure resource | Device no longer captures constructor thread as TKE source | native calls occur via Platform callback/command flow |
| Window domain policy | Window module | WindowModule/Configuration/command queue | Game requests, Platform applies |
| Graphics execution | Render | GraphicsManager/Vulkan on Render | Render initialization and RenderManager execute |
| Failure shutdown | Platform coordinator | Platform loop invokes existing runtime shutdown action | cleanup no longer falls back to host affinity |

## 10. Failure Semantics

### Platform failure

```text
Platform callback/Window.Run fails
    -> PlatformThreadRuntime logs original exception
    -> EngineLoop invokes runtime shutdown on Platform
    -> Game/Render/Worker stop and join
    -> Platform cleanup completes
    -> original exception is rethrown to caller
```

### Game failure

```text
Game runtime logs original exception
    -> root cancellation
    -> Platform continues until it observes/handles shutdown
    -> Render/Worker are stopped through Platform shutdown path
```

### Render failure

```text
Render runtime logs original exception
    -> root cancellation
    -> Platform loop failure/close path performs shutdown
    -> Render resources are disposed on Render
```

### Worker failure

Worker failures are captured into `WorkerResult.Failed` for the declared owner. A Worker thread failure is stored in the pool failure slot and logged. Worker shutdown is coordinated by Platform.

## 11. Runtime Verification

### Build

```text
dotnet build The-King-Engine.sln --no-restore
```

Result:

```text
0 errors
0 warnings
```

### Tests

```text
dotnet test TKingEngine.Test/TKingEngine.Test.csproj --no-restore
```

Result:

```text
76 passed
0 failed
```

### Native runtime

The CyA runtime reached:

```text
TKingEngine is fully Complete.
First platform render callback observed.
First RenderManager frame observed.
```

The call stack for the Platform failure path included:

```text
SilkNetWindowDevice.Run
  -> WindowLoopAdapter.Run
  -> EngineLoop.RunPlatformLoop
  -> PlatformThreadRuntime.Execute
```

This confirms that the native Window loop is now executing under the Platform runtime rather than the original host call stack.

## 12. Remaining Runtime Failure

The native run exposed a separate Render backend failure:

```text
VulkanDescriptorManager.GetOrCreate
  -> ErrorOutOfPoolMemory
  -> RenderThreadRuntime failure
```

This is a Graphics/Vulkan resource policy problem, not a Platform-thread ownership problem. It is now reported with the Render runtime role and causes the existing Platform-coordinated shutdown path instead of producing a secondary host-thread affinity violation.

The Render submission queue may subsequently report full/stopping because Render has already failed. That is a consequence of the Render failure, not the primary Platform runtime failure.

## 13. Known Implementation Boundary

Window creation still occurs during `WindowModule.Wire`, before `EngineLoop.Run` starts the dedicated Platform runtime. Runtime Window callbacks and native operations now execute through the Platform runtime, but composition-time Window construction remains a Build/Wire concern.

This is intentionally documented rather than hidden:

```text
Composition-time Window creation:
    current implementation executes during Build/Wire

Runtime Window callbacks/commands:
    execute on PlatformThreadRuntime
```

A future change that requires native Window creation itself to occur on the dedicated Platform thread must move the relevant composition boundary as a separate lifecycle change. It is not silently folded into this runtime correction.

## 14. Deferred Problems

- Vulkan descriptor pool exhaustion and GPU resource lifetime.
- Complete native Window creation-on-Platform migration during Build/Wire.
- Full `TKingEngine.Shutdown` state finalization after an asynchronous Platform close request.
- Worker result overflow and `WorkerWorkStatus.Dropped` semantics.
- ResourceChangeStabilizer task quiescence.
- EventBus owner-aware cross-thread routing.
- CPU Asset preparation and Render GPU upload ownership.
- Live Visual Studio Threads-window capture for all Worker threads under sustained load.

## 15. Final Runtime Rule

```text
Runtime = WHERE work executes
Module = WHAT domain responsibility exists
Backend = HOW external/native functionality is implemented
Worker = isolated execution and result production
```

The implementation now has an explicit physical Platform runtime. Game, Render and Worker runtimes remain physically separate. Module and backend ownership are not transferred to the runtime classes merely because those classes execute the work.
