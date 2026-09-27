# TKingEngine Phase 7 - Multithread-fähige Runtime-Grundlage

> Status: **Architektur vorbereitet, keine echte Parallelität implementiert**

## A. Thread-Modell

Die folgenden Rollen sind definiert. Eine Rolle ist nicht automatisch ein eigener OS-Thread.

```text
Engine Execution Context
    ├── GameInstance Execution Context
    ├── Window Affinity Context
    ├── Render Execution Context
    └── Worker Execution Context
```

### Engine Execution Context

Owner ist `TKingEngine`. Zuständig sind Engine-State, GameInstance-Registry, Composition-Anforderungen und später Scheduler-/Job-Infrastruktur. Der aktuelle Aufrufthread übernimmt diese Rolle.

### GameInstance Execution Context

Owner ist eine konkrete GameInstance. Zuständig sind Game Update, Fixed Update, Game-Lifecycle, Time, World und instance-lokale Runtime-Registries. Der aktuelle EngineLoop ist diesem Runtime-Graphen zugeordnet.

### Window Affinity Context

Owner ist die konkrete WindowInstance. Zuständig sind native Window API, Message Pump, Focus, Resize, Minimize, Cursor, Input-Callbacks und native Handles. Im aktuellen Silk.NET-Pfad ist dieser Kontext Main-/Platform-Thread-affin.

### Render Execution Context

Owner ist die Graphics-/Render-Runtime des gültigen Device-/Window-Scope. Zuständig sind Device, Presenter, Command Encoder, GPU-Bindings, Submission und Present.

### Worker Execution Context

Ein Worker-Kontext ist vorbereitet, aber nicht implementiert. Kandidaten sind Asset Loading, Shader Compilation, Mesh-/Chunk-Generation, World Generation und Pathfinding.

## B. Ownership-Regeln

1. Thread-Ausführung ist nicht gleich Ressourcenbesitz.
2. Die Engine besitzt spätere globale Scheduler-/Worker-Infrastruktur.
3. Die GameInstance besitzt ihre Runtime-Daten und Runtime-Registries.
4. Das Window besitzt native Window-Ressourcen und Platform-Affinität.
5. Die Render-Runtime besitzt oder synchronisiert Device-/Presentation-Zugriff.
6. Ein Worker-Job besitzt ein explizites Owner-Scope.
7. GameInstance-Jobs müssen vor dem Instance-Dispose beendet oder abgebrochen werden.
8. Worker-Ergebnisse werden später über definierte Result-/Command-Grenzen zurückgegeben.

## C. Begriffsdefinitionen

- **Thread-Safe:** Concurrent-Nutzung ist mit dokumentierten Synchronisationsregeln zulässig.
- **Thread-Affine:** Nutzung ist auf einen bestimmten Thread oder Execution Context beschränkt.
- **Main-Thread-Only:** Nutzung ist ausschließlich auf dem Window-/Main-/Game-Thread erlaubt.
- **Render-Thread-Only:** Nutzung ist ausschließlich im Render-/Device-Kontext erlaubt.
- **Unknown:** Die aktuelle Implementierung erlaubt keine belastbare Aussage.

## D. Affinity-Matrix

| System | Scope | Anforderung | Begründung |
| --- | --- | --- | --- |
| `TKingEngine` | Engine | Engine-context-affin | zentrale Registry- und Shutdown-Mutation |
| `EngineBootstrap` | Engine/Composition | Composition-context-affin | Graphaufbau, nicht thread-safe |
| `EngineOrchestrator` | GameInstance | Thread-affin | mutable Modul-Liste ohne Synchronisation |
| `GameInstance` | GameInstance | Game-context-affin | State-Übergänge und Close sind nicht concurrent-safe |
| `GameLifecycleAdapter` | GameInstance | Game-context-affin | sequenzielle Game-Aufrufe |
| `EngineLifecycle` | GameInstance | Thread-affin | mutable Tick-/Render-/Dispose-Listen |
| `EngineLoop` | Game/Window/Render | Window-/Render-affin | synchrone Callback-Ausführung |
| `RuntimeRegistry` | GameInstance | Thread-affin | Weiterleitung in mutable Loop-Listen |
| `WindowInstance` | Window | Main-/Platform-Thread-only | native Window API |
| Input Backend | Window/GameInstance | Main-/Window-affin, teils Unknown | native Device-Callbacks und State |
| Cursor Backend | Window | Main-Thread-only | Capture, Position und Visibility |
| Camera | GameInstance | Game-context-affin | mutable Transform/Projection |
| Time | GameInstance | Game-context-affin | Frame- und Fixed-Step-Accumulator |
| EventBus | GameInstance | nicht thread-safe | Dictionary/List ohne interne Synchronisation |
| `GraphicsManager` | Graphics/Window | Render-/Device-affin | Backend, Device, Presenter und Resize |
| `RendererManager` | GameInstance/Render | Render-thread-only | Queue, GPU Binding und Submission |
| Graphics Backend | Device/Window | Render-thread-only | konkrete GPU API und native Handles |
| Shader Compiler | Shared/Worker | Unknown | Concurrent-Vertrag fehlt |
| Asset Path Cache | Asset | Thread-Safe-Kandidat | `ConcurrentDictionary`, aber nicht der gesamte Loader |
| Texture/Mesh GPU Manager | Device/GameInstance | Render-/Device-affin | GPU-Zugriff und mutable Ressourcen |
| Material | GameInstance | Game-context-affin | mutable Materialdaten und GPU-Referenzen |
| Logger | Engine/Shared | Thread-Safe erforderlich | zukünftige Worker-/Render-Logs |
| Config/Requirements | Engine/GameInstance | immutable nach Composition | Snapshot über Context-Grenzen möglich |

