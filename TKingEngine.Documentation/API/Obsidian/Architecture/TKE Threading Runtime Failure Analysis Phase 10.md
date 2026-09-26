# TKE Threading Runtime Failure Analysis - Phase 10

**Status:** Diagnose abgeschlossen; keine Codeänderung in dieser Analysephase  
**Date:** 2026-09-26  
**Scope:** Laufzeitfehler, stille Thread-Abbrüche, Deadlocks, Synchronisationsreihenfolge, Queue-Wakeup und Thread-Lifecycle. RendererModule und `TKingEngine.Graphics` werden nicht als eigenes Architekturproblem untersucht; Graphics-/Vulkan-Fehler werden nur als beobachtete Ursache für Render-Failure-Signale referenziert.

## 1. Executive Summary

Die aktuelle aktive Arbeitsbaum-Architektur besitzt im laufenden Pfad:

```text
Host/Main caller
  -> EngineLoop.Run
     -> ThreadRole.Platform auf dem Caller-Thread
     -> Silk.NET Window.Run
        -> GameThreadRuntime
        -> RenderThreadRuntime
        -> WorkerPool
```

Ein separater Platform-Runtime-Thread ist im aktuellen Arbeitsbaum nicht aktiv: `PlatformThreadRuntime.cs` ist im Workspace gelöscht und `EngineLoop.Run` führt `window.Run()` im bestehenden Aufruferkontext aus. Die `ThreadRole.Platform`-Rolle ist damit aktuell an den Window-Loop-Aufrufer gebunden.

Die wichtigsten Laufzeitbefunde sind:

1. Game- und Render-Startbarrieren besitzen grundsätzlich `finally`-Signale, sodass Exception-Pfade nach Start nicht dauerhaft auf `initialized` oder `renderInitialized` warten sollten. Ein echter Block ist jedoch möglich, wenn `initializeGame()` oder `InitializeRenderAll()` selbst dauerhaft blockiert.
2. Vor der jeweiligen Startbarriere wird ein Fehler zuverlässig erst nach dem Barrier-Signal sichtbar. Während einer lang laufenden Initialisierung gibt es keinen Timeout und keine externe Progress-/Failure-Signalisierung.
3. `EngineThreadingContext` signalisiert Cancellation synchron. Ein Callback, der innerhalb `CancellationTokenSource.Cancel()` blockiert, kann jeden Thread blockieren, der `BeginShutdown()` ausführt. Das ist ein potentieller systemweiter Blocking-Punkt.
4. `WorkerPool` speichert Worker-Fehler in `failure`, aber der aktive `EngineLoop` ruft `WorkerPool.ThrowIfFailed()` nicht auf. Ein Worker kann daher sterben, ohne dass Game oder Platform dies im normalen Framepfad erkennt.
5. Bei normalem Game-/Render-Fehler signalisiert der fehlerhafte Thread Cancellation. Die anderen Threads beenden ihre Loops, aber ein eindeutiger Fehlerpfad hängt davon ab, dass Platform später `ThrowIfFailed()` aufruft oder ein Callback auslöst. Das ist eine verspätete Fehlerweitergabe, kein garantiert sofortiger Engine-Abbruch.
6. `wake.Set()` plus Queue `TryWrite` ist grundsätzlich korrekt als binäres Wakeup-Modell, weil ein gesetztes `AutoResetEvent` erhalten bleibt. Es gibt kein offensichtliches Lost-Wakeup-Fenster zwischen Queue-Drain und `WaitOne`. Es gibt aber Queue-/Stop-Rennen, bei denen eine Nachricht abgelehnt wird und der aufrufende Pfad eine Exception erzeugt.
7. `RenderThreadRuntime.StartRuntime()` und `GameThreadRuntime.StartRuntime()` warten ohne Timeout. Ein Thread, der in Initialisierung oder einem externen/native Call hängt, hält den Platform-Callback dauerhaft fest.
8. Die Lifecycle-Reihenfolge ist im normalen Event-Ordering korrekt, aber sie hängt davon ab, dass der Bootstrap-`Loaded`-Handler vor `EngineLoop.OnLoad` registriert wurde. Diese Reihenfolge ist aktuell durch die Subscription-Reihenfolge gegeben, aber nicht durch einen expliziten Barriervertrag.

