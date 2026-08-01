# 🏛️ TKingEngine Architektur-Verfassung

Stand: 02.07.2026
Version: V3.3 - (Service Communication Layer Update)

Die Architektur definiert die erlaubten
Abhängigkeiten, Verantwortlichkeiten und
Lebenszyklen aller Engine-Komponenten.

Verstöße gegen diese Regeln gelten als
Architekturfehler.

## 🧠 Überblick

**TKingEngine** ist nach einem strikten Schichtenmodell aufgebaut.
Jede Schicht hat eine klar definierte Aufgabe und
darf nur bestimmte andere Schichten kennen.
Verstöße dagegen sind keine Stilfrage — sie brechen die Architektur.

| Ebene / Schicht    | Leitfrage                | Aufgabe                               |
|--------------------|--------------------------|---------------------------------------|
| 📦 Assets          | **WOHER**                | Asset-Pipeline                        |
| 🧱 Abstractions    | **WAS**                  | Verträge (Contracts)                  |
| 📜 Composition     | **WIE (Lifecycle-Form)** | Lifecycle-Vertrag & Register          |
| ⚙️ Core            | **WANN**                 | Herz der Engine                       |
| 🧩 Modules         | **WIE (Feature)**        | Bausteine der Engine                  |
| 🔌 Infrastructure  | **WOMIT**                | Übersetzer zu externer Technik        |
| 🚀 Root            | **WER**                  | Zünder / Composition Root             |
| 🎮 Game (CyA, ...) | **WARUM**                | Spiellogik                            |

---

## 📦 TKingEngine.Assets

> 🚧 Status: Klassen nicht implementiert
>
> Diese Schicht existiert architektonisch bereits,
> ist aber aktuell noch nicht implementiert.

**Assets** ist die eigenständige Pipeline für das Laden,
Cachen und Importieren von Engine-Ressourcen.

**Enthält:**
- `AssetLoader`
- `AssetCache`
- `TextureImporter`
- `ModelImporter`
- `ShaderLoader`
- Asset-Pipeline

**Kennt:**
- Abstractions ✅

**Nicht erlaubt:**
- Composition
- Core
- Modules
- Infrastructure (direkter Zugriff)
- Root
- Game-Logik

Module fragen Assets ausschließlich über Abstractions-Interfaces an (z. B. `IAssetHandle<T>`), nie über konkrete Importer-Klassen.

---

## 🧱 TKingEngine.Abstractions

> ✅ Status: Stabil

**Abstractions** enthält ausschließlich Verträge — keine Logik, keine Abhängigkeiten, keine konkreten Klassen.

**Erlaubt:**
- Interfaces (`IRenderer`, `IMesh`, `IShaderProgram`, ...)
- Events (reine Signaturen/Delegates, keine Verarbeitung)
- DTOs, Structs, Records (reine Datenstrukturen)
- Enums (`KeyCode`, `MouseButton`, ...)
- Abstrakte Basisklassen ohne Logik

**Nicht erlaubt:**
- Jegliche Logik
- Abhängigkeiten auf andere Engine-Schichten
- Konkrete Klassen oder Implementierungen

> Abstractions darf von keiner anderen Engine-Schicht wissen. Sie ist die Basis, auf der alle anderen aufbauen.

---

## 📜 TKingEngine.Composition

> ✅ Status: Stabil

**Composition** ist der generische Lifecycle-**Vertrag** der Engine. 
Hier wird **definiert**, was ein Modul lebensphasentechnisch können muss,
aber **nicht**, wie der Loop selbst läuft.

**Enthält:**

- Context:   `IModuleContext`, `ModuleContext`
- Services:  `IModuleServices`, `ModuleServices`
- Lifecycle: `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivateableModule`, `IRuntimeModule`, `IDisposableModule`
- Registry:  `ModuleRegistry`, `RuntimeRegistry`, `IModuleRegistry`, `IRuntimeRegistry`, `IModuleServiceRegistry`, `ModuleServiceRegistry`

**Kennt:**
- Abstractions ✅

**Nicht erlaubt:**
- Assets
- Composition
- Core
- Modules
- Infrastructure
- Root
- Game-Logik

**Warum eine eigene Schicht statt Teil von Core:
** Der Lifecycle-Vertrag ist eine *Form* (Interfaces + Registry-Mechanik), kein *Ablauf*.
Core nutzt diese Form, um den Loop zu treiben — aber die Form selbst gehört konzeptionell zu Abstractions-nahem Vertragsdenken,nicht zum Herzschlag der Engine.
Das trennt "was ein Lifecycle ist" von "wann er läuft".

**Der EINE offizielle Engine-Lifecycle, den Composition definiert:**

```
Build → Config → Wire → Validate → Activate → Runtime → Dispose
```

Dieser Lifecycle gehört ausschließlich den Engine-**Modulen**. Niemand sonst implementiert diese Interfaces vollständig — insbesondere nicht Backends (siehe Vulkan-Abschnitt) und nicht Sub-Strukturen innerhalb eines Moduls.

### Services — Kommunikations- und Bindungs-Layer

