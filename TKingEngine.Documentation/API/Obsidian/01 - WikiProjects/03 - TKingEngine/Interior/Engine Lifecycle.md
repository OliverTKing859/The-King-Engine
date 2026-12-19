---
Datum: 30.08.2026
Aktualisiert: 19.12.2026 – API-Start-Fassade, ausgelagerte Composition-Komponenten, owner-seitige Backend-Registrierung
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
Tags:
  - Documentation
  - Engine
  - TKE
  - Lifecycle
Architektur: "5.0"
---

# 🔄 TKE Engine Lifecycle

## 🧭 Overview

Der **TKE Engine Lifecycle** beschreibt den vollständigen Lebenszyklus der `TKingEngine` – vom Start der Anwendung über die Komposition und Initialisierung aller Kernsysteme bis hin zum aktiven Engine-Loop und dem kontrollierten Shutdown.

Der Lifecycle verbindet dabei mehrere zentrale Bereiche der Engine:

* `EngineIgniter` als öffentlicher Engine-Einstieg
    
* `EngineCompositionBuilder` als Modul- und Runtime-Composition
    
* `EngineOrchestrator` als Modul-Lifecycle-Koordinator
    
* die Kernmodule `WindowModule`, `InputModule`, `CursorModule`, `GraphicsModule` und `RendererModule`
    
* `EngineLoop` und `EngineLifecycle` für den aktiven Runtime-Betrieb
    
* `IGame` als Client-Anwendung
    

Der gesamte Ablauf lässt sich in sechs große Abschnitte unterteilen:

1. 🚀 **Startup** – Einstieg der Anwendung und Aufbau der grundlegenden Engine-Infrastruktur
    
2. 🧩 **Composition** – Erstellung und Registrierung der Engine-Module
    
3. 🏗️ **Pre-Runtime Initialization** – Build, Config, Service Registration, Wire und Validate
    
4. 🪟 **Platform Initialization** – Aufbau des Engine-Loops und Warten auf das native Window-Loaded-Event
    
5. ⚡ **Runtime Activation** – Aktivierung der Hardware-Ressourcen und Registrierung der Runtime-Manager
    
6. 🏃 **Active Runtime & Shutdown** – Frame-Ausführung bis zum Schließen des Fensters und anschließender Ressourcenfreigabe
    

---

## 🔄 Complete Lifecycle

Der vollständige Engine-Lifecycle folgt diesem grundlegenden Ablauf:

```mermaid
flowchart TD
    A["1. Program Start"]
    B["2. EngineIgniter.Ignite(game, config?)"]
    C["3. EngineCompositionBuilder.Build(game, config)"]
    D["4. Register Modules"]
    E["5. Pre-Runtime Initialization"]
    F["6. Initialize EngineLoop"]
    G{"Window Loaded?"}
    H["7. Activate Modules"]
    I["8. Register Runtime Managers"]
    J["9. Load Client Game"]
    K["10. Active Engine Loop"]
    L{"Window Closing?"}
    M["11. Dispose Modules"]
    N["12. Dispose Registered Runtime Systems"]
    O["13. Engine Shutdown Complete"]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G -->|Yes| H
    H --> I
    I --> J
    J --> K
    K --> L
    L -->|Yes| M
    M --> N
    N --> O
```

Die entscheidende Grenze innerhalb dieses Ablaufs ist der Übergang zwischen **Pre-Runtime** und **Runtime**.

Bis einschließlich `Validate` arbeitet die Engine hauptsächlich mit CPU-seitiger Struktur und Konfiguration. Erst nachdem das native Fenster vom Betriebssystem erfolgreich geladen wurde, dürfen hardwareabhängige Systeme aktiviert werden.

---

# 🚀 1. Engine Startup

Der öffentliche Einstiegspunkt der Engine ist die API-Start-Fassade:

```csharp
EngineStartup.Start(IGame game, GameConfig? config = null)   // TKE.API
```

Diese Methode wird von der Spiel-Anwendung aufgerufen und übernimmt anschließend die
Kontrolle über den Engine-Start. Die Fassade referenziert `TKE.Root` nicht
compile-seitig; sie löst den öffentlichen Startvertrag `IEngineStartup` zur Laufzeit
aus der deployten Engine-Runtime-Assembly auf. Root bleibt interne Engine-Schicht.

### 🔗 Startup Chain

