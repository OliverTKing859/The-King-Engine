---
Datum: 01.09.2026
Aktualisiert: 07.09.2026
Siehe auch:
  - "[[The King's Intelligents]]"
  - "[[Agent Roles System]]"
  - "[[Agent Rules System]]"
  - "[[Ticket System]]"
  - "[[TKI Agency Context]]"
Tags:
  - TKI
  - Agency
  - TKE
  - Context
Architektur: "5.0"
---

# ⚙️ TKE Context

## 🧭 Identity

**TKE (TKingEngine)** ist eine modulare Game Engine.

Die Engine trennt bewusst:

```text
Composition
    ↓
Lifecycle-Orchestrierung
    ↓
Runtime-Ausführung
```

Jeder Bereich besitzt eine eigene Verantwortung.

> **Die Engine soll wissen, was existiert, wann es existiert und wann es ausgeführt wird, ohne diese Verantwortlichkeiten unnötig miteinander zu vermischen.**

---

# 🏗️ Architecture

Die aktuelle Architektur basiert auf klar getrennten Layern.

```mermaid
flowchart TD
    Game["🎮 Game / Client"]

    Root["🚀 TKE.Root"]
    API["🎮 TKE.API"]
    Internal["🔒 TKE.Internal"]
    Composition["📜 TKE.Composition"]
    Core["⚙️ TKE.Core"]
    Modules["🧩 TKE.Modules"]
    Infrastructure["🛠️ TKE.Infrastructure"]
    Mathematics["📐 TKE.Mathematics"]
    Assets["🖼️ TKE.Assets"]
    Documentation["📚 TKE.Documentation"]
    Graphics["🖌️ TKE.Graphics"]

    Game --> API
    Game --> Root

    Root --> API
    Root --> Composition
    Root --> Core
    Root --> Modules
    Root --> Infrastructure
    Root --> Internal
    Root --> Mathematics
    Root --> Graphics

    Core --> API
    Core --> Composition
    Core --> Internal

    Composition --> API
    Composition --> Internal

    Modules --> API
    Modules --> Graphics
    Modules --> Internal

    Infrastructure --> Composition
    Infrastructure --> Graphics
    Infrastructure --> Internal
    Assets --> API
    Assets --> Internal

    API --> Mathematics

    Graphics --> API
    Graphics --> Mathematics

    Documentation
```

---

# 🧱 Layer Model

## 🎮 TKE.API

**Öffentliche Vertragsschicht der Engine.**

Enthält Verträge, die von externen Consumern wie Spielen oder Anwendungen benötigt werden.

```text
TKE.API
    → Public Contracts
    → Public Interfaces
    → External-facing abstractions
```

`TKE.API` beschreibt das **Was**, nicht das **Wie**.

### Regeln

- Keine konkreten Engine-Implementierungen.
    
- Nur tatsächlich benötigte öffentliche Verträge.
    
- `public` nur, wenn ein Consumer den Typ außerhalb der zuständigen Assembly benötigt.
    

---

## 🔒 TKE.Internal

**Interne Vertragsschicht der Engine.**

Sie ersetzt den internen Teil des früheren `TKE.Abstraction`-Layers.

```text
TKE.Internal
    → Internal Contracts
    → Internal Interfaces
    → Internal Engine Communication
```

`TKE.Internal` ist **keine zweite Public API**.

Es enthält Verträge, die für die interne Zusammenarbeit benötigt werden, aber nicht nach außen gehören.

### Grundregel

> Wenn ein Vertrag intern benötigt wird, aber kein Bestandteil der öffentlichen Engine-Schnittstelle ist, gehört er grundsätzlich nach `TKE.Internal`.

---

## 📜 TKE.Composition

**Vermittlungsschicht der Engine.**

Sie verbindet Module, Services und andere Engine-Komponenten.

```text
TKE.Composition
    → Modules
    → Services
    → Contexts
    → Component Binding
```

Composition besitzt keine eigene Game-Logik und ist nicht die zentrale Runtime.

### Grundregel

> Composition verbindet Komponenten, sie führt sie nicht dauerhaft aus.

---

## ⚙️ TKE.Core

**Zentrale Runtime- und Ausführungslogik.**

Core beantwortet:

> **„Wie läuft die Engine?“**

Enthält unter anderem:

```text
Time
Lifecycle
Frame
Loop
Orchestrator
Event Bus
Runtime Context
```

Core steuert:

```text
Initialization
    ↓
Frame Update
    ↓
Fixed Update
    ↓
Render
    ↓
Shutdown
```