`IModuleServices` ist der **einzige erlaubte Kanal** zwischen Root und Infrastructure.
Root kennt Infrastructure-Typen **nicht direkt** — stattdessen registriert Root
konkrete Infrastructure-Factories über `IModuleServiceRegistry`, und Module fragen
diese Factories ausschließlich über das `IModuleServices`-Interface ab.


#### 📡 Service Flow Architektur

```text
Infrastructure
    ↓
Backend Services (Factories / Adapters)
    ↓
IModuleServices (Communication Layer)
    ↓
Resolvers (Backend Selection & Creation)
    ↓
ModuleContext (Runtime Binding Snapshot)
    ↓
Module / Manager (Runtime Logic)
```

#### ⚠️ Wichtige Eigenschaften von Services

✔ Dienste sind:
- temporär (nur Bootstrapping / Wire / Activate)
- Vermittlungsschicht
- Factory-Provider
- Resolver-Basis

#### ❌ Dienste sind NICHT:
- permanenter DI Container
- Runtime-State Holder
- Game-Logik Layer

#### 📜 Registry-System
- ModuleRegistry
- RuntimeRegistry
- ModuleServiceRegistry

---

## ⚙️ TKingEngine.Core

> ✅ Status: Stabil

**Core** ist das Herz der Engine — der Loop, die Zeit und der **Lifecycle-Antrieb** selbst.
Core beantwortet "Wie läuft eine Engine ab?", nicht "Welche Module hat diese konkrete Engine?".

**Verantwortlich für:**
- `EngineLifecycle`
- `EngineLoop`
- `EngineOrchestrator`
- Runtime
- Time
- `EngineContext`

**Kennt:**
- Abstractions ✅
- Composition ✅ *(der Lifecycle-Vertrag UND der Service-Vermittlungs-Vertrag, den der Orchestrator ausführt und durchreicht)*

**Nicht erlaubt:**
- Assets
- Core
- Modules
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET)
- Root
- Game-Logik

```csharp
// ✅ Erlaubt in Core
IModule module;
IBuildableModule lifecycle;

// ❌ Verboten in Core
WindowModule window; // Das ist Modules-Wissen, gehört nicht zu Core
```

> Core ist damit weiterhin das Gehirn der Engine — es treibt den Lifecycle aktiv (über den Orchestrator),
> kennt aber keine einzelne konkrete Modul-Klasse.

### Warum der EngineOrchestrator zu Core gehört

> Der `EngineOrchestrator` steuert Build → Wire → Validate → Activate → Runtime → Dispose.
> Das ist Lifecycle — und Lifecycle ist genau das, was Core per Definition verantwortet.
> Fachlich gehört der Orchestrator damit zu Core, nicht zu Root.

Der `EngineOrchestrator` in Core kennt also nur:
- Es gibt Module (über `IModule`)
- Es gibt Phasen (über die Composition-Interfaces)
- Es gibt eine Registry

Er kennt **nicht**, dass `WindowModule` oder `RendererModule` existieren.
Diese Registrierung passiert weiterhin in Root,
im Bootstrap-Bereich (siehe Root-Abschnitt) — der Orchestrator wird von dort aus mit bereits fertigen
`IModule`-Instanzen gefüttert (`orchestrator.Register(new WindowModule(...))`),
kennt aber selbst nur die Schnittstelle.

Der `EngineOrchestrator` reicht während der Activate-Phase ein `IModuleServices`
an jedes `IActivatableModule` weiter. Er kennt dabei nur die Schnittstelle,
nie die konkreten Infrastructure-Factories, die darin registriert sind.


---

## 🧩 TKingEngine.Modules

> ✅ Status: Stabil

**Modules** sind Engine-Features. Sie implementieren den von Composition vorgegebenen Lifecycle-Vertrag.

**Beispiele:**
- `WindowModule`
- `InputModule`
- `RendererModule`
- `CameraModule`
- `MeshModule`
- `TextureModule`
- `ShaderModule`
- `AudioModule`
- `PhysicsModule`

**Jedes Modul besitzt einen Manager.**
Der Manager enthält die eigentliche Modul-Logik:
- Zustände verwalten
- Daten weiterleiten
- Backend ansprechen (über Resolver)
- Runtime-Ereignisse verarbeiten

**Kennt:**
- Abstractions ✅

**Nicht erlaubt:**
- Assets
- Composition
- Core
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET — keine Ausnahmen)
- Root
- Game-Logik

> Modules = Feature-Logik auf Engine-Ebene, unabhängig von der konkreten Technik.
> Module kommunizieren über Abstractions und Events — nicht über konkrete Infrastruktur-Klassen.

---

## 🔌 TKingEngine.Infrastructure

> ✅ Status: Stabil

**Infrastructure** ist der Übersetzer zwischen Engine-Verträgen und externer Technik.
Sie implementiert die Interfaces aus Abstractions mit konkreten Bibliotheken — und enthält **sowohl** den Resolver **als auch** die Backends.
Beide gehören vollständig in diese Schicht, weil sie ausschließlich mit konkreter, austauschbarer Technik zu tun haben, nicht mit Engine-Feature-Logik.

