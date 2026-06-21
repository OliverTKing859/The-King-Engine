# TKingEngine — Architektur (v3.0)

## Überblick

TKingEngine ist nach einem strikten Schichtenmodell aufgebaut. Jede Schicht hat eine klar definierte Aufgabe und darf nur bestimmte andere Schichten kennen. Verstöße dagegen sind keine Stilfrage — sie brechen die Architektur.

Gegenüber v2 wurden zwei strukturelle Probleme behoben:

1. **Module kannten Core** — das war nie nötig und hat die Grenze zwischen "Herz der Engine" und "Engine-Feature" verwischt.
2. **Vulkan hatte sich zu einem zweiten Orchestrator-/Modulsystem entwickelt** — ein Lifecycle-Baum innerhalb des Lifecycle-Baums. Vulkan ist kein Modul, sondern reine Infrastruktur mit einer starren, von der API erzwungenen Reihenfolge.

Daraus resultiert eine neue Schicht: **`TKingEngine.Composition`** — der generische Lifecycle-Vertrag, den vorher Core implizit mitgetragen hat. Außerdem wurde die Pipeline zwischen Modul und Infrastruktur um **Manager → Resolver → Backend → Context** präzisiert, und **`TKingEngine.Assets`** wurde als eigene Schicht für die Asset-Pipeline ausgegliedert.

| Schicht | Frage | Kurzformel |
|---|---|---|
| Abstractions | WAS | Verträge (Contracts) |
| Composition | WIE (Lifecycle-Form) | Lifecycle-Vertrag & Registry |
| Core | WANN | Herz der Engine (Loop & Zeit) |
| Modules | WIE (Feature) | Bausteine der Engine |
| Infrastructure | WOMIT | Übersetzer zu externer Technik |
| Assets | WOHER | Asset-Pipeline |
| Root | WER | Zünder / Composition Root |
| Game (CyA, ...) | WARUM | Spiellogik |

---

## Abstractions

Abstractions enthält ausschließlich Verträge — keine Logik, keine Abhängigkeiten, keine konkreten Klassen.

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

Abstractions darf von keiner anderen Engine-Schicht wissen. Sie ist die Basis, auf der alle anderen aufbauen.

---

## Composition *(neu in v3.0)*

Composition ist der generische Lifecycle-**Vertrag** der Engine — losgelöst von Core. Hier wird **definiert**, was ein Modul lebensphasentechnisch können muss, aber **nicht**, wie der Loop selbst läuft (das bleibt Core).

**Enthält:**
- Context: `IModuleContext`, `ModuleContext`
- Lifecycle: `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivateableModule`, `IRuntimeModule`, `IDisposableModule`
- Registry: `ModuleRegistry`, `RuntimeRegistry`, `IModuleRegistry`, `IRuntimeRegistry`

**Kennt:**
- Abstractions ✅

**Nicht erlaubt:**
- Core, Modules, Infrastructure, Assets, Root, Game

**Warum eine eigene Schicht statt Teil von Core:** Der Lifecycle-Vertrag ist eine *Form* (Interfaces + Registry-Mechanik), kein *Ablauf*. Core nutzt diese Form, um den Loop zu treiben — aber die Form selbst gehört konzeptionell zu Abstractions-nahem Vertragsdenken, nicht zum Herzschlag der Engine. Das trennt "was ein Lifecycle ist" von "wann er läuft".

**Der EINE offizielle Engine-Lifecycle, den Composition definiert:**

```
Build → Config → Wire → Validate → Activate → Runtime → Dispose
```

Dieser Lifecycle gehört ausschließlich den Engine-**Modulen**. Niemand sonst implementiert diese Interfaces vollständig — insbesondere nicht Backends (siehe Vulkan-Abschnitt) und nicht Sub-Strukturen innerhalb eines Moduls.

---

## Core

Core ist das Herz der Engine — der Loop, die Zeit und der **Lifecycle-Antrieb** selbst. Core beantwortet "Wie läuft eine Engine ab?", nicht "Welche Module hat diese konkrete Engine?".