```text
Application Main Entry
        ↓
EngineStartup.Start(game, gameConfig)            (TKE.API — öffentliche Fassade)
        ↓
EngineIgniter.Start(game, gameConfig)            (TKE.Root — interne IEngineStartup-Implementierung)
        ↓
EngineComposition.Compose(game, gameConfig)      (TKE.Composition)
        ↓
EngineCompositionBuilder.Build(game, gameConfig)
        ├── ConsoleLoggerFactory.Create()        (Logger-Erzeugung, Infrastructure)
        ├── ConfigurationBootstrap.Resolve()     (Roots, Boot-Merge, Provider-Auswahl)
        ├── LoggerBootVisibility.Apply()         (EngineLoggerVisible.toml)
        ├── EngineRuntimeCreation.Create()       (Core-Factory: Threading, Worker, Orchestrator, Loop-Grundlagen)
        ├── ModuleRegistration.Register()        (Modul-Entries + Dependency-Plan + owner-seitige Backend-Registrierung)
        ├── ServiceRegistration.Register()       (Runtime-Services)
        ├── Build → Configure → Wire → Validate  (Core-Orchestrator)
        └── EngineRuntimeWiring.Wire()           (Context, Loop, Game-Adapter, Bindings)
        ↓
run delegate
        ↓
EngineLoop.Run()
```

Dabei werden zunächst die grundlegenden Voraussetzungen der Engine erzeugt:

* `ILogger` (Sichtbarkeit aus `EngineLoggerVisible.toml`)
* `EngineConfig`
* `EngineCompositionBuilder`

Erst danach beginnt die eigentliche Composition der Engine.

### 🎯 Verantwortlichkeit

`EngineIgniter` ist die interne Root-Implementierung und implementiert `IEngineStartup`.
Der Client kennt sie nicht direkt; er nutzt die API-Fassade `EngineStartup`.

Der Client muss nicht wissen, wie Module, Contexts, Services, Lifecycle-Phasen oder Runtime-Registrierungen intern zusammengesetzt werden.

---

# 🧩 2. Engine Composition

Die eigentliche Zusammensetzung der Engine findet innerhalb von:

```text
EngineCompositionBuilder.Build(game, gameConfig)
```

statt.

`EngineCompositionBuilder` koordiniert nur die Sequenz. Sie erzeugt den Logger über
`ConsoleLoggerFactory` und wendet die Boot-Sichtbarkeit (`EngineLoggerVisible.toml`)
an, löst über `ConfigurationBootstrap` die Konfigurationswurzeln und neutralen
Provider-Werte auf, erzeugt die Core-Runtime über die Factory
(`IEngineRuntimeFactory`), instanziiert Module über ihre public Creation-Entries und
registriert sie. Backend-Services werden nicht mehr zentral instanziiert: Jedes Modul
registriert seine eigenen Backend-Services owner-seitig über `IBackendServiceRegistrar`.
Anschließend führt der Core-Orchestrator die vorbereitenden Phasen aus und
`EngineRuntimeWiring` richtet Context, Loop und Game-Adapter ein;
`EngineRuntimeLifecycleBindings` bindet Loaded-, Shutdown- und Disposal-Callbacks,
`CompositionCleanup` Rollingt bei Fehlern kontrolliert zurück.

## 🏛️ Composition Root

Der grundlegende Aufbau sieht vereinfacht so aus:

```mermaid
flowchart TD
    Root["EngineIgniter"]
    EB["EngineCompositionBuilder"]
    Reg["ModuleRegistration"]
    Dep["ModuleDependencyPlanner"]
    Orch["Core.EngineOrchestrator"]
    SC["Core.Services.IServiceContext"]
    SR["Core.ServiceRegistry"]

    Root --> EB
    EB --> Reg
    Reg --> Dep
    Dep --> Orch
    Orch --> SC
    Orch --> SR

    subgraph Modules["Registered Modules"]
        Cfg["Configuration"]
        Time["Time"]
        W["Window"]
        I["Input"]
        Cur["Cursor"]
        Assets["Assets"]
        Shader["Shader"]
        Graphics["Graphics"]
        Mesh["Mesh"]
        Texture["Texture"]
        Material["Material"]
        Camera["Camera"]
        UI["UI"]
        Renderer["Renderer"]
    end

    Dep --> Cfg
    Dep --> Time
    Dep --> W
    Dep --> I
    Dep --> Cur
    Dep --> Assets
    Dep --> Shader
    Dep --> Graphics
    Dep --> Mesh
    Dep --> Texture
    Dep --> Material
    Dep --> Camera
    Dep --> UI
    Dep --> Renderer
```

### 📋 Aktuelle Modulreihenfolge

