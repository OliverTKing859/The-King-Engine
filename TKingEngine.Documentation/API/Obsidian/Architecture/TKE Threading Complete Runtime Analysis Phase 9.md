# TKingEngine Threading Complete Runtime Analysis - Phase 9

**Status:** Analyse abgeschlossen; keine Engine-Codeänderung in Phase 9  
**Stand:** 2026-09-26  
**Evidenz:** Statische Codeanalyse, vorhandene Tests und vorhandene Repository-Dokumentation. Die in der Aufgabenstellung genannte Visual-Studio-Beobachtung wird als externe Runtime-Evidenz separat ausgewiesen. Es wurden keine neuen Live-Logs, Thread IDs oder Call Stacks in diesem Repository gefunden.

## 1. Executive Summary

TKE besitzt im implementierten Code vier physische Thread-Kategorien:

1. Der Platform-Kontext ist der Thread, der `EngineLoop.Run()` aufruft. Bei `TKingEngine.Start` ist das der aufrufende Host-/Main-Thread. `EngineThreadingContext` erzeugt keinen Platform-Thread.
2. `GameThreadRuntime` erzeugt genau einen dedizierten, nicht hintergrundfähigen OS-Thread namens `TKE Game Thread`.
3. `RenderThreadRuntime` erzeugt genau einen dedizierten, nicht hintergrundfähigen OS-Thread namens `TKE Render Thread`.
4. `WorkerPool` erzeugt `max(1, ProcessorCount - 2)` dedizierte Worker-Threads namens `TKE Worker 01` bis `TKE Worker NN`.

Die logischen Rollen `Platform`, `Game`, `Render` und `Worker` sind daher nicht bloß Dokumentation. Für Game, Render und Worker existieren physische Threads. `Platform` ist jedoch eine Rolle auf einem bereits vorhandenen Aufruferthread. Es gibt keinen zusätzlichen TKE-Main-Thread neben diesem Platform-Thread.

Der Runtime-Kontrollfluss ist nicht mehr der alte vollständig serielle Window-Callback-Pfad. Platform callbacks pumpen Window und Input, übergeben Nachrichten an Game, Game erzeugt Snapshots, Platform reicht Snapshots an Render weiter, und Render führt Lifecycle-Render sowie Graphics-Submit aus. Die separaten Game-/Render-Threads werden nach `Loaded` gestartet, nicht durch `EngineThreadingContext.Start`.

Die wichtigste reale Abweichung vom Blueprint ist die Zuordnung der Frame-Grenze: `GameThreadRuntime` erzeugt den Frame, aber `EngineLoop.OnRender` wird auf Platform aufgerufen und postet den Snapshot an Render. Eine zusätzliche Game-to-Render-Submission-Queue existiert für Render submissions, ist aber unabhängig vom Frame-Snapshot-Pfad. `EventBus` ist synchron und intern nicht thread-safe; er ist keine allgemeine Thread Boundary.

Die Debugger-Beobachtung `TKE Platform Thread`, `TKE Worker <N>`, `.NET ThreadPool`, `.NET ThreadPool IO`, `Counter Poller` und `TP Gate`, aber fehlender Game-/Render-Threads, ist mit dem Quellcode nicht vollständig vereinbar: Der Quellcode und die Runtime-Tests erzeugen Game und Render explizit. Ohne denselben Startlauf, Zeitpunkt und Thread-Filter ist die Beobachtung nicht als Widerlegung oder Bestätigung der Source-of-Truth ausreichend. Sie bleibt externe, nicht reproduzierte Evidenz.

## 2. Analysis Scope

Untersucht wurden `EngineThreadingContext`, `GameThreadRuntime`, `RenderThreadRuntime`, `WorkerPool`, `BoundedMessageQueue`, `EngineLoop`, `EngineBootstrap`, `EngineLifecycle`, Window-/Input-/Renderer-/Graphics-Grenzen, Configuration-Hot-Reload, EventBus, vorhandene Tests und die Phase-1-bis-8-Dokumentation.

Gesucht wurden OS-Threads, ThreadPool-/Task-Nutzung, Rollen, Namen, Affinität, Queues, Locks, Cancellation, Waits, Joins, Events, GPU-Waits, Ownership und Cross-Thread-Referenzen.

Nicht durchgeführt wurden Engine-Reparaturen, Locks, Refactorings, Diagnose-Hooks oder ein Live-GPU-/Silk.NET-Lauf. Die Analyse ist deshalb überwiegend **STATIC ANALYSIS ONLY**.

## 3. Architecture Model

Der Threading-Blueprint beschreibt die fachliche Trennung:

```text
Platform / Window
        |
        +--> Game boundary --> Game / simulation ownership
        |
        +--> Render boundary -> Render / graphics ownership
        |
        +--> Worker boundary -> isolated CPU/I/O work
```

Game besitzt veränderbaren Simulationszustand. Render besitzt Render-/Graphics-Zustand. Platform besitzt native Window-/Input-Operationen. Worker liefern Ergebnisse an einen benannten Owner zurück. Übergaben sollen über immutable Werte oder gerichtete Queues erfolgen.

Der vorgesehene Lifecycle ist:

```text
Build -> Config -> Wire -> Validate -> Activate -> Runtime -> Dispose
```

## 4. Implementation Model

`ThreadRole` definiert `Unknown`, `Platform`, `Game`, `Render` und `Worker`. `EngineThreadingContext` verwaltet Rollen, Owner-Referenzen, Role-Scopes, Lifecycle-Zustand und Root-Cancellation. Er dokumentiert ausdrücklich, dass er keine Betriebssystem-Threads erzeugt.

Physische Thread-Erzeuger sind ausschließlich:

| Erzeuger | Codepfad | Scheduler | Lifetime |
|---|---|---|---|
| Game | `GameThreadRuntime.Start` | `new Thread(Run)` | von Start bis `StopAndJoin` |
| Render | `RenderThreadRuntime.Start` | `new Thread(Run)` | von Start bis `StopAndJoin` |
| Worker | `WorkerPool.Start` | `new Thread(() => RunWorker(i))` | von Start bis Pool-Join |
| Platform | Host-Aufrufer von `EngineLoop.Run` | kein TKE-Scheduler | Window loop lifetime |
| Hot reload | `FileSystemWatcher`/Framework callback und `Task.Delay` | .NET runtime intern | event-/delay-bezogen |

`Task.Run`, `Task.Factory.StartNew`, `Parallel.*`, `ThreadPool.*` und `LongRunning` wurden im Engine-Code nicht gefunden. `ResourceChangeStabilizer` verwendet `async Task.Delay`; die Fortsetzungen laufen jedoch über den normalen .NET-Scheduler und sind kein TKE-owned Worker-Pool.

## 5. Runtime Model

Beim normalen Lauf gilt statisch folgender Kontrollfluss:

```text
Host thread
  -> EngineBootstrap.Build
  -> TKingEngine.Run
  -> EngineLoop.Run
  -> Silk.NET Window.Run                 [Platform role]
       Loaded
         -> WorkerPool.Start              [Worker threads]
         -> Activate / Runtime
         -> RenderThread.Start             [Render thread created]
         -> GameThread.Start               [Game thread created]
       Update
         -> ProcessPlatformCommands
         -> PollPlatformInput
         -> Game message queue
       Game thread
         -> input/config/frame processing
         -> FrameContextSnapshot
       Render callback on Platform
         -> Render message queue
       Render thread
         -> Render lifecycle
         -> Graphics command recording / submit
```

Die Runtime-Tests bestätigen die physische Thread-Erzeugung für Game, Render und Worker. Eine echte Produkt-Runtime mit Silk.NET/Vulkan ist in der normalen Test-Suite nicht nachgewiesen.

## 6. Physical Thread Inventory

| Thread | Physisch vorhanden | Erzeuger | Start | Name | ID | Rolle | Lifetime |
|---|---|---|---|---|---|---|---|
| Main / Host | Ja, falls Host `Start` auf Main aufruft | Host-Anwendung | vor `EngineBootstrap.Build` | wird nur bei leerem Namen zu `TKE Platform Thread` | zur Laufzeit unbekannt | Platform | bis Window loop endet |
| Platform | Ja als Ausführungskontext, kein eigener TKE-Thread | `EngineLoop.Run`-Aufrufer | `threading.Start`, danach `EnterRole(Platform)` | `TKE Platform Thread`, nur wenn vorher namenlos | zur Laufzeit unbekannt | Platform | `Window.Run` |
| Game | Ja | `GameThreadRuntime.Start` | `Thread.Start` | `TKE Game Thread` | zur Laufzeit unbekannt | Game | Start bis Join |
| Render | Ja | `RenderThreadRuntime.Start` | `Thread.Start` | `TKE Render Thread` | zur Laufzeit unbekannt | Render | Start bis Join |
| Worker 01..N | Ja | `WorkerPool.Start` | `Thread.Start` je Worker | `TKE Worker 01`..`NN` | zur Laufzeit unbekannt | Worker | Start bis Pool-Join |
| .NET ThreadPool | Möglich für Framework-/Library-Arbeit | CLR/Framework | nicht TKE-owned | CLR-standard | unbekannt | keine TKE-Rolle | Framework-controlled |
| .NET ThreadPool IO | Möglich bei I/O-Libraries | CLR/Framework | nicht TKE-owned | CLR-standard | unbekannt | keine TKE-Rolle | Framework-controlled |
| TP Gate / Counter Poller | In der Nutzerbeobachtung sichtbar | CLR/Debugger/Runtime | nicht aus TKE-Code ableitbar | unbekannt | unbekannt | keine TKE-Rolle | CLR-controlled |
| Hot-reload delay continuations | Möglich | `Task.Delay` in Stabilizer | impliziter .NET Scheduler | unbekannt | unbekannt | keine TKE-Rolle | bis Delay/Cancellation |

`Thread ID`-Spalten sind absichtlich unbekannt. Der Code liest IDs für Diagnostik, schreibt aber keine persistente Runtime-Evidenz in diesem Repository.

## 7. Logical Thread Roles

`ThreadRole` ist ein logischer Scope, der über `[ThreadStatic] currentFrame` auf dem aktuellen OS-Thread liegt. `EnterRole` registriert für exklusive Rollen den Owner. `Worker` ist absichtlich nicht exklusiv: mehrere Worker dürfen dieselbe Rolle gleichzeitig betreten.

`RequireRole` prüft sowohl Rolle als auch denselben `Thread`-Owner des Role-Scopes. `RequireRoleOwnerThread` prüft den registrierten exklusiven Owner. Das ist echte Laufzeit-Affinitätsvalidierung, aber keine Thread-Erzeugung und keine OS-Scheduling-Garantie.

## 8. Thread Naming

Die Namen werden tatsächlich gesetzt:

- Platform: `EngineLoop.Run` setzt `TKE Platform Thread` nur bei leerem aktuellem Namen. Ein bereits benannter Host-Thread bleibt anders benannt.
- Game: `GameThreadRuntime.Start` setzt immer `TKE Game Thread`.
- Render: `RenderThreadRuntime.Start` setzt immer `TKE Render Thread`.
- Worker: `WorkerPool.Start` setzt `TKE Worker NN` mit zweistelliger Nummer.

Bewertung: **PARTIAL**. Die TKE-Threads sind benannt, aber Platform wird nicht unabhängig erzeugt und ein vorhandener Host-Name wird nicht überschrieben. Fehlende Namen in einem Debugger beweisen nicht, dass der physische Thread fehlt.

## 9. Thread Affinity

