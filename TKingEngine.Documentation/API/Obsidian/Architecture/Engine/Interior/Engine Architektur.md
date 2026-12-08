---
Datum: 01.08.2026
Aktualisiert: 07.09.2026
Siehe auch:
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
Tags:
  - Documentation
  - Engine
  - TKE
  - Architectur
Architektur: "5.0"
---

# 🏗️ TKE Engine Architecture

## 🧭 Overview

Die **TKE Engine Architecture** beschreibt den strukturellen Aufbau der _TKingEngine (TKE)_ – von der Client-Anwendung über die Engine-Infrastruktur und das Module-System bis hin zu Plattform- und Grafik-Backends.

Das zentrale Architekturprinzip lautet:

> **Die Engine trennt Composition, Lifecycle-Orchestrierung und Runtime-Ausführung voneinander.**

Dadurch weiß jede Schicht nur über die Verantwortlichkeiten, die sie tatsächlich benötigt.

### 🗺️ Architektur auf einen Blick

```mermaid
flowchart TD
    App["🎮 Client Application"]
    Shell["🚀 TKingEngine"]
    Boot["🧩 EngineBootstrap"]
    Orch["🎛️ EngineOrchestrator"]
    Modules["📦 Engine Modules"]
    Loop["🔄 EngineLoop"]
    Runtime["🏃 EngineLifecycle"]
    Platform["🪟 Platform Backends"]
    Graphics["🖌️ TKE.Graphics"]
    Vulkan["🌋 Vulkan Backend"]

    App --> Shell
    Shell --> Boot
    Boot --> Orch
    Orch --> Modules
    Modules --> Platform
    Modules --> Graphics
    Graphics --> Vulkan

    Boot --> Loop
    Loop --> Runtime
    Runtime --> Modules
    Runtime --> App
```

---

# 🚀 1. Engine Entry & Startup

Der Einstiegspunkt der Engine liegt in der Client-Anwendung.

Der Client übergibt seine `IGameApplication` an:

```csharp
TKingEngine.Start(game);
```

Von diesem Zeitpunkt an übernimmt die Engine die Kontrolle über den weiteren Aufbau.

### 🔗 Startup Flow

```text
Application Main
      ↓
TKingEngine.Start(game)
      ↓
Create Development Logger
      ↓
Create EngineConfig
      ↓
Create EngineBootstrap
      ↓
EngineBootstrap.Build(game)
      ↓
Create TKingEngine
      ↓
engine.Run()
      ↓
EngineLoop.Run()
```

### Verantwortlichkeiten

**`TKingEngine`**

Die äußere Engine-Fassade. Sie verbirgt die interne Infrastruktur vor der Client-Anwendung.

**`EngineBootstrap`**

Die zentrale **Composition Root**. Hier wird festgelegt, welche Komponenten existieren, wie sie miteinander verbunden werden und in welcher Reihenfolge sie aufgebaut werden.

**`EngineConfig`**

Stellt die grundlegenden Konfigurationswerte der Engine bereit.

**`ILogger`**

Wird bereits vor dem eigentlichen Engine-Aufbau bereitgestellt, damit alle nachfolgenden Komponenten über eine Logging-Infrastruktur verfügen.

---

# 🧩 2. Composition Root

Die eigentliche Zusammensetzung der Engine findet im `EngineBootstrap` statt.

Der Bootstrapper erstellt den Orchestrator, registriert die Module und stellt die benötigten Contexts und Services bereit.

```mermaid
flowchart TD
    EB["🧩 EngineBootstrap"]
    Orch["🎛️ EngineOrchestrator"]
    MC["🔗 ModuleContext"]
    SR["⚙️ ServiceRegistry"]

    EB -->|"creates"| Orch
    Orch -->|"maintains"| MC
    Orch -->|"maintains"| SR

    subgraph Modules["📦 Registered Modules"]
        WM["🪟 WindowModule"]
        IM["🎮 InputModule"]
        CM["🖱️ CursorModule"]
        GM["🎨 GraphicsModule"]
        RM["🖥️ RendererModule"]
    end

    Orch --> WM
    Orch --> IM
    Orch --> CM
    Orch --> GM
    Orch --> RM

    WM --> MC
    IM --> MC
    CM --> MC
    GM --> MC
    RM --> MC
```