**Kennt:**
- Abstractions ✅
- Externe Libraries (Vulkan- , OpenGL- , DX12 aka Silk.NET, Dateisystem, Audio, ...) ✅

**Nicht erlaubt:**
- Assets (DEBUG AUSNAHME)
- Composition
- Core
- Modules
- Root
- Game-Logik

```csharp
// ✅ Typisches Infrastructure-Muster
class OpenGLShaderProgram : IShaderProgram { ... }
class VulkanRendererBackend : IRendererBackend { ... }
class SilkNetWindow : IWindow { ... }
```

> Infrastructure = "Wie wird etwas umgesetzt." Sie kennt die Außenwelt, aber nicht den Rest der Engine.
> Infrastructure kommuniziert mit der restlichen Engine **ausschließlich indirekt**:
> Root erzeugt eine konkrete Infrastructure-Factory (z. B. `RendererBackendServices`)
> und registriert sie über `IModuleServiceRegistry` in Composition. Module greifen
> danach nur über `IModuleServices` und das zugehörige Abstractions-Interface
> (z. B. `IRendererBackendServices`) darauf zu — niemals über `new` auf den
> konkreten Infrastructure-Typ.

### Resolver

Der Resolver entscheidet, **welche konkrete Backend-Implementierung** verwendet wird.

```
RendererManager  (Modules)
    ↓
RendererResolver  (Infrastructure)
    ↓
Vulkan / DX12 / OpenGL  (Infrastructure)
```

Der Manager kennt **nur** den Resolver, niemals die konkrete API.
Der Resolver selbst kapselt die Auswahllogik (Konfiguration, Plattform-Fähigkeiten, Fallback-Strategie)
und liegt vollständig in Infrastructure — der Manager ruft über eine Abstractions-Schnittstelle hinein, kennt aber nicht, dass z. B. `VulkanBackend` existiert.

---

## 🚀 TKingEngine.Root

> ✅ Status: Stabil

**Root** ist der Zünder der Engine — der Composition Root.
Er ist die einzige Schicht, die alle anderen zusammenbringt und konkrete Implementierungen erzeugen darf.

**Kennt:**
- Assets ✅
- Abstractions ✅
- Composition ✅
- Core ✅
- Modules ✅

**Nicht erlaubt:**
- Infrastructure *(direkte Typ-Referenz/`new`)* — Root darf Infrastructure-Factories
  nur erzeugen und über `orchestrator.ServiceRegistry.Register<TAbstraction>(...)`
  in Composition registrieren. Root darf niemals einen konkreten Infrastructure-Typ
  an ein Module weiterreichen oder dort als Feldtyp verwenden.

> Root ist die einzige Stelle, an der alles zusammenkommt.
> Danach herrscht wieder Schichtentrennung.

### EngineBootstrap

`EngineBootstrap` ist der einzige Ort der gesamten Engine, der weiß,
dass `WindowModule`, `InputModule`, `RendererModule`, `CursorModule` usw. konkret existieren.
Er erzeugt diese Instanzen und reicht sie an den `EngineOrchestrator` weiter,
der sie nur noch über die Composition-Interfaces kennt und ausführt:

```csharp
var orchestrator = new EngineOrchestrator(...);

orchestrator.Register(new WindowModule(logger));
orchestrator.Register(new InputModule(logger));
orchestrator.Register(new CursorModule(logger));
orchestrator.Register(new RendererModule(logger));

orchestrator.Build();
```

Die Registrierung der konkreten Module-Instanzen lebt also direkt hier im Bootstrap — es gibt **keinen** separaten `Root.Modules`-Namespace mehr.

**Damit ergibt sich die Kernfrage klar beantwortet:**
- **Core** = *Wie läuft eine Engine ab?* (Lifecycle-Mechanik, kennt nur `IModule`)
- **Root** = *Welche Module hat diese konkrete Engine?* (kennt `WindowModule`, `RendererModule`, ...)

**Was Root nicht darf:**
- Game-Logik kennen

Root gibt nach der Initialisierung nur Interfaces oder Manager an die restliche Engine weiter — keine konkreten Klassen.

```csharp
// ✅ Root erzeugt konkret, gibt aber nur Interface weiter
IWindow window = new SilkNetWindow(config);

// ❌ Root gibt konkrete Klasse nach außen
SilkNetWindow window = new SilkNetWindow(config); // niemals so weitergeben
```

```csharp
// ✅ Root erzeugt Infrastructure-Factory, registriert sie aber nur über Composition
orchestrator.ServiceRegistry.Register<IRendererBackendServices>(
    new RendererBackendServices()
    );

// ❌ Root reicht Infrastructure-Typ direkt an ein Modul weiter
var renderer = new RendererModule(logger, eventBus, new RendererBackendServices()); // niemals so
```

### 🚨 Wichtige Lifecycle-Regel: Native Fenster-Zugriffe

Native Silk.NET-Objekte (window.CreateInput(), window.Native,
GPU-Context) existieren erst nach dem Load-Event, also erst in der Activate()-Phase — niemals in Wire().

