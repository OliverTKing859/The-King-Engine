# TKE Threading Runtime Failure Analysis - Phase 10 Instrumentation

**Status:** Diagnoseinstrumentierung implementiert  
**Scope:** Core Loop, EngineLoop, Bootstrap und WorkerPool. RendererModule und `TKingEngine.Graphics` wurden nicht geändert.

## 1. Instrumentierte Bereiche

### EngineLoop / Platform

- Platform execution context and loop entry
- `EngineLoop.OnLoad` entered/completed
- `EngineLoop.OnUpdate` first callback
- `EngineLoop.OnRender` first callback
- first Game frame queued by Platform
- Game/Render queue rejection
- Platform close callback
- Platform loop failure with thread ID, role, state and stack
- Loaded callback subscription order for `EngineLoop.OnLoad` and `EngineBootstrap.loaded`

### EngineBootstrap

The actual `Loaded` callback sequence now logs:

```text
WorkerPool.Start
RunActivatePhase
RunRuntimePhase
RenderThread.Start
GameThread.Start
```

The Bootstrap `Loaded` callback has explicit entered/completed messages.

### GameThreadRuntime

- Game thread creation/name/managed ID
- entry into `Run`
- initialization start/completion
- initialization signal set
- startup wait before/after
- runtime start requested/signal set/completed
- runtime/cancellation wait before/after
- wake wait/awake at Debug level
- first Game frame queued
- first Game frame published
- first Game frame processed
- Game/input/config queue rejection
- structured failure block
- stopping/stopped messages

### RenderThreadRuntime

- Render thread creation/name/managed ID
- entry into `Run`
- initialization wait before/after
- runtime start requested/signal set/completed
- Platform wait for `renderInitialized` before/after
- Render lifecycle initialization start/completion
- `renderInitialized` signal set
- wake wait/awake at Debug level
- first Render frame queued
- first Render frame received
- first Render frame dispatched
- Render/presentation queue rejection
- structured Render failure block
- Render resource disposal failure
- stopping/stopped messages

### WorkerPool

- Worker creation/name/managed ID
- Worker started/stopped
- Worker failure including ID/thread/role/exception
- Worker shutdown wake signal

## 2. Expected Successful Startup Sequence

The exact log order may contain module logs between these messages, but the relevant sequence is:

```text
Platform runtime entered
Platform loop entered
Loaded callback subscription: EngineBootstrap.loaded
Loaded callback subscription: EngineLoop.OnLoad
Platform Loaded callback entered: EngineBootstrap.loaded
Startup step: WorkerPool.Start
Worker NN created
Worker NN started
Startup step: RunActivatePhase
Startup step: RunRuntimePhase
Startup step: RenderThread.Start
Render thread created
Render thread entered Run
Render initialization wait started
Startup step: GameThread.Start
Game thread created
Game thread entered Run
Game initialization START
Game initialization COMPLETE
Game initialized signal set
Platform Loaded callback completed: EngineBootstrap.loaded
Platform Loaded callback entered: EngineLoop.OnLoad
Render runtime start requested
Render runtime start signal set
Render lifecycle initialization START
Render lifecycle initialization COMPLETE
Render initialized signal set
Platform finished waiting for Render initialization
Render runtime started
Game runtime start requested
Game runtime started / runtime signal set
Platform Loaded callback completed: EngineLoop.OnLoad
FIRST PLATFORM UPDATE
FIRST GAME FRAME QUEUED BY PLATFORM
FIRST GAME FRAME PUBLISHED
FIRST GAME FRAME PROCESSED
FIRST PLATFORM RENDER CALLBACK
FIRST RENDER FRAME QUEUED
FIRST RENDER FRAME RECEIVED
FIRST RENDER FRAME DISPATCHED
```

The two Loaded subscription logs identify the actual callback registration order. They do not change that order.

## 3. Interpretation of Blocking Sequences

### Game initialization blocked

```text
Game thread created
Game thread entered Run
Game initialization START
```

without:

```text
Game initialization COMPLETE
Game initialized signal set
```

means Game is still inside `initializeGame()` or a call below it. Platform is expected to remain in `GameThreadRuntime.Start().initialized.Wait()`.

### Render initialization blocked

```text
Render lifecycle initialization START
```

without:

```text
Render lifecycle initialization COMPLETE
Render initialized signal set
```

means Render is still inside `lifecycle.InitializeRenderAll()`. Platform is expected to remain in `RenderThreadRuntime.StartRuntime().renderInitialized.Wait()`.