**Verantwortlich für:**
- `EngineLifecycle`
- `EngineLoop`
- `EngineOrchestrator` *(verschoben aus Root, siehe Begründung unten)*
- Runtime
- Time
- `EngineContext`

**Kennt:**
- Abstractions ✅
- Composition ✅ *(der Lifecycle-Vertrag, den der Orchestrator ausführt)*

**Nicht erlaubt:**
- Modules ❌ *(weiterhin verboten — Core kennt keine konkrete Modul-Klasse wie `WindowModule`)*
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET)
- Assets
- Root
- Game-Logik

```csharp
// ✅ Erlaubt in Core
IModule module;
IBuildableModule lifecycle;

// ❌ Verboten in Core
WindowModule window; // Das ist Modules-Wissen, gehört nicht zu Core
```

### Warum der EngineOrchestrator zu Core gehört

Der `EngineOrchestrator` steuert Build → Wire → Validate → Activate → Runtime → Dispose. Das ist Lifecycle — und Lifecycle ist genau das, was Core per Definition verantwortet. Fachlich gehört der Orchestrator damit zu Core, nicht zu Root.

**Wichtige Trennung dabei:** Der bisherige `EngineOrchestrator` hatte zwei Rollen gleichzeitig — Lifecycle-Steuerung **und** Composition Root (`Add(new WindowModule(...))` etc.). Diese beiden Rollen gehören logisch nicht zusammen:

- **Lifecycle-Steuerung** (Phasen durchlaufen, Registry abarbeiten) → **Core**, über den Orchestrator
- **Wissen, welche konkreten Module existieren** (`WindowModule`, `RendererModule`, `InputModule`, ...) → bleibt **Root**

Der `EngineOrchestrator` in Core kennt also nur:
- Es gibt Module (über `IModule`)
- Es gibt Phasen (über die Composition-Interfaces)
- Es gibt eine Registry

Er kennt **nicht**, dass `WindowModule` oder `RendererModule` existieren. Diese Registrierung passiert weiterhin in Root, im Bootstrap-Bereich (siehe Root-Abschnitt) — der Orchestrator wird von dort aus mit bereits fertigen `IModule`-Instanzen gefüttert (`orchestrator.Register(new WindowModule(...))`), kennt aber selbst nur die Schnittstelle.

Core ist damit weiterhin das Gehirn der Engine — es treibt den Lifecycle aktiv (über den Orchestrator), kennt aber keine einzelne konkrete Modul-Klasse.

---

## Modules

Modules sind Engine-Features. Sie implementieren den von Composition vorgegebenen Lifecycle-Vertrag.

**Beispiele:**
`WindowModule`, `InputModule`, `RendererModule`, `CameraModule`, `MeshModule`, `TextureModule`, `ShaderModule`, `AudioModule`, `PhysicsModule`

**Module besitzen:**
Build, Config, Wire, Validate, Activate, Runtime, Dispose (über Composition-Interfaces)

**Jedes Modul besitzt einen Manager.** Der Manager enthält die eigentliche Modul-Logik:
- Zustände verwalten
- Daten weiterleiten
- Backend ansprechen (über Resolver, siehe unten)
- Runtime-Ereignisse verarbeiten

```
RendererModule
    ↓
RendererManager
```

### Manager vs. Service

Nicht jede Logik-Klasse ist ein Manager. Die Unterscheidung ist wichtig für spätere Ownership-Klarheit:

**Manager** besitzt Zustand — er verwaltet etwas dauerhaft:

```csharp
public sealed class TextureManager
{
    private readonly Dictionary<TextureId, Texture> textures;

    public Texture Load(...) { ... }
}
```

**Service** besitzt keinen oder kaum Zustand — er erledigt eine Aufgabe und gibt das Ergebnis zurück, ohne es zu besitzen:

```csharp
public sealed class TextureImporterService
{
    public TextureData Import(string path)
    {
        ...
    }
}
```

