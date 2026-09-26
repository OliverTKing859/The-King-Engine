# TKingEngine Threading Ownership & Responsibility Analysis - Phase 10A

**Status:** Analyse abgeschlossen; keine Codeänderung in Phase 10A  
**Stand:** 2026-09-26  
**Grundlage:** Phase 1, Phase 3, Phase 3.5, Phase 9, Phase 10, aktueller Repository-Code und vorhandene Tests.

## 1. Executive Summary

TKE unterscheidet derzeit nicht überall explizit genug zwischen:

```text
THREAD OWNERSHIP
Wer darf die Operation auf welchem physischen/logischen Thread ausführen?

RESPONSIBILITY OWNERSHIP
Welche Schicht bzw. welches Modul definiert und koordiniert die fachliche Operation?
```

Die tatsächliche Verteilung ist grundsätzlich tragfähig, aber über mehrere Ebenen verteilt:

- `EngineThreadingContext` definiert Rollen, Affinitätsprüfungen und Root-Cancellation, besitzt aber keine Domäne und erzeugt keine Threads.
- `GameThreadRuntime`, `RenderThreadRuntime` und `WorkerPool` besitzen die Ausführungskontexte und deren technischen Lebenszyklus, aber nicht die fachlichen Domänen der Module.
- `EngineLoop` orchestriert Platform-Callbacks und Übergabepunkte; er sollte keine Window-, Input- oder Graphics-Domäne besitzen.
- Root-Module besitzen die Domänenzusammensetzung und registrieren Runtime-Arbeit.
- Module-Manager besitzen den jeweiligen Domänenzustand und definieren konkrete Role-Checks.
- Backends übersetzen neutrale TKE-Verträge in externe APIs.
- Infrastructure kapselt native Ressourcen und native API-Anforderungen.
- API-Verträge dürfen keine konkreten Thread- oder Backend-Implementierungen besitzen.

Die wichtigste Architekturentscheidung dieser Analyse lautet:

> **Die Core-Runtime besitzt Ausführung, Scheduling, Role-Affinität und Runtime-Lifetime. Das jeweilige Modul besitzt die Domäne, den Domänenzustand und die fachliche Entscheidung, welche Arbeit an welche Runtime-Boundary übergeben wird. Backend und Infrastructure besitzen nur die technische Übersetzung und native Ressourcenanforderung.**

Das Repository verletzt diese Regel nicht überall, aber an mehreren Stellen ist der Owner nur implizit:

1. Window-Domain und native Window-Owner sind korrekt getrennt, jedoch über `WindowModule`, `WindowPlatformCommandQueue`, `WindowInstance`, Backend und Device verteilt.
2. Renderer-Submission wird auf Game erzeugt, Renderer-/Graphics-Zustand liegt auf Render; die Runtime transportiert die Daten, entscheidet aber teilweise auch über Dispatch und Resource-Disposal.
3. Configuration erkennt Änderungen extern, lädt sie über Worker und wendet sie auf Game an; `ResourceChangeStabilizer` läuft jedoch außerhalb des TKE-owned Worker-Lifecycles.
4. `GameThreadRuntime` transportiert Input, Window-Configuration und Frames, obwohl die fachlichen Verantwortungen bei Input, Window, Configuration und EngineLifecycle liegen.
5. `WorkerWorkStatus.Dropped` ist im Vertrag vorhanden, wird aber vom aktuellen `WorkerPool` nicht erzeugt. Es ist nicht geklärt, ob es einen Jobzustand oder Queue-/Deliveryzustand ausdrückt.

## 2. Analysis Scope

Untersucht wurden:

- `EngineThreadingContext`, `ThreadRole`, `ThreadingLifecycleState` und Affinity-Exceptions.
- `GameThreadRuntime`, `RenderThreadRuntime`, `WorkerPool`, `WorkerJob`, `WorkerResult`, `WorkerWorkStatus`.
- `EngineLoop`, `EngineLifecycle`, `EngineBootstrap` und Root-Lifecycle.
- Window-, Input-, Cursor-, Graphics-, Renderer-, Configuration-, Assets-, Mesh-, Texture-, Material-, Shader-, Camera- und Time-Module.
- Silk.NET Window/Input/Cursor sowie Vulkan-/Graphics-Backendgrenzen.
- `EventBus`, Channels, `BoundedMessageQueue`, Window-Command-Queue und Render-Submission-Queue.
- `FileSystemWatcher`, `ResourceChangeStabilizer`, `Task.Delay` und Config-Hot-Reload.
- Vorhandene Threading-, Window- und Worker-Tests.

Diese Phase verändert keinen Code. Die Korrekturen aus Phase 10 sind Bestandteil der Implementierungsbasis, werden hier aber nur hinsichtlich ihrer Verantwortungszuordnung bewertet.

## 3. Evidence Model

### 3.1 Architektur-Evidenz

Die verbindlichen Architekturregeln stammen aus Phase 1 und Phase 3.5:

- Game ist Owner von Simulation und mutablem Game-State.
- Render ist Owner von Renderer, Graphics, Swapchain, Command Recording und GPU-Ressourcen.
- Platform ist Owner von Window und nativen Platform-Operationen.
- Worker bearbeiten isolierte CPU-/I/O-Arbeit und liefern Ergebnisse an einen Owner.
- EventBus ist kein impliziter Thread-Dispatcher.
- Kommunikation erfolgt über explizite gerichtete Übergaben.

### 3.2 Implementierungs-Evidenz

Physische Threads werden in `GameThreadRuntime.Start`, `RenderThreadRuntime.Start` und `WorkerPool.Start` erzeugt. `EngineThreadingContext.Start` erzeugt keinen Thread. Platform ist der Thread, der `EngineLoop.Run` und `Window.Run` aufruft.

### 3.3 Runtime-Evidenz

Phase 10 zeigte im tatsächlichen CyA-Lauf:

```text
TKingEngine is fully Complete.
First platform render callback observed.
First RenderManager frame observed.
```

Die Runtime-Tests bestätigen physische Game-/Render-/Worker-Threads. Produktive Thread IDs, Parallel Stacks und native Call Stacks liegen nicht dauerhaft im Repository vor. Runtime-Aussagen ohne diese Logs werden deshalb als statisch abgeleitet gekennzeichnet.

## 4. Responsibility Vocabulary

| Kürzel | Bedeutung |
|---|---|
| O | Domain Owner: besitzt die fachliche Wahrheit und den mutablen State |
| E | Executor: führt eine Operation auf einem Thread aus |
| A | Adapter: übersetzt zwischen Schichten oder APIs |
| R | Reader: liest einen fremden, veröffentlichten Snapshot/Wert |
| W | Writer: schreibt auf den eigenen State oder eine definierte Boundary |
| X | Forbidden: darf diese Verantwortung nicht übernehmen |
| ? | Im aktuellen Code nicht eindeutig oder nicht vollständig belegt |