## 2. Current Runtime Inventory

| Runtime | Aktuelle physische Existenz | Erzeuger | Aktuelle Ausführung |
|---|---|---|---|
| Platform | ja als Window-Owner-Kontext, aber kein separater TKE-Platform-Thread im aktiven Arbeitsbaum | Aufrufer von `EngineLoop.Run` | `using EnterRole(Platform)` um `window.Run()` |
| Game | ja | `GameThreadRuntime.Start` | `new Thread(Run)`, `TKE Game Thread` |
| Render | ja | `RenderThreadRuntime.Start` | `new Thread(Run)`, `TKE Render Thread` |
| Worker | ja, Anzahl `ProcessorCount - 2`, mindestens 1 | `WorkerPool.Start` | `new Thread(RunWorker)` |
| CLR ThreadPool | möglich | Framework | nicht TKE-owned |
| FileSystemWatcher callback | möglich | OS/.NET | nicht TKE-role-markiert |
| `Task.Delay` continuation | möglich | .NET scheduler | nicht TKE-role-markiert |

Die Arbeitsbaum-Situation ist damit von einem Modell mit separatem `PlatformThreadRuntime` zu unterscheiden. Eine Datei gleichen Namens ist aktuell nicht aktiv vorhanden; daraus darf nicht geschlossen werden, dass die Klasse logisch oder physisch läuft.

## 3. Startup Control Flow

### 3.1 `EngineBootstrap.Build`

Fundstelle: `TKingEngine.Root/Engine/EngineBootstrap.cs`.

```text
Build [Host/Main caller]
  -> new EngineThreadingContext [Created]
  -> new WorkerPool [Created]
  -> ModuleRegistration
  -> ServiceRegistration
  -> RunBuildPhase
  -> RunConfigPhase
  -> RunWirePhase
  -> RunValidatePhase
  -> EngineLoop construction
  -> Game/Render callbacks configured
  -> Window/Config/Input dispatchers bound
  -> Loaded handler bound
  -> return TKingEngine
```

Der Window-Device wird während `RunWirePhase` durch `WindowModule.Wire` erzeugt. Im aktuellen Arbeitsbaum wird dort ein Platform Role-Scope verwendet, obwohl `EngineThreadingContext` noch `Created` ist. `CanEnterRole` erlaubt Platform in `Created`/`Starting`; der Host-Thread wird dadurch als Platform Owner registriert. Das ist relevant für jede spätere dedizierte Platform-Runtime: Ein anderer Thread kann die exklusive Platform-Rolle danach nicht betreten, solange dieser Owner nicht übertragen/freigegeben wird.

### 3.2 `window.Loaded`

`EngineBootstrap` registriert seinen `loaded`-Handler bereits während `Build`. `EngineLoop.Run` registriert `OnLoad` erst unmittelbar vor `window.Run`.

Aktuelle erwartete Multicast-Reihenfolge:

```text
Window.Loaded invocation
  1. EngineBootstrap.loaded
       -> StartWorkerPool
       -> RunActivatePhase
       -> RunRuntimePhase
       -> StartRenderThread
       -> StartGameThread
  2. EngineLoop.OnLoad
       -> ProcessPlatformCommands
       -> Lifecycle.InitializeAll
       -> RenderThreadRuntime.StartRuntime
       -> GameThreadRuntime.StartRuntime
```

**Wichtig:** Diese Reihenfolge ist eine implizite Delegate-Registrierungsabhängigkeit. Wird die Registration-Reihenfolge geändert, kann `OnLoad` `StartRuntime()` aufrufen, bevor Render/Game gestartet wurden.

### 3.3 Thread- und State-Zustände im normalen Start