| System | Soll-Rolle | Tatsächlicher Ausführungskontext | Enforced? |
|---|---|---|---|
| Silk.NET Window | Platform | Thread des `Window.Run`-Aufrufs | Ja: native `ownerThread` plus Role-Checks |
| Window commands | Platform | Platform callback/pump | Ja: Queue/Window owner |
| Input polling | Platform | `OnUpdate` vor dem Post an Game | Ja: `RequireRole(Platform)` |
| Input state mutation | Game | `ApplyPlatformInputEvent`/Game lifecycle | Ja: `RequireRole(Game)` |
| Game lifecycle | Game | Game OS thread | Ja: `EngineLifecycle` |
| Frame preparation | Game | Game OS thread | Ja: `RequireRole(Game)` |
| Renderer | Render | Render OS thread | Ja: `RequireRole(Render)` |
| Graphics/Vulkan path | Render | Render lifecycle/render callback | im Enginepfad durch Render role; native Backenddetails statisch zu prüfen |
| Worker execution | Worker | Pool-created OS threads | Role-Scope; mehrere Owner erlaubt |
| Config discovery | nicht TKE-role-bound | FileSystemWatcher/Task continuation | Nein; Übergabe wird erst beim Game apply geschützt |
| EventBus | Publisher-defined | synchron auf Publisherthread | Nein, keine interne Synchronisation |

Die Affinitätsmechanismen sind stärker als reine Dokumentation. Sie erzwingen aber nicht, dass externe Callbacks nur auf dem gewünschten Thread entstehen; sie werfen bei falschem Aufruf.

## 10. Ownership Matrix

| State | Owner | Thread | Cross-thread access | Transfer |
|---|---|---|---|---|
| Game state | Game systems / game | Game | Render erhält nur Renderdaten; Worker erhält Closure-Zugriff, falls vom Game erfasst | Game lifecycle / immutable result |
| World state | Aktuell kein aktiver vollständiger Runtime-Owner nachgewiesen | vermutlich Game bei registrierter Nutzung | statisch nicht vollständig spezifiziert | kein aktiver World-transfer |
| Input state | InputManager/InputState | Game für Mutation; Platform pollt native Geräte | Platform erzeugt immutable events | Game message channel |
| Window state | Silk.NET WindowDevice | Platform | andere Rollen nur über Requests/Snapshots | platform command queue / values |
| Config state | ConfigManager/effective document | Initial Platform; Reload-Anwendung Game | Worker erzeugt Candidate | bounded channels |
| Graphics state | GraphicsManager/backend | Render nach Render initialization | Platform sendet Resize value | Render message |
| Renderer state | RendererManager/RenderQueue | Render; Enqueue ist Game | Game erzeugt submission snapshot | GameRenderSubmissionQueue |
| RenderQueue | Renderer-owned mutable queue | Render | keine direkte Cross-thread read/write nach Queue API | Game submissions |
| Asset state | Asset managers/cache | aufrufender Owner; kein allgemeiner Worker-Pfad | mutable GPU data kann Render-affin sein | keine vollständige Asset boundary |
| Mesh/Texture/Shader | Manager/Graphics resources | Creation/usage abhängig vom Aufrufer; GPU disposal Render | snapshots für submissions | RenderSubmission values, sonst direkte APIs |
| FrameContext | Game erstellt/mutiert | Game | Render liest Snapshot | `FrameContextSnapshot.Capture` |
| Lifecycle state | jeweilige Runtime/EngineLifecycle | Platform für init/dispose, Game für simulation, Render für render init/render | durch Role checks | kein gemeinsamer State-lock |

## 11. Read/Write Matrix

| Zustand | Schreiber | Leser | Zeitpunkt/Thread | Bewertung |
|---|---|---|---|---|
| `TimeState` | Game `ProcessFrame` | Game lifecycle/game | Game | eindeutig |
| `InputState` | Game `ApplyPlatformInputEvent`, Input lifecycle | Game/game facade | Game | Übergabe sauber; Game facade darf nicht extern parallel mutieren |
| Native input context | Silk backend poll | Platform | Platform | platform-affin |
| `FrameContext` | Game `PrepareFrame` | Game systems | Game | mutable nur vor Capture |
| `FrameContextSnapshot` | Game publish via `Volatile.Write` | Platform reads `LatestFrame`, Render reads message payload | Game -> Platform -> Render | immutable contract statisch vorgesehen |
| Renderer submission | Game `Enqueue` | Render `TryRead` | Game/Render | bounded channel, snapshot payload |
| Config Manager | initial Platform, reload Game | Game/game modules | phaseabhängig | Initial/Runtime ownership unterscheidet sich |
| Event handler registry | setup thread via Subscribe | publisher via Publish | synchron | kein Cross-thread Schutz |
| Worker job dictionary | Game submit, Worker completion | Pool intern | Game/Worker | `ConcurrentDictionary` |

Potential cross-thread mutation remains wherever a callback/closure captures mutable objects. The queue transfers references, not deep copies; its documented ownership transfer cannot invalidate aliases.

## 12. Communication Matrix

| Grenze | Input | Output | Mechanismus | Synchronisation |
|---|---|---|---|---|
| Platform -> Game | immutable input, frame, window config | Game actions/state mutation | bounded `Channel<GameThreadMessage>` | wake event; no blocking write |
| Platform -> Render | frame snapshot, presentation change | graphics resize/render work | `BoundedMessageQueue<RenderMessage>` | wake event; no blocking write |
| Game -> Render | immutable draw submissions | render queue objects | `GameRenderSubmissionQueue` | bounded Channel |
| Game -> Worker | delegate + linked cancellation | job ID | WorkerPool work queue | `AutoResetEvent` |
| Worker -> Game | `WorkerResult` | config/result application | bounded result queue | Game polls; no callback |
| Platform -> Window | commands | native Window mutation | `WindowPlatformCommandQueue` | platform pump |
| File watcher -> Game | reload path | candidate request | config request channel + wake | Task/worker handoff |
| Render -> Game | no normal result channel found | none | direct failure/cancellation only | no normal reverse boundary |