- Regel: Wire() = nur konstruieren & verdrahten. Activate() = native Ressourcen anfassen.
- Lösung: Zentrale Lazy-Properties auf WindowModule:

```csharp
    public IWindowInputContext InputContext => inputContext ??= Facade.CreateInput();
    public INativeWindowHandle NativeHandle => nativeHandle ??= Facade.GetNativeHandle();
```

Andere Module greifen darauf nur aus ihrer eigenen Activate() zu — nie aus Wire().

---

## 🎮 Game (CyA, ...)

> 🧪 Status: Experimentell

**Das Game** kennt die Engine, aber die Engine kennt das Game nicht.

**Engine Module besitzen:**
Build, Config, Wire, Validate, Activate, Runtime, Dispose (über Composition-Interfaces)

**Kennt:**
- Abstractions ✅
- Assets (Produkt Dateien via Texturen, Shader) ✅
- Modules (als Facade) ✅
- Core — nur in seltenen, begründeten Ausnahmefällen ✅

**Nicht erlaubt:**
- Assets (direkter Zugriff — nur über Modules-Facade)
- Composition
- Infrastructure
- Root
- Engine-interne Implementierungsdetails

Die Engine weiß nichts von `CyA`, `Player`, `Quests`, `NPCs`, `Wettersystem`, `Chunksystem` oder spielspezifischer Gameplay-Logik.
Das ermöglicht, dieselbe Engine für mehrere Spiele zu verwenden.

---

## Architekturdiagramm

```mermaid
graph TD

    subgraph GAME_LAYER["Game Layer"]
        GAME[🎮 CyA]
    end

    subgraph ROOT_LAYER["Composition Root"]
        ROOT[🚀 EngineBootstrap]
    end

    subgraph ENGINE_LAYER["TKingEngine"]

        subgraph FEATURES["Feature Layer"]
            MODUL[🧩 Modules]
        end

        subgraph RUNTIME["Runtime Layer"]
            CORE[⚙️ Core]
            COMPO[📜 Composition]
        end

        subgraph PLATFORM["Platform Layer"]
            INFRA[🔌 Infrastructure]
            ASSET[📦 Assets]
        end

        subgraph FOUNDATION["Foundation"]
            ABSTR[🧱 Abstractions]
        end

    end

    GAME --> ROOT

    ROOT --> MODUL
    ROOT --> CORE
    ROOT --> COMPO
    ROOT -->|nur via Composition.Services registriert| INFRA
    ROOT --> ASSET

    MODUL --> ABSTR
    CORE --> ABSTR
    COMPO --> ABSTR
    INFRA --> ABSTR
    ASSET --> ABSTR
    
    %% =========================
    %% Styling
    %% =========================
    
    style GAME  fill:#1D5C3C,stroke:#7BD9A8,color:#7BD9A8

    style ASSET fill:#5C2D91,stroke:#C3A6F2,color:#C3A6F2
    style ABSTR fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style MODUL fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style CORE  fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style COMPO fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style INFRA fill:#993C1D,stroke:#F0997B,color:#F0997B
    style ROOT  fill:#3d1f0f,stroke:#a0522d,color:#c8845a
```

---

## Abhängigkeitsdiagramm

```mermaid
graph TD

    subgraph GAME_LAYER["GAME"]
        GAME[🎮 CyA / Game]
    end

    subgraph ROOT_LAYER["ROOT"]
        ROOT[🚀 EngineBootstrap]
    end

    subgraph ENGINE_LAYER["TKingEngine"]

        subgraph FEATURE_LAYER["Feature Layer"]
            MODUL[🧩 Modules]
        end

        subgraph RUNTIME_LAYER["Runtime Layer"]
            CORE[⚙️ Core]
            COMPO[📜 Composition]
        end

        subgraph PLATFORM_LAYER["Platform Layer"]
            INFRA[🔌 Infrastructure]
            ASSET[📦 Assets]
        end

        subgraph FOUNDATION_LAYER["Foundation Layer"]
            ABSTR[🧱 Abstractions]
        end

    end

    %% =========================
    %% Root
    %% =========================

    ROOT --> MODUL
    ROOT --> CORE
    ROOT --> COMPO
    ROOT -->|nur via Composition.Services registriert| INFRA
    ROOT --> ASSET

    %% =========================
    %% Engine Dependencies
    %% =========================

    MODUL --> COMPO
    MODUL --> ABSTR

    CORE --> COMPO
    CORE --> ABSTR

    COMPO --> ABSTR

    INFRA --> ABSTR
    ASSET --> ABSTR

    %% =========================
    %% Game
    %% =========================

    GAME --> MODUL
    GAME --> ABSTR

    %% =========================
    %% Styling
    %% =========================

    style GAME  fill:#1D5C3C,stroke:#7BD9A8,color:#7BD9A8

    style ASSET fill:#5C2D91,stroke:#C3A6F2,color:#C3A6F2
    style ABSTR fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style MODUL fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style CORE  fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style COMPO fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style INFRA fill:#993C1D,stroke:#F0997B,color:#F0997B
    style ROOT  fill:#3d1f0f,stroke:#a0522d,color:#c8845a
```