Core ist **nicht** die öffentliche Engine-API.

---

## 🧩 TKE.Modules

**Konkrete funktionale Engine-Features.**

Aktuelle Module:

```text
WindowModule
InputModule
CursorModule
GraphicsModule
RendererModule
```

Module kapseln ihre eigene interne Funktionalität und kommunizieren über definierte Engine-Verträge.

### Grundregel

> Module enthalten konkrete Engine-Features, aber nicht die zentrale Engine-Orchestrierung.

---

## 🛠️ TKE.Infrastructure

**Schutzschicht zwischen TKE und externen Technologien.**

Infrastructure kapselt externe Bibliotheken und Plattformimplementierungen.

Aktuelle beziehungsweise geplante Technologien:

```text
Silk.NET
StbImageSharp
```

Beispiele:

```text
Window Backend
Input Backend
Cursor Backend
```

### Grundregel

> Externe APIs sollen nicht unnötig direkt in Core, Modules oder anderen Engine-Schichten verwendet werden.

Infrastructure ist die **Schutzmauer zwischen TKE und externen Technologien**.

---

## 📐 TKE.Mathematics

**Unabhängige mathematische Basisschicht.**

Beispiele:

```text
Vec2
Vec3
Vec4
Quat
Mat4x4

Plane
Frustum
Aabb
Ray
```

`TKE.Mathematics` besitzt keine Abhängigkeit auf andere TKE-Layer.

### Grundregel

> Mathematics darf nicht von höheren Engine-Schichten abhängig werden.

---

## 🖼️ TKE.Assets

**Zukünftiger Asset-Layer.**

Geplant für:

```text
Texture Loading
Model / Mesh Loading
Shader Loading
JSON Loading
Asset Registry
Asset Cache
Asset Paths
```

Assets sind für Ressourcenverwaltung zuständig, nicht für Runtime-Orchestrierung.

---

## 🖌️ TKE.Graphics

**Aktiver fundamentaler Graphics-Layer ab Architecture 5.0.**

Aktuelle Komponenten:

```text
Graphics Device
Rendering Context
Command Submission
Render Pipeline
Buffers
Shaders
Framebuffers
Swapchain
```

Backend-Status:

```text
Vulkan: aktiv
OpenGL: vorbereitet, nicht implementiert
Direct3D 12: vorbereitet, nicht implementiert
```

Graphics enthält backend-neutrale Surface-, Extent- und Frame-Daten, den Backend-Vertrag und die konkreten GPU-API-Implementierungen. Die Assembly referenziert nur `TKE.API` und `TKE.Mathematics`; sie kennt weder Infrastructure noch Window- oder Engine-Lifecycle-Typen.

---

## 🚀 TKE.Root

**Composition Root und äußerer Einstiegspunkt der Engine.**

Wichtige Komponenten:

```text
TKingEngine
EngineBootstrap
```

Root beantwortet:

> **„Wie wird aus den einzelnen Engine-Komponenten eine laufende Engine?“**

Root darf interne Komponenten zusammensetzen und konfigurieren.

Interne Implementierungen sollen dadurch jedoch nicht automatisch öffentlich werden.

Beispiel:

```csharp
public sealed class TKingEngine
{
    private readonly EngineLoop loop;

    internal TKingEngine(EngineLoop loop)
    {
        this.loop = loop;
    }

    public void Run() => loop.Run();
}
```

Extern sichtbar:

```text
TKingEngine
└── Run()
```

Intern:

```text
EngineLoop
EngineContext
Lifecycle Internals
Internal Modules
Internal Services
```

---

## 📚 TKE.Documentation

Reine Dokumentationsschicht.

Enthält:

```text
Architecture
Design Decisions
System Documentation
Technical References
```

Sie besitzt keinen Runtime-Code und beeinflusst die Engine-Ausführung nicht.

---

# 🔗 Dependency Principles

Die Layer besitzen bewusst definierte Abhängigkeiten.

Das wichtigste Modell:

```text
Game
 ↓
TKE.API + TKE.Root

TKE.Root
 ↓
Composition
Core
Modules
Infrastructure
Graphics
Internal
Mathematics

Core
 ↓
API
Composition
Internal

Modules
 ↓
API
Graphics
Internal

Infrastructure
 ↓
Composition
Graphics
Internal
External Technologies

Graphics
 ↓
API
Mathematics
Silk.NET Graphics APIs

API
 ↓
Mathematics
```