|Geplante Reihenfolge|Modul|Lifecycle-Prerequisites|
|---:|---|---|
|1|`Configuration`|—|
|2|`Time`|—|
|3|`Window`|Configuration|
|4|`Input`|Configuration, Window|
|5|`Cursor`|Window, Input|
|6|`Assets`|— (registriert auch Asset-Contributors)|
|7|`Shader`|Assets|
|8|`Graphics`|Configuration, Window|
|9|`Mesh`|Graphics|
|10|`Texture`|Assets, Graphics|
|11|`Material`|Shader|
|12|`Camera`|—|
|13|`UI`|—|
|14|`Renderer`|Assets, Graphics, Mesh, Shader, Texture|

Die Composition übergibt die Modulmenge an `ModuleDependencyPlanner`; die Modulklasse deklariert ihre Lifecycle-Prerequisites über `IModule.Dependencies`. Der Planner sortiert deterministisch und lehnt fehlende Module, doppelte Identitäten und Zyklen ab.

Sie bildet gleichzeitig die Grundlage für die deterministische Ausführung der Modul-Lifecycle-Phasen.

---

# 🏗️ 3. Pre-Runtime Initialization

Nach der Registrierung aller Module beginnt der **synchrone Pre-Runtime-Lifecycle**.

Die Pipeline besteht aus:

```text
Build
  ↓
Config
  ↓
Service Registration
  ↓
Wire
  ↓
Validate
```

Diese Phasen werden vom `EngineOrchestrator` über alle registrierten Module ausgeführt.

## 🧱 Verantwortlichkeiten

### `EngineCompositionBuilder`

Der Composition-Builder besitzt den einmaligen Engine-Zusammenbau; der Core-Orchestrator besitzt die Lifecycle-Zustandsmaschine. Der Builder selbst führt nur noch die Sequenz aus; die Verantwortlichkeiten sind ausgelagert:

* `EngineRuntimeCreation` — Runtime-Erzeugung über die Core-Factory (Threading, Worker-Pool, Diagnostics, Orchestrator, EventBus)
* `ConfigurationBootstrap` — Config-Roots, Boot-Merge, Provider-Auswahl; danach `LoggerBootVisibility.Apply` (Boot-Sichtbarkeit)
* `ModuleRegistration` — Modul-Instanziierung über die public Creation-Entries, Dependency-Plan, Registrierung im Orchestrator und Aufruf der owner-seitigen `IBackendServiceRegistrar`
* `ServiceRegistration` — Runtime-Services (EventBus, Threading, Worker, Diagnostics, Game-Thread-Services)
* `EngineRuntimeWiring` — Context Creation, Loop-Konfiguration, Game-Adapter, neutrale Resize-Übergabe
* `EngineRuntimeLifecycleBindings` — Loaded-, Shutdown- und Disposal-Bindings
* `CompositionCleanup` — Rollback bei Composition-Fehlern mit erhaltener `AggregateException`-Semantik

Der Builder ruft die Composition-Phasen auf dem Core-Orchestrator auf, richtet den
Runtime-/Shutdown-Handoff ein und gibt den Run-Delegate zurück. Die
Lifecycle-, Threading-, Disposal- und Rollback-Reihenfolge ist unverändert.
    

### `EngineOrchestrator`

Der Orchestrator führt die Lifecycle-Phasen für die Module aus.

Vereinfacht:

```csharp
foreach (var module in order)
{
    // entsprechende Lifecycle-Phase ausführen
}
```

Die Reihenfolge bleibt dabei deterministisch.

### Module

Die Module implementieren die tatsächliche domänenspezifische Logik.

Beispielsweise kann das `InputModule`:

* in `Build` seinen `InputManager` erzeugen
    
* in `Wire` Window-Modulverträge oder Backend-Dienste beziehen
    
* in `Validate` seine Abhängigkeiten überprüfen
    
* in `Activate` Hardware-Zugriff vorbereiten
    
* in `Runtime` seinen Manager registrieren
    

### Contexts und Registries

Während der Composition stellt Core zwei getrennte Read-Kontexte bereit: `IModuleContext` steht in `Wire` für deklarierte Peer-Module und provider-owned Modulverträge zur Verfügung; `IServiceContext` kann in `Configure` und `Wire` ausschließlich Engine-/Backend-Dienste auflösen. `IModuleRegistry` ist der Composition-Schreibweg für Modulinstanzen, `IServiceRegistry` der Schreibweg für Backend-Dienste. Provider-/Consumer-Metadaten liegen als `ModuleContractPolicyAttribute` in Internal.

```text
Module
   │
   ├── Dependencies
   │      └── deklarierte Lifecycle-Prerequisites
   ├── IModuleContext
   │      └── deklarierte Peer-Module / provider-owned Contracts
   └── IServiceContext
          └── Engine-/Backend-Services
```

---

# 🪟 4. Platform Initialization

Nach erfolgreicher `Validate`-Phase ist die Engine strukturell aufgebaut, aber noch nicht vollständig hardwareaktiv.