## 13. Queue Analysis

| Queue | Producer | Consumer | Capacity | Ordering/backpressure | Cancellation/shutdown |
|---|---|---|---:|---|---|
| Game messages | Platform and possibly non-platform config producer | Game | 16,384 | FIFO; `TryWrite`, full returns false | cancellation stops loop; writer completed on dispose |
| Render messages | Platform | Render | 256 | FIFO; `TryWrite`, full returns false | `Complete`, stop flag, cancellation |
| Worker work | Game | multiple Workers | 256 | Channel FIFO; multi-reader | `Complete`, linked cancellation, worker joins |
| Worker results | Workers | Game | configurable, default 256 | multi-writer, single reader | failed write drops result after job disposal |
| Window platform commands | non-Platform callers | Platform | default 128 | FIFO; pump-owned | accepting flag/queue completion in module |
| Config reload requests | watcher/stabilizer | Game | 16, DropOldest | newest pressure is preferred | writer completed on dispose |
| Config game applications | Worker | Game | 16, `Wait` but only `TryWrite` used | FIFO | drain/complete on dispose |
| GameRenderSubmissionQueue | Game | Render | 8192 | FIFO; single writer/reader | complete/discard on Renderer dispose |
| Renderer `RenderQueue` | Renderer | Renderer | no channel; in-memory collection | frame-local enqueue/clear | clear on dispose |

`Channel<T>` is thread-safe for the configured producer/consumer model. `BoundedMessageQueue` additionally enforces declared role endpoints. `GameRenderSubmissionQueue` uses a channel and role checks but is a separate abstraction. `RenderQueue` itself is not a cross-thread queue; it is Render-local mutable state.

## 14. Synchronization Analysis

| Mechanism | Zweck | Waiter/owner | Blocking risk |
|---|---|---|---|
| `lock(roleGates)` | exclusive logical role ownership and scope counts | callers entering/releasing role | short administrative lock |
| `Interlocked`/`Volatile` | state transitions, publication, failure slots | all runtime components | non-blocking, except cancellation coordination |
| `AutoResetEvent wake` | wake Game/Render/Worker loops | respective runtime thread | intentional blocking while idle |
| `ManualResetEventSlim` | startup/completion barriers | Platform waits for runtime initialization | startup blocking |
| `WaitHandle.WaitAny` | Game/Render wait for runtime start or cancellation | Game/Render | intentional startup wait |
| `Thread.Join` | deterministic shutdown | Platform waits for Game/Worker/Render | blocking; ordered shutdown |
| `CancellationToken` | root/job cancellation | all runtimes | signal only; not completion |
| `ConcurrentDictionary` | Worker job bookkeeping | Game/Workers | internal concurrent collection |
| stabilizer `lock(sync)` | pending filesystem changes | watcher/delay continuations | local, short |
| EventBus | none | no waiter | no lock; synchronous dispatch |
| GPU fences/semaphores | GPU/graphics completion where backend uses them | graphics backend | GPU-specific; exact backend path requires live/native inspection |

No global Engine/Game/Renderer/Graphics/World lock was found. `EngineThreadingContext.SignalCancellation` can spin while another thread is inside cancellation callbacks; this is a coordination wait, not a normal frame-path wait.

## 15. Blocking Analysis

Confirmed blocking operations in normal lifecycle:

- Platform waits in `GameThreadRuntime.Start` for Game initialization.
- Platform waits in `RenderThreadRuntime.Start` for Render initialization.
- Platform waits in `StartRenderRuntime` for Render resource initialization.
- Platform joins Game, Worker and Render during shutdown.
- Game and Render block on their wake events while idle.
- Workers block on `AutoResetEvent.WaitOne` while no work is available.

No `Task.Wait`, `.Result` or `GetAwaiter().GetResult` was found in the engine runtime path. Queue writes use `TryWrite`, so a full queue causes rejection/error handling rather than producer blocking. `Task.Delay` in hot reload is asynchronous, not a synchronous wait.

## 16. Deadlock Analysis

**Confirmed:** No static proof of an existing deadlock was found.

**Normal directed wait graph:**

```text
Platform shutdown
  -> Game Join
  -> Worker Join
  -> Render Join
  -> module/resource disposal
```

**Potential:** A user callback executed on Game, Render or Worker could synchronously call an API that waits for its caller or for a later queue consumer. The current source does not establish such a cycle.

**Guarded:** Game and Render reject self-join. Worker and Render stop paths are invoked from Platform in the normal bootstrap path. Cancellation callbacks wake sleeping runtimes.

**Impossible under shown normal control flow:** The explicit cycles `Game -> Render -> Game`, `Game -> Worker -> Game` and `Render -> Worker -> Render` are not introduced by the runtime orchestration itself. They remain possible only through arbitrary user callbacks or future code.

## 17. Lifecycle Analysis

### Creation and start

`Build` creates threading context, worker pool, modules and runtimes. `threading.Start` changes logical context state but creates no thread. On Window `Loaded`, Worker Pool starts, Activate and Runtime phases run, then Render and Game OS threads are created.

### Running

Game and Render first enter `Starting`, signal initialization, and wait for Platform to call their runtime-start methods. Worker threads enter `Worker` and wait for work. Platform remains inside Silk.NET `Window.Run`.

### Cancellation and stop

`BeginShutdown` transitions the shared context to `Stopping` and cancels the root token. Game, Worker and Render observe cancellation. Explicit `StopAndJoin` calls provide completion before dependent disposal.

### Dispose

`EngineLoop.Run` finally disposes Game runtime, Render runtime, Worker pool and threading context. The bound bootstrap shutdown additionally stops accepting Window commands, joins runtime threads, processes remaining Platform commands, runs module Dispose and completes shutdown.

## 18. Startup Analysis