Owner und Executor sind nicht synonym. Beispiel: `WindowModule` ist Domain Owner der Window-Domain, `Platform Thread` ist Executor nativer Window-Operationen, `SilkNetWindowDevice` ist technischer Owner des nativen Device-Handles.

## 5. Thread Creation and Identity Decisions

| Entscheidung | Implementiert in | Architektur-Ebene | Verantwortung |
|---|---|---|---|
| Game OS-Thread erzeugen | `GameThreadRuntime.Start` | Core Runtime | Runtime-Lifetime und Execution Context |
| Render OS-Thread erzeugen | `RenderThreadRuntime.Start` | Core Runtime | Runtime-Lifetime und Execution Context |
| Worker OS-Threads erzeugen | `WorkerPool.Start` | Core Runtime | Pool-Lifetime und Execution Context |
| Platform-Thread wählen | Host ruft `EngineLoop.Run` auf | Composition/Host | Platform ist der Window-Owner-Aufrufer |
| Thread-Namen setzen | Runtime-Klassen und `EngineLoop` | Core Runtime | Diagnose, nicht Ownership |
| Logische Rolle betreten | `EngineThreadingContext.EnterRole` | Core Runtime | Role-Scope und Affinitätsmetadaten |
| Rolle erzwingen | `RequireRole`/`RequireRoleOwnerThread` | Core Runtime | Runtime-Guard |
| Native Window-Owner erzwingen | `SilkNetWindowDevice.RequireOwnerThread` | Infrastructure | technische Silk.NET-Anforderung |
| Thread-ID lesen | Runtime/Tests/Diagnostics | Core/Test | Evidenz, keine Ownership-Entscheidung |
| Runtime-Cancellation | `EngineThreadingContext` | Core Runtime | globales Stop-Signal |

`Thread.CurrentThread` im Device ist eine technische native API-Anforderung. Es definiert nicht alleine die gesamte TKE-Architektur; die TKE-Architektur definiert, dass dieser native Owner im Platform-Kontext liegt.

## 6. Main Role Model

### 6.1 Platform

#### Architecture

Platform empfängt native Window-Callbacks, pollt native Input-Geräte, verarbeitet Platform Commands und hält native Window-/Handle-/Presentation-Operationen auf einem Owner-Thread.

#### Implementation

Der Host-/Aufruferthread ruft `EngineLoop.Run` und `Window.Run` auf. `EngineLoop` verwendet `EnterRole(Platform)`. `SilkNetWindowDevice` speichert den Creating-/Owner-Thread und prüft ihn bei nativen Operationen. Platform erzeugt keine TKE-Game-/Render-Daten direkt, sondern postet immutable Nachrichten.

#### Runtime

Im tatsächlichen Lauf sind Window Load, Update, Render callback, Resize, Close und Platform Command Pump auf dem Window-Owner sichtbar. Game und Render laufen zusätzlich auf ihren eigenen OS-Threads.

#### Responsibility

- Domain Owner: `WindowModule`/Window-Domain.
- Execution Owner: Platform Thread.
- Technical native resource owner: `SilkNetWindowDevice` und Silk.NET backend.
- Orchestrator: `EngineLoop` und `WindowModule`.

### 6.2 Game

#### Architecture

Game besitzt Simulation, mutable Game-State, Input-State nach Übergabe, Time-State, Game-Lifecycle, Config-Anwendung und Frame-Preparation.

#### Implementation

`GameThreadRuntime` erzeugt einen OS-Thread, initialisiert das Game, verarbeitet Input-/Config-/Frame-Nachrichten und ruft `EngineLifecycle` Game-Phasen auf. Module wie Input, Time, Camera, Material, Mesh, Texture und Renderer-Enqueue sichern Game-Operationen teilweise mit `RequireRole(Game)`.

#### Runtime

`CyAGame.Initialize` und `CyAGame.Update` laufen auf `TKE Game Thread`. `RendererFacade.Submit` wird auf Game aufgerufen und erzeugt immutable Render submission data.

#### Responsibility

- Domain Owner: Game-/Simulation- und Game-Module.
- Execution Owner: Game Thread.
- Boundary Owner: GameThreadRuntime für Game-Eingang; jeweiliges Modul für semantische Interpretation.
- Forbidden: native Window-Calls, Vulkan/GPU Calls, direkte Render-State-Mutation.

### 6.3 Render

#### Architecture

Render besitzt Renderer State, Graphics Device, Surface, Swapchain, Command Recording, Submit, Present und GPU Resource Lifetime.

#### Implementation

`RenderThreadRuntime` erzeugt den OS-Thread, wartet auf Platform-Start, ruft `InitializeRenderAll`, dispatcht Frame-/Presentation-Messages und führt `EngineLifecycle.Render` aus. `GraphicsManager` und RendererManager erzwingen Render-Rolle. Vulkan führt Acquire/Record/Submit/Present aus.

#### Runtime

Der Platform Render callback postet Snapshots. Der Render Thread verarbeitet sie. Phase-10-Diagnostik bestätigte sowohl Platform Render callback als auch `RendererManager.Render`.

#### Responsibility

- Domain Owner: GraphicsModule, RendererModule und ihre Manager.
- Execution Owner: Render Thread.
- Backend Owner: Vulkan backend/context/renderer für native Vulkan resources.
- Forbidden: native Window state mutation, Game simulation, Input state mutation.

### 6.4 Worker

#### Architecture

Worker führen unabhängige CPU-/I/O-Arbeit aus. Sie besitzen keine fremde mutable Domain. Ergebnisse werden als immutable `WorkerResult` an den Owner übergeben.

#### Implementation

`WorkerPool` erzeugt dedicated Worker threads. Game submitten Jobs. Worker lesen `BoundedMessageQueue<WorkItem>`, führen Delegate aus und schreiben Results. `ConcurrentDictionary` verwaltet Job-Lifetime.

#### Runtime

Config-Hot-Reload nutzt Worker für TOML-Laden/Mergen. Worker Results werden von Game gepollt und dort angewendet. Andere vollständige Asset-/Mesh-/Texture-Worker-Pipelines sind nicht aktiv belegt.

#### Responsibility

- Domain Owner: weiterhin das anfordernde Modul bzw. Game.
- Execution Owner: WorkerPool.
- Result Owner: der im Queue-Vertrag deklarierte Consumer, aktuell Game.
- Forbidden: GPU API, native Window, direkte Game-/Render-State-Mutation.

## 7. External Execution Contexts

### 7.1 .NET ThreadPool

