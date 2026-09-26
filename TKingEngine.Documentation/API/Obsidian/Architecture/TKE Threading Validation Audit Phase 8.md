# TKE Threading - Phase 8: Validation, Stress Testing and Threading Audit

**Status:** Validiert mit bekannten Integrationsgrenzen

**Stand:** 2026-09-26

## 1. Thread Naming

Die physischen Runtime-Threads verwenden eindeutige Namen:

| Physical context | Thread name |
|---|---|
| Platform / current Main callback | `TKE Platform Thread` when unnamed |
| Game | `TKE Game Thread` |
| Render | `TKE Render Thread` |
| Worker 1 | `TKE Worker 01` |
| Worker N | `TKE Worker NN` |

TKE besitzt aktuell keinen zusaetzlichen separaten Main-Thread. Der Silk.NET Window-Owner und Platform-Callback laeuft auf dem Thread, der den Engine-Loop ausfuehrt. Dieser Thread wird deshalb als `TKE Platform Thread` benannt; er wird nicht als Game Thread bezeichnet.

## 2. Thread Identity

Die Identitaet eines Execution Context besteht aus:

```text
Managed Thread ID
Thread.Name
ThreadRole
Role owner
Threading lifecycle state
```

Die vorhandene `EngineThreadingContext` bleibt die einzige Role-/Affinity-Quelle. Es wurde keine konkurrierende Thread-Identity-Architektur eingefuehrt.

## 3. Thread Affinity Validation

Validierte Owner:

| System | Expected role / owner |
|---|---|
| Silk.NET Window | Platform owner thread |
| Input State | Game |
| Time State | Game |
| Camera State | Game |
| Config application | Game |
| Renderer | Render |
| GraphicsManager | Render |
| Vulkan Surface / Swapchain path | Render execution path |
| GPU resource managers | Render |
| Worker execution | Worker |

Falsche Aufrufe werden ueber `RequireRole`, `RequireRoleOwnerThread` oder die native Window-Owner-Pruefung erkannt.

## 4. Startup Validation

Der validierte Startup-Pfad lautet:

```text
Build -> Config -> Wire -> Validate
  -> Window Loaded
  -> Worker Pool Start
  -> Activate
  -> Runtime registration
  -> Render thread creation
  -> Game thread creation
  -> Platform initialization
  -> Render initialization
  -> Game runtime start
  -> Runtime
```

Runtime beginnt erst, nachdem Game-, Render- und Worker-Endpunkte erzeugt wurden und ihre jeweiligen Startbarrieren durchlaufen koennen.

## 5. Shutdown Validation

Der validierte Shutdown-Pfad lautet:

```text
Stop accepting Platform commands
  -> BeginShutdown
  -> Game Join
  -> Worker Pool Join
  -> Render Join
  -> Render-owned GPU cleanup
  -> Module Dispose
  -> CompleteShutdown
  -> Window/platform cleanup
```

Cancellation allein wird nicht als Thread-Completion betrachtet. Game, Worker und Render werden vor der Zerstörung abhängiger Ressourcen gejoint.

## 6. Window Tests

Die Repository-Tests validieren Window-/Platform-Command-Boundaries und Platform-Affinity.

Abgedeckt sind:

- Platform-only Window Commands
- Command Rejection nach Stop
- Cursor-/Window-Command Ownership
- Input Platform Boundary

Live Silk.NET-/GPU-Window-Stresstests sind in der normalen Test-Suite nicht enthalten.

## 7. Render Tests

`RenderThreadRuntimeTests` validieren:

- physische Render-Thread-Identitaet
- `TKE Render Thread` naming
- Render Lifecycle Initialization
- Render callback auf `ThreadRole.Render`
- Presentation Boundary auf Render
- stale Presentation Generation
- Render-owned Disposal auf Render
- Render Completion vor Dispose

## 8. Worker Tests

`WorkerPoolTests` validieren:

- Worker Role
- Worker Thread Naming
- Work Submission
- Result Delivery zum Game Owner
- Generation Transfer
- Request Cancellation
- Burst Work mit bounded Result Capacity
- Stop und Join