---

## Piplinediagramm

```mermaid
graph TD

    GAME[Game]

    MOD[Module]

    SER[Service]

    RES[Resolver]

    BACK[Backend]

    CONT[Context]

    SRC[Source Code]

    GAME --> MOD
    MOD --> SER
    SER --> RES
    RES --> BACK
    BACK --> CONT
    CONT --> SRC
```

---

## Kurzreferenz: Was darf was kennen?

| Schicht        | Abstractions | Composition | Core | Modules | Infrastructure | Assets | Root | Game |
|:--------------:|:--:|:---:|:--:|:--:|:---:|:--:|:--:|:---:|
| Abstractions   | ➖ | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Composition    | ✅ | ➖ | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Core           | ✅ | ✅ | ➖ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Modules        | ✅ | ✅ | ❌ | ➖ | ❌ | ❌ | ❌ | ❌ |
| Infrastructure | ✅ | ❌ | ❌ | ❌ | ➖ | ❌ | ❌ | ❌ |
| Assets         | ✅ | ❌ | ❌ | ❌ | ❌ | ➖ | ❌ | ❌ |
| Root           | ✅ | ✅ | ✅ | ✅ | (3) | ✅ | ➖ | ❌ |
|                |     |    |    |     |    |    |     |    |
| Game           | ✅ | ❌ | (1) | ✅ | ❌ | ✅ | (2) | ➖ |

(1) Game darf Core nur in begründeten Ausnahmefällen verwenden.

(2) Game darf Assets Textures verwenden. Engine darf Assets Logik verwenden per Abstraktion

(3) Root darf Infrastructure-Typen instanziieren, um sie als Factory zu
registrieren — greift aber selbst nie direkt auf sie zu und reicht sie nie
als konkreten Typ weiter. Der Zugriffspfad für Module läuft ausschließlich
über `Composition.Services` (`IModuleServices`).

---

## 📖 Glossar: Begriffe und ihre Bedeutung

| Begriff                 | Bedeutung | Darf eigenen Lifecycle haben? |
|:-----------------------:|:--|:--|
| **Module**              | Engine-Feature mit vollem Composition-Lifecycle (Build…Dispose) | ✅ Ja — voller Vertrag |
| **Manager**             | Enthält die Logik eines Moduls; verwaltet Zustand, leitet an Resolver/Backend weiter | ❌ Kein eigener Lifecycle-Vertrag, wird vom Modul gehalten |
| **Resolver**            | Wählt zur Laufzeit/Konfiguration die konkrete Backend-Implementierung aus — liegt vollständig in Infrastructure | ❌ Reine Auswahllogik |
| **Backend**             | Konkrete Infrastruktur-Implementierung einer externen API (Vulkan, DX12, OpenGL) | ⚠️ Nur die schmale Schnittstelle `Initialize/RenderFrame/Resize/Shutdown` — kein Composition-Interface |
| **Context**             | Reiner Zustands-/Handle-Container innerhalb eines Backends | ❌ Niemals — nur Daten |
| **Orchestrator**        | Trifft Reihenfolge-Entscheidungen zwischen unabhängigen Modulen; liegt in **Core**, kennt nur `IModule`, nicht die konkreten Modul-Klassen. Es gibt genau einen globalen Engine-Orchestrator. | ✅ Genau einmal in der Engine: `EngineOrchestrator` |
| **Service**             | Vermittelt den Zugriff zwischen Engine-Modulen und Infrastructure. Erstellt Resolver und kapselt den Einstiegspunkt zu konkreten Backends, ohne dass Module diese kennen müssen. | ❌ Kein eigener Lifecycle, keine Feature-Logik, keine Ownership von Engine-Ressourcen |
| **Service-Vermittlung** | Composition-Mechanismus (`IModuleServices`), über den Root Infrastructure-Factories registriert und Module sie typsicher abrufen, ohne Infrastructure direkt zu referenzieren | ❌ Kein eigener Lifecycle, reiner Lookup |

**Kernregel:** Es gibt genau **einen** Orchestrator in der gesamten Engine.
Jede Domäne, die intern komplex wird (Vulkan heute, potenziell Input,
Wettersystem oder Chunks später), bekommt **kein** zweites Orchestrator-/Modul-System,
sondern wird nach dem Schema **Manager → Resolver → Backend → Context → Source Code** strukturiert.

---

## 📖 Glossar: Emoji-Konventionen und ihre Bedeutung in den XML-Summary

Emojis in den XML-Kommentaren (`///`) sind funktionale Architektur-Marker.
Sie zeigen Entwicklern sofort beim Hovern im Code,
welche Rolle eine Komponente einnimmt und welche Schichten-Regeln für sie gelten.