`TextureImporterService` importiert Texturdaten, verwaltet aber keine Texturen — das bleibt Aufgabe des `TextureManager`. Services sind die natürlichen Bausteine für reine Transformationen (Import, Konvertierung, Berechnung) und werden in der Regel ohne eigenen Lifecycle-Vertrag instanziiert, oft sogar zustandslos und beliebig oft aufrufbar.

**Kennt:**
- Abstractions ✅
- Composition ✅ *(um die Lifecycle-Interfaces zu implementieren)*

**Nicht erlaubt:**
- Core ❌ *(Module brauchen Core nicht — sie werden von Core/EngineOrchestrator aufgerufen, nicht umgekehrt; diese Abhängigkeit war in v2 unnötig und wird gestrichen)*
- Infrastructure (kein Vulkan, kein OpenGL, kein Silk.NET — keine Ausnahmen)
- Assets (Module fragen Assets über Abstractions-Interfaces an, nicht direkt)
- Root
- Game-Logik

Modules = Feature-Logik auf Engine-Ebene, unabhängig von der konkreten Technik. Module kommunizieren über Abstractions und Events — nicht über konkrete Infrastruktur-Klassen.

---

## Infrastructure

Infrastructure ist der Übersetzer zwischen Engine-Verträgen und externer Technik. Sie implementiert die Interfaces aus Abstractions mit konkreten Bibliotheken — und enthält **sowohl** den Resolver **als auch** die Backends. Beide gehören vollständig in diese Schicht, weil sie ausschließlich mit konkreter, austauschbarer Technik zu tun haben, nicht mit Engine-Feature-Logik.

**Kennt:**
- Abstractions ✅
- Externe Libraries (Vulkan, OpenGL, DX12, Silk.NET, Dateisystem, Audio, ...) ✅

**Nicht erlaubt:**
- Composition, Core, Modules, Assets, Root, Game-Logik

### Resolver

Der Resolver entscheidet, **welche konkrete Backend-Implementierung** verwendet wird.

```
RendererManager  (Modules)
    ↓
RendererResolver  (Infrastructure)
    ↓
Vulkan / DX12 / OpenGL  (Infrastructure)
```

Der Manager kennt **nur** den Resolver, niemals die konkrete API. Der Resolver selbst kapselt die Auswahllogik (Konfiguration, Plattform-Fähigkeiten, Fallback-Strategie) und liegt vollständig in Infrastructure — der Manager ruft über eine Abstractions-Schnittstelle hinein, kennt aber nicht, dass z. B. `VulkanBackend` existiert.

### Backend

Jedes Backend implementiert denselben schmalen Vertrag — unabhängig davon, wie komplex die zugrunde liegende API intern ist:

```csharp
public sealed class VulkanBackend
{
    public void Initialize();
    public void RenderFrame();
    public void Resize();
    public void Shutdown();
}
```

`DX12Backend`, `OpenGLBackend` folgen demselben Vertrag. Nach außen ist jedes Backend für den Resolver/Manager identisch zu bedienen.

### Wichtige Erkenntnis: Vulkan ist kein Engine-Modul

Vulkan besitzt **keinen** Engine-Lifecycle, **keinen** Engine-Orchestrator und **keinen** Runtime-Registrierungsmechanismus. Vulkan besitzt eine eigene, von der API selbst erzwungene, starre Reihenfolge (Instance → Device → Surface → Swapchain → ...), die sich fundamental von der freien Modul-Komposition der Engine unterscheidet. Diese fremde Reihenfolge darf nicht in das Composition-Lifecycle-Pattern der Engine gepresst werden — das hat in v2 zum "zweiten Orchestrator" geführt.

**Statt** (v2, verworfen):
```
VulkanOrchestrator
    ↓
VulkanModule
    ↓
SubModule   (jeweils mit vollem Lifecycle-Interface)
```

**wird verwendet** (v3.0):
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

### Context