### Thread failed during initialization

```text
Game/Render thread entered Run
Game initialization START
ENGINE THREAD FAILURE
... State: Stopped
```

or:

```text
Render lifecycle initialization START
ENGINE THREAD FAILURE
... State: Stopped
```

means the `finally` signal should allow the waiting Platform call to return, after which `ThrowIfFailed()` should expose the saved exception.

### Thread stopped by cancellation

```text
runtime/cancellation wait completed
Game/Render thread stopping
Game/Render thread stopped
```

without an `ENGINE THREAD FAILURE` block means the thread ended through cancellation/stop rather than a captured exception. This must not be interpreted as successful runtime activation without also checking the runtime state and root cancellation state.

## 4. Queue Diagnostics

Normal successful writes are intentionally not logged per frame. Only these events are logged:

```text
FIRST GAME FRAME QUEUED BY PLATFORM
FIRST GAME FRAME QUEUED
FIRST RENDER FRAME QUEUED
Game frame queue write failed/full/stopped
Game input queue write failed/full/stopped
Game configuration queue write failed/full/stopped
Render frame queue write failed/full/stopped
Render presentation queue write failed/full/stopped
Game frame rejected by queue
Render frame rejected by queue
```

The logs distinguish queue admission failure from a thread that never reached its loop.

## 5. Failure Visibility

Game, Render and Platform failures now include:

```text
Thread
ManagedThreadId
ThreadRole
State
Exception
StackTrace
```

The existing `ExceptionDispatchInfo` storage and cancellation behavior remain unchanged. Worker failures are logged with Worker ID, managed thread ID, role, exception and stack trace. Worker failure propagation to EngineLoop remains an unresolved behavior and is intentionally not changed by instrumentation.

## 6. No Diagnostic Timeouts

No `Wait(TimeSpan)`, timeout, retry loop or forced cancellation was added to the startup waits. The purpose of the logs is to identify the exact wait/initialization boundary without hiding an indefinite wait.

## 7. Current Unknowns After Instrumentation

The following require a real next Engine start and log capture:

- whether the active Window callback thread is the expected Platform owner in Visual Studio,
- whether `GameThreadRuntime.Start()` returns normally after initialization,
- whether `RenderThreadRuntime.StartRuntime()` returns after `renderInitialized`,
- whether the first Game frame is published and processed,
- whether the first Render frame reaches `Dispatch`,
- whether a Worker fails before or during the reported Game/Render issue,
- whether the active runtime contains a separate `PlatformThreadRuntime` or uses the caller of `EngineLoop.Run`.

No runtime cause is claimed solely because an instrumentation point exists. The next run must be classified by the observed log sequence.

## 8. Observed CyA Diagnostic Run

One native run after instrumentation produced the following verified milestones:

```text
Platform runtime entered | Name=TKE Platform Thread | Id=2 | Role=Platform
Platform loop entered | Name=TKE Platform Thread | Id=2 | Role=Platform
Worker 01..14 created and started
Render thread created | Name=TKE Render Thread | Id=20 | Role=Render
Render thread entered Run | ... | Id=20 | Role=Render
Game thread created | Name=TKE Game Thread | Id=21 | Role=Game
Game thread entered Run | ... | Id=21 | Role=Game
Game initialization START
Game initialization COMPLETE
Game initialized signal set
Render runtime start requested
Render lifecycle initialization START
Render lifecycle initialization COMPLETE
Render initialized signal set
Render runtime started
Game runtime started / runtime signal set
FIRST PLATFORM UPDATE
FIRST GAME FRAME PUBLISHED
FIRST GAME FRAME QUEUED
FIRST PLATFORM RENDER CALLBACK
FIRST RENDER FRAME QUEUED
FIRST RENDER FRAME RECEIVED
FIRST GAME FRAME PROCESSED
FIRST RENDER FRAME DISPATCHED
```

The same run then produced two distinct failure observations:

1. Render failed in the existing Vulkan path with `ErrorOutOfPoolMemory` while allocating a descriptor set. This is outside the instrumentation scope and no Graphics/Renderer fix was made.
2. After Render cancellation, Platform rejected a subsequent Render frame queue write and reported `Render frame rejected by queue`.

This run proves that Platform, Game, Render and Worker startup reached their expected diagnostic points. It does not prove that the runtime remains healthy after the existing Render backend failure.