## 📋 Modulregistrierung

Die aktuelle Registrierung erfolgt deterministisch:

```text
1. WindowModule
2. InputModule
3. CursorModule
4. GraphicsModule
5. RendererModule
6. ( ... )
```

Diese Reihenfolge ist aktuell **explizit im Bootstrapper definiert**.

### 🪟 WindowModule

Stellt den grundlegenden Plattform- und Fensterkontext bereit.

### 🎮 InputModule

Verarbeitet Eingabegeräte und baut auf dem Window-Kontext auf.

### 🖱️ CursorModule

Verarbeitet Cursor-bezogene Funktionalität und verwendet Informationen aus Window und Input.

### 🎨 GraphicsModule

Verantwortet Graphics-Komposition, Surface-Projektion, `GraphicsManager`, Public Facade und Backend-Lifetime. Das Modul benötigt den nativen Fensterkontext, gibt an `TKE.Graphics` aber nur neutrale `GraphicsSurfaceInfo`-Daten weiter.

### 🖥️ RendererModule

Bindet den `RendererManager` an den Render-Lifecycle. Der Manager adaptiert `FrameContext` zu `GraphicsFrame` und reicht den Frame an den neutralen `IGraphicsFrameSink` des Graphics-Managers weiter. Das Modul besitzt weder Backend noch Window-Abhängigkeit.

---

# 🏗️ 3. Composition & Initialization

Nach der Modulregistrierung beginnt der eigentliche Aufbau der Module.

Die Engine verwendet hierfür einen phasenbasierten Lifecycle:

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

Diese Phasen bilden die **Pre-Runtime Initialization**.

Sie bereiten die Engine vollständig vor, ohne bereits in den eigentlichen Runtime-Betrieb einzutreten.

---

## 🏗️ Build

In `Build` erstellt ein Modul seine internen Komponenten.

Beispiele:

* Manager
    
* State-Container
    
* interne Datenstrukturen
    
* Hilfskomponenten
    
* lokale Ressourcen
    

Ein Modul sollte hier grundsätzlich nur seinen **eigenen internen Zustand** aufbauen.

---

## ⚙️ Config

`Config` verarbeitet die Konfiguration des Moduls.

Mögliche Quellen sind beispielsweise:

* `EngineConfig`
    
* XML
    
* JSON
    
* Startparameter
    
* subsystem-spezifische Konfiguration
    

Das Ergebnis ist ein konfigurierter, aber noch nicht vollständig verdrahteter Modulzustand.

---

## 🔗 Service Registration

Nach `Config` stellt der `EngineBootstrap` benötigte Plattform- und Backend-Services bereit.

Beispiele:

```text
IWindowBackendServices
IInputBackendServices
ICursorBackendServices
```

Diese Services werden über die `ServiceRegistry` zugänglich gemacht.

Graphics folgt demselben Muster: `IGraphicsBackendServices` wird in der `ServiceRegistry` registriert und in `GraphicsModule.Wire` bezogen. In `GraphicsModule.Activate` erzeugt der Resolver anhand der `GraphicsSettings` das konkrete Backend.

---

## 🔌 Wire

In `Wire` werden Abhängigkeiten aufgelöst.

Module können über den `ModuleContext` andere Module beziehen:

```csharp
var window = context.Get<WindowModule>();
```

Backend-Services werden über den Service-Kontext aufgelöst:

```csharp
var backend = services.Get<IInputBackendServices>();
```

Damit ist `Wire` die zentrale Phase für die **Dependency Resolution innerhalb der Engine**.

---

## ✅ Validate

Die letzte Pre-Runtime-Phase überprüft den entstandenen Zustand.

Typische Prüfungen:

* Sind benötigte Abhängigkeiten vorhanden?
    
* Sind Konfigurationswerte gültig?
    
* Sind interne Zustände konsistent?
    
* Ist das Modul bereit für die Aktivierung?
    

Schlägt die Validierung fehl, wird der Engine-Start abgebrochen.

---

# 🪟 4. Platform Boundary

Nach erfolgreicher Validierung erreicht die Engine eine wichtige architektonische Grenze:

> **Von reinem Engine-Aufbau zu nativer Plattform- und Hardware-Interaktion.**

Die Engine erstellt nun den `EngineLoop` und verbindet ihn mit dem `WindowModule`.