TKE verwendet keine explizite `Task.Run`, `Task.Factory.StartNew`, `Parallel`- oder `ThreadPool`-API für Engine-Arbeit. Frameworks können dennoch CLR ThreadPool- oder IO-Threads erzeugen. Diese Threads haben keine TKE-Role und keinen TKE-Owned Lifecycle.

**Ownership:** CLR/Framework.  
**TKE responsibility:** externe Completion nicht als Engine-Owner behandeln; Daten nur über eine TKE Boundary übernehmen.

### 7.2 FileSystemWatcher

`ResourceWatcher` empfängt Created/Changed/Deleted/Renamed-Callbacks aus einem framework-controlled Kontext. Der Callback besitzt weder Platform-, Game-, Render- noch Worker-Role. Er beobachtet lediglich externe Ressourcen und ruft den Stabilizer auf.

### 7.3 Task-based asynchronous work

`ResourceChangeStabilizer` startet `_ = StabilizeAsync(...)`. `Task.Delay(...).ConfigureAwait(false)` garantiert keinen Game- oder Platform-Thread. Die Fortsetzung stabilisiert externe Dateiereignisse, entscheidet aber nicht direkt über Game-State.

**Gap:** Diese Tasks sind nicht vollständig im TKE Thread-Lifecycle joinbar. Die Config-Service-Grenze verhindert im aktuellen Pfad die direkte Config-Mutation: Candidate-Erzeugung/Anwendung läuft über Channels und Worker/Game. Die Task-Quiescence bleibt eine offene Verantwortungsfrage.

### 7.4 Silk.NET/native callbacks

Silk.NET ruft Window Load/Update/Render/Resize/Focus/Closing auf dem nativen Window-Owner-Kontext auf. `SilkNetWindowDevice` validiert dies. Die Callback-Quelle gehört Infrastructure/Backend; die fachliche Auswertung gehört WindowModule/EngineLoop/jeweiliger Boundary.

## 8. Where Thread Responsibilities Are Defined

| Ort | Definiert | Definiert nicht |
|---|---|---|
| `ThreadRole` | Namen der logischen Rollen | Domänenverantwortung |
| `EngineThreadingContext` | Scope, Owner-Thread, Role-Check, Cancellation-State | Game-/Window-/Graphics-Domain |
| `GameThreadRuntime` | Game-Thread-Erzeugung, Message Dispatch, Game-Lifetime | fachliche Input-/Config-/Window-Policy |
| `RenderThreadRuntime` | Render-Thread-Erzeugung, Render-Dispatch, Render-Lifetime | konkrete Renderer-/Graphics-Policy |
| `WorkerPool` | Worker-Erzeugung, Work-/Result-Lifetime | Bedeutung des Job-Ergebnisses |
| `EngineLoop` | Platform Callback-Orchestration und Boundary-Aufrufe | Window-Domain und Vulkan-Domain |
| `EngineLifecycle` | Phasen-Dispatch und Registrierungsreihenfolge | Thread-Erzeugung |
| Root Module | Domain-Zusammensetzung und Runtime-Registrierung | OS-Scheduler |
| Module Manager | Domain State und fachliche Operationen | native API-Übersetzung |
| Backend | abstrakte API-Implementierung/Übersetzung | allgemeiner Engine-Threadplan |
| Infrastructure Device | native Ressourcen und technische Affinität | fachliche Domänenpolicy |
| API | öffentliche Verträge | konkrete Thread-/Backend-Implementierung |

Der Hauptbefund ist eine **verteilte, aber nicht überall explizit dokumentierte Entscheidungskette**. Die Implementierung hat die korrekten Role-Checks an vielen Managern, aber die verantwortliche Schicht ist nicht aus jedem Entry Point unmittelbar ersichtlich.

## 9. Module vs Runtime: General Decision

Die Verantwortung soll nicht pauschal nur im Modul oder nur in Core liegen.

```text
Core Thread Runtime owns:
    physical execution context
    thread creation/name
    role scope and affinity enforcement
    wake/wait mechanics
    cancellation and join
    generic message/worker transport

Module owns:
    domain state
    domain policy
    domain lifecycle registration
    semantic interpretation of messages
    construction of owner-bound payloads

Backend owns:
    implementation of a neutral module/graphics/input contract
    external API translation
    backend-local resource rules

Infrastructure owns:
    native resource handles
    external callback adapters
    technical native API affinity requirements

API owns:
    public capability contracts and neutral data contracts
    no concrete thread, queue, backend, or native policy
```

`GameThreadRuntime` darf also Game-Arbeit ausführen, aber nicht entscheiden, was Window-Configuration fachlich bedeutet. `WindowConfigurationService` darf den Desired State interpretieren, aber nicht `Thread.Start` oder native Silk.NET APIs ausführen.

## 10. GameThreadRuntime Responsibility Analysis

| Member | Tatsächliche Aufgabe | Richtiger Owner | Bewertung |
|---|---|---|---|
| `Configure` | fachliche Callbacks entgegennehmen | Runtime transportiert; Module/Game liefern Policy | Adapterpunkt, kein Domain Owner |
| `Start` | Game OS-Thread erzeugen und Initialisierung abwarten | Core Runtime | korrekt |
| `StartRuntime` | Platform gibt Startsignal und Initialextent | Core Runtime + Platform orchestration | korrekt, Extent ist Platform-Datenwert |
| `PostFrame` | Platform -> Game Frame-Nachricht | Core Runtime | korrekt |
| `PostInputEvent` | Platform -> Game immutable Input-Nachricht | Core Runtime transportiert; InputModule interpretiert | korrekt getrennt |
| `PostWindowConfiguration` | externe Config -> Game-Nachricht | Core Runtime transportiert; Window/Config interpretiert | korrekt als Boundary, fachlich indirekt |
| `WakeGameThread` | Wake-Signal | Core Runtime | korrekt |
| `WakeGameBoundary` | Wake-Signal, aktuell keine starke separate Semantik | Core Runtime | Responsibility unklar/dupliziert |
| `Run` | Role betreten, Game initialisieren, Boundary-Prozess, Message-Dispatch | Core Runtime Executor | darf keine fachliche Policy enthalten |
| `Dispatch(PlatformInput)` | Callback an InputModule | InputModule besitzt Interpretation | Runtime transportiert |
| `Dispatch(WindowConfiguration)` | Callback an WindowConfigurationService | Configuration/Window besitzen Policy | Runtime transportiert |
| `Dispatch(Frame)` | Time/Lifecycle/Frame-Processing auslösen | GameThreadRuntime orchestriert Game frame | im Core vertretbar |
| `ProcessFrame` | Time, Game lifecycle, FrameContext | Game/EngineLifecycle; Runtime sequenziert | geteilt, muss dokumentiert bleiben |
| `PublishInitialFrame` | initialen Snapshot erzeugen | Game/Frame ownership, Runtime führt aus | korrekt |