| Schritt | Thread | Role | State vorher/nachher | Wait/Barrier |
|---|---|---|---|---|
| `EngineLoop.Run` | Host/Window owner | Platform | Threading `Created -> Starting -> Running` | kein Threadstart |
| `loaded` | Platform/Window owner | Platform | Worker `Created -> Starting -> Running` | `Thread.Start` ohne Join |
| `RunActivatePhase` | Platform | Platform | Module Active | ggf. Backend/native work |
| `RunRuntimePhase` | Platform | Platform | Runtime registrations | keine Threadbarriere |
| `StartRenderThread` | Platform | Platform | Render `Created -> Starting` | `initialized.Wait()` |
| Render `Run` | Render OS thread | Render | thread state Starting | `initialized.Set()` |
| `StartGameThread` | Platform | Platform | Game `Created -> Starting` | `initialized.Wait()` |
| Game `Run` | Game OS thread | Game | thread state Starting | `initialized.Set()` |
| `OnLoad` | Platform | Platform | Render/Game Starting -> Running | `renderInitialized.Wait()`, `runtimeStarted.Set()` |
| `StartRenderRuntime` | Platform | Platform | Render Starting -> Running | Render `renderInitialized.Wait()` |
| `StartGameRuntime` | Platform | Platform | Game Starting -> Running | Game `runtimeStarted.Set()` |

## 4. Render Initialization Analysis

### 4.1 `RenderThreadRuntime.Start`

Fundstelle: `TKingEngine.Core/Loop/RenderThreadRuntime.cs`.

```csharp
thread = new Thread(Run) { ... };
thread.Start();
initialized.Wait();
ThrowIfFailed();
```

`initialized.Wait()` wartet darauf, dass der Render-Thread entweder:

- in `Run` `initialized.Set()` erreicht, oder
- in `finally` `initialized.Set()` erreicht.

### 4.2 Render `Run`

```text
EnterRole(Render)
  -> initialized.Set()
  -> WaitAny(runtimeStarted, rootCancellation)
  -> if cancellation/stop: return
  -> lifecycle.InitializeRenderAll()
  -> renderResourcesInitialized = true
  -> renderInitialized.Set()
  -> while not cancellation and not stop:
       wake.WaitOne()
       drain Render messages
```

### 4.3 `renderInitialized` guarantee

`renderInitialized.Set()` steht sowohl im normalen Initialisierungspfad als auch im `finally`-Block:

```csharp
finally
{
    if (renderResourcesInitialized)
        disposeRenderResources();

    initialized.Set();
    renderInitialized.Set();
    state = Stopped;
    wake.Set();
}
```

Damit ist statisch bestätigt:

- `InitializeRenderAll()` wirft: `failure` wird gesetzt, Cancellation wird begonnen, `renderInitialized` wird im `finally` signalisiert, `StartRuntime` kehrt aus dem Wait zurück und `ThrowIfFailed()` kann die Exception weitergeben.
- Render kehrt wegen Cancellation vor `InitializeRenderAll()` zurück: `renderInitialized` wird im `finally` signalisiert, aber es gibt möglicherweise keine `failure`-Exception.
- Render hängt dauerhaft innerhalb `InitializeRenderAll()`: `finally` wird nicht erreicht; Platform wartet dauerhaft auf `renderInitialized.Wait()`.

### 4.4 Sicher bestätigter Render-Risiko-Befund

**Datei:** `TKingEngine.Core/Loop/RenderThreadRuntime.cs`  
**Methoden:** `StartRuntime`, `Run`  
**Ursache:** unbounded synchronous wait on initialization completion.  
**Laufzeitverhalten:** Platform bleibt in `renderInitialized.Wait()` blockiert, wenn Render lifecycle initialization in einem langen/native/blockierenden Aufruf hängt.  
**Einfluss:** Window callback thread verarbeitet keine weiteren callbacks; Game may be started only after this wait returns; debugger shows Platform waiting and Render möglicherweise ohne sichtbare Fortschrittsänderung.

Das ist kein bestätigter Deadlock-Zyklus, sondern ein **potential indefinite wait**.

## 5. Game Thread Analysis

### 5.1 `GameThreadRuntime.Start`

```csharp
thread = new Thread(Run) { Name = "TKE Game Thread" };
thread.Start();
initialized.Wait();
ThrowIfFailed();
```

### 5.2 Game `Run`

```text
EnterRole(Game)
  -> timeUpdater.Reset()
  -> initializeGame()
  -> initialized.Set()
  -> WaitAny(runtimeStarted, rootCancellation)
  -> processGameBoundary()
  -> PublishInitialFrame()
  -> wake.WaitOne()
  -> processGameBoundary()
  -> drain Game messages
```