```mermaid
flowchart LR
    Validate["✅ Validate Complete"]
    Loop["🔄 Create EngineLoop"]
    Events["🔗 Bind Window Events"]
    Run["🪟 window.Run()"]
    Loaded["📡 Loaded Event"]

    Validate --> Loop
    Loop --> Events
    Events --> Run
    Run --> Loaded
```

Dabei werden unter anderem Events verbunden:

```csharp
window.Facade.Loaded += loadedHandler;
window.Facade.OnClose += orchestrator.RunDisposePhase;
```

Anschließend startet die native Window-Loop.

---

# 🚀 5. Runtime Activation

Die `Loaded`-Phase markiert den Übergang vom vorbereiteten Zustand in den aktiven Engine-Betrieb.

```mermaid
flowchart TD
    Loaded["🪟 Window Loaded"]
    Activate["🚀 RunActivatePhase()"]
    Runtime["🔄 RunRuntimePhase()"]
    Game["🎮 Load Game Services"]
    Loop["🏃 Active Engine Loop"]

    Loaded --> Activate
    Activate --> Runtime
    Runtime --> Game
    Game --> Loop
```

## 🚀 Activation

`IActivatableModule` aktiviert Komponenten, die erst jetzt sinnvoll erzeugt oder gebunden werden können.

Beispiele:

**Input**

* Hardware-Backends aktivieren
    
* Eingabegeräte anbinden
    
* Runtime-Zustände aktivieren
    

**Graphics**

* Grafik-Backend erzeugen
    
* Graphics-Surface anbinden
    
* GPU-bezogene Ressourcen initialisieren
    

Der entscheidende Punkt:

> **Activation erzeugt bzw. aktiviert operative Ressourcen – sie führt noch keine regelmäßigen Frame-Ticks aus.**

---

## 🔄 Runtime Registration

Danach folgt `IRuntimeableModule`.

Hier registrieren die Module ihre Manager im `EngineLifecycle`.

Beispiele:

```text
CursorManager
InputManager
GraphicsManager (Initialisierung)
RendererManager
```

Dadurch muss der `EngineLoop` die konkreten Module nicht kennen.

Er kennt lediglich die Runtime-Verträge.

---

# 🏃 6. Active Runtime

Sobald die Runtime registriert wurde, beginnt der eigentliche Engine-Betrieb.

Der `EngineLoop` arbeitet dabei mit abstrakten Runtime-Schnittstellen.

```mermaid
flowchart LR
    Loop["🔄 EngineLoop"]
    Pre["⬅️ PreTick"]
    Tick["🎮 Tick"]
    Fixed["⚙️ FixedTick"]
    Post["➡️ PostTick"]
    Render["🎨 Render"]

    Loop --> Pre
    Pre --> Tick
    Tick --> Fixed
    Fixed --> Post
    Post --> Render
    Render --> Loop
```

---

# 🔄 7. Frame Lifecycle

Ein einzelner Frame besteht aus mehreren logisch getrennten Schritten.

|Phase|Vertrag|Hauptverantwortung|
|---|---|---|
|⬅️ `PreTick`|`IPreTickable`|Eingaben und vorbereitende Zustände|
|🎮 `Tick`|`ITickable`|Spielsimulation und Logik|
|⚙️ `FixedTick`|`IFixedTickable`|Deterministische Systeme wie Physik|
|➡️ `PostTick`|`IPostTickable`|Zustandsübergänge und Nachbearbeitung|
|🎨 `Render`|`IRenderable`|Darstellung des aktuellen Zustands|

### Frame Sequence

```mermaid
sequenceDiagram
    participant Window as 🪟 Platform Window
    participant Engine as 🔄 EngineLoop
    participant Cursor as 🖱️ CursorManager
    participant Input as 🎮 InputManager
    participant Game as 🎮 GameApplication
    participant Renderer as 🖥️ RendererManager
    participant Graphics as 🎨 GraphicsManager

    Window->>Engine: OnUpdate(deltaTime)

    Engine->>Engine: BeginFrame(deltaTime)

    Engine->>Cursor: PreTick(tick)
    Engine->>Input: PreTick(tick)

    Engine->>Game: Tick(tick)

    Engine->>Input: PostTick(tick)

    Window->>Engine: OnRender(deltaTime)

    Engine->>Renderer: Render(frameContext)
    Renderer->>Graphics: Render(graphicsFrame)
```