### Befund

`GameThreadRuntime` ist kein neuer Domain Owner für Input, Window oder Config. Es ist eine **typed execution boundary**. Der aktuelle Name und die Callback-Zahl können diesen Unterschied verschleiern, ändern aber nicht den tatsächlichen Owner.

## 11. RenderThreadRuntime Responsibility Analysis

| Member | Tatsächliche Aufgabe | Richtiger Owner | Bewertung |
|---|---|---|---|
| `Start` | Render OS-Thread erzeugen | Core Runtime | korrekt |
| `StartRuntime` | Platform gibt Render-Freigabe, wartet Init | Core Runtime/Platform orchestration | korrekt |
| `PostFrame` | Platform -> Render Snapshot | Core Boundary; Frame fachlich Game | indirekte Boundary |
| `PostPresentationChange` | Platform -> Render Presentation value | Core Boundary; Presentation Policy Module | korrekt transportiert |
| `StopAndJoin` | Render stoppen/joinen | Core Runtime | korrekt |
| `Run` | Role, Wait, Render lifecycle init, Message loop, Dispose callback | Core Runtime Executor | Dispose-Callback ist Root-/Module-responsibility input |
| `Dispatch(Frame)` | `EngineLifecycle.Render` aufrufen | EngineLifecycle/Renderer | Runtime dispatcht |
| `Dispatch(Presentation)` | Generation prüfen, Handler ausführen | Presentation/Graphics policy | Runtime enthält minimale Reihenfolge-/Stale-Policy |
| `BindPresentationHandler` | Module callback anbinden | Composition boundary | korrekt, aber Handler-Policy außerhalb |
| `disposeRenderResources` | callback für Renderer/Texture/Mesh/Graphics dispose | Root composition + modules | Runtime besitzt nicht die Ressourcen selbst |

### Befund

`RenderThreadRuntime` besitzt die Render-Ausführung, nicht die Renderer- oder Vulkan-Domain. Die Delegation `disposeRenderResources` ist technisch korrekt für Render-Affinität, aber die Root-Composition entscheidet, welche Module zusammen disposed werden. Das muss als **Render execution ownership plus module resource ownership** dokumentiert bleiben.

## 12. WorkerPool Responsibility Analysis

### 12.1 Work ownership

```text
Game
  -> WorkerPool.Submit(delegate, generation, cancellation)
  -> WorkItem owns request until execution
Worker
  -> executes delegate with WorkerJob.Token
Worker
  -> creates immutable WorkerResult
Game
  -> TryReadResult and applies domain result
```

`WorkerJob` besitzt Job-ID, Generation und Cancellation-Source. `WorkerPool` besitzt das technische Jobbookkeeping. Das fachliche Ergebnis gehört nicht dem Worker, sondern dem Consumer/Owner nach erfolgreicher Übergabe.

### 12.2 Cancellation

- Root Cancellation wird mit Request Cancellation verknüpft.
- `WorkerPool.StopAndJoin` cancelt aktive Jobs, signalisiert Wake und joint alle Worker.
- Der Worker erzeugt `Cancelled`, wenn das Token bereits gesetzt ist oder eine passende `OperationCanceledException` auftritt.
- Cancellation ist ein Job-/Execution-Zustand, kein direkter Domain-State.

### 12.3 Generation

`Generation` wird vom Submitter vergeben und im Result zurückgegeben. Die Generation ist ein fachlicher Stale-/Versionierungswert, den der Owner interpretiert. Der Worker erzeugt keine fachliche Generation.

### 12.4 `Dropped` status

`WorkerWorkStatus.Dropped` existiert im Enum, aber `WorkerPool.Execute` erzeugt nur `Cancelled`, `Completed` und `Failed`. Wenn die Result-Queue voll ist, wird das Result aktuell nicht als `Dropped` in die Queue geschrieben; das Result und der Job werden verworfen.

| Frage | Befund |
|---|---|
| Wo entsteht `Dropped` aktuell? | Nirgends im Produktionscode |
| Ist es ein Job-Zustand? | Nicht eindeutig; Job wurde ggf. ausgeführt, Result-Zustellung scheiterte |
| Ist es ein Queue-Zustand? | Semantisch eher ja: Result konnte nicht zugestellt werden |
| Wer müsste entscheiden? | WorkerPool als Delivery-Owner, mit fachlicher Policy des Auftraggebers |
| Wer interpretiert es? | Der Game-/Result-Owner, falls ein Result veröffentlicht wird |
| Ist es derzeit vertraglich klar? | Nein |

**Bewertung:** `Dropped` ist ein **Architecture/Contract Gap**, kein nachgewiesener Thread-Affinity-Fehler. Phase 10A repariert ihn nicht.

## 13. EventBus Responsibility Analysis

### Current implementation

`EventBus` verwendet synchrones `Publish`, kopiert die Handler-Liste und ruft Handler im aktuellen Publisherthread auf. Registry und Handler-Listen sind normale `Dictionary`-/`List`-Strukturen ohne interne Synchronisation.

### Role semantics

| Publisher | Tatsächlicher Dispatch-Thread | Consumer | Boundary |
|---|---|---|---|
| Platform resize | Platform | synchron registrierte Handler | keine Queue |
| Game gameplay event | Game | synchron registrierte Handler | keine Queue |
| Render event | nur falls Render publiziert | Render | keine Queue |
| Worker event | nicht als aktiver Standardpfad belegt | Worker/Publisher | keine automatische Queue |

### Normal Event Dispatch vs Thread-Aware Dispatch

```text
Normal Event Dispatch:
    Publish = synchron im aktuellen Owner-Kontext

Thread-Aware Dispatch:
    wäre eine explizite Owner Boundary/Queue
    und ist nicht Teil der aktuellen EventBus-Implementierung
```

Der EventBus ist nicht allgemein thread-safe und besitzt keine automatische Cross-Thread-Zustellung. Das ist aktuell kein automatisch zu reparierender Befund, weil Cross-Thread-Kommunikation bereits über spezialisierte Boundaries erfolgt. Ein EventBus-Lock würde Verantwortung nicht klären, sondern Shared Mutable State globalisieren.

## 14. Configuration and Hot Reload Responsibility

### Responsibility chain

```text
FileSystemWatcher
  -> observes external file change [framework callback]
ResourceChangeStabilizer
  -> debounce/retry/readability decision [external async task]
ConfigurationService
  -> queues reload request [Config boundary]
Game
  -> submits Worker load/merge request
Worker
  -> creates immutable ConfigurationReloadCandidate
Game
  -> publishes ConfigManager update and Applying callbacks
WindowConfigurationService
  -> interprets Window subset and posts Platform command
Platform
  -> applies native Window operation
```