Ein Context besitzt **ausschließlich Zustand** — niemals Verhalten und niemals Lifecycle-Phasen.

**Beispiele für Inhalt:** `VkInstance`, `VkDevice`, `VkQueue`, `VkSwapchainKHR`, `VkCommandBuffer`, `VkFence`

**Ein Context besitzt explizit kein:**
Build, Wire, Validate, Activate, Runtime, Dispose als eigenständige, von außen aufrufbare Phasen.

> **Context = Zustand. Nicht Verhalten.**

Ein Context wird ausschließlich von seinem Owner (dem Backend) befüllt und gelesen. Er kann nicht "sich selbst bauen" oder unabhängig disposed werden — das verhindert, dass aus einem Context erneut ein verstecktes Orchestrator-Muster entsteht.

### Source Code

Die eigentliche Vulkan-Logik (Swapchain Creation, Pipeline Creation, Command Recording, Synchronization, Presentation) bleibt innerhalb der Infrastruktur, typischerweise als private Methoden des jeweiligen Backends. Diese Logik orientiert sich an den Regeln der jeweiligen API (Vulkan, DX12, OpenGL) — nicht an den Engine-Modul-Regeln. Eine 800-Zeilen-`Initialize()`-Methode wird in private Helper-Methoden derselben Klasse aufgeteilt (`BuildSwapchain(...)`, `BuildPipeline(...)`), niemals in eigenständige Klassen mit eigenem Lifecycle-Interface.

---

## Assets *(neu in v3.0)*

Assets ist die eigenständige Pipeline für das Laden, Cachen und Importieren von Engine-Ressourcen — vorher implizit über Module/Infrastructure verteilt, jetzt als eigene Schicht ausgegliedert.

**Enthält:**
`AssetLoader`, `AssetCache`, `TextureImporter`, `ModelImporter`, `ShaderLoader`, Asset-Pipeline

**Kennt:**
- Abstractions ✅

**Nicht erlaubt:**
- Composition, Core, Modules, Infrastructure (direkter Zugriff), Root, Game-Logik

Module fragen Assets ausschließlich über Abstractions-Interfaces an (z. B. `IAssetHandle<T>`), nie über konkrete Importer-Klassen.

---

## Root

Root ist der Zünder der Engine — der Composition Root. Er ist die einzige Schicht, die alle anderen zusammenbringt und konkrete Implementierungen erzeugen darf.

**Kennt:**
- Abstractions ✅
- Composition ✅
- Core ✅
- Modules ✅
- Infrastructure ✅
- Assets ✅

### EngineBootstrap

`EngineBootstrap` ist der einzige Ort der gesamten Engine, der weiß, dass `WindowModule`, `InputModule`, `RendererModule`, `CursorModule` usw. konkret existieren. Er erzeugt diese Instanzen und reicht sie an den `EngineOrchestrator` (liegt in Core) weiter, der sie nur noch über die Composition-Interfaces kennt und ausführt:

```csharp
var orchestrator = new EngineOrchestrator(...);

orchestrator.Register(new WindowModule(logger));
orchestrator.Register(new InputModule(logger));
orchestrator.Register(new CursorModule(logger));
orchestrator.Register(new RendererModule(logger));

orchestrator.Build();
```

Die Registrierung der konkreten Module-Instanzen lebt also direkt hier im Bootstrap — es gibt **keinen** separaten `Root.Modules`-Namespace mehr. Was vorher als eigene Klassen-Sammlung unter `Root.Modules` existierte, ist jetzt Teil von `EngineBootstrap` selbst: Erzeugen, Registrieren, an den Orchestrator übergeben — alles an einer Stelle.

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

Root ist die einzige Stelle, an der alles zusammenkommt. Danach herrscht wieder Schichtentrennung.

---

## Game (CyA, ...)

Das Game kennt die Engine, aber die Engine kennt das Game nicht.

**Kennt:**
- Abstractions ✅
- Modules (als Facade) ✅
- Core — nur in seltenen, begründeten Ausnahmefällen ✅