```text
Application / host thread
  -> TKingEngine.Start
  -> EngineBootstrap.Build
     -> ThreadingContext, WorkerPool, modules
     -> Build -> Config -> Wire -> Validate
  -> EngineLoop.Run [Platform context]
  -> Window.Run
  -> Window.Loaded
     -> WorkerPool.Start
     -> Activate
     -> Runtime registration
     -> RenderThread.Start
     -> GameThread.Start
  -> Window load callback / OnLoad [Platform]
     -> Lifecycle.InitializeAll [Platform]
     -> Render StartRuntime
     -> Game StartRuntime
  -> Update/Render callbacks
```

Graphics and platform-bound initialization initially runs on Platform through `Lifecycle.InitializeAll`. Render-owned initialization runs later on Render through `InitializeRenderAll`. Game initialization runs in `GameThreadRuntime.Run` before Game runtime start.

## 19. Runtime Analysis

- Window callbacks are invoked by Silk.NET on the Window owner thread, guarded by `SilkNetWindowDevice.RequireOwnerThread`.
- `OnUpdate` pumps platform commands and polls platform input, then posts one Game frame message.
- Game wakes, processes the Game boundary, dispatches input/config/frame messages, advances time and lifecycle ticks, then captures a frame snapshot.
- `OnRender` executes on Platform, reads the latest Game snapshot and posts it to Render.
- Render wakes, drains Render messages and invokes `EngineLifecycle.Render` on Render.
- Worker work is submitted only from Game and results are polled by Game, with no worker callback directly mutating Game state.

## 20. Shutdown Analysis

The bound shutdown action is:

```text
Platform close callback
  -> stop accepting platform commands
  -> BeginShutdown / root cancellation
  -> Game StopAndJoin
  -> Worker StopAndJoin
  -> Render StopAndJoin
  -> process platform commands
  -> orchestrator Dispose phase
  -> lifecycle system disposal
  -> CompleteShutdown
```

Render-owned resources are disposed in the Render thread's `finally` when Render resources were initialized. Module disposal occurs after joins in the bootstrap shutdown. This ordering is statically coherent, but live close/resize races and callbacks already queued in native libraries are not tested here.

## 21. Platform Analysis

`SilkNetWindowDevice` captures `Thread.CurrentThread` in its constructor and requires that same object for every native operation, callback, input-context access and `Window.Run`. `EngineLoop.Run` enters `ThreadRole.Platform` around `window.Run`.

Window mode, cursor, position and close requests from other contexts go to `WindowPlatformCommandQueue`; Platform pumps and applies them. Resize is handled on Platform and posts a `RenderPresentationChange` plus synchronously publishes `WindowChangedEvent` on the Platform publisher thread.

The Platform boundary is therefore concrete and enforced for native Window work. It is not a separate TKE OS thread unless the host itself chooses to call the engine from one.

## 22. Game Analysis

Game is a physical dedicated thread. It owns `IGame.Initialize`, time advancement, input event application, Config application, PreTick/Tick/FixedTick/PostTick, frame preparation and the latest frame publication.

The Game message channel has a large bounded capacity and uses non-blocking writes. Platform posts frame and input messages. A full queue causes `EngineLoop.OnUpdate` to throw rather than waiting. Game lifecycle lists are sequential and role-checked.

## 23. Render Analysis

Render is a physical dedicated thread. It waits for Platform release, calls `InitializeRenderAll`, drains frame and presentation messages, invokes Render lifecycle and performs renderer/graphics work.

The Render message boundary is Platform-to-Render, not Game-to-Render. Game produces `FrameContextSnapshot`; Platform obtains it via `Volatile.Read` and posts it. Presentation generations discard stale resize changes by monotonically checking `lastPresentationGeneration`.

`RendererManager.Render` runs on Render, drains Game submissions, creates command encoders/render encoders, emits draw commands and calls `graphics.Submit`. The exact Vulkan acquire/record/submit/present implementation is backend-specific; no reliable live call stack or GPU synchronization trace exists in the repository.

## 24. Worker Analysis

Workers are dedicated non-background threads. Pool start is Platform-affine. Game submits delegates into a bounded work channel and supplies linked cancellation. Workers enter `ThreadRole.Worker`, wait on an `AutoResetEvent`, execute jobs, and write `WorkerResult` to the Game-owned result channel.

Worker roles are non-exclusive, so role checks identify the class of work but not a unique worker. Job cancellation is linked to root cancellation and per-request cancellation. If the result queue is full, the result is not delivered and the job is disposed; the pool does not block for result backpressure.

## 25. Input Analysis

```text
Silk.NET input context [Platform]
  -> device Poll [Platform]
  -> PlatformInputEventSink / immutable event
  -> GameThread message channel
  -> InputManager.ApplyPlatformInputEvent [Game]
  -> InputState mutation [Game]
  -> Input PreTick/analyzer/action maps [Game]
  -> Game reads facade/state [Game]
```

Cursor operations differ: cursor mode/position requests may be applied immediately when called by Platform, or queued to the Platform command queue from another role. Thus cursor can appear functional while gameplay input is absent without implying different native thread affinity.

The static cause of an input symptom cannot be uniquely concluded without a live event trace. The code path requires Platform polling, successful event enqueue, Game wake, message dispatch and Game-side consumption. Any failure in that chain is observable only with runtime evidence. No repair is made here.

## 26. Config Analysis

Startup Config loading is synchronous in composition/Platform setup. Runtime hot reload is:

```text
FileSystemWatcher callback
  -> ResourceChangeStabilizer async delay/retry
  -> bounded pendingReloadRequests [DropOldest]
  -> wake Game
  -> Game submits worker load/merge job
  -> WorkerResult
  -> pendingGameApplications
  -> Game PublishConfiguration / ConfigManager update
```

The stabilizer owns a lock-protected pending map. Its async delay tasks are not TKE Worker threads and are not synchronously joined by `Dispose`; cancellation is requested, but full task quiescence is not established by the code. Config application itself is Game-affine. Config file persistence is synchronous on the calling thread.