| Emoji | Architektur-Rolle | Bedeutung & Funktion in der TKingEngine |
|:-:|:--|:--|
| 🧠 | **Architecture & Orchestration** | Kennzeichnet den globalen `EngineOrchestrator` (Core) oder Struktur-Manager, die übergreifende Ablaufentscheidungen treffen. |
| ⚙️ | **System Logic & Core Engine** | Markiert Kern-Logik und Backend-Engine-Systeme aus der **Core**-Schicht (z. B. `EngineLoop`, `Time`). |
| 📦 | **Data, State & Context** | Kennzeichnet reine Zustände und Datencontainer ohne Verhalten. (Z. B. DTOs in **Abstractions** oder die Vulkan/DX12-`Contexts` in **Infrastructure**). |
| 🔄 | **Pipeline & Lifecycle** | Signalisiert Komponenten, die aktiv am offiziellen Engine-Lifecycle teilnehmen (`Build` → `Dispose`), oder Teile der `Asset-Pipeline` sind. |
| 🩷 | **Lifecycle (Das Lebenszeichen)** | Signalisiert Komponenten und Phasen, die direkt den offiziellen Engine-Lifecycle durchlaufen (Build $\rightarrow$ Dispose). Es steht für das "Dasein" und die Existenzberechtigung eines Moduls. |
| 🐍 | **Pipeline & Datenfluss** | Kennzeichnet eine lineare, fließende Daten-Verarbeitungskette ohne starren Loop (z. B. die Asset-Pipeline beim Importieren, Laden oder Transformieren von Ressourcen). |
| 🔄 | **Updates & Processing Loop** | Markiert die kontinuierliche, sich wiederholende Ausführung zur Laufzeit (z. B. Frame-Updates, Input-Abfragen pro Frame oder Render-Loops innerhalb des EngineLoop).|
| 🚀 | **Runtime APIs & Composition Root** | Markiert den Zünder der Engine (`EngineBootstrap` in **Root**), kritische Fast-Paths oder performancerelevante Runtime-Schnittstellen. |
| 🧭 | **Navigation & Service-Routing** | Kennzeichnet die Service-Vermittlung (`IModuleServices`), API-Resolver oder Routing-Mechanismen zwischen Modulen und Infrastruktur. |
| ⌛ | **Frame Time & Delta** | Kennzeichnet dynamische Zeitmessung, variable Frame-Schritte (`Deltatime`), verstrichene CPU-Ticks oder das Handling einzelner Frames. |
| ⏱️ | **Fixed Time & Accumulation** | Markiert akkumulierte Zeitpuffer (`Accumulated time`) und den deterministischen, physikalischen Herzschlag der Engine (`Fixed Ticks`). |
| 🗺️ | **Mappings, Actions & Grids** | Kennzeichnet Eingabe-Zuweisungen (`Actionmaps`, `Mapping`), mathematische Rauschfunktionen (`Noise` für Chunks/Generierung) oder logische Daten-Karten. |
| 🔍 | **Search & Lookup** | Kennzeichnet Suchoperationen, Filterungen, das Finden von Modulen/Services in Registries oder Datei-Lookups in der Asset-Pipeline. |
|||
| ⚠️ | **Limitations & Critical Notes** | **Wichtiger Warnmarker:** Signaliert Architektur-Ausnahmen, Thread-Grenzen im Backend oder kritische Schichten-Restriktionen. |
| ♻️ | **Thread-Safe** | Signalisiert, dass eine Komponente oder Methode bedenkenlos von mehreren Threads gleichzeitig aufgerufen werden kann (z. B. zustandslose **Services** oder unveränderliche DTOs). |
| ⛔ | **Main Thread Only** | **Kritischer Marker:** Signalisiert, dass diese Komponente *nicht* thread-sicher ist und exklusiv auf einem bestimmten Thread (z. B. dem Engine-Main-Thread im `InputState`) aufgerufen werden muss. |
| 🔒 | **Internally Synchronized** | Kennzeichnet Komponenten, die intern über Locks, Mutexe oder atomare Operationen selbst für ihre Thread-Sicherheit sorgen (wichtig für zukünftige Synchronisationsgrenzen in **Managern** oder **Backends**). |
|||
| 🏗️ | **Phase 1 & 2: Build & Factory** | Markiert Konstruktion, `Create()`-Methoden, Fabriken (Factories) und die `Build`-Phase des Lifecycles (`IBuildableModule`). |
| 🔌 | **Phase 3: Wire & Bind** | Kennzeichnet das Verknüpfen und Zusammenstecken von Abhängigkeiten in der `Wire`-Phase (`IWireableModule`). |
| ✅ | **Phase 4: Validate & Check** | Markiert die Überprüfung von Konfigurationen und Systemzuständen in der `Validate`-Phase (`IValidatableModule`). |
| 🚀 | **Phase 5: Activate & Launch** | Signalisiert das Zünden und Starten der Systeme in der `Activate`-Phase (`IActivateableModule`) sowie Performance-Fast-Paths. |
| 🔁 | **Phase 6: Runtime & Processing** | Markiert den aktiven Herzschlag der Engine, Frame-Updates, kontinuierliche Verarbeitung und das `IRuntimeModule`. |
| 🧹 | **Phase 7: Dispose & Cleanup** | Kennzeichnet die kontrollierte Freigabe von Ressourcen, das Zerstören (`Destroy()`) und das `IDisposableModule`. |
|||
| 🧩 | **Module & Context** | Kennzeichnet konkrete Modul-Implementierungen (`IModule`, `Module`), deren Instanziierung oder den `ModuleContext`. |
| 📚 | **Module Collection & Registry** | Markiert die Auflistung aller Module, Meta-Module oder das zentrale Registrierungs-Verzeichnis (`ModuleRegistry`). |
| 🧷 | **Service & Vermittler** | Kennzeichnet eine zustandslose Hilfs- oder Transformations-Komponente (`IModuleServices`, `ModuleService`). |
| 🧺 | **Service Registry** | Markiert den Container, über den Root Infrastructure-Factories typsicher für die Module anmeldet (`IModuleServiceRegistry`). |
| 📊 | **Module Order & Metrics** | Signalisiert die Bestimmung, Sortierung oder Analyse der Modul-Reihenfolge innerhalb des Orchestrators. |
|||
| 📄 | **Names Properties** | Kennzeichnet Bezeichner- und Namens-Eigenschaften (z. B. `string Name`, `string Id`, Bezeichner von Modulen oder Ressourcen). |
| 📜 | **Registry & Register** | Markiert Registrierungs-Systeme, Anmelde-Funktionen oder Lookup-Tabellen (z. B. `ModuleRegistry`, `ServiceRegistry`). |
| 🔼 | **Enabled Flags (bool)** | Signalisiert Aktivierungs-Zustände (z. B. `bool IsEnabled`, `bool Active`) – Wert schaltet eine Funktion ein. |
| 🚩 | **Status Flags (bool)** | Kennzeichnet reine Zustandsabfragen und Prädikate (z. B. `bool IsValid`, `bool IsInitialized`, `bool IsRunning`). |
| 🔽 | **Disabled Flags (bool)** | Signalisiert Deaktivierungs- oder Sperr-Zustände (z. B. `bool IsDisabled`, `bool IsDisposed`) – Wert schaltet eine Komponente aus. |
|||
| ⌨️ | **Keyboard Input** | Kennzeichnet Klassen, Enums (z. B. `KeyCode`) oder Event-Strukturen, die exklusiv zur Tastatur-Verarbeitung gehören. |
| 🖱️ | **Mouse Input** | Kennzeichnet Maus-Interaktionen, Cursor-Zustände, Koordinaten-Konvertierungen und `MouseButton`-Enums. |
| 🎮 | **Game & High-Level Input** | Markiert Schnittstellen zur Gameplay-Logik (**Game-Layer** wie `CyA`) oder High-Level Gamepad- und Controller-Abstraktionen. |
| 🕹️ | **Joystick & Hardware-Axis** | Kennzeichnet dedizierte, hardwarenahe Joystick-Achsen, Flugsteuerungs-Peripherie oder alternative Eingabegeräte. |