Jetzt wird die Runtime-Infrastruktur vorbereitet.

## ⚙️ Engine Runtime Infrastructure

Unter anderem werden aufgebaut:

* `EngineContext`
    
* `EngineLoop`
    
* `EngineLoopRegistry`
    
* `EngineLifecycle`
    

Der EngineLoop erhält Zugriff auf das zentrale Fenster.

Anschließend werden die relevanten Window-Events gebunden:

```csharp
window.Facade.Loaded += loadedHandler;
window.Facade.OnClose += orchestrator.RunDisposePhase;
```

### 🪟 Warum wartet die Engine auf `Loaded`?

Bestimmte Plattform- und Hardware-Ressourcen benötigen ein tatsächlich vom Betriebssystem erzeugtes Fenster.

Dazu gehören beispielsweise:

* native Window Handles
    
* Graphics Surfaces
    
* Vulkan-/OpenGL-Kontexte
    
* bestimmte Input-/Hardware-Schnittstellen
    

Deshalb endet der synchrone Pre-Runtime-Aufbau zunächst in einem Wartezustand.

```mermaid
flowchart LR
    A["Validate Complete"]
    B["Initialize EngineLoop"]
    C["Bind Window Events"]
    D{"Window Loaded?"}
    E["Activate"]
    F["Runtime Registration"]

    A --> B
    B --> C
    C --> D
    D -->|Yes| E
    E --> F
```

---

# 🚀 5. Runtime Activation

Sobald das native Fenster erfolgreich geladen wurde, wird der Runtime-Lifecycle aktiviert.

Der Ablauf innerhalb des `Loaded`-Callbacks lautet:

```text
window.Facade.Loaded
        ↓
RunActivatePhase()
        ↓
RunRuntimePhase()
        ↓
game.LoadServices(context)
        ↓
EngineLoop Runtime
```

## ⚡ Activation

`IActivatableModule` ist für die Aktivierung operativer Ressourcen verantwortlich.

Typische Aufgaben:

* Erzeugen nativer Backend-Instanzen
    
* Erstellen von GPU-Kontexten
    
* Aktivieren von Hardware-Schnittstellen
    
* Herstellen von Plattformbindungen
    

`GraphicsModule` bindet in dieser Phase die neutrale `GraphicsSurfaceInfo` an den `GraphicsManager`. Die Factory erzeugt dabei das konfigurierte Backend-Objekt; native GPU-Ressourcen entstehen erst bei `GraphicsManager.Initialize()` im anschließenden Engine-Lifecycle.

### Wichtig

Während `Activate` werden die Runtime-Manager **noch nicht in den Frame-Loop eingetragen**.

Activation bedeutet:

> „Das Modul ist technisch bereit.“

---

## 🏃 Runtime Registration

`IRuntimeableModule` verbindet anschließend die vorbereiteten Manager mit dem Engine-Loop.

Beispielsweise:

```text
InputModule
    └── InputManager

CursorModule
    └── CursorManager

GraphicsModule
    └── GraphicsManager (Initializable)

RendererModule
    └── RendererManager (Renderable)
```

Diese Manager werden über `IRuntimeRegistry` an die entsprechenden Runtime-Hooks registriert:

```text
RegisterInitializable
RegisterPreUpdate
RegisterUpdate
RegisterFixedUpdate
RegisterPostUpdate
RegisterRender
```

Runtime Registration bedeutet damit:

> „Das Modul nimmt ab jetzt aktiv am Engine-Loop teil.“

---

# 🏃 6. Active Engine Runtime

Nachdem alle Runtime-Systeme registriert wurden, beginnt der eigentliche Engine-Betrieb.

Der `EngineLoop` kontrolliert von diesem Zeitpunkt an den Frame-Ablauf.

Die Module selbst orchestrieren den Frame nicht.

Stattdessen führt der Loop die registrierten Manager und die Client-Anwendung über definierte Interfaces aus.

---

## 🔄 Frame Lifecycle

Ein Frame besteht aus mehreren logisch getrennten Phasen:

```mermaid
sequenceDiagram
    participant Window as Platform Window
    participant Engine as EngineLoop
    participant Cur as CursorManager
    participant Input as InputManager
    participant Game as IGame
    participant Renderer as RendererManager
    participant Gfx as GraphicsManager

    loop Frame Tick
        Window->>Engine: Update(deltaTime)

        Engine->>Cur: PreTick(tick)
        Engine->>Input: PreTick(tick)

        Engine->>Game: Tick(tick)

        Engine->>Input: FixedTick(tick)

        Engine->>Input: PostTick(tick)

        Window->>Engine: Render(deltaTime)
        Engine->>Renderer: Render(frameContext)
        Renderer->>Gfx: Render(graphicsFrame)
    end
```