### ⚠️ Wichtig

Eine Assembly darf nicht einfach eine andere Schicht referenzieren, nur weil ein Typ dort verfügbar ist.

Vor einer neuen Abhängigkeit muss geprüft werden:

1. Ist die Abhängigkeit architektonisch notwendig?
    
2. Gehört der benötigte Vertrag wirklich in diese Schicht?
    
3. Sollte stattdessen `TKE.API` oder `TKE.Internal` verwendet werden?
    
4. Entsteht dadurch eine unerwünschte Rückabhängigkeit?
    

---

# 🧩 Composition Model

Die Engine wird über `EngineBootstrap` zusammengesetzt.

Aktuelle Modulreihenfolge:

```text
1. WindowModule
2. InputModule
3. CursorModule
4. GraphicsModule
5. RendererModule
```

Der Aufbau erfolgt phasenweise:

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

---

## 🏗️ Build

Das Modul erstellt seinen internen Zustand.

Beispiele:

```text
Managers
State Containers
Internal Data
Local Resources
```

Ein Modul soll hier grundsätzlich nur seinen eigenen Zustand aufbauen.

---

## ⚙️ Config

Konfiguration wird verarbeitet.

Mögliche Quellen:

```text
EngineConfig
XML
JSON
Startup Parameters
Subsystem Configuration
```

---

## 🔗 Service Registration

Benötigte Backend- und Plattform-Services werden registriert.

Beispiele:

```text
IWindowBackendServices
IInputBackendServices
ICursorBackendServices
```

Graphics verwendet keinen globalen Backend-Service oder Resolver. `GraphicsBackendFactory` wird in der Composition Root direkt an `GraphicsModule` uebergeben.

---

## 🔌 Wire

Abhängigkeiten werden aufgelöst.

Module können andere Module über den `ModuleContext` beziehen.

```csharp
var window = context.Get<WindowModule>();
```

Backend-Services werden über den Service-Kontext bezogen.

```csharp
var backend = services.Get<IInputBackendServices>();
```

---

## ✅ Validate

Der vorbereitete Zustand wird überprüft.

Beispiele:

```text
Dependencies vorhanden
Configuration gültig
Internal State konsistent
Module bereit zur Aktivierung
```

Bei fehlgeschlagener Validierung darf die Engine nicht regulär starten.

---

# 🔄 Lifecycle Model

Nach erfolgreicher Pre-Runtime-Initialisierung beginnt die Runtime-Aktivierung.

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
 ↓
Activate
 ↓
Runtime
 ↓
Dispose
```

### 🚀 Activate

Operative Ressourcen werden erzeugt oder aktiviert.

Beispiele:

```text
Input Hardware
Graphics Backend
Graphics Surface
Runtime Resources
```

Activation bedeutet noch nicht, dass regelmäßige Frame-Ausführung stattfindet. Im aktuellen Graphics-Pfad bindet `GraphicsModule.Activate` die neutrale Surface-Beschreibung; GPU-Ressourcen entstehen erst in `GraphicsManager.Initialize`.

---

# 🏃 Runtime Model

Der `EngineLoop` kennt keine konkreten Module.

Er arbeitet gegen Runtime-Verträge.

```text
IPreTickable
ITickable
IFixedTickable
IPostTickable
IRenderable
```

Ein Frame folgt grundsätzlich:

```text
PreTick
   ↓
Tick
   ↓
FixedTick
   ↓
PostTick
   ↓
Render
```

Der EngineLoop orchestriert die Reihenfolge.

Die eigentliche Arbeit wird von registrierten Runtime-Komponenten durchgeführt.

---

# 📡 Communication

Für unterschiedliche Kommunikationsprobleme existieren unterschiedliche Mechanismen.

```text
ModuleContext
    → Module Dependency Access

ServiceContext / ServiceRegistry
    → Backend / Service Access

IEventBus
    → Loose Runtime Communication

IRuntimeRegistry
    → Runtime Registration

EngineLoop
    → Deterministic Runtime Execution
```

Diese Mechanismen sollen nicht beliebig miteinander vermischt werden.

Graphics-Resizes verwenden keinen EventBus-Pfad. Window-Extents laufen als `FrameContext` über `RendererManager` und `GraphicsFrame` zum `GraphicsManager`.

---

# 🏛️ Module Model

Ein Modul ist eine eigenständige Engine-Komponente.

Ein Modul kann intern beispielsweise besitzen:

```text
Module
├── Managers
├── State
├── Backend
└── Internal Services
```

Das Modul besitzt die Lifetime seiner eigenen internen Komponenten.

Ein Modul besitzt **nicht** die Lifetime eines anderen Moduls.

Beispiel:

```text
Module A
├── owns → Manager A
├── owns → Backend A
└── accesses → Module B