### 5.3 `initialized` guarantee

`initialized.Set()` steht nach `initializeGame()`, und der `finally`-Block setzt es erneut. Daher gilt:

- Exception in `timeUpdater.Reset`/`initializeGame`: `failure` wird gespeichert, Logger/Cancellation laufen, `finally` signalisiert `initialized`, Platform verlässt `Wait()` und `ThrowIfFailed()` kann die Exception sehen.
- Dauerblock in `initializeGame`: `finally` wird nicht erreicht; Platform wartet dauerhaft auf `initialized.Wait()`.
- Cancellation während des Initialisierungs-Waits: Cancellation callback setzt `runtimeStarted` und `wake`, aber `initialized` wird erst beim Verlassen des Thread-Codes gesetzt.

### 5.4 Game-spezifischer Blocking-Befund

**Datei:** `GameThreadRuntime.cs`  
**Methode:** `Start`  
**Ursache:** Platform wartet synchron auf Game-Initialisierung ohne Timeout.  
**Laufzeitverhalten:** Ein blockierendes `IGame.Initialize`, synchrones Asset-/Shader-/Texture-Laden oder ein externer Wait hält Platform in `initialized.Wait()`.

**Datei:** `GameThreadRuntime.cs`  
**Methode:** `Run`  
**Ursache:** `processGameBoundary()` und `PublishInitialFrame()` werden nach Runtime-Start synchron auf Game ausgeführt; Fehler werden erst über Game-Catch/Cancellation sichtbar.  
**Laufzeitverhalten:** Game kann bereits `Running` sein, aber kein erstes Frame veröffentlichen; Platform wartet zu diesem Zeitpunkt nicht mehr auf Game, sondern erhält die Fehlerdiagnose erst über spätere Platform callbacks/`ThrowIfFailed`.

## 6. Wait / Join Dependency Graph

### 6.1 Normal startup

```text
Platform callback
  -> StartRenderThread
       -> Render Thread initialized.Set
       -> Platform initialized.Wait returns
  -> StartGameThread
       -> Game Thread initialized.Set
       -> Platform initialized.Wait returns
  -> OnLoad
       -> Render StartRuntime
            -> runtimeStarted.Set
            -> Platform renderInitialized.Wait
       -> Game StartRuntime
            -> runtimeStarted.Set
```

### 6.2 Normal shutdown

```text
Platform OnClose
  -> BeginShutdown
  -> Game StopAndJoin
       -> runtimeStarted.Set / wake.Set
       -> Game exits
       -> Platform Join returns
  -> Worker StopAndJoin
       -> work.Complete / cancel jobs / wake.Set
       -> Worker joins
  -> Render StopAndJoin
       -> stopRequested=1 / messages.Complete / runtimeStarted.Set / wake.Set
       -> Render joins
  -> module dispose
```

### 6.3 Potential cycles searched

| Cycle | Static result |
|---|---|
| Platform -> Render wait; Render -> Platform wait | No direct Render wait on Platform found. Potential indefinite Render initialization wait exists. |
| Platform -> Game wait; Game -> Platform wait | No direct Game wait on Platform found. Game may synchronously perform Platform-affine work through a faulty callback, which would be a future/user callback cycle. |
| Platform -> Worker join; Worker -> Platform wait | Worker delegates have no standard Platform wait. User-supplied work could create one. |
| Game -> Render wait; Render -> Game wait | No synchronous Game-to-Render wait in normal path. Render submissions are non-blocking. |
| Game -> Worker wait; Worker -> Game wait | No `Task.Wait`/`Result` worker path found. Result delivery is polled by Game. |
| Render -> Worker wait; Worker -> Render wait | No active standard path found. |
| Cancellation callback -> same-thread cancellation | `SignalCancellation` explicitly avoids recursive same-thread spin; other callbacks can still block. |

## 7. EngineThreadingContext Synchronization Analysis

### `EnterRole`

Uses `lock(roleGates[roleIndex])` to serialize role-owner registration and active-scope count. The lock is short and does not invoke callbacks.