**Nicht erlaubt:**
- Composition
- Infrastructure
- Assets (direkter Zugriff — nur über Modules-Facade)
- Root
- Engine-interne Implementierungsdetails

Die Engine weiß nichts von CyA, Player, Quests, NPCs, Wetter, Chunks oder spielspezifischer Gameplay-Logik. Das ermöglicht, dieselbe Engine für mehrere Spiele zu verwenden.

---

## Vollständige Pipeline (Top-Down)

```
Game
    ↓
TKingEngine.Root  (EngineBootstrap erzeugt & registriert konkrete Module)
    ↓
TKingEngine.Core  (EngineOrchestrator treibt den Lifecycle)
    ↓
Engine Modules
    ↓
Manager
    ↓
TKingEngine.Infrastructure (Resolver wählt Backend)
    ↓
Backend
    ↓
Backend Contexts
    ↓
Source Code
```

---

## Sichtbarkeitsregel *(neu in v3.0)*

```
internal standardmäßig
public nur bei Bedarf — und begründet
```

Diese Regel ist Teil der Enforcement-Strategie: Sie verhindert, dass aus Versehen Klassen einer Schicht von einer Schicht erreichbar sind, die sie laut Layer-Regeln nicht kennen dürfte.

---

## Abhängigkeitsdiagramm

```mermaid
graph TD
    G[CyA / GAME]
    TKMR[TKingEngine.Root]
    TKEC[TKingEngine.Core]
    TKECMP[TKingEngine.Composition]
    TKEM[TKingEngine.Modules]
    TKEI[TKingEngine.Infrastructure]
    TKEAS[TKingEngine.Assets]
    TKEA[TKingEngine.Abstractions]

    G --> TKEM
    G --> TKEC

    TKMR --> TKEA
    TKMR --> TKECMP
    TKMR --> TKEC
    TKMR --> TKEM
    TKMR --> TKEI
    TKMR --> TKEAS

    TKEC --> TKEA
    TKEC --> TKECMP

    TKECMP --> TKEA

    TKEM --> TKEA
    TKEM --> TKECMP

    TKEI --> TKEA

    TKEAS --> TKEA

    style G      fill:#0F6E56,stroke:#5DCAA5,color:#5DCAA5
    style TKMR   fill:#3d1f0f,stroke:#a0522d,color:#c8845a
    style TKEM   fill:#185FA5,stroke:#85B7EB,color:#85B7EB
    style TKEC   fill:#3C3489,stroke:#AFA9EC,color:#AFA9EC
    style TKECMP fill:#5C2D91,stroke:#C3A6F2,color:#C3A6F2
    style TKEA   fill:#7a0000,stroke:#E24B4A,color:#F88B8A
    style TKEI   fill:#993C1D,stroke:#F0997B,color:#F0997B
    style TKEAS  fill:#1D5C3C,stroke:#7BD9A8,color:#7BD9A8
```

---

## Kurzreferenz: Was darf was kennen?

| Schicht | Abstractions | Composition | Core | Modules | Infrastructure | Assets | Root | Game |
|---|---|---|---|---|---|---|---|---|
| Abstractions | — | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Composition | ✅ | — | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Core | ✅ | ✅ | — | ❌ | ❌ | ❌ | ❌ | ❌ |
| Modules | ✅ | ✅ | ❌ | — | ❌ | ❌ | ❌ | ❌ |
| Infrastructure | ✅ | ❌ | ❌ | ❌ | — | ❌ | ❌ | ❌ |
| Assets | ✅ | ❌ | ❌ | ❌ | ❌ | — | ❌ | ❌ |
| Root | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | — | ❌ |
| Game | ✅ | ❌ | (¹) | ✅ | ❌ | ❌ | ❌ | — |

(¹) Game darf Core nur in begründeten Ausnahmefällen verwenden.

---

## Glossar: Begriffe und ihre Bedeutung