Der `EngineLoop` orchestriert dabei die Reihenfolge.

Die eigentliche Arbeit wird von den registrierten Runtime-Komponenten ausgeführt.

---

# 📡 8. Runtime Communication

Die Engine verwendet unterschiedliche Kommunikationswege für unterschiedliche Aufgaben.

```text
🔗 ModuleContext
    → Dependency Access während Composition / Wiring

⚙️ ServiceContext
    → Zugriff auf Plattform- und Backend-Services

📡 IEventBus
    → Entkoppelte Event-Kommunikation während der Runtime

🏃 IRuntimeRegistry
    → Registrierung von Runtime-Komponenten

🔄 EngineLoop
    → Deterministische Ausführung der Runtime-Komponenten
```

## 🔌 Dependency Access

Während des Aufbaus können Module andere Module über den `ModuleContext` beziehen.

```csharp
var window = context.Get<WindowModule>();
```

Das bedeutet jedoch nicht, dass das Modul Ownership über das andere Modul erhält.

---

## 📡 Event Communication

Für lose gekoppelte Kommunikation steht der `IEventBus` weiterhin zur Verfügung. Die aktive Graphics-Pipeline verwendet ihn jedoch nicht für Window-Resizes.

```mermaid
sequenceDiagram
    participant Window as 🪟 Window
    participant Engine as 🔄 EngineLoop
    participant Renderer as 🖥️ RendererManager
    participant Graphics as 🎨 GraphicsManager

    Window->>Engine: Render(deltaTime)
    Engine->>Renderer: FrameContext(width, height)
    Renderer->>Graphics: GraphicsFrame(extent)
    Graphics->>Graphics: Resize bei geänderter Extent
```

`EngineLoop` übernimmt die reale Window-Größe in jeden `FrameContext`. `RendererManager` projiziert sie in `GraphicsFrame.Extent`; `GraphicsManager` invalidiert bei einer Änderung das Backend. Damit benötigt `TKE.Graphics` weder `IEventBus` noch `WindowResizedEvent` oder Window-Verträge.

---

# 🧠 9. Architecture Layers

Die Engine lässt sich strukturell in mehrere Verantwortungsbereiche aufteilen.

```mermaid
flowchart TD
    App["🎮 Application / Client"]

    subgraph Shell["🚀 Engine Shell"]
        TKE["TKingEngine"]
        Bootstrap["EngineBootstrap"]
    end

    subgraph Core["🧠 Engine Core"]
        Orch["EngineOrchestrator"]
        Loop["EngineLoop"]
        Lifecycle["EngineLifecycle"]
    end

    subgraph Composition["🧩 Composition"]
        ModuleContext["ModuleContext"]
        ServiceContext["ServiceContext"]
        Registry["Registries"]
    end

    subgraph Modules["📦 Root Modules"]
        Window["WindowModule"]
        Input["InputModule"]
        Cursor["CursorModule"]
        Graphics["GraphicsModule"]
        Renderer["RendererModule"]
    end

    subgraph Backend["⚙️ Platform Backends"]
        WindowBackend["Window Backend"]
        InputBackend["Input Backend"]
    end

    GraphicsLayer["🖌️ TKE.Graphics / Vulkan"]

    App --> TKE
    TKE --> Bootstrap
    Bootstrap --> Core
    Core --> Composition
    Composition --> Modules
    Modules --> Backend
    Graphics --> GraphicsLayer
    Renderer --> Graphics
```

### 🎮 Application / Client

Beinhaltet das eigentliche Spiel.

Wichtiger Akteur:

```text
IGameApplication
```

Die Client-Anwendung soll die interne Engine-Infrastruktur nicht direkt verwalten.

---

### 🚀 Engine Shell

Verantwortlich für den äußeren Einstiegspunkt der Engine.

```text
TKingEngine
EngineBootstrap
```

---

### 🧠 Engine Core

Verantwortlich für Orchestrierung und Runtime.

```text
EngineOrchestrator
EngineLoop
EngineLifecycle
```

---

### 🧩 Composition

Stellt die Mechanismen bereit, mit denen Komponenten miteinander verbunden werden.