## 27. Asset Analysis

The active asset API is predominantly synchronous. `AssetLoader` uses a `ConcurrentDictionary` for path caching and `File.ReadAllBytes`; Texture and Shader loaders perform synchronous file/image/shader work. No complete Asset Request -> Worker -> Owner -> Render Upload pipeline was found.

Meshes, textures and shaders can cross into Renderer as captured data for `RenderSubmission`, but the general lifetime and creation thread of all resource managers is not unified by one worker boundary. GPU resource creation/disposal is expected to be Render-affine where guarded by the relevant manager, but a live backend trace is unavailable.

## 28. EventBus Analysis

`EventBus.Publish` copies the handler list and invokes handlers synchronously on the publishing thread. `Subscribe`, `Unsubscribe`, `Clear` and `Publish` access a normal `Dictionary<Type, object>` and `List<Action<T>>` without internal synchronization.

Known publication: `EngineLoop.OnResize` publishes `WindowChangedEvent` on Platform. Gameplay events published from Game callbacks execute on Game. No evidence shows EventBus being used as a queue or asynchronous boundary. Concurrent publish/subscribe is therefore not supported by implementation; ownership must be externally coordinated.

## 29. FrameContext Analysis

Game creates a mutable `FrameContext` during initial publication and each processed frame. Game lifecycle frame preparers mutate/read it. `FrameContextSnapshot.Capture` copies the values, and `latestFrame` is published with `Volatile.Write`.

Platform reads the latest snapshot using `Volatile.Read` during `OnRender`. It wraps the snapshot in a Render message. Render creates a Render context from the snapshot. The intended alias-free boundary is present for FrameContext itself. The queue still transfers object/reference payloads; immutable snapshot semantics depend on the snapshot and its contained values remaining immutable.

## 30. Resource Lifetime Analysis

| Resource | Creation/owner thread | Consumer | Dispose thread | Shutdown dependency |
|---|---|---|---|---|
| Window/native handle | Platform | Platform/native callbacks | Platform/module phase | all native users stopped |
| Input context/devices | Platform initialization | Platform poll, Game state path | module dispose after Game join | Game must stop first |
| Graphics device/surface/swapchain | initial Platform or Render-owned initialization depending module registration | Render | Render resource cleanup / module disposal | Render join and native Window ordering |
| Command encoders/buffers | Render | Render submit | Render scope/disposal | GPU backend completion |
| Renderer queue/submissions | Game produces, Render owns runtime queue | Render | Render/Renderer dispose | Game and Render joins |
| Worker jobs | Game creates, Worker executes | Game result consumer | Worker completion/dispose | Worker join before dependent module disposal |
| Config watcher/stabilizer | Config service / framework callbacks | Game application | Config dispose | async callback quiescence not fully joinable |
| Asset CPU cache | calling owner | calling systems | module owner | synchronous API; no worker contract |

## 31. Race Condition Analysis

| Finding | Classification | Evidence |
|---|---|---|
| Frame publication race | Protected by `Volatile` and immutable snapshot contract | Game write / Platform read |
| Input state mutation from Platform | Not present in intended active path | Platform sends immutable event; Game mutates |
| EventBus concurrent mutation | Potential | unsynchronized Dictionary/List |
| Result overflow loses WorkerResult | Confirmed behavior | `TryWrite` false path disposes result/job |
| Hot-reload callback after Dispose | Potential | async stabilizer tasks are cancellation-requested, not joined |
| Config request drops newest/oldest under pressure | Confirmed policy behavior | `DropOldest` request channel |
| Render submission alias mutation | Potential | queue transfers references; capture functions define snapshot depth |
| Resize/close native race | Not reproducible from static analysis | no live Silk.NET stress evidence |
| GPU resource lifetime race | Not reproducible from static analysis | backend/live GPU completion unavailable |
| Worker job completion during disposal | Mitigated by worker join, but result handling may be discarded | Pool stop/join before module disposal |

## 32. Architecture/Implementation/Runtime Matrix

| Bereich | Architektur | Implementierung | Runtime | Abweichung |
|---|---|---|---|---|
| Platform | eigener Platform-Kontext | Host caller + Platform role | Window callback thread | kein eigener Platform OS-Thread |
| Game | eigener Game thread | `GameThreadRuntime` | `TKE Game Thread` | keine statisch nachgewiesene Abweichung |
| Render | eigener Render thread | `RenderThreadRuntime` | `TKE Render Thread` | Frame wird über Platform weitergeleitet |
| Worker | Worker pool | dedicated `Thread[]` | `TKE Worker NN` | kein CLR ThreadPool für TKE jobs |
| Input | Platform ingest, Game ownership | poll + message + Game apply | Platform poll/Game consume | Ereigniskette kann bei Queue/Callback ausfallen |
| Graphics | Render-owned backend | Render lifecycle and submit | Render execution | live Vulkan call path nicht belegt |
| Window | Platform-owned | native owner thread + command queue | Platform | host thread is Platform |
| Config | external detect, Game apply | watcher + Task delay + WorkerPool + Game apply | mixed framework/Worker/Game | Stabilizer task lifetime nicht joinbar |
| Assets | Worker/owner pipeline vorgesehen | überwiegend synchron | aufrufender Thread | Worker pipeline fehlt |
| Lifecycle | ordered phases | implemented with role checks | phases split Platform/Game/Render | Dispose mostly Platform after joins |

## 33. Problem Classification