Hier ist die passende Erweiterung für dein Regelwerk. Diese Emojis sind extrem wichtig, da sie Entwicklern beim Hovern im Code sofort signalisieren, wie sich eine Komponente oder Methode in Bezug auf **Parallelisierung und Multithreading** (passend zu deinen *Grundregeln für künftige Parallelisierung*) verhält.

---

### 🧵 Thread-Sicherheit & Nebenläufigkeit

Diese Emojis normieren die Thread-Garantien von Klassen und Methoden, um Race Conditions zu verhindern und Synchronisationsgrenzen (z. B. an den Backend- und Manager-Schichten) klar zu definieren.

| Emoji | Architektur-Rolle | Bedeutung & Funktion in der TKingEngine |
| --- | --- | --- |

---

## Grundregeln für künftige Parallelisierung *(Keine Implementierung)*

Multithreading, Hot Reload oder ein Job-/Task-System werden **nicht** jetzt implementiert.
Es wird aber bereits jetzt festgehalten, welche Regeln die Architektur einhalten muss,
damit eine spätere Parallelisierung möglich ist, ohne bestehende Schichtgrenzen zu verletzen.

Das ist die Verfassung der Engine — nicht die Gesetze für Polizei, Gerichte oder Straßenplanung.
Diese kommen später, aber die Verfassung muss schon heute verhindern, dass sich das Projekt selbst blockiert.

**Was hier bewusst NICHT dokumentiert wird:** Task System, Job System, Fiber Scheduler, Worker Threads, Work Stealing, ECS-Scheduler.
Das sind Lösungen für ein Problem, das die Engine noch nicht hat.
Sie würden heute nur zusätzliche, verfrühte Komplexität erzeugen.

**Was stattdessen gilt — sechs Regeln:**

### 👑 Regel 1 — Ownership

Jedes Objekt hat genau **einen** Besitzer.

```
VulkanBackend
 └─ besitzt VulkanDeviceContext

TextureManager
 └─ besitzt Texture
```

**Nicht erlaubt:** mehrere Stellen, die sich dieselbe Ressource teilen (`TextureManager ↔ RendererManager ↔ VulkanBackend` besitzen alle dieselbe Resource).
Das führt später unausweichlich zu Race Conditions.