### Responsibility classification

| Tätigkeit | Domain Owner | Executor | Current layer |
|---|---|---|---|
| Änderung entdecken | external filesystem | FileSystemWatcher callback | Core HotReload/Infrastructure boundary |
| Debounce/retry | HotReload utility | Task continuation | Core HotReload |
| Datei laden/mergen | ConfigurationService | TKE Worker | Root/Configuration + Core Worker |
| Config state mutieren | Config module | Game | Root/Modules + Game Runtime |
| Window config interpretieren | WindowConfigurationService | Game | Window Module |
| Native Window apply | Window domain/backend | Platform | Window Module + Infrastructure |
| Graphics config apply | Graphics domain | Render | Graphics Module |

### Befund

Die Daten- und Mutationsgrenze ist im aktuellen Config-Pfad überwiegend korrekt. Die externe `Task.Delay`-Lifetime ist jedoch nicht TKE-owned und nicht vollständig joinbar. Das ist ein **lifecycle responsibility gap**, nicht der Beweis, dass Worker direkt fremden State mutieren.

## 15. Window Deep Analysis

### 15.1 Creation

```text
EngineBootstrap.Build
  -> ModuleRegistration / WindowModule.Wire
  -> WindowInstanceFactory
  -> SilkNetWindowBackend
  -> SilkNetWindowDevice constructor
  -> ownerThread = Thread.CurrentThread
  -> Silk.NET Window.Create
```

Der Device-Owner ist der Thread, der während Wire das Window erstellt. In der normalen Composition ist dies der spätere Host-/Platform-Aufruferthread.

### 15.2 Domain vs native ownership

| Verantwortung | Owner | Thread | Layer |
|---|---|---|---|
| Window Domain State | WindowModule/WindowInstance/WindowConfigurationService | Desired State auf Game/Composition; Runtime Snapshot | Module |
| Native Window handle | SilkNetWindowDevice | Platform owner | Infrastructure |
| Silk.NET API translation | SilkNetWindowBackend | Platform/creation context | Infrastructure Backend |
| Window mode policy | WindowConfigurationService/WindowTransition | Game entscheidet, Platform führt aus | Module |
| Native fullscreen | SilkNetWindowDevice/WindowPlatform | Platform | Infrastructure/Platform boundary |
| Native resize detection | Silk.NET callback/device | Platform | Infrastructure |
| Resize-to-render transfer | EngineLoop/RenderThreadRuntime | Platform produziert, Render konsumiert | Core boundary |
| Title desired state | WindowConfigurationService | Game/Config owner | Module |
| Title native apply | Device command handler | Platform | Infrastructure |
| Close request decision | Game/host/Window domain | caller/Platform command | Module/Root |
| Close native operation | Device | Platform | Infrastructure |
| Window dispose | WindowModule/WindowInstance | Platform after joins | Module + Infrastructure |

### 15.3 Is Infrastructure defining too much?

`SilkNetWindowDevice.RequireOwnerThread` is justified as a native API safety guard. It does not define Game-vs-Render-vs-Worker policy. The TKE Role is supplied by callers and command boundaries. Infrastructure is therefore defining **technical native affinity**, not the entire TKE architecture.

### 15.4 Window responsibility violations

- No confirmed wrong-thread native Window call in the active path.
- Window configuration desired state and native application are separated.
- `WindowModule.Dispose` currently enters `Platform` around manager disposal; this is correct for native Window ownership but the module owns the disposal policy.
- `WindowInstance` directly couples domain snapshot publication to native callbacks; this is a valid adapter coupling, not a second Thread Runtime.
- Window Domain ownership is distributed across `WindowModule`, `WindowInstance`, `WindowConfigurationService`, `WindowTransition` and Device. This is a **documentation/Responsibility clarity gap**, not necessarily a runtime violation.

## 16. Infrastructure, Backend and Module Separation

### Window

- API: `IWindow`/configuration contracts.
- Module: Window state, transitions, desired state, platform command boundary.
- Backend: resolves concrete Window implementation.
- Infrastructure: Silk.NET window and native handle.
- Thread runtime: Platform execution and callback loop.

### Input

- API: input facade/state contracts.
- Module: InputState, analyzer, registry, action maps, device manager policy.
- Backend: `IInputBackend` resolution and Silk.NET conversion.
- Infrastructure: native input context/device callbacks.
- Thread runtime: Platform capture and Game processing transport.

### Graphics

- API/Graphics contracts: neutral device, presenter, command, submission contracts.
- Module: `GraphicsManager` lifecycle adapter and graphics domain ownership.
- Backend: `VulkanBackend` implementation.
- Infrastructure/Graphics API: Vulkan context/device/surface/swapchain/presenter.
- Thread runtime: Render execution, initialization, message dispatch, join.

### Renderer

- API: renderer facade and submission contract.
- Module: `RendererManager`, render submission capture, RenderQueue, render lifecycle.
- Backend: none for domain renderer; Graphics backend consumes commands.
- Infrastructure: no native Window ownership.
- Thread runtime: invokes render manager on Render.

### Configuration

- API: `IConfig`, `IGameConfiguration`.
- Module: ConfigState, ConfigManager, configuration policy/application.
- Root service: file loading, watcher/stabilizer coordination and Worker binding.
- Backend/infrastructure: file/TOML readers/writers.
- Thread runtime: Game applies; Worker parses/merges; external callback detects.

### Assets

- API: Asset facade/contracts.
- Module: path registry, AssetManager, loader policy.
- Infrastructure: synchronous file/image backend.
- Thread runtime: no complete Asset Worker pipeline currently active.

### Mesh, Texture, Material, Shader

- Domain Managers own logical resources and Game-side creation/capture policy.
- Mesh/Texture managers also expose Render-affine binding/resource methods.
- Graphics/GPU creation is Render-affine through registration and Role checks.
- Shader/Texture CPU file loading remains synchronous and may execute on the caller, especially Game initialization.
- This split is functional but requires explicit documentation of CPU-data vs GPU-resource ownership.

### Camera

- Module manager owns camera/game view state.
- Game Role is enforced.
- Renderer reads transferred frame/view data, not camera state directly in the intended path.

### Time

- Time module owns TimeState.
- Game Role is enforced for state reads/writes and frame advancement.
- `GameThreadRuntime.ProcessFrame` invokes the time updater; Runtime executes, Time module owns semantics.

## 17. Ownership Matrix

Legend: `O` Domain Owner, `E` Executor, `A` Adapter, `R` Reader, `W` Writer, `X` Forbidden, `?` unknown/incomplete.