### 🧭 Frame Phases

#### 1. 🔵 Pre-Tick

Vorbereitung des Frame-Zustands.

Beispiele:

* `CursorManager` aktualisiert Cursorinformationen
    
* `InputManager` pollt Hardware
    
* Input-Buffer werden aktualisiert
    

#### 2. 🎮 Tick / Update

Hier wird die eigentliche Spiellogik ausgeführt.

Dazu gehören unter anderem:

```csharp
IGame.Tick()
```

sowie weitere registrierte `ITickable`-Systeme.

#### 3. ⏱️ Fixed Tick

Der Fixed-Tick dient zeitlich deterministischen Systemen wie beispielsweise Physik.

Die Anzahl der benötigten Fixed-Ticks wird anhand der akkumulierten Zeit bestimmt.

Dadurch kann die Physik unabhängig von der tatsächlichen Render-Framerate betrieben werden.

#### 4. 🔄 Post-Tick

Nachbereitung des aktuellen Frames.

Beispielsweise kann das Input-System:

* Zustandsübergänge berechnen
    
* ActionMaps aktualisieren
    
* temporäre Buffer zurücksetzen
    

#### 5. 🎨 Render

Der EngineLoop erstellt einen `FrameContext`.

Dieser kann unter anderem enthalten:

* `FrameID`
    
* `DeltaTime`
    
* `Alpha`

* `Width` und `Height`
    

Anschließend werden die registrierten `IRenderable`-Systeme ausgeführt. `RendererManager` übernimmt die Werte in einen backend-neutralen `GraphicsFrame`; dadurch erkennt `GraphicsManager` Extent-Änderungen ohne Window- oder EventBus-Abhängigkeit in `TKE.Neutral`.

---

# 📡 7. Runtime Communication

Während der Runtime existieren mehrere unterschiedliche Kommunikationswege.

Die Architektur trennt dabei bewusst zwischen **direkter Abhängigkeit**, **entkoppelter Kommunikation** und **Runtime-Ausführung**.

## 🔌 Dependency Access

`IModuleContext` löst deklarierte Peer-Module oder provider-owned Modul-Contracts auf. `IServiceContext` löst ausschließlich Engine-/Backend-Dienste auf; `ModuleDependencyPlanner` plant Lifecycle-Prerequisites vor dem Orchestrator.

```csharp
var window = modules.Get<WindowModule>();
```

Dieser Mechanismus dient dazu, während der Wire-Phase bestehende Module zu beziehen.

---

## 🧩 Facade Access

Für kontrollierten Zugriff während des laufenden Betriebs können Module bewusst begrenzte Facades bereitstellen.

Beispielsweise:

```text
CursorModule
      │
      ▼
IInput Facade
      │
      ▼
InputModule
```

Das `CursorModule` muss dadurch nicht auf die vollständige interne Struktur des `InputModule` zugreifen.

---

## 📡 Event Bus

Für vollständig entkoppelte Kommunikation steht das `IEventBus`-System zur Verfügung.

```mermaid
flowchart LR
    Window["WindowModule"]
    Bus["IEventBus"]
    Consumers["Event Consumers"]

    Window -->|Publish Event| Bus
    Bus -->|Event| Consumers
```

Damit können Ereignisse veröffentlicht werden, ohne dass der Sender seine Empfänger direkt kennen muss. Die aktive Graphics-Resize-Pipeline ist davon bewusst getrennt: Extents fließen über `FrameContext` und `GraphicsFrame` zum `GraphicsManager`; `TKE.Neutral` referenziert weder `IEventBus` noch `WindowResizedEvent`.

---

## 🏃 Runtime Registration

Die tatsächliche Frame-Ausführung erfolgt nicht über direkte Modulaufrufe.

Stattdessen:

```text
Module
   ↓
IRuntimeRegistry
   ↓
EngineLifecycle
   ↓
EngineLoop
   ↓
Manager
```

Der EngineLoop kennt dadurch keine konkreten Implementierungen des Spiels oder bestimmter Hardware.

---

# 🧹 8. Shutdown

Der Shutdown wird durch das Schließen des Hauptfensters ausgelöst.

```text
Window.OnClose
      ↓
Dispose Modules
      ↓
Dispose explizit registrierter Runtime-Systeme
      ↓
Process Shutdown
```

Der Bootstrapper bindet `EngineOrchestrator.RunDisposePhase` bereits während `Build`; `EngineLoop.Run` bindet seinen Close-Handler danach. Die Multicast-Events werden in dieser Registrierungsreihenfolge ausgeführt. Deshalb baut der aktuelle Stand zuerst die Module und anschließend die explizit als disposable registrierten Runtime-Systeme ab.