```text
IModule
ModuleContext
ServiceContext
ModuleRegistry
ServiceRegistry
Lifecycle Interfaces
```

---

### 📦 Root Modules

Kapseln die jeweiligen Engine-Domänen.

```text
WindowModule
InputModule
CursorModule
GraphicsModule
RendererModule
```

Ein Modul ist dabei nicht einfach nur ein Container.

Es fungiert als **Composition Root seiner eigenen Domäne** und verwaltet seine internen Manager. `GraphicsModule` besitzt über `GraphicsManager` das Graphics-Backend; `RendererModule` besitzt nur den Frame-Adapter.

---

### ⚙️ Platform / Backend

Hier befinden sich konkrete Plattform- und Hardware-Abstraktionen.

Beispiele:

```text
IWindowBackend
IInputBackend
```

Window, Input und Cursor liegen als Plattform-Backends unter `TKE.Infrastructure`. `IGraphicsBackend` und die konkrete Vulkan-Implementierung liegen dagegen in `TKE.Graphics`.

---

# 🗑️ 10. Ownership & Lifetime

Die Engine folgt einem klaren Ownership-Modell.

```mermaid
classDiagram
    class EngineBootstrap
    class EngineOrchestrator
    class Module
    class Manager
    class Backend
    class EngineLoop
    class EngineLifecycle

    EngineBootstrap --> EngineOrchestrator : creates
    EngineOrchestrator --> Module : owns lifetime
    Module --> Manager : owns
    Module --> Backend : owns
    EngineLoop --> EngineLifecycle : owns
```

### 🎛️ EngineOrchestrator

Besitzt und verwaltet die Lifetime der registrierten Module.

### 📦 Module

Besitzen ihre internen Manager und die von ihnen erzeugten Backend-Komponenten.

### 🔄 EngineLoop

Verwaltet den aktiven Runtime-Ablauf und führt die registrierten Runtime-Komponenten aus.

### ⚠️ Ownership-Regel

Ein Modul darf niemals die Lifetime eines Schwestermoduls übernehmen.

Insbesondere gilt:

```text
Module A
   │
   ├── owns → eigene Manager
   ├── owns → eigene Backends
   └── accesses → Module B

Module A
   ✕
   └── darf Module B nicht disposen
```

---

# 🧹 11. Shutdown & Disposal

Der Shutdown beginnt mit dem Schließen des nativen Fensters.

Der Abbau erfolgt grundsätzlich **rückwärts zur Aufbauordnung**.

```mermaid
flowchart TD
    Close["🪟 Window OnClose"]
    Runtime["🧹 EngineLifecycle.DisposeAll()"]
    Modules["🧹 EngineOrchestrator.RunDisposePhase()"]

    Renderer["🖥️ RendererModule"]
    Graphics["🎨 GraphicsModule"]
    Cursor["🖱️ CursorModule"]
    Input["🎮 InputModule"]
    Window["🪟 WindowModule"]

    Close --> Modules
    Modules --> Renderer
    Renderer --> Graphics
    Graphics --> Cursor
    Cursor --> Input
    Input --> Window
    Window --> Runtime
```

Die Modul-Reihenfolge lautet:

```text
Renderer
    ↓
Graphics
    ↓
Cursor
    ↓
Input
    ↓
Window
```

Der Grund dafür ist die Abhängigkeit der höherliegenden Systeme von den darunterliegenden Ressourcen.

Beispielsweise benötigt Graphics den nativen Window-Kontext. Deshalb wird `RendererModule` zuerst, `GraphicsModule` danach und `WindowModule` zuletzt abgebaut. Der aktuell später registrierte `EngineLoop`-Close-Handler ruft anschließend `EngineLifecycle.DisposeAll()` für explizit registrierte Runtime-Disposables auf; Manager- und Backend-Ownership verbleibt bei den Modulen.

---

# 🧭 12. Complete Engine Lifecycle

Der gesamte Lebenszyklus lässt sich auf folgende Pipeline reduzieren:

```mermaid
flowchart TD
    Start["🚀 Application Start"]

    Startup["1. Startup"]
    Composition["2. Composition"]
    Initialization["3. Pre-Runtime Initialization"]
    Platform["4. Platform Initialization"]
    Activation["5. Runtime Activation"]
    Runtime["6. Active Runtime"]
    Shutdown["7. Shutdown"]

    Start --> Startup
    Startup --> Composition
    Composition --> Initialization
    Initialization --> Platform
    Platform --> Activation
    Activation --> Runtime
    Runtime --> Shutdown
    Shutdown --> End["✅ Engine Exit"]
```