| Begriff | Bedeutung | Darf eigenen Lifecycle haben? |
|---|---|---|
| **Module** | Engine-Feature mit vollem Composition-Lifecycle (Build…Dispose) | ✅ Ja — voller Vertrag |
| **Manager** | Enthält die Logik eines Moduls; verwaltet Zustand, leitet an Resolver/Backend weiter | ❌ Kein eigener Lifecycle-Vertrag, wird vom Modul gehalten |
| **Resolver** | Wählt zur Laufzeit/Konfiguration die konkrete Backend-Implementierung aus — liegt vollständig in Infrastructure | ❌ Reine Auswahllogik |
| **Backend** | Konkrete Infrastruktur-Implementierung einer externen API (Vulkan, DX12, OpenGL) | ⚠️ Nur die schmale Schnittstelle `Initialize/RenderFrame/Resize/Shutdown` — kein Composition-Interface |
| **Context** | Reiner Zustands-/Handle-Container innerhalb eines Backends | ❌ Niemals — nur Daten |
| **Orchestrator** | Trifft Reihenfolge-Entscheidungen zwischen unabhängigen Modulen; liegt in **Core**, kennt nur `IModule`, nicht die konkreten Modul-Klassen. Es gibt genau einen globalen Engine-Orchestrator. | ✅ Genau einmal in der Engine: `EngineOrchestrator` |
| **Service** | Erledigt eine zustandslose (oder fast zustandslose) Aufgabe — importiert, konvertiert, berechnet. Besitzt keine Ressourcen. | ❌ Kein Lifecycle, keine Ownership |

**Kernregel:** Es gibt genau **einen** Orchestrator in der gesamten Engine. Jede Domäne, die intern komplex wird (Vulkan heute, potenziell Input, Wettersystem oder Chunks später), bekommt **kein** zweites Orchestrator-/Modul-System, sondern wird nach dem Schema **Manager → Resolver → Backend → Context → Source Code** strukturiert.

---

## Änderungen gegenüber v2 im Überblick

- **Neu:** Schicht `TKingEngine.Composition` — Lifecycle-Vertrag von Core entkoppelt.
- **Neu:** Schicht `TKingEngine.Assets` — Asset-Pipeline ausgegliedert.
- **Geändert:** `Core` kennt jetzt `Composition` statt `Modules`. Die Abhängigkeit `Module → Core` entfällt vollständig.
- **Geändert:** `Modules` kennt jetzt `Composition` statt `Core`.
- **Geändert:** `EngineOrchestrator` liegt jetzt in **Core** (Lifecycle-Mechanik), nicht mehr in Root. Er kennt nur `IModule`, keine konkreten Modul-Klassen.
- **Geändert:** Die konkrete Modul-Registrierung (`Add(new WindowModule(...))`) liegt jetzt in `EngineBootstrap` innerhalb von **Root** — als Teil des Bootstraps selbst, nicht mehr als eigener `Root.Modules`-Namespace.
- **Neu:** `Manager → Resolver → Backend → Context → Source Code` als explizite Pipeline zwischen Modul und Infrastruktur — Resolver und Backend liegen beide vollständig in **Infrastructure**.
- **Neu:** Vulkan (und zukünftige komplexe Backends) folgen explizit **nicht** dem Modul-Lifecycle, sondern dem schmalen Backend-Vertrag + Context-Pattern.
- **Neu:** Sichtbarkeitsregel `internal` als Standard.
- **Neu:** Begriff **Service** vom Begriff **Manager** abgegrenzt (zustandslose Aufgabe vs. Ressourcen-Ownership).
- **Neu:** Sechs Grundregeln als architektonische "Verfassung" für künftige Parallelisierung (Ownership, keine fremden Daten verändern, Events/Commands statt Direktaufrufe, Contexts als reine Daten, Manager als Synchronisationsgrenze, Backends als Thread-Grenze) — ohne jede konkrete Multithreading-Implementierung.

---

## Grundregeln für künftige Parallelisierung *(neu in v3.0 — Verfassung, keine Implementierung)*