---

## 🧹 Module Disposal

Der `EngineOrchestrator` baut die eigentlichen Module in umgekehrter Registrierungsreihenfolge ab.

Auch hier gilt:

> **Reverse Registration Order**

```mermaid
flowchart TD
    A["Window.OnClose"]
    B["RunDisposePhase"]
    C["RendererModule"]
    D["GraphicsModule"]
    E["CursorModule"]
    F["InputModule"]
    G["WindowModule"]
    H["EngineLifecycle.DisposeAll"]
    I["Engine Shutdown Complete"]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G --> H
    H --> I
```

### 📋 Dispose-Reihenfolge

|Reihenfolge|Modul|Abbau|
|---|---|---|
|1|`RendererModule`|Frame-Sink-Bindung und Renderer-Manager|
|2|`GraphicsModule`|GPU-, Swapchain- und Graphics-Ressourcen|
|3|`CursorModule`|Cursor-/Input-Abhängigkeiten|
|4|`InputModule`|Eingabegeräte und Backend-Ressourcen|
|5|`WindowModule`|Native Window- und Plattform-Ressourcen|

Das `WindowModule` wird bewusst zuletzt abgebaut, da andere Systeme während ihres Teardowns weiterhin auf den Fensterkontext angewiesen sein können.

## 🏃 Runtime Disposal

`EngineLoop.OnClose` ruft danach `EngineLifecycle.DisposeAll()` auf. Diese Liste enthält nur Systeme, die explizit als `IDisposable` registriert wurden. Graphics- und Renderer-Manager werden durch ihre besitzenden Module entsorgt; die Runtime-Registrierung als `IInitializable` oder `IRenderable` überträgt kein Ownership an `EngineLifecycle`.

---

# 🗑️ 9. Resource Ownership

Das Lifecycle-System basiert auf einem klaren Ownership-Modell.

```mermaid
flowchart TD
    Bootstrap["EngineCompositionBuilder"]
    Orch["EngineOrchestrator"]
    Module["Module"]
    Manager["Managers"]
    Backend["Backend Resources"]
    Loop["EngineLoop"]
    Runtime["Runtime Managers"]

    Bootstrap -->|creates| Orch
    Orch -->|owns lifetime of| Module
    Module -->|owns| Manager
    Module -->|owns| Backend
    Loop -->|executes| Runtime
```

## 🎯 Ownership Rules

### `EngineOrchestrator`

Besitzt die Lifetime der registrierten Module.

### Module

Besitzen und verwalten ihre eigenen:

* Manager
    
* State-Container
    
* Backend-Instanzen
    
* direkten Ressourcen
    

### `EngineLoop`

Verwaltet die Runtime-Ausführung und führt die registrierten Runtime-Systeme aus. Die Registrierung allein überträgt keine Ressourcen-Ownership vom besitzenden Modul an den Loop.

### Keine Fremdensorgung

Ein Modul darf niemals die Lifetime eines Schwestermoduls übernehmen.

Beispielsweise darf:

```text
GraphicsModule
```

nicht selbst:

```text
WindowModule.Dispose()
```

aufrufen.

Die Lifetime der Module bleibt ausschließlich Aufgabe des `EngineOrchestrator`.

---

# 🧠 10. Engine Lifecycle Architecture

Das gesamte System lässt sich auf wenige zentrale Verantwortlichkeiten reduzieren:

```mermaid
flowchart TD
    EB["EngineCompositionBuilder"]
    ORCH["EngineOrchestrator"]
    CTX["Module / Service Contexts"]
    MOD["Core Modules"]
    LOOP["EngineLoop"]
    LIFE["EngineLifecycle"]
    GAME["IGame"]
    MAN["Runtime Managers"]

    EB -->|Composition| ORCH
    ORCH -->|Controls| MOD
    ORCH -->|Provides| CTX

    EB -->|Initializes| LOOP
    LOOP -->|Owns Runtime| LIFE
    LIFE -->|Invokes| MAN

    GAME -->|Participates in| LOOP
```

Damit ergeben sich drei zentrale Verantwortungsbereiche:

### 🧩 Composition

`EngineCompositionBuilder` und `EngineOrchestrator` bauen die Engine auf.

### 📦 Domain Ownership

Die einzelnen Module besitzen und verwalten ihre eigenen Systeme.

### 🏃 Runtime Execution

`EngineLoop` und `EngineLifecycle` führen die registrierten Runtime-Komponenten aus.

---

# 🧭 11. Lifecycle in einem Modell

Der komplette Lifecycle lässt sich auf folgende Kette reduzieren:

```mermaid
flowchart LR
    A["Startup"]
    B["Composition"]
    C["Build"]
    D["Config"]
    E["Service Registration"]
    F["Wire"]
    G["Validate"]
    H["Window Loaded"]
    I["Activate"]
    J["Runtime Registration"]
    K["Frame Loop"]
    L["Shutdown"]
    M["Dispose"]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G --> H
    H --> I
    I --> J
    J --> K
    K --> L
    L --> M
```

Die wichtigste architektonische Grenze lautet:

```text
                PRE-RUNTIME
                     │
      Build → Config → Services → Wire → Validate
                     │
                     ▼
              Native Window Loaded
                     │
                     ▼
               RUNTIME SETUP
                     │
             Activate → Runtime
                     │
                     ▼
              ACTIVE ENGINE LOOP
                     │
                     ▼
                  SHUTDOWN
                     │
                  Dispose
```

---

# ⚠️ 12. Architectural Observations

## ⚠️ Deterministische Composition

Der gesamte Pre-Runtime-Aufbau erfolgt linear und sequenziell.

Das macht den Ablauf:

* vorhersehbar
    
* reproduzierbar
    
* leicht zu verfolgen
    
* weitgehend frei von Race-Conditions innerhalb des Lifecycle-Aufbaus
    

---

## 🪟 Asynchrone Runtime-Grenze

Der Übergang zwischen Composition und Runtime erfolgt über das native `Window.Loaded`-Event.

Dadurch wird die reine CPU-seitige Objektkomposition von der hardwareabhängigen Aktivierung getrennt.

Das ist besonders relevant für Graphics- und Plattform-Backends.

---

## 🧹 Zwei Ebenen des Disposal

Das Disposal ist auf zwei Ebenen verteilt:

```text
EngineOrchestrator
    ↓
Base Modules
    ↓
EngineLifecycle
    ↓
explizit registrierte Runtime-Disposables
```

`EngineOrchestrator` räumt im aktuellen Callback-Ablauf zuerst die Module und deren eigene Manager auf. `EngineLifecycle` entsorgt anschließend nur explizit als disposable registrierte Runtime-Systeme. Die normalen `IInitializable`- und `IRenderable`-Registrierungen erzeugen keine zweite Ownership-Beziehung.

---

## 🧩 Starke Entkopplung des EngineLoops

Der `EngineLoop` kennt keine konkreten Spiel- oder Hardwareimplementierungen.

Er arbeitet stattdessen über abstrahierte Runtime-Verträge wie:

```text
IPreTickable
ITickable
IFixedTickable
IPostTickable
IRenderable
```

Dadurch bleibt der Frame-Loop unabhängig von den konkreten Subsystemen.

---

# ❓ 13. Open Questions

## ❓ Dispose Error Isolation

Was passiert, wenn ein Modul während `RunDisposePhase()` eine Exception auslöst?

Falls der Orchestrator die Schleife unmittelbar beendet, könnten nachfolgende Module möglicherweise nicht mehr entsorgt werden.

Insbesondere muss sichergestellt werden, dass ein Fehler im `GraphicsModule` nicht verhindert, dass `WindowModule` anschließend ebenfalls freigegeben wird.

---

## ❓ Multi-Window Support

Der aktuelle Lifecycle ist stark an ein zentrales `WindowModule` und dessen `Loaded`-/`OnClose`-Events gekoppelt.

Es ist daher zu prüfen, wie sich das Modell bei mehreren gleichzeitig betriebenen Fenstern verhalten würde.

---

# 📚 14. Relevant Code References

## 🧩 Composition Builder

**Namespace**

```text
TKingEngine.Composition
```

**Datei**

```text
TKingEngine.Composition/EngineComposition.cs
TKingEngine.Composition/EngineCompositionBuilder.cs
TKingEngine.Composition/Bootstrap/ConfigurationBootstrap.cs
TKingEngine.Composition/Runtime/EngineRuntimeCreation.cs
TKingEngine.Composition/Runtime/EngineRuntimeWiring.cs
TKingEngine.Composition/Runtime/EngineRuntimeLifecycleBindings.cs
TKingEngine.Composition/Runtime/CompositionCleanup.cs
TKingEngine.Composition/Registration/ModuleRegistration.cs
TKingEngine.Composition/Registration/ServiceRegistration.cs
```

**Verantwortung**

Sequenz-Koordination des Engine-Zusammenbaus: Logger + Boot-Sichtbarkeit, Configuration-Bootstrap, Runtime-Erzeugung über die Core-Factory, Modul- und Service-Registrierung, Wiring, Lifecycle-Bindings und Rollback.

## 🚀 Public Entry