Die Tests verwenden keine globalen Locks und warten nicht zyklisch auf Game/Render Completion.

## 9. Config Tests

Der aktive Config-Pfad ist:

```text
FileSystemWatcher / Stabilizer
  -> bounded reload request
  -> Game
  -> Worker TOML load/merge
  -> WorkerResult
  -> Game Config Apply
```

Die bestehende Hot-Reload-Testabdeckung prueft Detection, Debounce, Retry, Cancellation und Callback-Verhalten. Die vollstaendige Stabilizer-Task-Quiescence bleibt eine bekannte Luecke.

## 10. Asset Tests

Die Asset API ist aktuell synchron. `AssetLoader` besitzt nur einen lokalen Pfad-Cache mit `ConcurrentDictionary`.

Es gibt noch keinen vollstaendigen Runtime-Asset-Request, Worker-Result und Render-Upload-Test. GPU Resource Creation bleibt durch Render-Affinity geschuetzt.

## 11. Race Analysis

### Abgesichert durch Ownership / Boundary

- Platform Input zu Game Input State
- Platform Resize zu Render Swapchain
- Game Frame Data zu Render
- Game Render Submission zu Render
- Worker Config Result zu Game Config State
- Render GPU Cleanup vor Window Cleanup
- Worker Completion vor Module Disposal

### Verbleibende Race-Risiken

- `ResourceChangeStabilizer` verwendet weiterhin fire-and-forget-artige Delay-Fortsetzungen.
- FileWatcher/Stabilizer Callback Quiescence ist nicht vollstaendig joinbar.
- Synchronous Asset-/Shader-Aufrufe koennen weiterhin auf ihrem aufrufenden Owner blockieren.
- Worker Result Overflow kann Ergebnisse verwerfen.
- Live Resize-/Fullscreen-/Close-Rennen mit realem Silk.NET/Vulkan sind nicht automatisiert getestet.

## 12. Deadlock Analysis

Normaler Shutdown besitzt den gerichteten Wait-Graph:

```text
Platform shutdown
  -> Game join
  -> Worker join
  -> Render join
  -> Module disposal
```

Nicht vorgesehen sind die Zyklen:

```text
Game -> Render -> Game
Game -> Worker -> Game
Render -> Worker -> Render
Platform -> Render -> Platform
```

`Thread.Join`, `Task.Wait`, `Task.Result` und unbounded Runtime-Completion-Waits wurden nicht als normaler Game-/Render-Pfad eingefuehrt.

## 13. Lock Audit

| Synchronization | Zweck | Bewertung |
|---|---|---|
| Role gates | exklusiver Role Owner | erforderlich |
| Stabilizer local lock | Pending Change Map | lokal begrenzt |
| WindowTransition lock | serialisierte native Transition | Platform-bound |
| Asset path cache | Cache-Zugriffe | lokales Cache-Detail |
| Worker job dictionary | Pool-internes Job Bookkeeping | Worker-Infrastruktur |
| Vulkan fences/semaphores | CPU/GPU synchronization | GPU-spezifisch, kein Engine-Lock |

Nicht vorhanden:

- globaler Engine Lock
- globaler Game Lock
- globaler Graphics Lock
- globaler Renderer Lock
- globaler World Lock
- EventBus Lock als Dispatcher-Ersatz

## 14. Queue Audit

| Queue | Producer | Consumer | Capacity | Full / Stop behavior |
|---|---|---|---:|---|
| Input/Game | Platform | Game | bounded | reject on stop/full |
| Game/Render | Game | Render | 8192 | reject on stop/full |
| Platform/Render | Platform | Render | 256 | reject on stop/full |
| Work | Game | Worker | 256 | reject on stop/full |
| Worker Results | Worker | Game | 256 | result may be dropped when full |
| Config Reload Request | Stabilizer | Game | 16 | latest-oriented bounded request behavior |
| Config Game Application | Game-side production | Game | 16 | bounded and completed on dispose |