Multithreading, Hot Reload oder ein Job-/Task-System werden **nicht** jetzt implementiert. Es wird aber bereits jetzt festgehalten, welche Regeln die Architektur einhalten muss, damit eine spätere Parallelisierung möglich ist, ohne bestehende Schichtgrenzen zu verletzen. Das ist die Verfassung der Engine — nicht die Gesetze für Polizei, Gerichte oder Straßenplanung. Diese kommen später, aber die Verfassung muss schon heute verhindern, dass sich das Projekt selbst blockiert.

**Was hier bewusst NICHT dokumentiert wird:** Task System, Job System, Fiber Scheduler, Worker Threads, Work Stealing, ECS-Scheduler. Das sind Lösungen für ein Problem, das die Engine noch nicht hat. Sie würden heute nur zusätzliche, verfrühte Komplexität erzeugen.

**Was stattdessen gilt — sechs Regeln:**

### Regel 1 — Ownership

Jedes Objekt hat genau **einen** Besitzer.

```
VulkanBackend
 └─ besitzt VulkanDeviceContext

TextureManager
 └─ besitzt Texture
```

**Nicht erlaubt:** mehrere Stellen, die sich dieselbe Ressource teilen (`TextureManager ↔ RendererManager ↔ VulkanBackend` besitzen alle dieselbe Resource). Das führt später unausweichlich zu Race Conditions.

### Regel 2 — Keine fremden Daten verändern

Ein Modul darf nicht direkt interne Daten eines anderen Moduls verändern.

```
✅ InputModule  → sendet Event → CameraModule reagiert selbst
❌ InputModule  → camera.Position = ...
```

### Regel 3 — Kommunikation über Commands oder Events

Direkte Aufrufe über Modulgrenzen hinweg werden vermieden — Kommunikation läuft über Events/Commands. Das ist die Grundlage, auf der Multithreading später aufbaut, ohne die Architektur umzubauen.

```
✅ Game → Event → Renderer verarbeitet Event
❌ Game → ruft Vulkan direkt auf
```

### Regel 4 — Contexts sind Datencontainer

Bereits etabliert (siehe Context-Abschnitt oben): keine Logik, keine Threads, keine Ownership-Wechsel — nur Daten.

### Regel 5 — Manager besitzen Zustand

Manager sind die natürliche zukünftige Synchronisationsgrenze. `TextureManager` besitzt alle Texturen, `MeshManager` besitzt alle Meshes — dadurch ist für jede Ressource sofort erkennbar, wer schreibend zugreifen darf.

### Regel 6 — Backends sind Thread-Grenzen

Ab dem Backend beginnt die rein technische Welt. Genau dort, und nirgendwo höher in der Pipeline, dürfen später eigene Threads entstehen:

```
Game → Modules → Manager → Resolver → Backend
                                          │
                                          ├─ Render Thread
                                          ├─ Upload Thread
                                          └─ Present Thread
```

Der Rest der Engine muss davon nichts wissen — Threads sind Implementierungsdetail des Backends, nicht der Modul-Pipeline.

### Multithreading-Ziel (Langfristformulierung)

> Die Architektur muss so aufgebaut sein, dass zukünftige Parallelisierung möglich ist, ohne die bestehenden Schichtgrenzen zu verletzen. Ownership muss eindeutig sein. Kommunikation erfolgt über Events, Commands oder Abstractions-Verträge. Kein Modul darf implizit vom Thread-Modell eines anderen Moduls abhängig sein.

---

## Langfristige Ziele

- Klare Ownership-Regeln
- Ein offizieller Engine-Lifecycle (Composition)
- Backends als reine Infrastruktur, ohne zweiten Orchestrator
- Strikte Layer-Grenzen, perspektivisch durch Architektur-Tests erzwungen
- Vorbereitung auf: Multithreading, Hot Reload, Asset Pipeline, DX12, OpenGL, zukünftige Engine-Module