### 🔄 Detaillierter Ablauf

```text
🚀 Application Start
        ↓
TKingEngine.Start()
        ↓
🧩 EngineBootstrap
        ↓
📦 Register Modules
        ↓
🏗️ Build
        ↓
⚙️ Config
        ↓
⚙️ Register Platform Services
        ↓
🔌 Wire
        ↓
✅ Validate
        ↓
🔄 Create EngineLoop
        ↓
🪟 window.Run()
        ↓
📡 Window Loaded
        ↓
🚀 Activate
        ↓
🔄 Runtime Registration
        ↓
🎮 Load Game Services
        ↓
🏃 Active Engine Runtime
        ↓
    PreTick
        ↓
      Tick
        ↓
   FixedTick
        ↓
    PostTick
        ↓
     Render
        ↓
   ↺ Next Frame
        ↓
🪟 Window Close
        ↓
🧹 Dispose Modules
        ↓
Renderer → Graphics → Cursor → Input → Window
        ↓
🧹 Dispose Runtime Registrations
        ↓
✅ Engine Shutdown Complete
```

---

# 🏛️ 13. Architectural Principles

Aus der aktuellen Struktur ergeben sich mehrere zentrale Architekturprinzipien.

### 🎯 Deterministische Composition

Die Engine wird in einer explizit definierten Reihenfolge aufgebaut.

Dadurch ist der Boot-Prozess nachvollziehbar und reproduzierbar.

### 🧩 Separation of Responsibilities

`EngineBootstrap`, `EngineOrchestrator`, `EngineLoop`, `EngineLifecycle` und die Module besitzen jeweils klar getrennte Aufgaben.

### 🔌 Dependency Injection through Contexts

Module erzeugen ihre Abhängigkeiten nicht eigenständig, sondern beziehen sie während der Composition über Contexts und Registries.

### 📡 Loose Runtime Coupling

Runtime-Kommunikation kann über Facades und den `IEventBus` erfolgen, wodurch direkte Abhängigkeiten reduziert werden.

### 🔄 Lifecycle-driven Architecture

Module werden nicht einfach erstellt und sofort verwendet.

Stattdessen durchlaufen sie definierte Zustände:

```text
Build
→ Config
→ Wire
→ Validate
→ Activate
→ Runtime
→ Dispose
```

### 🧹 Reverse Teardown

Ressourcen werden entgegen ihrer Aufbauabhängigkeiten freigegeben.

Dadurch bleiben benötigte unterliegende Ressourcen so lange verfügbar, wie höherliegende Systeme sie benötigen.

### 🧠 EngineLoop Abstraction

Der `EngineLoop` kennt keine konkreten Implementierungen der Spiel- oder Subsystemlogik.

Er arbeitet gegen Runtime-Verträge wie:

```text
IPreTickable
ITickable
IFixedTickable
IPostTickable
IRenderable
```

Dadurch bleibt der Loop unabhängig von konkreten Game- und Infrastrukturimplementierungen.

---

# ⚠️ 14. Architectural Observations

Die aktuelle Architektur besitzt einige Punkte, die langfristig relevant sein können.

### ⚠️ Hartcodierte Modulreihenfolge

Die Modulreihenfolge wird aktuell explizit definiert.

Eine automatische Dependency-Sortierung ist derzeit nicht vorhanden beziehungsweise nicht ersichtlich.

### ⚠️ Lifecycle Interface Boilerplate

Wenn Module mehrere Lifecycle-Interfaces implementieren müssen, können leere Methoden entstehen.

Beispielsweise:

```csharp
public void Build()
{
}
```

Hier sollte langfristig geprüft werden, ob die aktuelle Interface-Struktur tatsächlich den gewünschten Grad an Flexibilität bietet.

### ⚠️ Disposal Error Isolation

Eine Exception während des Disposal-Prozesses könnte verhindern, dass nachfolgende Module ebenfalls entsorgt werden.

Dies sollte insbesondere für Graphics- und Window-Ressourcen überprüft werden.