Keine Queue ist als unbegrenzter globaler Shared-State-Container ausgelegt.

## 15. Resource Lifetime Audit

| Resource | Owner | Creation | Usage | Destruction |
|---|---|---|---|---|
| Window | Platform | Wire / Window creation | Platform callbacks | Platform after Render join |
| Native Handle | Platform transfer | Window Loaded / Activate | Render Surface creation | invalid after Window disposal |
| Surface | Render | Render Graphics initialization | Render | Render before Window disposal |
| Swapchain | Render | Render Graphics initialization | Render | Render after GPU-safe stop |
| Renderer | Render | Runtime registration / Render startup | Render | Render thread |
| GPU Mesh/Texture | Render | Render initialization or Render binding | Render | Render thread |
| Game State | Game | Game runtime | Game | Game/module shutdown |
| Worker Threads | Worker Pool | Worker startup | Worker | Worker Pool join |
| Config State | Game after apply | Startup/Game apply | Game | Module shutdown |
| Frame Snapshot | Game creates | Render consumes | frame lifetime | eligible after Render consumption |

## 16. Performance Audit

Automatisiert validiert:

- bounded Worker burst
- no unbounded queue growth in tested burst
- Render boundary message capacity
- Worker cancellation and completion
- Game/Render/Worker Role transitions

Noch nicht quantitativ gemessen:

- Game frame stalls under real GPU load
- Render frame pacing under live Vulkan
- Worker CPU utilization under real Asset/Chunk workloads
- GPU utilization
- live Resize/Swapchain recreation latency

## 17. Thread Matrix

| System | Owner | Thread | Read | Write | Communication | Lifetime | Sync |
|---|---|---|---|---|---|---|---|
| Game State | Game | Game | Game | Game | snapshots/results | Runtime | ownership |
| Input | Game | Game | Game | Game | Platform events | Runtime | bounded queue |
| Time | Game | Game | Game | Game | Frame snapshot | Runtime | affinity |
| Camera | Game | Game | Game | Game | Frame matrices | Runtime | snapshot |
| Config | Game after apply | Game | Game | Game | Worker result | Engine | bounded queues |
| Window | Platform | Platform | Platform / snapshots | Platform | commands/messages | Platform | boundary |
| Renderer | Render | Render | Render | Render | Game submissions | Render | queue |
| Graphics | Render | Render | Render | Render | presentation messages | Render | ownership |
| Swapchain | Render | Render | Render | Render | presentation messages | Render | GPU sync |
| Worker Pool | Worker Pool | Worker | pool-local | pool-local | Game requests/results | Engine | bounded queues |
| EventBus | domain owner | caller domain | owner-local | owner-local | no implicit cross-thread path | Engine | none/global |

## 18. Final Architecture Status

```text
TKE Platform Thread
  owns Window and native platform state

TKE Game Thread
  owns Game, Input, Time, Camera and Config application

TKE Render Thread
  owns Renderer, Graphics, Surface, Swapchain and GPU state

TKE Worker NN
  owns Worker execution only
```

The architecture is validated at the unit/runtime-contract level. It is not claimed to be fully stress-tested against a live Vulkan Window, real GPU pressure or all native fullscreen/resize timing permutations.

## 19. Known Limitations

- Platform remains the original Window callback/Main execution thread; there is no separate physical Platform thread.
- No live Visual Studio thread-window capture is part of automated tests.
- No live GPU integration stress suite exists in the repository.
- ResourceChangeStabilizer task completion is not fully joinable.
- Asset and Shader CPU pipelines are not fully Worker-migrated.
- Worker-to-Render upload work is not active.
- Worker result overflow is intentionally lossy at the current bounded capacity.

## 20. Recommended Future Work

1. Add a live Silk.NET/Vulkan integration test harness.
2. Add failure injection for Surface, Swapchain and Graphics startup.
3. Add a tracked Stabilizer task lifecycle with explicit quiescence.
4. Add Asset CPU result and Render upload integration.
5. Add runtime metrics for queue latency, stalls and Worker utilization.
6. Add repeated live startup/shutdown stress runs.