### 🔒 Regel 2 — Keine fremden Daten verändern

Ein Modul darf nicht direkt interne Daten eines anderen Moduls verändern.

```
✅ InputModule  → sendet Event → CameraModule reagiert selbst
❌ InputModule  → camera.Position = ...
```

### 📡 Regel 3 — Kommunikation über Commands oder Events

Direkte Aufrufe über Modulgrenzen hinweg werden vermieden — Kommunikation läuft über Events/Commands.
Das ist die Grundlage, auf der Multithreading später aufbaut, ohne die Architektur umzubauen.

```
✅ Game → Event → Renderer verarbeitet Event
❌ Game → ruft Vulkan direkt auf
```

### 📦 Regel 4 — Contexts sind Datencontainer

Bereits etabliert (siehe Context-Abschnitt oben):
keine Logik,
keine Threads,
keine Ownership-Wechsel — nur Daten.

### 🧠 Regel 5 — Manager besitzen Zustand

Manager sind die natürliche zukünftige Synchronisationsgrenze.
`TextureManager` besitzt alle Texturen, `MeshManager` besitzt alle Meshes — dadurch ist für jede Ressource sofort erkennbar,
wer schreibend zugreifen darf.

### 🧵 Regel 6 — Backends sind Thread-Grenzen

Ab dem Backend beginnt die rein technische Welt.
Genau dort, und nirgendwo höher in der Pipeline,
dürfen später eigene Threads entstehen:

```
Game → Modules → Manager → Resolver → Backend
                                          │
                                          ├─ Render Thread
                                          ├─ Upload Thread
                                          └─ Present Thread
```

Der Rest der Engine muss davon nichts wissen — Threads sind Implementierungsdetail des Backends, nicht der Modul-Pipeline.

### Multithreading-Ziel (Langfristformulierung)

> Die Architektur muss so aufgebaut sein, dass zukünftige Parallelisierung möglich ist, ohne die bestehenden Schichtgrenzen zu verletzen.
> Ownership muss eindeutig sein.
> Kommunikation erfolgt über Events, Commands oder Abstractions-Verträge.
> Kein Modul darf implizit vom Thread-Modell eines anderen Moduls abhängig sein.

---

## 🌟 Langfristige VISION

### 🚀 Architekturziele

- ✅ Klare Ownership-Regeln
- ✅ Ein offizieller Engine-Lifecycle
- ✅ Strikte Layer-Grenzen

### 🔮 Zukunft

- DX12 Backend
- OpenGL Backend
- Asset Pipeline
- Hot Reload
- Multithreading


## 🌋 Vulkan ist kein Engine-Modul

Vulkan besitzt **keinen** Engine-Lifecycle,
**keinen** Engine-Orchestrator
und **keinen** Runtime-Registrierungsmechanismus.
Vulkan besitzt eine eigene, von der API selbst erzwungene,
starre Reihenfolge (Instance → Device → Surface → Swapchain → ...),
die sich fundamental von der freien Modul-Komposition der Engine unterscheidet.
Diese fremde Reihenfolge darf nicht in das Composition-Lifecycle-Pattern der Engine gepresst werden.

```
VulkanBackend
    ↓
Contexts
    ↓
Source Code
```

```
VulkanBackend
 ├─ VulkanDeviceContext
 ├─ VulkanSwapchainContext
 ├─ VulkanPipelineContext
 ├─ VulkanFrameContext
 ├─ VulkanResourceContext
 └─ VulkanSynchronizationContext
```

### 📦 Context

Ein Context besitzt **ausschließlich Zustand** — niemals Verhalten und niemals Lifecycle-Phasen.

**Beispiele für Inhalt:** `VkInstance`, `VkDevice`, `VkQueue`, `VkSwapchainKHR`, `VkCommandBuffer`, `VkFence`

**Ein Context besitzt explizit kein:**
Build, Wire, Validate, Activate, Runtime, Dispose als eigenständige, von außen aufrufbare Phasen.

> **Context = Zustand. Nicht Verhalten.**

Ein Context wird ausschließlich von seinem Owner (dem Backend) befüllt und gelesen. Er kann nicht "sich selbst bauen" oder unabhängig disposed werden — das verhindert, dass aus einem Context erneut ein verstecktes Orchestrator-Muster entsteht.

### ⚒️ Source Code

Die eigentliche Vulkan-Logik (Swapchain Creation, Pipeline Creation,
Command Recording, Synchronization, Presentation)
bleibt innerhalb der Infrastruktur,
typischerweise als private Methoden des jeweiligen Backends.
Diese Logik orientiert sich an den Regeln der jeweiligen API
(Vulkan, DX12, OpenGL) — nicht an den Engine-Modul-Regeln.
Eine 800-Zeilen-`Initialize()`-Methode wird in private Helper-Methoden derselben Klasse aufgeteilt (`BuildSwapchain(...)`, `BuildPipeline(...)`),
niemals in eigenständige Klassen mit eigenem Lifecycle-Interface.