### ⚠️ Multi-Window Support

Der aktuelle Lifecycle ist stark an das zentrale `WindowModule` und dessen `Loaded`-/`OnClose`-Events gekoppelt.

Bei zukünftiger Unterstützung mehrerer Fenster müsste geprüft werden, ob diese Architektur weiterhin ausreicht.

### ⚠️ Thread Affinity

Der zentrale Lifecycle ist deterministisch und sequenziell ausgelegt.

Es findet keine automatische Verteilung der Lifecycle- oder Frame-Arbeit auf mehrere Threads statt.

Das bedeutet jedoch nicht, dass Spiele oder einzelne Subsysteme grundsätzlich keine eigenen Worker-Threads verwenden dürfen.

---

# 🔍 15. Relevant Code References

## 🚀 Engine Shell

**Namespace**

```text
TKingEngine.Root.Engine
```

**Wichtige Dateien**

```text
TKingEngine.Root/Engine/TKingEngine.cs
TKingEngine.Root/Engine/EngineBootstrap.cs
```

**Verantwortung**

Einstiegspunkt und Composition Root der Engine.

---

## 🎛️ Orchestration

**Namespace**

```text
TKingEngine.Core.Orchestrator
```

**Datei**

```text
TKingEngine.Core/Orchestrator/EngineOrchestrator.cs
```

**Verantwortung**

Orchestriert Modulregistrierung und Lifecycle-Phasen.

---

## 🔄 Runtime

**Namespaces**

```text
TKingEngine.Core.Loop
TKingEngine.Core.Lifecycle
```

**Dateien**

```text
TKingEngine.Core/Loop/EngineLoop.cs
TKingEngine.Core/Lifecycle/EngineLifecycle.cs
```

**Verantwortung**

Frame-Ausführung, Timing und Runtime-Manager.

---

## 🧩 Composition

**Namespaces**

```text
TKingEngine.Composition.Context.Modules
TKingEngine.Composition.Context.Services
TKingEngine.Composition.Lifecycle
```

**Wichtige Komponenten**

```text
IModule
IModuleContext
IServiceContext
ModuleContext
ServiceContext
Lifecycle Interfaces
```

---

## 📦 Engine Modules

**Namespace**

```text
TKingEngine.Root.Engine.Modules
```

**Aktuelle Module**

```text
WindowModule
InputModule
CursorModule
GraphicsModule
RendererModule
```

---

## ⚙️ Platform & Backend

**Namespaces**

```text
TKingEngine.Infrastructure.*
TKingEngine.Graphics.*
TKingEngine.Internal.*
```

**Typische Abstraktionen**

```text
IWindowBackend
IInputBackend
IGraphicsBackend
```

`IWindowBackend` und `IInputBackend` gehören zu Infrastructure; `IGraphicsBackend` gehört zur eigenständigen Graphics-Schicht.

---

# 🧭 16. Architectural Summary

Die TKE-Architektur lässt sich auf ein einfaches Modell reduzieren:

```text
🎮 Game
   ↓
🚀 TKingEngine
   ↓
🧩 EngineBootstrap
   ↓
🎛️ EngineOrchestrator
   ↓
📦 Modules
   ├──→ ⚙️ Infrastructure Platform Backends
   └──→ 🖌️ TKE.Graphics / Vulkan
```

Parallel dazu:

```text
🧩 EngineBootstrap
   ↓
🔄 EngineLoop
   ↓
🏃 EngineLifecycle
   ↓
🎮 Game + Runtime Managers
```

Damit existieren zwei miteinander verbundene, aber getrennte Verantwortungsbereiche:

### 🧩 Composition

```text
Bootstrap
   ↓
Orchestrator
   ↓
Modules
   ↓
Contexts / Services
```

### 🏃 Runtime

```text
EngineLoop
   ↓
EngineLifecycle
   ↓
Runtime Managers
   ↓
Game
```

Der zentrale Gedanke der Architektur ist damit:

> **Die Composition bestimmt, was existiert und wie es verbunden ist.  
> Der Lifecycle bestimmt, wann etwas aufgebaut, aktiviert, ausgeführt und zerstört wird.  
> Der EngineLoop bestimmt, wann Runtime-Arbeit stattfindet.**

Diese Trennung bildet das strukturelle Fundament der **TKingEngine**.

---
