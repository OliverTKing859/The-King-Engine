# TKE-Lifecycle (Aktueller Stand)

> Status: **Aktuelle Implementierung nach Phase 8**

Dieses Dokument beschreibt den Lifecycle, der im Repository tatsächlich implementiert ist. Es ist keine Zielarchitektur. Vorbereitete oder zukünftige Funktionen sind ausdrücklich gekennzeichnet.

## 1. Engine-Struktur

```mermaid
flowchart TD
    ENGINE[TKingEngine]
    REG[GameInstanceRegistry]
    A[GameInstance A]
    B[GameInstance B]
    CA[Composition A]
    CB[Composition B]
    ENGINE --> REG
    REG --> A
    REG --> B
    A --> CA
    B --> CB
```

`TKingEngine` besitzt die `GameInstanceRegistry`, Logger-/Config-Referenzen und den Engine-Zustand. Jede GameInstance erhält ihren eigenen Composition-, Modul-, Service- und Runtime-Graphen.

Aktuelle Einschränkung: `TKingEngine.Run()` führt aus Kompatibilitätsgründen die erste registrierte Instance aus. `Run(GameInstanceId)` führt eine bestimmte Instance aus. Ein gemeinsamer Scheduler für gleichzeitig aktive Instances ist vorbereitet, aber nicht implementiert.

## 2. Engine-Lifecycle

```text
EngineBootstrap erzeugt
    -> EventBus erzeugt
    -> EngineBootstrap.Build(game, id, GameConfig)
    -> GameCompositionBuilder.Prepare()
    -> GameRuntimeBuilder.Build()
    -> TKingEngine erzeugt (State = Ready)
    -> TKingEngine.Run()
    -> Engine State = Running
    -> ausgewählte GameInstance.Run()
    -> Engine.Shutdown()
    -> GameInstanceRegistry.Dispose()
    -> Engine State = Disposed
```

`EngineBootstrap` besitzt selbst keinen öffentlichen Zustands-Enum. `EngineState` gehört zu `TKingEngine`.

## 3. GameInstance-Lifecycle

### Aktuelle beobachtbare Zustände

```text
Created
    -> Validated
    -> Running
    -> Closing
    -> Disposed

Running / Startfehler
    -> Failed
```

Der öffentliche Zustand ist `GameInstanceState`. Eine Instance wird erst nach erfolgreicher Composition- und Runtime-Shell-Erzeugung erstellt; ihr Konstruktor setzt sie deshalb auf `Validated`.

### Tatsächlicher Ablauf

```text
GameInstance angefordert
    -> GameConfig.Requirements gelesen
    -> ModuleCompositionResolver.Resolve
    -> GameCompositionBuilder erzeugt
    -> Module ausgewählt und erzeugt
    -> Services registriert
    -> Build
    -> Config
    -> Wire
    -> Validate
    -> GameRuntimeBuilder erzeugt Loop/Runtime-Shell
    -> GameInstance erzeugt (Validated)
    -> Run
    -> Running
    -> Game Initialize / Runtime Registration
    -> Runtime
    -> Close
    -> Closing
    -> Loop-/Window-Close angefordert
    -> EngineOrchestrator.RunDisposePhase()
    -> Disposed
```

Bei einer Window-Composition werden `Game.Initialize`, Modul-Aktivierung und Runtime-Registrierung bis zum `Loaded`-Event des konkreten Windows verzögert. Bei einer headless Composition ruft `GameRuntimeBuilder` die Aktivierungsfunktion direkt auf.

Wichtig: `GameInstance.State` wechselt beim Aufruf von `Run()` auf `Running`, bevor eine Window-Composition zwingend das native `Loaded`-Signal erhalten hat. Native Readiness ist noch kein eigener öffentlicher GameInstance-Zustand.

## 4. Composition und Dependencies

```mermaid
flowchart TD
    GAME[GameConfig.Requirements]
    RESOLVE[ModuleCompositionResolver]
    PLAN[ModuleCompositionPlan]
    COMP[GameCompositionBuilder]
    RUNTIME[GameRuntimeBuilder]
    LIFE[EngineOrchestrator Lifecycle]
    GAME --> RESOLVE --> PLAN --> COMP --> RUNTIME --> LIFE
```

Aktuelle Capability-Abhängigkeiten:

```text
Input    -> Window
Cursor   -> Window, Input
Graphics -> Window
Assets   -> Texture
Mesh     -> Graphics
Texture  -> Graphics
Shader   -> Assets
Material -> Shader, Texture
Renderer -> Graphics, Mesh, Shader, Texture
```

Der Resolver dedupliziert gemeinsame Capabilities innerhalb einer Composition und erkennt Zyklen. Reflection wird nicht verwendet.

## 5. Modul-Lifecycle