## E. Sichere Datenübergaben

Direkte Cross-Thread-Mutation fremder Runtime-Objekte ist nicht zulässig. Vorgesehene Muster:

```text
Window Callback
    -> immutable Window/Input Snapshot
    -> GameInstance

Game Runtime
    -> immutable RenderFrame / RenderCommand-Daten
    -> Render Context

Worker
    -> immutable JobResult
    -> Owner-GameInstance
```

Aktuell existiert noch keine produktive Queue-Infrastruktur. `WindowResizedEvent` ist bereits ein neutrales DTO mit `WindowId`; der EventBus ist jedoch synchron und nicht thread-safe.

## F. Runtime Commands

Ein generisches Command-System wurde bewusst nicht eingeführt. Für spätere Execution-Grenzen ist folgender Vertrag vorgesehen:

```text
Command
    Owner Scope
    GameInstanceId / WindowId, falls erforderlich
    Immutable Payload
    Ziel-Execution-Context
```

Commands sind sinnvoll für Game -> Render, Game/Engine -> Window, Worker -> Game und Engine -> GameInstance. Normale same-context Methodenaufrufe werden nicht künstlich in Commands umgewandelt.

## G. Worker-Grundlage

Es gibt aktuell keinen WorkerPool, keinen Threadpool und keine `Task.Run()`-Architektur.

Verbindliche spätere Regeln:

- Jeder Job besitzt Owner-Scope und Cancellation-Lifetime.
- GameInstance-Jobs enden vor dem GameInstance-Dispose.
- Engineweite Worker enden erst beim Engine-Shutdown.
- Ergebnisse sind immutable oder werden über eine Owner-Queue übertragen.
- Worker führen keine nativen Window- oder GPU-Operationen direkt aus.

## H. EngineLoop-Bewertung

Der aktuelle Loop ist ein konkreter synchroner Runtime-/Window-Loop und nicht thread-safe. Die Ownership erlaubt später sowohl:

```text
Shared Engine Scheduler
    -> mehrere GameLoopContexts
```

als auch:

```text
Engine
    -> eigener GameLoop pro GameInstance
```

`EngineLoopRegistry` und `EngineLifecycle` bleiben dabei pro GameInstance-/Loop-Scope und dürfen keine globale Systemliste werden.

## I. Statischer/globaler Zustand

Im aktuellen `TKingEngine.*`-Buildpfad wurden keine persistenten Modul-, Window- oder Game-Singletons gefunden. Statische Engine-Felder sind überwiegend Logging-Konstanten, Parser-/Factory-Methoden oder immutable Hilfsdaten.

Die älteren Singleton-Quellen unter `Create your Adventure` gehören nicht zum aktuellen TKE-Buildpfad. Anwendungsnahe mutable Debug-/Input-Statics unter `CyA` sind außerhalb der Engine-Ownership und müssen bei einer späteren Multi-Instance-Ausführung separat überprüft werden.

## J. Lifecycle und Threading

```text
Create / Build / Config / Register / Wire / Validate
    -> Composition Context, aktuell sequenziell

Native Resources Ready
    -> Window-/Device-affiner Kontext

Activate
    -> erforderlicher Native-/Render-Kontext

Runtime
    -> Game-/Window-/Render-/Worker-Grenzen

Close
    -> Runtime Registration stoppen, Jobs abbrechen

Dispose
    -> Owner-Kontext gibt Ressourcen frei
```

Kein Thread und kein Job darf nach dem Dispose seines Owners weiterleben. Fehler bei Activation oder Runtime müssen später zuerst Jobs/Commands stoppen, bevor Ressourcen freigegeben werden.

## K. API-Grenzen

Die öffentliche API enthält keine Vulkan-, OpenGL-, D3D12- oder Silk.NET-spezifischen Threadingdetails. Thread-Affinität wird zunächst durch Architekturregeln und Modulverträge beschrieben, nicht durch ein künstliches `IThreadAware` an jedem Objekt.


## L. Risiken

1. `EventBus` ist ausdrücklich nicht thread-safe.
2. Lifecycle-, Loop-, Window- und Composition-Registries sind nicht für parallele Mutation ausgelegt.
3. `RendererManager.Render` und `GraphicsManager` besitzen keine Render-Thread-Synchronisation.
4. Input-/Cursor-Backends benötigen Plattformtests für tatsächliche Affinität.
5. Logger-Thread-Safety ist Zielvertrag, aber noch nicht vollständig verifiziert.
6. Der concurrent Asset-Pfadcache macht nicht automatisch File IO, Logger oder Asset-Objekte thread-safe.
7. Activation-Rollback und Job-Cancellation sind nicht vollständig implementiert.


## M. Ergebnis

Phase 7 implementiert keine Parallelität, erfüllt aber die Designgrundlagen:

- Thread-Rollen und Ownership sind getrennt.
- Window-, Render-, Game- und Worker-Grenzen sind benannt.
- Affinitäten sind pro System bewertet.
- Unsichere Systeme werden nicht fälschlich als thread-safe markiert.
- Cross-Thread-Daten sollen über immutable Commands, Messages, Snapshots oder Results übertragen werden.
- Runtime-Registries bleiben scope-lokal.
- Owner-Lifetime bestimmt Thread-/Job-Lifetime.
- Kein globaler Thread- oder Job-Singleton wurde eingeführt.

```text
Engine owns Engine execution infrastructure.
GameInstance owns Game execution state.
Window owns native affinity.
Render owns GPU affinity.
Workers return data to their owner.
Cross-thread mutation uses explicit transfer boundaries.
```