- **Architecture Gap:** Die gewünschte vollständige Asset-/Worker-/GPU-Transferarchitektur ist für die vorhandenen synchronen Asset-APIs nicht vollständig spezifiziert.
- **Implementation Gap:** EventBus bietet keine Synchronisation, obwohl Cross-Thread-Nutzung nicht durch den Vertrag ausgeschlossen wird.
- **Runtime Gap:** Die externe Beobachtung ohne Game-/Render-Threads widerspricht dem Quellcodepfad und muss mit demselben Startlauf verifiziert werden.
- **Ownership Problem:** World-/allgemeiner Asset-State besitzt im aktuellen aktiven Runtime-Code keinen vollständig dokumentierten eindeutigen Thread-Owner.
- **Communication Problem:** Render Frame geht Game -> Snapshot -> Platform callback -> Render; diese indirekte Grenze ist real, aber nicht identisch mit einem direkten Game-to-Render frame queue.
- **Synchronization Problem:** Hot-reload task quiescence und EventBus concurrent access sind nicht vollständig abgesichert.
- **Lifetime Problem:** Stabilizer-Fortsetzungen können nach Dispose noch cancellation-/callback-bezogen in flight sein.
- **Performance Problem:** Synchronous asset/shader/image work kann den jeweiligen Owner blockieren; volle bounded queues führen zu Fehlerpfaden oder Ergebnisverlust.

## 34. Root Causes

### Root Cause A: Rollen- und Thread-Erzeugung sind getrennte Verantwortungen

`EngineThreadingContext.Start` startet keine Threads. Physische Game-/Render-/Worker-Erzeugung liegt in drei anderen Runtime-Klassen; Platform liegt beim Host. Eine Debugger-Sicht, die nur Role- oder CLR-Threads zeigt, kann deshalb falsch interpretiert werden.

### Root Cause B: Mehrere gerichtete Grenzen statt einer zentralen Rendergrenze

Frame snapshot, presentation change und draw submissions verwenden unterschiedliche Produzenten und Queues. Das ist implementiert, aber die Begriffe Game->Render und Platform->Render dürfen nicht vermischt werden.

### Root Cause C: Synchronous EventBus und framework-owned async callbacks

EventBus hat keine Synchronisationsgarantie. Hot reload verwendet `FileSystemWatcher` und `Task.Delay`, die außerhalb des TKE Worker-Lifecycle liegen. Beide Pfade sind keine universelle TKE Thread Boundary.

## 35. Symptoms

Mögliche oder berichtete Symptome sind fehlende Input-Reaktionen, fehlende Game-/Render-Sichtbarkeit im Debugger, verzögerte oder verworfene Config-Reloads, Render-/Resize-Probleme und Shutdown-/Callback-Rennen. Diese Symptome sind nicht jeweils eigene Root Causes.

## 36. Consequences

- Fehlende Game-/Render-Threads im Debugger können ein Beobachtungs-/Zeitpunktproblem oder ein Startup-Abbruch sein; der Code allein entscheidet das nicht.
- Input kann nur funktionieren, wenn Platform pollt, die Event-Queue schreibt, Game geweckt wird und Game die Nachricht dispatcht.
- Eine volle Queue führt je nach Queue zu Exception, Reject, DropOldest oder verworfenem WorkerResult.
- EventBus-Handler laufen auf dem Publisherthread und können dadurch unerwartet Platform-, Game- oder andere Threadarbeit synchron ausführen.
- Hot-reload Dispose garantiert nicht statisch, dass jede Delay-Fortsetzung bereits beendet ist.

## 37. Actual Runtime Diagram

Nur aus Code nachgewiesene Beziehungen:

```text
ACTUAL TKE RUNTIME

Host / caller thread
  |
  +-- EngineLoop.Run
       |
       +-- [Platform role] Silk.NET Window.Run
       |      |
       |      +-- Loaded -> start WorkerPool, RenderThread, GameThread
       |      +-- Update -> platform pump + input poll -> Game message queue
       |      +-- Render callback -> latest Game snapshot -> Render message queue
       |      +-- Resize -> presentation message + synchronous EventBus publish
       |      +-- Close -> cancellation + joins + disposal
       |
       +-- [Game role] TKE Game Thread
       |      +-- initialize Game
       |      +-- input/config/frame dispatch
       |      +-- tick lifecycle
       |      +-- FrameContextSnapshot
       |      +-- GameRenderSubmissionQueue producer
       |
       +-- [Render role] TKE Render Thread
       |      +-- render initialization
       |      +-- Frame/presentation queue consumer
       |      +-- GameRenderSubmissionQueue consumer
       |      +-- Renderer -> Graphics -> backend submit
       |
       +-- [Worker role] TKE Worker 01..N
              +-- Work queue consumer
              +-- WorkerResult queue producer -> Game

Framework-owned, not TKE-role-owned:
  FileSystemWatcher callbacks / ResourceChangeStabilizer Task.Delay continuations
  CLR ThreadPool/IO/diagnostic runtime threads where libraries use them
```

## 38. Intended vs Implemented vs Runtime

### Intended architecture

```text
Platform | Game | Render | Worker Pool
explicit ownership
immutable directed boundaries
ordered lifecycle and joined shutdown
```

### Implemented architecture

```text
Platform = host caller context
Game = one dedicated Thread
Render = one dedicated Thread
Worker = dedicated Thread array
queues = Channels with role checks
EventBus = synchronous and unsynchronized
hot reload = FileSystemWatcher + async stabilizer + WorkerPool result path
```

### Actual runtime

Der Quellcode erwartet den oben dargestellten Platform/Game/Render/Worker-Graph. Produktive Thread IDs, Call Stacks und tatsächliche callback timings liegen nicht im Repository vor. Die gemeldete Visual-Studio-Sicht ist daher ein zu verifizierender Runtime-Befund, nicht als statisch bewiesene Architekturabweichung zu übernehmen.

## 39. Required Corrections

Keine dieser Korrekturen wurde in Phase 9 ausgeführt:

- Runtime-Evidence für denselben Startlauf erfassen: IDs, Namen, Role, Startup-Zeitpunkt und Call Stacks.
- Ursache eines konkreten Input-Ausfalls entlang Poll -> Sink -> Game Queue -> Dispatch messen.
- EventBus-Nutzungsvertrag hinsichtlich Cross-Thread Publish/Subscribe explizit festlegen.
- Hot-reload task completion und Dispose-Grenze als eigene Lifecycle-Frage behandeln.
- Asset-/GPU-Transfer und mutable Referenzen mit einem eindeutigen Owner versehen.
- Queue-full-, result-drop- und shutdown-Verhalten fachlich entscheiden.