### `ExitRole`

Restores `[ThreadStatic]` frame and takes the same role gate to decrement scope count. A scope must be disposed on its entering thread and in reverse order.

### `ReleaseRoleOwner`

Takes a role gate and requires zero active scopes. It cannot transfer a role while a scope is active. It is not used by normal Game/Render startup to transfer Platform ownership.

### `SignalCancellation`

```text
first caller:
  cancellationSignalState 0 -> 1
  cancellation.Cancel() synchronously
  state -> 2

other caller while state 1:
  spin until state != 1
```

**Potential blocking:** `CancellationTokenSource.Cancel()` runs registered callbacks synchronously. If any callback blocks or waits for the caller, all concurrent `SignalCancellation` callers can spin indefinitely. Current registered runtime callbacks only set events, but external registrations are possible.

### `CompleteShutdown`

Moves `Stopping -> Stopped` without joining threads. It is therefore only a lifecycle-state completion signal, not evidence that all physical threads have completed. Runtime classes must join first.

## 8. Queue Analysis

### 8.1 Game Channel

`Channel<GameThreadMessage>` is bounded, `SingleReader=true`, `SingleWriter=false`, `FullMode=Wait`, but producers use `TryWrite`, never an async blocking write.

#### Full queue

- `PostFrame` returns false; `EngineLoop.OnUpdate` throws.
- `PostInputEvent` returns false; `PlatformInputEventSink` throws.
- `PostWindowConfiguration` returns false; caller receives false.

This is a deliberate non-blocking policy, but a full Game queue can still turn Platform input/update into a Platform failure.

#### Wake correctness

`TryWrite` followed by `wake.Set()` is correctly ordered. If the Game thread is already awake or processing, the event remains signaled or another drain observes the message. If a producer writes after the consumer has drained and before `WaitOne`, `AutoResetEvent` preserves the signal.

No definite lost-wakeup race was found.

### 8.2 Render `BoundedMessageQueue`

Producer: Platform. Consumer: Render. `TryWrite` checks cancellation/state, then writes. `PostFrame`/`PostPresentationChange` sets `wake` only when write succeeds.

#### Stop race

`StopAndJoin` sets `stopRequested`, completes the channel, sets `runtimeStarted`, sets `wake`, and joins. A concurrent Platform `PostFrame` can observe Running before completion and race with `Complete`; `TryWrite` then returns false. The caller may throw `InvalidOperationException` from `OnRender`, which enters Platform failure handling.

This is not a deadlock but is a shutdown-race/error-propagation problem.

#### Wake correctness

The same binary-event argument as Game applies. A successful write always sets the event. A failed write does not need to wake the consumer because the message was not accepted.

### 8.3 Worker queues

Worker work uses an `AutoResetEvent` plus queue. Shutdown completes the work channel, cancels jobs and sets wake. A worker may drain already accepted items after state transitions to Stopping because the inner drain does not re-check pool state before every item; jobs are cancelled, so normal execution produces Cancelled results, but user delegates must honor their cancellation token.

Worker results use `TryWrite`. If full, the completed result is discarded with no owner-visible `Dropped` state.

## 9. Thread Failure Visibility

### Game

`GameThreadRuntime`:

- captures `ExceptionDispatchInfo`,
- logs `Game thread failed`,
- calls `threading.BeginShutdown`,
- exposes `ThrowIfFailed()`.

`EngineLoop.OnUpdate` calls `gameThread.ThrowIfFailed()` before posting work. Therefore Game failures are eventually visible while Update callbacks continue.

**Gap:** If Platform stops receiving Update callbacks, the failure may not be surfaced through `EngineLoop` until shutdown/host observation.

### Render

`RenderThreadRuntime`:

- captures `ExceptionDispatchInfo`,
- logs `Render thread failed`,
- calls `threading.BeginShutdown`,
- exposes `ThrowIfFailed()`.

`EngineLoop.OnUpdate` calls `renderThread.ThrowIfFailed()`, but `OnRender` does not call it before the queue post. If Update stops while Render fails, failure propagation is delayed.

### Worker

`WorkerPool.RunWorker` captures an unexpected worker exception into `failure` and logs it. However:

```text
WorkerPool.ThrowIfFailed()
```

is not called by `EngineLoop`, `EngineBootstrap` or `ConfigurationService` in the normal runtime path.

**Sicher bestätigter Fehler:** A Worker can terminate unexpectedly and its stored failure can remain unobserved by the engine orchestration.

### Platform

In the current active worktree, Platform is the `EngineLoop.Run` caller. `EngineLoop.Run` has a catch around `window.Run` and invokes `runtimeShutdown` when the Platform role owner is still valid. A Window-loop exception is rethrown after best-effort shutdown.

## 10. Silent Failure Findings

### Confirmed / high confidence

1. **Worker failure not polled**
   - **File:** `WorkerPool.cs`, `RunWorker`, `ThrowIfFailed`.
   - **Cause:** Failure is stored but no normal EngineLoop polling path calls `ThrowIfFailed`.
   - **Runtime:** Worker thread may die while Game and Platform continue with reduced worker capacity.
   - **Impact:** Missing Config/asset/background results without immediate engine diagnosis.

2. **Cancellation can look like successful runtime start**
   - **Files:** `GameThreadRuntime.Run`, `RenderThreadRuntime.Run`, `StartRuntime`.
   - **Cause:** Early cancellation exits `Run` without setting `failure`; `finally` signals the startup event; the waiting `StartRuntime` may return without a failure even though the runtime is already `Stopped`.
   - **Runtime:** Platform can continue after `StartRuntime` while Game/Render thread is stopped.
   - **Impact:** Game/Render may be absent in Visual Studio despite startup methods returning.

3. **Unexpected Window.Run return can bypass bound runtime shutdown**
   - **File:** `EngineLoop.Run`, `finally`.
   - **Cause:** Cleanup executes after `window.Run()` returns; if no `OnClose`/runtimeShutdown occurred, it disposes runtimes directly. WorkerPool cleanup requires Platform role if still Running.
   - **Runtime:** Host-side finally can hit Worker Platform affinity or dispose in an order not coordinated by the Platform callback.
   - **Impact:** shutdown failure or secondary affinity exception.

### Potential

- A long-running `initializeGame`/`InitializeRenderAll` has no timeout or progress failure.
- A blocked cancellation callback can block `BeginShutdown`.
- A Render failure may wait for the next Platform Update callback before `ThrowIfFailed` is observed.
- Double invocation of `runtimeShutdown` is possible if `OnClose` invokes it and a subsequent Window exception enters the outer catch.

## 11. Lifecycle Analysis

| Phase | Expected thread | Current execution | Assessment |
|---|---|---|---|
| Build | composition caller | Host/Main | composition-only, but Window creation occurs here |
| Config | composition caller | Host/Main | synchronous startup config |
| Wire | composition caller | Host/Main; Window Device created here | native ownership is composition-coupled |
| Validate | composition caller | Host/Main | no runtime threads yet |
| Loaded handler | Platform/Window callback | current Platform owner | starts Worker, Activate, Runtime, Render/Game threads |
| InitializeAll | Platform | `EngineLoop.OnLoad` | Platform module initialization |
| Render initialize | Render | `InitializeRenderAll` | Render-affine |
| Game initialize | Game | `initializeGame` | Game-affine |
| Runtime | Game/Render/Platform | split by Runtime | correct intended split |
| Shutdown | Platform coordinator | `OnClose`/runtimeShutdown | normal path ordered; unexpected loop return is weaker |
| Dispose | Platform for modules, Render for render resources | mixed explicit callbacks | depends on successful shutdown path |

### Startup timing issue

The fact that `Loaded` starts Game/Render before `OnLoad` initializes modules is intentional in the current design: the worker/runtime endpoints are created first, then barriers release them. It is fragile because it depends on event handler registration order.

## 12. Visual Studio Explanation

### A) Thread never started

Possible for Game/Render if `window.Loaded` never fires or the Bootstrap `loaded` handler is not invoked. `StartGameThread` and `StartRenderThread` are only called inside `EngineBootstrap.loaded`.

Concrete locations:

- `EngineBootstrap.loaded`
- `windowAdapter.Loaded += loaded`
- `EngineLoop.Run` event subscriptions