`GameCompositionBuilder.Prepare()` führt aktuell aus:

```text
Ausgewählte Modulinstanzen registrieren
    -> Ausgewählte Backend-Services registrieren
    -> Build
    -> Config
    -> Wire
    -> Validate
```

`EngineOrchestrator` führt diese Phasen ausschließlich für Module aus, die im aufgelösten Plan registriert sind. `Activate` und `Runtime` werden nach der Runtime-Shell-Erzeugung und, falls erforderlich, nach Window-Readiness durch `GameRuntimeBuilder` ausgeführt.

| Phase | Aktueller Owner | Aktuelle Aufgabe |
| --- | --- | --- |
| Build | `EngineOrchestrator` ruft Modul auf | Manager, Facades und Domain-Objekte erzeugen |
| Config | `EngineOrchestrator` ruft Modul auf | modulspezifische Konfiguration; viele Module sind No-Op |
| Service Registration | `GameCompositionBuilder` | ausgewählte Backend-Service-Factories |
| Wire | `EngineOrchestrator` ruft Modul auf | Verdrahtung über Module-/Service-Context |
| Validate | `EngineOrchestrator` ruft Modul auf | Built-/Wired-Zustand prüfen |
| Native Resources Ready | Window-Callback oder Aktivierung | nur bei ausgewählten Window-/Graphics-Modulen relevant |
| Activate | `GameRuntimeBuilder` über Orchestrator | ausgewählte Module aktivieren |
| Runtime | `GameRuntimeBuilder` über `RuntimeRegistry` | Runtime-Systeme registrieren |
| Dispose | `EngineOrchestrator` rückwärts | modulbesessene Ressourcen freigeben |

## 6. Window-Lifecycle

`WindowInstance` besitzt ein konkretes Backend/Context/Facade-Verhältnis und stellt `WindowId` sowie den Window-Zustand bereit. `WindowRegistry` besitzt die Sammlung innerhalb einer Composition.

```text
WindowInstance erzeugt
    -> natives Backend konfiguriert
    -> natives Loaded
    -> Ready
    -> Active / Suspended
    -> Closing
    -> Closed
    -> Disposed
```

`Window.Loaded` ist ein lokales Readiness-Signal des Windows, kein globales Engine-Startsignal.

`Window.Close()` ruft nur die konkrete Window-Operation auf. Es ruft weder `TKingEngine.Shutdown()` noch direkt `GameInstance.Close()` auf.

Aktuelle Einschränkung: `EngineLoop.OnClose` disposed die Runtime-Lifecycle-Registrierungen. Die vollständige Trennung zwischen Window-Close und allen GameInstance-Effekten bleibt technische Schuld; ein explizites `GameInstance.Close()` führt zusätzlich den vollständigen Modul-Dispose aus.

## 7. Close und Shutdown

### `Window.Close()`

- schließt den konkreten Window-/Backend-Pfad,
- löst das Window-Close-Callback aus,
- disposed über `EngineLoop.OnClose` die Runtime-Systeme dieses Loops,
- disposed nicht automatisch die vollständige Modul-Composition,
- beeinflusst andere GameInstances nicht direkt.

### `GameInstance.Close()`

- Zustand wird `Closing`,
- eigener Loop/Window-Pfad wird geschlossen,
- `EngineOrchestrator.RunDisposePhase()` wird einmal ausgeführt,
- bei Erfolg wird der Zustand `Disposed`,
- bei Fehler wird der Zustand `Failed`.

### `TKingEngine.Shutdown()`

- Engine-Zustand wird `ShuttingDown`,
- alle GameInstances der Engine werden disposed,
- jede Instance führt ihren eigenen Close-/Dispose-Pfad aus,
- Engine-Zustand wird `Disposed`.

Der Engine-Shutdown ist idempotent. Eine geschlossene oder fehlgeschlagene Instance wird nicht erneut aktiviert.

## 8. Runtime-Registries und Loop

```text
GameInstance A
    -> EngineLoopRegistry A
    -> EngineLifecycle A

GameInstance B
    -> EngineLoopRegistry B
    -> EngineLifecycle B
```

`RuntimeRegistry` ist eine Forwarding-Facade zum konkreten `EngineLoopRegistry`. Es ist kein globaler Service Locator und vermischt keine Instance-Systeme.

Die aktuellen Lifecycle-Listen sind normale `List<T>`-Instanzen. Sie sind nicht für parallele Registrierung oder Dispatching geeignet.

## 9. Fehler- und Abbruchpfade

### Composition-/Build-/Wire-/Validate-Fehler

Resolver- und Modulphasenfehler brechen den Build-Aufruf ab. Eine vollständige transaktionale Composition-Rollback-Komponente existiert noch nicht. Bereits erzeugte Modulinstanzen vor einem Fehler sind daher ein bekannter technischer Schuldenpunkt.