| Responsibility | Platform | Game | Render | Worker | Module | Backend | Infrastructure |
|---|---|---|---|---|---|---|---|
| Native Window | E | X | X | X | O/A | A | O/W |
| Window State | E/R native | O desired state | R presentation value | X | O | A | W native snapshot |
| Window Configuration | E command apply | O/decision | X | candidate data only | O | X | A native |
| Input Capture | E/W | R events | X | X | O interpretation | A | O native input |
| Input Processing | X | O/E | X | X | O | A | native source only |
| Game Simulation | X | O/E/W | X | X | O | X | X |
| Frame Construction | X | O/E/W | R | X | O semantics | X | X |
| Render Submission | R callback path | O/E/W request | O/E consume | X | O Renderer | X | X |
| GPU Commands | X | X | E/W | X | O Graphics/Renderer | A/O backend | native resource implementation |
| Presentation | detects resize | requests mode | O/E swapchain/present | X | O Window/Graphics split | A | native API |
| Asset Loading | X | current caller | R upload data | E CPU work | O Asset domain | A parser/loader | O file/image API |
| CPU Worker Jobs | X | O request | O request when defined | E | O requesting module | X | external APIs only |
| Worker Results | X | O/E apply | O/E apply when defined | W result | O result semantics | X | X |
| Configuration Detection | X | R requests | X | X | O Config/HotReload | X | A FileSystem |
| Configuration Application | Platform subset | O/E Game subset | O/E Graphics subset | X | O policy | A | W native only |
| Shutdown | E/orchestrator | stop execution | release Render resources | cancel/stop | O module disposal | A dispose | O native release |

### Matrix interpretation

The same row may have multiple owners because responsibility is split by domain and execution. For example, Window Configuration is owned semantically by Window/Config Module, decided on Game for runtime changes, and applied on Platform by Infrastructure.

## 18. Thread Responsibility Matrix

| Thread Role | Must Own | May Read | May Write | Must Never Own |
|---|---|---|---|---|
| Platform | native Window callback execution, native Window commands, input capture, resize/close detection | Window snapshots, Game-published frame snapshots, immutable commands | native Window state, Platform command effects, external event publication in Platform context | Game simulation, Game InputState mutation, Render-owned Graphics state, Worker job results directly |
| Game | Game State, simulation, TimeState, InputState after event application, Config game application, FrameContext construction | immutable Platform input/config values, WorkerResults, Window snapshots, Render-independent resources | Game State, InputState, ConfigManager, immutable Render submissions, Worker requests | native Window APIs, Vulkan/GPU APIs, RenderQueue mutation, direct Worker-owned state |
| Render | Renderer state, RenderQueue, GraphicsManager/backend, swapchain/presenter/GPU resources, Render lifecycle | immutable FrameContextSnapshot, PresentationChange, RenderSubmission, CPU prepared data | Render state, Graphics state, GPU command/resource state | Game State, InputState, native Window mode/title, direct Config Manager mutation |
| Worker | only current WorkItem execution context and local computation | immutable job input, cancellation token | local result and WorkerResult publication | Game/Render/Window mutable state, native Vulkan, native Window, arbitrary EventBus cross-thread publication |

## 19. Module Responsibility Matrix

| Module | Domain Owner | Thread Owner | Backend Owner | Infrastructure |
|---|---|---|---|---|
| Window | WindowModule, WindowInstance, ConfigurationService | Platform for native apply; Game for desired runtime decision | WindowBackend/Resolver | SilkNetWindowDevice/native handle |
| Input | InputManager, InputState, Analyzer, Registry | Platform capture; Game process | InputBackend/Resolver | Silk.NET input context/devices |
| Graphics | GraphicsManager and GraphicsModule | Render | VulkanBackend | VulkanContext/device/surface/swapchain |
| Renderer | RendererManager/Facade/RenderQueue | Game creates submissions; Render consumes/renders | Graphics contract, no separate native renderer backend | none for Window/native access |
| Configuration | ConfigModule/ConfigManager/ConfigurationService | Game applies; Worker loads; external callback detects | TOML loader/writer | FileSystemWatcher/file I/O |
| Assets | AssetsModule/AssetManager/AssetLoader | current caller; Worker not fully active | image/file backend | file system/image library |
| Mesh | MeshManager | Game logical creation; Render binding/GPU use | Graphics binding factory | GPU buffer implementation through Graphics |
| Texture | TextureManager | Game logical creation; Render resource/binding | Graphics resource factory | image/GPU resource implementation |
| Material | MaterialManager | Game | shader/texture contracts | none direct |
| Shader | ShaderManager/ShaderLoader | Game/current synchronous load; Render pipeline use | shader binary/backend pipeline | file/compiler/native shader APIs |
| Camera | CameraManager | Game | none | none |
| Time | TimeManager/TimeState | Game | none | clock implementation |

## 20. GameThreadRuntime Foreign Responsibility Review

### PlatformInput

`GameThreadRuntime` owns only delivery and dispatch. `InputManager.ApplyPlatformInputEvent` owns event interpretation and state mutation. This is correctly split.

### WindowConfiguration

`GameThreadRuntime` transports an immutable `WindowSettingsChange`. `WindowConfigurationService` owns semantic application and uses `WindowPlatformCommandQueue`. This is correctly split after Phase 10 Title wiring.

### Frame

Runtime receives timing/extent from Platform but `ProcessFrame` executes Time, EngineLifecycle Game phases and FrameContext preparation. This is a valid Core orchestration responsibility, provided it does not become a second Game domain manager.

### `processGameBoundary`

This callback is currently ConfigurationService's `ApplyPendingGameChanges`. The runtime schedules the callback, but Configuration owns interpretation and ConfigManager mutation. The generic callback shape hides that ownership and is a clarity gap, not proof of wrong execution.

### Overall finding

GameThreadRuntime does not currently own Window, Input or Config domains. It owns a transport/execution boundary. Its public/internal callback surface makes this less explicit and should be addressed only in Phase 10B if a concrete correction is selected.

## 21. RenderThreadRuntime Foreign Responsibility Review

`RenderThreadRuntime` invokes lifecycle initialization and rendering but does not construct Graphics objects or implement Vulkan. `disposeRenderResources` is provided by Root composition and calls Renderer, Texture, Mesh and Graphics managers.

The runtime owns:

- physical Render thread,
- Role scope,
- start barrier,
- generic Render message dispatch,
- stop/join,
- callback execution on Render.

The runtime does not own:

- swapchain policy,
- Vulkan resource construction,
- Renderer draw semantics,
- GPU command encoding,
- Window native state.

The presentation generation check is a small generic stale-message policy at the boundary. The meaning of the presentation change remains Graphics/Window module responsibility.

## 22. EngineLoop Responsibility Review

`EngineLoop` owns Platform callback orchestration:

- binds Window callbacks,
- pumps Platform commands,
- polls Platform input,
- posts Game frames/input,
- posts Render snapshots/presentation changes,
- invokes runtime shutdown.

It does not own:

- Window transition policy,
- Input state semantics,
- Game simulation,
- Graphics state,
- Vulkan operations.

`EngineLoop` is therefore a Composition/Core adapter between Window callbacks and Runtime boundaries. Its `OnResize` synchronous EventBus publication remains publisher-affine Platform behavior.

## 23. EngineLifecycle Responsibility Review

`EngineLifecycle` owns ordered registration lists and phase dispatch. It requires:

- Platform for `InitializeAll` and `DisposeAll`,
- Game for PreTick/Tick/FixedTick/PostTick/PrepareFrame,
- Render for `InitializeRenderAll` and `Render`.

It does not own physical threads. It is a dispatch registry whose executor is supplied by the relevant Runtime. Module Runtime registration decides which manager is placed in which phase.

## 24. Wrong / Missing / Duplicate Responsibility Findings

### 24.1 Responsibility clarity gaps

| Finding | Current Owner/Thread/Layer | Expected | Classification | Evidence |
|---|---|---|---|---|
| Game runtime callback semantics hidden behind generic Actions | GameThreadRuntime / Game / Core | named domain adapters remain module-owned | WRONG LAYER CLARITY | `Configure` callbacks |
| Render resource disposal aggregated in Root callback | Root callback executes Render | modules own resources, Render executes | DUPLICATE RESPONSIBILITY RISK | `ConfigureRenderThread` |
| Window state distributed over five types | WindowModule/Instance/Config/Transition/Device | explicit domain-vs-native split | MISSING DOCUMENTED OWNER | Window code path |
| Config Stabilizer task lifetime external | HotReload Task / no TKE role | tracked external boundary or explicit non-owned contract | MISSING LIFETIME OWNER | `_ = StabilizeAsync` |
| `Dropped` status has no producer semantics | WorkerPool / WorkerResult | define Queue delivery vs Job state | MISSING CONTRACT OWNER | enum vs Execute |
| Asset CPU/GPU ownership split incomplete | caller/Managers/Graphics | explicit CPU result -> Render upload owner | MISSING OWNER | synchronous loaders |

### 24.2 No confirmed wrong-thread findings

- Native Window operations are Platform-affine and guarded.
- Input State mutation is Game-affine and guarded.
- GraphicsManager operations are Render-affine and guarded.
- Renderer enqueue is Game-affine; Render consumes submissions.
- Time/Camera/Material logical state is Game-affine.
- Worker execution is Worker-affine and result delivery is Game-owned.

## 25. Responsibility Rules for Main Modules

### Window

```text
WindowModule owns Window domain policy and desired state.
Platform executes native Window operations.
SilkNet Device owns native Silk.NET resource access.
EngineLoop transports callbacks/commands.
```

### Input

```text
InputModule owns input state, mappings and interpretation.
Platform captures native events.
Game applies events and consumes input state.
Backend translates Silk.NET input.
```

### Graphics

```text
GraphicsModule/Manager owns graphics domain lifecycle.
Render executes GraphicsManager operations.
Vulkan backend owns Vulkan implementation.
Infrastructure owns Vulkan handles and native calls.
```

### Renderer

```text
RendererModule owns rendering domain and submission semantics.
Game creates immutable submission data.
Render consumes and executes Renderer.
Graphics owns GPU-facing execution.
```

### Configuration

```text
Configuration module owns Config state and application policy.
File watcher only detects.
Worker loads/merges immutable candidate.
Game commits game Config.
Window/Graphics owners apply their subsets through their boundaries.
```

### Assets, Mesh, Texture, Material, Shader

```text
Modules own logical resource state.
Workers may prepare CPU data only when explicitly requested.
Render owns GPU creation/use/disposal.
Backends translate resource contracts.
Infrastructure owns native resource handles.
```

### Camera and Time

```text
Modules own domain state.
Game owns all mutable runtime reads/writes.
Render receives prepared values/snapshots.
```

## 26. Architecture / Implementation / Runtime Matrix

| Role | Architecture | Implementation | Runtime |
|---|---|---|---|
| Platform | native Window/Input callback owner | Host caller + `ThreadRole.Platform` + Device owner | Silk.NET callbacks on Window owner |
| Game | Game/Simulation/Input/Time owner | dedicated `GameThreadRuntime` | `TKE Game Thread` executes Game callbacks |
| Render | Renderer/Graphics/GPU owner | dedicated `RenderThreadRuntime` + role-checked managers | `TKE Render Thread` executes render lifecycle |
| Worker | isolated CPU/I/O execution | `WorkerPool` dedicated threads | `TKE Worker NN` executes WorkItems |
| ThreadPool | external implementation detail | no explicit TKE usage; Task.Delay possible | CLR-controlled, no TKE role |
| FileWatcher | external detector | `ResourceWatcher` callback | framework callback context |
| EventBus | synchronous publisher context | unsynchronized Dictionary/List | publisher thread |

## 27. Communication and Boundary Ownership

| Boundary | Producer | Consumer | Domain Owner | Runtime/transport owner |
|---|---|---|---|---|
| Platform -> Game input | Platform/Input backend | Game/InputManager | InputModule | GameThreadRuntime Channel |
| Platform -> Game frame | EngineLoop/Platform | GameThreadRuntime | Game/Time | GameThreadRuntime Channel |
| Config -> Game | Config watcher/Worker result | Game Config service | Configuration module | channels + Game wake |
| Game -> Platform Window | Game/Window config | Platform Window queue | WindowModule | WindowPlatformCommandQueue |
| Platform -> Render presentation | Window callback | Render/Graphics | Window/Graphics | RenderThreadRuntime queue |
| Game -> Render submission | Renderer facade/Game | Renderer/Render | RendererModule | GameRenderSubmissionQueue |
| Game -> Worker | requesting module | WorkerPool | requesting module | WorkerPool work queue |
| Worker -> Game result | WorkerPool | Config/Game | requesting module | WorkerPool result queue |
| EventBus | current publisher | synchronous handlers | publisher/domain | no cross-thread transport |

## 28. Blocking and Synchronization Responsibility

Core Runtime owns generic waits:

- startup barriers,
- wake events,
- cancellation wakeup,
- joins during shutdown.

Domain modules own no global synchronization. Their state should remain owner-confined. Backend owns GPU waits/fences/semaphores as native API synchronization. Infrastructure owns native callback constraints. The current `ResourceChangeStabilizer` local lock protects only its pending map and does not establish domain ownership.

## 29. Shutdown Responsibility Matrix