## 40. Recommended Correction Order

1. Runtime-Evidenz und Startup-/Shutdown-Timeline verifizieren.
2. Game-, Render- und Platform-Thread-Identität im konkreten Hostlauf abgleichen.
3. Input-Pipeline mit IDs und Nachrichtenanzahlen nachvollziehen.
4. Ownership und Threadvertrag für EventBus, Config, Assets und World-State festschreiben.
5. Queue overflow, callback quiescence und resource lifetime bewerten.
6. Erst danach gezielte Korrekturen an der jeweils betroffenen Grenze planen.

## 41. Open Questions

- Welcher konkrete Host-Thread ruft `EngineBootstrap.Build` und `EngineLoop.Run` im beobachteten Visual-Studio-Lauf auf?
- Wurde der Debugger angehalten, bevor `Window.Loaded` Game und Render startet, oder nach einem Startup-Fehler?
- Welche Thread IDs und Stackframes gehören zur Beobachtung `TKE Platform Thread`, `TP Gate` und `Counter Poller`?
- Wird in der realen Anwendung `Window.Run` synchron auf demselben Thread wie `Build` aufgerufen?
- Welche konkreten Vulkan-Backendmethoden führen Acquire, Present, Fences und `DeviceWaitIdle` aus?
- Werden Renderer-/Asset-Objekte nach Erstellung noch mutiert, nachdem sie als Submission snapshot erfasst wurden?
- Gibt es externe EventBus-Subscriptions oder Publishes von Worker-/ThreadPool-Callbacks?
- Werden World-, Mesh-, Texture- oder Shader-Manager aus Game und Render gleichzeitig verwendet?

## 42. Final Threading Model

| Abschlussfrage | Ergebnis |
|---|---|
| Physical Main Thread | **YES**, als Host-Main möglich; kein eigener TKE-Main-Thread |
| Physical Platform Thread | **YES**, als Host-/Window-Owner-Kontext; **NO** als von TKE erzeugter separater Thread |
| Physical Game Thread | **YES** im implementierten Startpfad |
| Physical Render Thread | **YES** im implementierten Startpfad |
| Worker Pool | **YES**, dedicated `Thread[]` |
| Thread Naming | **PARTIAL** |
| Game Ownership | **PARTIAL**: Game-Pfad klar, World-/allgemeine mutable State-Lücken |
| Render Ownership | **PARTIAL**: Render runtime klar, vollständige GPU-/Asset-Lifetime live nicht belegt |
| Platform Ownership | **VALID** für native Window-/command path |
| Cross-Thread Communication | **PARTIAL**: gerichtete Queues vorhanden, EventBus ist keine Boundary |
| Synchronization | **PARTIAL**: Runtime-Grundlagen vorhanden, EventBus/Hot reload gaps |
| Lifecycle | **PARTIAL**: ordered start/stop/join vorhanden, externe async callbacks bleiben offen |
| Shutdown | **PARTIAL**: normaler Join-Graph vorhanden, native/async race live nicht verifiziert |

### ROOT CAUSES

- `EngineThreadingContext` verwaltet Rollen, erzeugt aber keine Threads.
- Platform ist ein Aufrufer-/Window-Owner-Kontext statt ein eigener TKE-Thread.
- Frame-, Resize- und Render-Submission-Grenzen besitzen unterschiedliche Producer/Consumer-Paare.
- EventBus und Hot reload liegen teilweise außerhalb der TKE-Thread-Lifecycle-Kontrolle.

### SECONDARY SYMPTOMS

- Game-/Render-Threads können in einer Debuggeransicht fehlen oder zu spät sichtbar sein.
- Input kann trotz funktionierendem Cursor fehlen, wenn die Game-Nachrichtenkette nicht vollständig läuft.
- Config-Ergebnisse können durch bounded-channel policy verzögert oder verloren werden.
- Asynchrone Hot-reload-Fortsetzungen können mit Dispose zeitlich überlappen.

### ARCHITECTURE GAPS

- Vollständige Asset-/World-/GPU-Ownership ist nicht durchgehend spezifiziert.
- EventBus-Verhalten für Cross-Thread-Verwendung ist nicht als Boundary definiert.
- Runtime-Evidence-Modell für Thread-Identität und Startup-Phasen fehlt in der Produktbeobachtung.

### IMPLEMENTATION GAPS

- EventBus synchronisiert Dictionary/List-Zugriffe nicht.
- Resource-Stabilizer-Tasks werden bei Dispose nicht gejoint.
- Worker-Result-Overflow verwirft Ergebnisse statt eine explizite Backpressure-Entscheidung zu exponieren.

### RUNTIME GAPS

- Die vorliegende Debugger-Beobachtung kann mit Source und Tests nicht abschließend korreliert werden.
- Reale Silk.NET/Vulkan-Callstacks, IDs und GPU-Waits sind nicht repositoryseitig nachgewiesen.
- Live Close/Resize/Config/Input-Stressverhalten ist statisch nicht beweisbar.

### REQUIRED CORRECTION ORDER

```text
Runtime-Evidenz
  -> Thread-/Startup-Korrelation
  -> Input-/Queue-Korrelation
  -> Ownership-Verträge
  -> Async-/Resource-Lifetime
  -> gezielte Architektur-/Implementierungskorrekturen
```

Phase 9 bestätigt damit nicht, dass TKE fehlerfrei ist. Sie bestätigt, welche Threads der Code tatsächlich erzeugt, welche Rolle Platform tatsächlich besitzt, welche Grenzen wirklich existieren und an welchen Stellen eine spätere Phase zuerst messen und dann korrigieren muss.