### Aktivierungsfehler

`GameInstance.Run()` setzt die Instance auf `Failed`, wenn der delegierte Loop-/Runtime-Aufruf fehlschlägt. Ein vollständiger modulweiser Deactivate-/Rollback-Pfad ist nicht implementiert. Andere bereits erzeugte GameInstances werden dadurch nicht automatisch disposed.

### Cleanup-Fehler

Wenn `GameInstance.Close()` beim Cleanup fehlschlägt, bleibt die Instance `Failed`. Die Modul-Dispose-Phase des Orchestrators ist idempotent.

## 10. Ownership und Scope

| System | Aktueller Scope | Aktueller Owner |
| --- | --- | --- |
| Engine-Zustand/Registry | Engine | `TKingEngine` |
| Composition-Graph | GameInstance | `GameCompositionBuilder`/`EngineOrchestrator` |
| Runtime-Loop/Lifecycle | GameInstance | `GameRuntimeBuilder`/`EngineLoop` |
| Game/GameContext/Adapter | GameInstance | Runtime-Graph und Instance-Zuordnung |
| Window-Sammlung | GameInstance/Window | `WindowRegistry` |
| natives Window/Backend | Window | `WindowInstance`/Backend |
| Input/Cursor-State | aktuelle Composition/Window-Zuordnung | Input-/Cursor-Module |
| Camera/Time | GameInstance | jeweilige Module |
| Renderer-Queue | GameInstance/Render-Context | `RendererManager` |
| Graphics Backend/Device/Presenter | aktuelle Composition/Device und Window-Presentation | `GraphicsManager` |
| Asset-Pfadcache | Modulinstanz | `AssetLoader`; nicht global geteilt |
| Worker Runtime | Nicht implementiert | Zukunft: Engine oder GameInstance |

## 11. Threading-Status

TKE ist aktuell nicht multithreaded. Die folgenden Punkte sind Architekturregeln, keine aktiven Thread-Implementierungen:

- Window/native APIs: Main-/Platform-Thread-only
- Graphics Backend/Device/Presenter: Render-/Device-affin
- Renderer-Submission: Render-Context-affin
- Game/Camera/Time: GameInstance-Context-affin
- EventBus: nicht thread-safe
- Lifecycle und Registries: context-affin und nicht concurrent-safe
- Asset-Pfadcache: `ConcurrentDictionary`, aber `AssetLoader` insgesamt nicht automatisch thread-safe
- Worker-Jobs: nicht implementiert
- Runtime Commands: kein generisches Subsystem implementiert

Cross-Context-Daten sollen später über immutable Snapshots, Commands, Messages, Queues oder Results übertragen werden. Direkte Mutation fremder GameInstance-, Window- oder GPU-Objekte ist keine gültige zukünftige Grenze.

## 12. Architekturdiagramm

```mermaid
flowchart TD
    ENGINE[TKingEngine]
    ENGINE --> ER[Engine State + GameInstanceRegistry]
    ER --> A[GameInstance A]
    ER --> B[GameInstance B]
    A --> CA[Requirements -> Composition A]
    B --> CB[Requirements -> Composition B]
    CA --> MA[Module / Runtime A]
    CB --> MB[Module / Runtime B]
    MA --> WA[WindowRegistry A]
    MB --> WB[WindowRegistry B]
```

## 13. Aktuell / Vorbereitet / Zukunft

### Aktuell

- GameInstance-IDs und Registries pro Engine
- capability-basierter Composition-Plan
- selektiver Modul-Lifecycle
- Window-IDs und WindowRegistry
- explizite Engine-/GameInstance-Zustände
- rückwärts ausgeführter, idempotenter Modul-Dispose
- synchrone Loops pro Runtime

### Vorbereitet

- headless Composition ohne Window-Module
- getrennte GameInstance-Runtime-Registries
- neutrale Window-Resize-Daten
- immutable GameConfig/Requirements als Aufbauinput
- dokumentierte Thread-Affinitäten
- Trennung von Runtime Builder und Composition Builder

### Zukunft

- transaktionale Composition-Rückabwicklung
- eigener `NativeResourcesReady`-Zustand
- optionale capability-spezifische GameContext-Verträge
- gemeinsamer Scheduler oder eigene GameLoops
- Runtime Commands und Worker-Queues
- echte Game-/Render-/Worker-Threads
- vollständige Policy für Verlust des letzten Windows

## 14. Verbindliche Quelle

Der Code ist maßgeblich. Frühere Phasendokumente enthalten Planungskontext und können vorbereitete oder zukünftige Architektur beschreiben. Dieses Dokument beschreibt den aktuellen Lifecycle nach Phase 8.