| Shutdown action | Decides | Executes | Thread |
|---|---|---|---|
| stop accepting Window commands | Window/Root shutdown | WindowPlatformCommandQueue | Platform/Root |
| signal root cancellation | Engine Runtime | EngineThreadingContext | Platform or failing runtime |
| stop Game | EngineLoop/Root | GameThreadRuntime | Platform joins Game |
| stop Workers | EngineLoop/Root | WorkerPool | Platform joins Workers |
| stop Render | EngineLoop/Root | RenderThreadRuntime | Platform joins Render |
| release GPU resources | Graphics/Renderer modules | Render resource disposal callback | Render |
| dispose Config watcher | Configuration module | ConfigurationService | shutdown owner; external tasks remain concern |
| dispose native Window | Window module/device | WindowModule/Device | Platform |

The Runtime owns stop/join mechanics; modules own what their resource disposal means. A module must not create or dispose another module's thread lifetime merely because it consumes that module.

## 30. Final Architecture Rule

```text
Domain Responsibility
    -> owning Module / Manager
        -> requested Execution Role
            -> Core Thread Runtime boundary
                -> Backend / Infrastructure adapter
                    -> external/native execution
                        -> immutable result or owner-bound state update
```

Concretely:

```text
Thread Runtime owns:
    physical threads, role scopes, affinity guards, scheduling, wake/wait,
    cancellation, joins and generic transport execution.

Module owns:
    domain state, domain policy, lifecycle registration, interpretation of
    messages and creation of owner-bound payloads.

Backend owns:
    implementation of a neutral module contract and external API translation.

Infrastructure owns:
    native handles, callbacks, native resource lifetime and technical API affinity.

API owns:
    public contracts, capability data and neutral values; no concrete threading.
```

## 31. Final Architecture Decision Diagram

```text
                              TKingEngine Root / Composition
                                         |
                 +-----------------------+-----------------------+
                 |                       |                       |
          Platform execution       Game execution          Render execution
          [host Window owner]      [GameThreadRuntime]      [RenderThreadRuntime]
                 |                       |                       |
       WindowModule domain       Game/Config/Input/       RendererModule /
       WindowInstance policy     Time/Camera state        GraphicsModule domain
                 |                       |                       |
       WindowPlatformQueue       Game messages/results    Render messages/submissions
                 |                       |                       |
       SilkNet Window Device     GameLifecycleAdapter    GraphicsManager/Renderer
       native callbacks          simulation and frame    Vulkan backend
                 |                       |                       |
                 +-----------------------+-----------------------+
                                         |
                                  explicit immutable data
                                         |
                                   WorkerPool execution
                              CPU/I/O work -> owner result
```

This diagram describes responsibility and boundaries, not one physical thread hierarchy. Platform, Game, Render and Worker are separate execution contexts; modules remain domain owners and are not subthreads.

## 32. Phase-10A Decision List

### Valid responsibility placements

- `EngineThreadingContext`: Core execution/affinity, not domain.
- `GameThreadRuntime`: Game execution and generic Game boundary, not Input/Window/Config domain.
- `RenderThreadRuntime`: Render execution and generic Render boundary, not Vulkan/Renderer domain.
- `WorkerPool`: Work execution and delivery, not result semantics.
- `WindowModule`: Window domain policy; Platform executes native operations.
- `InputModule`: Input state/interpretation; Platform captures, Game applies.
- `GraphicsModule`: graphics lifecycle/domain; Render executes; Vulkan implements.
- `RendererModule`: render submission/render domain; Render executes.
- `ConfigModule`: configuration state/application; watcher detects, Worker prepares, Game commits.

### Responsibility gaps for Phase 10B

1. Make the distinction between runtime transport callback and module domain policy more explicit where needed.
2. Define `WorkerWorkStatus.Dropped` as either delivery state or job state.
3. Define an explicit lifetime owner for Stabilizer async tasks.
4. Define CPU Asset result ownership versus Render GPU upload ownership.
5. Document or narrow cross-thread EventBus use rather than adding global synchronization.
6. Verify native GPU waits and Render pacing independently of domain ownership.

## 33. Remaining Risks

- A generic callback in a Runtime can hide a module's semantic owner from code readers.
- Root-level aggregated Render disposal can be mistaken for Runtime ownership of module resources.
- Window desired state and native Window state have different owners and require continued boundary discipline.
- Framework callbacks and Tasks have no TKE Role and must not mutate TKE-owned state directly.
- Synchronous Asset/Shader/Texture loading may execute on Game even though future CPU preparation could belong to Worker.
- `Dropped` result semantics are not currently observable through a produced result.

## 34. Open Questions

- Should a future typed Runtime boundary replace generic callback names such as `processGameBoundary` while preserving the same architecture?
- Is Render submission dropping sufficient for all renderer commands, or are some commands persistent and non-droppable?
- Should Window configuration title/size/resizable changes have separate desired-state and completion acknowledgement contracts?
- Which external async callbacks are allowed to remain framework-owned, and who guarantees quiescence during Dispose?
- Which concrete Asset, Mesh, Texture and Shader operations are CPU-only, Render-only, or transferable immutable data?
- Does any external game code publish EventBus events from Worker or CLR ThreadPool contexts?

## 35. Phase-10B Requirements

Phase 10B may begin only after preserving the following order:

```text
1. Ownership
2. Layering
3. Thread boundaries
4. Module boundaries
5. Queues
6. Synchronization
7. Lifetime
8. Runtime verification
```

Phase 10B must not start by adding locks or moving arbitrary methods between threads. Each correction needs:

```text
Current domain owner
Current execution thread
Current layer
Expected domain owner
Expected execution thread
Expected layer
Boundary and transfer mechanism
Lifetime consequence
Verification evidence
```

## 36. Final Answer to the Architecture Question

Wenn eine neue TKE-Funktion implementiert wird, wird ihr Thread nicht aus dem Namen der Klasse oder aus dem verwendeten Backend abgeleitet. Die Entscheidung folgt dieser Kette:

```text
1. Welche Domain verändert oder besitzt den State?
2. Welches Modul besitzt diese Domain?
3. Ist die Operation native, Game-, Render- oder Worker-affin?
4. Welche Core-Runtime-Boundary führt diese Operation aus?
5. Welche immutable Nachricht, Command, Snapshot oder Result übergibt die Arbeit?
6. Wer besitzt den Result-State und dessen Lifetime?
```

Kurzregel:

> **Das Modul besitzt die Bedeutung. Die Thread-Runtime besitzt die Ausführung. Backend und Infrastructure besitzen die technische Übersetzung. Kein externer Callback darf ohne explizite Boundary zum Owner werden.**

Damit ist die Ownership-/Responsibility-Architektur für Phase 10B bestimmt, ohne in Phase 10A Code, Threads, Queues, Locks oder EventBus-Verhalten zu verändern.