### B) Thread started and waiting

Game may appear in `initialized.Wait`-related startup or `WaitAny(runtimeStarted, cancellation)`. Render may appear in `WaitAny(runtimeStarted, cancellation)` or `wake.WaitOne`. Workers normally appear in `wake.WaitOne`.

### C) Thread already ended

Game/Render set their state to `Stopped` in `finally` and remain absent from active Threads/Parallel Stacks after termination. A Render exception during initialization or rendering can cause this.

### D) Thread started but not shown in the selected Parallel Stack

Threads blocked in native Vulkan/Silk.NET code, `WaitHandle`, `AutoResetEvent`, or outside the currently selected async/managed call tree may not appear in the relevant Parallel Stack view. The Threads window is more authoritative than a single Parallel Stacks view.

### E) Thread blocked in synchronization

Concrete waits:

- Platform: `initialized.Wait`, `renderInitialized.Wait`, `Thread.Join`.
- Game: `WaitAny`, `wake.WaitOne`.
- Render: `WaitAny`, `wake.WaitOne`.
- Worker: `wake.WaitOne`.
- Shutdown: `Thread.Join` and `SignalCancellation` spin.

### F) Thread terminated by Exception

Game and Render catch exceptions, log and exit their loops. Worker catches unexpected exceptions and logs/stores them. Platform catches Window-loop exceptions and rethrows after best-effort shutdown. Therefore missing Game/Render threads can be a completed/failed state, not proof they were never created.

## 13. A. Sicher bestätigte Fehler

1. Worker failures are not polled by the normal EngineLoop/Bootstrap path.
2. `StartRuntime` waits have no timeout and can block indefinitely inside Game/Render initialization.
3. Early cancellation can leave a runtime in `Stopped` while its `StartRuntime` caller observes no `failure` exception.
4. Worker result queue overflow discards completed results without a delivered `Dropped` status.
5. Current Platform ownership is the `EngineLoop.Run` caller, not a dedicated Platform runtime in the active worktree.
6. Window creation and native state access are coupled to composition-time Device behavior, while runtime callbacks rely on the Window loop caller.

## 14. B. Wahrscheinliche Fehler

1. Platform/Window event subscription ordering is a hidden startup dependency.
2. A Render initialization/native call may hold Platform in `renderInitialized.Wait()`.
3. A Game initialization/user callback may hold Platform in `initialized.Wait()`.
4. Render failures may not be surfaced until a later Platform Update callback.
5. Unexpected `Window.Run` return may bypass the normal coordinated shutdown callback.

## 15. C. Mögliche Race Conditions

- `PostFrame` vs `RenderThreadRuntime.StopAndJoin`: accepted/rejected message races with queue completion.
- `PostInputEvent` vs Game disposal: Platform can observe a queue transition during shutdown.
- `PostWindowConfiguration` vs Config/Window shutdown: accepted command may remain unprocessed.
- Worker result write vs result queue completion: completed result can be lost.
- Root cancellation vs runtime startup: `StartRuntime` can signal a stopped thread.
- `runtimeShutdown` invoked from `OnClose` and potentially again from outer Window-loop failure handling.
- File watcher/Stabilizer callback vs Config dispose: cancellation is requested but asynchronous quiescence is not joined.

No definite lost-wakeup cycle was proven for `wake.Set()`/`wake.WaitOne()` because `AutoResetEvent` retains a signal and each successful queue write sets it.

## 16. D. Mögliche Deadlocks

### Potential indefinite waits

- Platform -> Render: `renderInitialized.Wait()` while Render blocks in `InitializeRenderAll`.
- Platform -> Game: `initialized.Wait()` while Game blocks in `initializeGame`.
- Platform -> Worker: `worker.Join()` while a Worker delegate ignores cancellation or blocks externally.
- Any shutdown caller -> cancellation callback: `SignalCancellation` waits/spins while synchronous callback execution is incomplete.

### No confirmed normal cycle

Static analysis did not confirm a normal cycle of:

```text
Game -> Render -> Game
Game -> Worker -> Game
Render -> Worker -> Render
Platform -> Game -> Platform
Platform -> Render -> Platform
```