Module A
└── ✕ darf Module B nicht disposen
```

---

# 🧹 Ownership & Disposal

Ownership muss eindeutig sein.

Grundregel:

> **Wer eine Ressource erzeugt und besitzt, ist grundsätzlich für deren Lifetime verantwortlich.**

Der Engine-Orchestrator verwaltet die Lifetime der Module.

Module verwalten ihre eigenen internen Komponenten.

Der Shutdown erfolgt grundsätzlich entgegengesetzt zur Aufbauabhängigkeit.

Aktuell:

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

Das Window darf nicht zerstört werden, solange abhängige Systeme wie Graphics noch dessen Ressourcen benötigen.

---

# 🔐 Visibility Model

TKE unterscheidet bewusst zwischen:

```text
public
internal
InternalsVisibleTo
```

### `public`

Nur für tatsächliche externe Verträge.

### `internal`

Für Implementierungsdetails innerhalb einer Assembly.

### `InternalsVisibleTo`

Gezielter Zugriff auf interne Typen durch ausgewählte Engine-Assemblies.

Beispiele:

```text
TKE.Internal
    → TKE.Modules
    → TKE.Infrastructure
    → TKE.Root

TKE.Core
    → TKE.Root

TKE.Modules
    → TKE.Root

TKE.Infrastructure
    → TKE.Root

TKE.Graphics
    → TKE.Modules
    → TKE.Root
```

> `InternalsVisibleTo` ist kein Ersatz für eine normale Architekturabhängigkeit.

---

# 🧭 Architectural Rules

Bei Änderungen an TKE sind insbesondere folgende Prinzipien zu beachten:

### 1. Separation of Responsibilities

Composition, Lifecycle und Runtime-Ausführung dürfen nicht unnötig vermischt werden.

### 2. Explicit Dependencies

Abhängigkeiten müssen bewusst und nachvollziehbar sein.

### 3. API Minimalism

Nicht jeder Typ und nicht jedes Member muss `public` sein.

### 4. Internal Contracts

Interne Kommunikation gehört nach Möglichkeit nach `TKE.Internal`.

### 5. Infrastructure Isolation

Externe Technologien sollen hinter der zuständigen Schicht gekapselt werden. Plattformtechnologien liegen in Infrastructure; Graphics-APIs wie Vulkan liegen hinter den Backend-Abstraktionen von `TKE.Graphics`.

### 6. Module Ownership

Ein Modul besitzt seine eigenen Ressourcen, nicht die Ressourcen anderer Module.

### 7. Deterministic Runtime

Der Runtime-Ablauf soll nachvollziehbar und definiert bleiben.

### 8. No Unnecessary Architecture

Neue Abstraktionen, Layer oder Abhängigkeiten sollen nicht nur eingeführt werden, weil sie technisch möglich sind.

> **Architektur soll ein Problem lösen, nicht zusätzliche Komplexität erzeugen.**

---

# 🤖 Agency Guidance

Dieser Kontext dient der Agency als **kompakte technische Grundlage**.

Er ersetzt nicht die vollständige TKE-Dokumentation.

Wenn ein Ticket einen Bereich betrifft, dessen genaue Regeln oder Implementierung nicht aus diesem Kontext hervorgehen, muss die Agency die entsprechende TKE-Dokumentation und den tatsächlichen Repository-Zustand prüfen.

```text
TKE Context
    ↓
Grundverständnis

TKE Documentation
    ↓
Detailliertes Wissen

Repository
    ↓
Tatsächlicher aktueller Zustand
```

### ⚠️ Source of Truth

Bei Widersprüchen gilt grundsätzlich:

```text
Aktueller Repository-Zustand
        ↓
Aktuelle technische Dokumentation
        ↓
TKE Context
```

Der Context ist eine **komprimierte Arbeitsgrundlage**, keine eigenständige Quelle für technische Implementierungsdetails.

---

# 🧱 TKE in einem Satz

> **TKE ist eine modulare Game Engine, deren Architektur Composition, Lifecycle-Orchestrierung und Runtime-Ausführung bewusst voneinander trennt und öffentliche, interne sowie externe technische Grenzen klar voneinander abgrenzt.**

---