**Namespace:** `TKingEngine.API.Core.Engine` (Fassade) · `TKingEngine.Root` (Runtime-Implementierung)
**Dateien:** `TKingEngine.API/Core/Engine/EngineStartup.cs`, `TKingEngine.Root/EngineIgniter.cs`
**Verantwortung:** `EngineStartup` ist die öffentliche, implementierungsfreie API-Start-Fassade und löst `IEngineStartup` zur Laufzeit aus der Engine-Runtime-Assembly auf. `EngineIgniter` ist die interne Root-Implementierung und startet die Composition synchron. Die Logger-Erzeugung liegt nicht mehr im Einstieg, sondern in `EngineCompositionBuilder`.

---

## 🎛️ Orchestration

**Namespace**

```text
TKingEngine.Core.Orchestrator
```

**Datei**

```text
TKingEngine.Core/Orchestrator/EngineOrchestrator.cs
TKingEngine.Composition/Module/Dependency/ModuleDependencyPlanner.cs
```

**Verantwortung**

Core erzwingt die Modul-Lifecycle-Phasen. Composition plant zuvor die Modulreihenfolge aus `IModule.Dependencies`.

---

## 🧩 Modules

**Namespace**

```text
TKingEngine.Modules.<Module>.<Module>Module
```

**Pfad**

```text
TKingEngine.Modules/
```

**Enthält**

```text
AssetsModule.cs
ConfigModule.cs
GraphicsModule.cs
InputModule.cs
RendererModule.cs
TextureModule.cs
WindowModule.cs
```

**Verantwortung**

Kapselung der jeweiligen Engine-Domänen und Vorbereitung ihrer Runtime-Komponenten.

---

## 🔗 Module and Service Contracts

**Namespace**

```text
TKingEngine.Core.Module
TKingEngine.Core.Services
```

**Verantwortung**

Modul-Lifecycle-, Module-Registry/Context- und Backend-Service-Registry-Verträge liegen in Core. Peer-Contracts liegen beim jeweiligen Modul und werden über `IModuleContext` aufgelöst.

---

## 🏃 Runtime

**Namespaces**

```text
TKingEngine.Core.Loop
TKingEngine.Core.Lifecycle
```

**Dateien**

```text
TKingEngine.Core/Loop/EngineLoop.cs
TKingEngine.Core/Lifecycle/EngineLifecycle.cs
TKingEngine.Core/Runtime/EngineRuntimeFactory.cs
TKingEngine.Core/Runtime/Contracts/EngineRuntimeContracts.cs
```

**Verantwortung**

Frame-Timing, Tick-Ausführung, Runtime-Manager und Rendering. Die Runtime-Factory erzeugt die internen Runtime-Objekte und stellt Composition sie ausschließlich als Contracts (`IEngineRuntimeFactory`, `IEngineOrchestratorContract`, `IEngineLoopContract`) bereit.

---

# 🎯 15. Summary

Der **TKE Engine Lifecycle** basiert auf einem deterministischen, phasenorientierten Aufbau.

Die zentrale Idee ist die klare Trennung zwischen:

```text
Composition
     ↓
Initialization
     ↓
Activation
     ↓
Runtime
     ↓
Shutdown
```

Dabei besitzt jede Schicht eine klar definierte Verantwortung:

|Bereich|Verantwortlich|
|---|---|
|Engine Entry (öffentlich)|`EngineStartup` (TKE.API)|
|Engine Entry (intern)|`EngineIgniter` (TKE.Root)|
|Module Composition|`EngineCompositionBuilder`|
|Module Lifecycle|`EngineOrchestrator`|
|Module Dependencies|`ModuleDependencyPlanner`|
|Runtime-Services|`ServiceRegistry`|
|Backend-Services|jeweiliges Modul (`IBackendServiceRegistrar`)|
|Hardware Activation|`IActivatableModule`|
|Runtime Registration|`IRuntimeableModule`|
|Frame Execution|`EngineLoop`|
|Runtime Execution|`EngineLifecycle`|
|Resource Ownership|jeweiliges Modul|
|Module Lifetime|`EngineOrchestrator`|

### 🧭 Das zentrale Prinzip

> **Die Engine baut sich zuerst vollständig strukturell auf, validiert ihren Zustand, wartet anschließend auf die native Plattform, aktiviert erst dann hardwareabhängige Systeme und übergibt schließlich die Kontrolle an den EngineLoop.**

Der Shutdown folgt dem gleichen Prinzip in umgekehrter Richtung:

```text
Active Runtime
      ↓
Module Disposal
      ↓
Runtime Disposal
      ↓
Process Exit
```

Damit bildet der Lifecycle die zeitliche Klammer um praktisch alle zentralen Systeme der `TKingEngine`.

---