The risk remains for arbitrary user delegates/callbacks that synchronously call back into another owner.

## 17. E. Fehlende Fehler-/Logging-Signalisierung

- `WorkerPool.failure` has no normal polling path.
- Cancellation-only runtime termination can have no `failure` object.
- Startup waits do not have timeout diagnostics or phase-specific wait logging.
- `EngineThreadingContext.CompleteShutdown` can mark logical state `Stopped` without proving every physical thread has joined.
- Queue rejection reports vary: Game frame throws, input throws, Config returns false, Render frame throws, Worker result is silently discarded.

## 18. F. Queue-Probleme

- Queue capacity is part of runtime stability but overflow semantics are not uniform.
- Game/Render queue full can turn a transient producer/consumer mismatch into a runtime failure.
- Worker result overflow is silent from owner perspective.
- Queue completion is not itself a wake signal for every queue; callers separately set `wake`, which is correct in current Stop methods but must remain coupled.
- Accepted messages can be discarded on shutdown because Render exits without draining after `stopRequested`/cancellation.

## 19. G. Lifecycle-/Startreihenfolge

### Correct in normal path

```text
Build
-> Config
-> Wire
-> Validate
-> Window.Run
-> Loaded: Worker/Activate/Runtime/Render Start/Game Start
-> OnLoad: InitializeAll/Render StartRuntime/Game StartRuntime
-> Runtime
```

### Fragile points

- Window creation occurs during Wire before runtime start.
- `Loaded` registration order controls whether thread endpoints exist before `OnLoad`.
- Runtime starts can be logically `Running` while the thread has already exited due cancellation.
- Window loop return without Close callback does not necessarily execute the same coordinated shutdown action.

## 20. H. Visual-Studio-Diagnosematrix

| VS observation | Most relevant code explanation | Classification |
|---|---|---|
| Platform + Workers only | Game/Render start handlers not called, or Game/Render already stopped | A/C/F |
| Game thread briefly visible then gone | `initializeGame`, `ProcessFrame`, lifecycle or user callback failed | C/F |
| Render thread briefly visible then gone | Render init/render failure, `failure` + cancellation + `finally` | C/F |
| Game/Render absent from Parallel Stacks but Threads window shows them | waiting in `WaitHandle`, `AutoResetEvent`, native call, or non-selected stack | B/D/E |
| Platform stuck in `renderInitialized.Wait` | Render blocked in `InitializeRenderAll` or native initialization | E |
| Platform stuck in Game `initialized.Wait` | Game blocked in `initializeGame` | E |
| Workers active, no Game results | Worker result overflow or Worker failure not polled | F/queue |

## 21. I. Recommended Fix Order

No fixes are implemented in this report. The diagnostic order is:

1. Make Worker failure visible to the active EngineLoop owner.
2. Make early-cancellation startup outcomes explicit: `StartRuntime` must distinguish successful running from stopped-before-start.
3. Add phase-specific diagnostics around `initialized`, `renderInitialized`, `runtimeStarted`, `wake` and joins before considering timeouts.
4. Unify failure handling for unexpected Window-loop return and normal Close callback.
5. Specify queue admission/overflow/delivery semantics consistently, especially Worker results.
6. Verify shutdown ordering and ensure all physical joins occur from the designated coordinator role.
7. Audit external cancellation registrations for synchronous blocking callbacks.
8. Only after the above, investigate remaining Graphics/Vulkan failures separately.

## 22. Final Diagnosis

The most likely reasons Game/Render are missing or short-lived in Visual Studio are not that the runtime classes fail to create OS threads by definition. The code does create them in `EngineBootstrap.loaded`. The stronger explanations are:

```text
Loaded handler not reached
    OR
Game/Render startup callback fails or is cancelled
    OR
Game/Render blocks in initialization and is not visible in the selected stack
    OR
Render fails, signals cancellation, and exits before VS inspection
    OR
Platform waits indefinitely on a startup barrier
```

The most concrete silent-failure defect is Worker failure visibility. The most concrete blocking defect is unbounded startup waiting around user/module/native initialization. The most concrete lifecycle defect is that logical cancellation/stopped state is not always equivalent to a successful runtime-start outcome.

No code was changed during this analysis phase.
