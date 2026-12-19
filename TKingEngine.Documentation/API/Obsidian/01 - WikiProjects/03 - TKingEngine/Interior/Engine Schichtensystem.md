---
Datum: 02.08.2026
Aktualisiert: 19.12.2026 – Abhängigkeitsstand ab Commit `f9643cd` (Referenzkorrekturen `fe06dd3`, vollständiger IVT-Entzug)
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Threading]]"
  - "[[Vertragsentwurf Sichtbarkeit und Assembly-Isolation]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Layer
Architektur: "6.0"
---


# Layers

Die TKingEngine ist in klar voneinander getrennte Runtime- und Build-Bereiche organisiert. Jeder Runtime-Layer besitzt eine definierte Verantwortung, eigene Sichtbarkeitsgrenzen und eine nachvollziehbare Abhängigkeitsrichtung. Build-Werkzeuge wie `TKingEngine.Keeper` prüfen diese Grenzen, sind aber kein Bestandteil der laufenden Engine.

Mit **Architecture 4.0** wurde der bisherige `TKE.Abstraction`-Layer vollständig abgelöst und in zwei unterschiedliche Konzepte aufgeteilt:

- **`TKE.API`** – öffentliche Verträge für Anwendungen und Spiele
    
- **`TKE.Internal`** – interne Verträge für die Engine selbst
    

Damit wird zwischen **öffentlicher Nutzung** und **interner Engine-Kommunikation** unterschieden.

Die Modulregistrierung liegt in `TKE.Composition`, der einzigen Engine-Assembly mit direkter `ProjectReference` auf `TKE.Modules`. Root startet den Composition-Aufbau über `EngineIgniter`, besitzt aber keine direkte Module-, Graphics- oder Core-Abhängigkeit. Core und Modules referenzieren Composition nicht zurück. Module-zu-Modul-Abhängigkeiten werden als provider-owned Serviceverträge deklariert und durch den `ModuleDependencyPlanner` in eine Lifecycle-Reihenfolge gebracht.

> **Grundprinzip:**  
> Ein Typ soll nur dann `public` sein, wenn er außerhalb seiner zuständigen Engine-Assembly tatsächlich benötigt wird. Auch innerhalb öffentlicher Klassen müssen nicht automatisch alle Methoden öffentlich sein.

---

## 🎮 TKE.API

> Status: ✅ Stabil

Der **API-Layer** stellt die öffentliche Vertragsschicht der TKingEngine dar. Er definiert diejenigen Schnittstellen, die eine Anwendung, ein Spiel oder ein anderer externer Consumer benötigt, um mit der Engine zu interagieren.

`TKE.API` ersetzt den früheren `TKE.Abstraction`-Layer.

### Aktuelle Komponenten

* Öffentliche Engine-Interfaces
    
* Öffentliche Verträge für Engine-Module
    
* Öffentliche Abstraktionen für externe Anwendungen
    

Der Layer soll grundsätzlich keine konkrete Engine-Implementierung enthalten.

**Zentrale Fragestellung:**

> *„Welche Funktionen darf ein externer Consumer der Engine benutzen?“*

### Aktuelle Abhängigkeiten

* `TKE.Mathematics`
    

### Sichtbarkeit

`TKE.API` bildet die **öffentliche Grenze der Engine**.

Typen und Member sollen nur dann `public` sein, wenn sie tatsächlich Bestandteil des öffentlichen Engine-Vertrags sind.

> **Grundsatz:** `TKE.API` beschreibt das **Was**, nicht das **Wie**.

---

## 📜 TKE.Composition

> Status: ✅ Stabil

Der **Composition-Layer** ist die obere Modul-Integrationsschicht. Er instanziiert und registriert Module, registriert ihre provider-owned Verträge und verbindet Core-Runtime, Infrastructure und Module zu einem lauffähigen Engine-Aufbau.

Composition besitzt keine Modul-Domänenimplementierungen. Sie referenziert die Modul-Lifecycle-, Module-Context/Registry- und Backend-Service-Verträge aus Core und verbindet diese mit den konkreten Modulen. Provider-owned Modulverträge liegen im jeweils besitzenden Modulbereich und werden über `IModuleContext` aufgelöst. `IServiceContext` ist für Engine-/Backend-Dienste reserviert. `EngineCompositionBuilder` ist der konkrete Composition-Ablauf; `ModuleRegistration` und `ServiceRegistration` sind getrennte Registrierungsadapter.

### Aktuelle Komponenten

* `EngineCompositionBuilder`, `ModuleRegistration` und `ServiceRegistration`
* `ModuleDependencyPlanner` für explizite `IModule.Dependencies`-Voraussetzungen
* `ModuleRegistration` übergibt die geplanten Module an Core; `ModuleContext` stellt die Read-Seite bereit
* `RuntimeRegistry` als Adapter von Core-Loop-Registrierung auf `Core.Module.IRuntimeRegistry`

**Zentrale Fragestellung:**

> *„Wie bringe ich verschiedene Engine-Komponenten zusammen?“*

### Aktuelle Abhängigkeiten

* `TKE.API`
* `TKE.Core`
* `TKE.Infrastructure`
* `TKE.Internal`
* `TKE.Modules`

> **Hinweis (Stand `f9643cd`):** Die direkte Referenz auf `TKE.Graphics` wurde entfernt
> (Commit `fe06dd3`). `EngineCompositionBuilder` verwendet allerdings weiterhin
> `GraphicsExtent2D` aus `TKingEngine.Graphics.Primitives` – ein transitiver
> Compile-Zugriff über `Modules`/`Infrastructure`. Die vollständige Entfernung der
> Graphics-Symbole aus Composition folgt der Contract-Migration aus dem
> [[Vertragsentwurf Sichtbarkeit und Assembly-Isolation|Vertragsentwurf]] (4.3 A4).

### Sichtbarkeit

Composition darf Module und Runtime-Assemblys referenzieren, um sie zusammenzuführen. Diese Richtung ist einseitig: Core und Modules hängen nicht von Composition ab. Composition bleibt außerdem frei von fachlichen Mesh-, Texture-, Shader- und Asset-Implementierungen; neutrale Payloads liegen in Internal, module-owned Verträge im jeweiligen Modul.

> **Grundsatz:** Composition besitzt den **Zusammenbau**, nicht die fachliche Implementierung der Module.

---

## ⚙️ TKE.Core

> Status: ✅ Stabil

Der **Core-Layer** bildet die zentrale Runtime- und Ausführungslogik der Engine.

Er steuert die zeitlichen und logischen Abläufe der Engine und bildet damit das Runtime-Zentrum unter Composition und Modules.

### Aktuelle Komponenten

* **Time**
    
* **Lifecycle**
    
* **Frame**
    
* **Loop**
    
* **Orchestrator**
    
* Platform-, Game-, Render- und Worker-Thread-Runtimes

* Worker-Pool und thread-affine Disposal-Koordination

* Modul-Lifecycle-Verträge, `IModuleRegistry`/`IModuleContext` sowie Backend-Service-Verträge (`IService`, `IServiceContext`, `IServiceRegistry`)

* **Event**
    
    * Event Bus
        
* Runtime Context
    

**Zentrale Fragestellung:**

> _„Wie läuft die Engine?“_

Der Core verarbeitet die Runtime-Phasen und treibt die Engine-Cycles an. Der Orchestrator erzwingt `Build → Configure → Wire → Validate → Activate → Runtime → Shutdown → Disposed`, verarbeitet die von Composition geplante Modulreihenfolge und rollt fehlgeschlagene Phasen kontrolliert zurück.

Dazu gehören unter anderem:

* Initialisierung
    
* Frame Update
    
* Fixed Update
    
* Render Cycle
    
* Resize Events
    
* Shutdown
    

### Aktuelle Abhängigkeiten

* `TKE.API`
* `TKE.Internal`
    

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`). `TKE.Core` deklariert keine
`InternalsVisibleTo`-Freigaben mehr. Der Zugriff von Composition auf Core-Runtime-
Komponenten wird durch die Contract-Migration gelöst
([[Vertragsentwurf Sichtbarkeit und Assembly-Isolation|Vertragsentwurf]], 4.3 A5);
bis dahin ist die Solution in diesem Bereich nicht compilebar. Root kommuniziert mit
Core nicht direkt.

> **Grundsatz:** Core ist die **Steuerzentrale der Runtime**, nicht die öffentliche Engine-API.

---

## 📚 TKE.Documentation

> Status: ✅ Stabil

Der **Documentation-Layer** ist eine reine Dokumentationsschicht.

Er enthält keinen ausführbaren Source Code und keine Runtime-Komponenten.

### Aktuelle Komponenten

* Markdown-Dokumentation
    
* Architekturdefinitionen
    
* Systemdokumentation
    
* Designentscheidungen
    
* technische Referenzen
    

**Zentrale Fragestellung:**

> *„Wo kann ich Informationen über die Engine nachschlagen?“*

### Aktuelle Abhängigkeiten

Keine.

### Sichtbarkeit

Keine Runtime-Sichtbarkeit. Die Dokumentation beeinflusst weder Build noch Runtime.

> **Grundsatz:** Documentation beschreibt die Engine, ist aber kein Bestandteil ihrer Ausführung.

---

## 🛡️ TKingEngine.Keeper

> Status: ✅ Aktiv · **Build-Zeit-Werkzeug, kein Runtime-Layer**

`TKingEngine.Keeper` enthält Roslyn-Analyzer, die Architekturregeln während der C#-Kompilierung prüfen. Der Compiler führt die Regeln auf den Quelltexten der Schichten aus; Verstöße mit Error-Severity verhindern den Build.

Der Keeper schützt damit die Abhängigkeitsrichtung und die Verantwortlichkeiten dieses Schichtsystems: Schichtgrenzen, Modulgrenzen, Ownership und Technologie-Isolation werden technisch überprüft, nicht nur dokumentiert.

**Zentrale Fragestellung:**

> *„Welche Architekturregeln kann der Compiler bereits vor der Ausführung verbindlich erzwingen?“*

Das vollständige Regelwerk mit allen Diagnose-Nummern, ihren Verletzungen und den korrekten Vorgehensweisen ist ausschließlich in [[Engine Keeper]] dokumentiert. Dieses Schichtdokument beschreibt nur das Konzept.

### Abhängigkeiten und Einbindung

Der Analyzer verwendet die Roslyn-Assemblies des installierten .NET-SDKs und hat keine Engine-Runtime-Abhängigkeiten. Alle Runtime-Engine-Assemblies binden ihn als Analyzer ein (`TKE.API`, `TKE.Composition`, `TKE.Core`, `TKE.Graphics`, `TKE.Infrastructure`, `TKE.Internal`, `TKE.Modules`, `TKE.Root`); `TKE.Test` prüft seine Diagnosen mit positiven und negativen Compiler-Tests.

`TKingEngine.Keeper` wird nicht als Runtime-Assembly in die Engine geladen und stellt keine Laufzeitdienste bereit.

> **Grundsatz:** Keeper bewacht die Architektur beim Build; die Engine-Runtime kennt und benötigt Keeper nicht.

---

## 🖌️ TKE.Graphics

> Status: ✅ Aktiv

Der **Graphics-Layer** bildet die fundamentale, backend-neutrale Graphics-Schicht der TKingEngine aka **Neutral-Graphics-Gate**. Er besitzt Graphics-Verträge, Datenstrukturen und Ressourcenabstraktionen. Die Anbindung konkreter Grafik-APIs liegt in `TKE.Infrastructure`.

Engine-Lifecycle und Feature-Orchestrierung gehören nicht in diesen Layer. Diese Verarbeitung erfolgt in `TKE.Modules.Graphics` und `TKE.Root`.

### Aktuelle Komponenten

* Backend-neutrale Adapter-, Device-, Surface- und Presenter-Verträge
* Graphics Commands, Submissions, Pipelines und GPU-Ressourcenabstraktionen
* Graphics-Extent-, Image-, Sampler- und Frame-Daten

**Zentrale Fragestellung:**

> *„Wie werden neutrale Graphics-Daten über eine konkrete GPU-API ausgegeben?“*

### Aktuelle Abhängigkeiten

* `TKE.Internal`
    
* `TKE.Mathematics`
    

### Externe Abhängigkeiten

Keine direkten. Konkrete API-Bibliotheken werden ausschließlich in `TKE.Infrastructure` eingebunden.

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`). `TKE.Graphics` deklariert keine
`InternalsVisibleTo`-Freigaben mehr. Die ehemaligen Freigaben an `TKE.Composition`,
`TKE.Modules` und `TKE.Root` für die interne Graphics-Kompositionsoberfläche sind
hinfällig; die notwendige Zusammenarbeit läuft über contractsfähige, explizit
freigegebene Typen (Contract-Migration, Vertragsentwurf 4.2.1/4.3).

> **Grundsatz:** Graphics kennt weder Infrastructure noch Window- oder Engine-Lifecycle-Typen. Native Window-Daten gelangen ausschließlich als neutrale Surface-Daten in den Layer.

---

## 🔒 TKE.Internal

> Status: ✅ Stabil

Der **Internal-Layer** ist die geschlossene Vertragsschicht der TKingEngine.

Er ersetzt den internen Teil des früheren `TKE.Abstraction`-Layers.

Während `TKE.API` für externe Consumer bestimmt ist, stellt `TKE.Internal` Verträge bereit, die ausschließlich von ausgewählten Engine-Assemblies benötigt werden.

### Aktuelle Komponenten

* Interne Interfaces
    
* interne Engine-Verträge
    
* interne Systemkommunikation
    
* interne Erweiterungspunkte
    

Die konkreten Implementierungen verbleiben in den jeweils zuständigen Layern.

**Zentrale Fragestellung:**

> *„Welche Schnittstellen benötigt die Engine intern, ohne sie öffentlich machen zu müssen?“*

### Aktuelle Abhängigkeiten

* `TKE.API`
    
* `TKE.Mathematics`
    

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`). `TKE.Internal` deklariert keine
`InternalsVisibleTo`-Freigaben mehr. Die Verträge bleiben bis zur Contract-Migration
`internal`; die für die Engine-Zusammenarbeit notwendigen Sichtbarkeitsanpassungen
sind im Vertragsentwurf (4.3 A1/A5) festgelegt.

### Architekturprinzip

`TKE.Internal` ist **keine zweite Public API**.

Ein Interface gehört nur dann nach `TKE.Internal`, wenn es für die interne Zusammenarbeit der Engine notwendig ist und nicht Teil des öffentlichen Vertrags sein soll.

> **Grundsatz:** `TKE.Internal` beschreibt das interne **Was**, ohne die konkrete Implementierung des **Wie** vorzugeben.

---

## 🛠️ TKE.Infrastructure

> Status: ✅ Stabil

Der **Infrastructure-Layer** bildet die Übersetzungsschicht zwischen externen Bibliotheken und der Engine.

Er kapselt externe Wrapper und Plattformimplementierungen und verhindert, dass externe APIs direkt in Core oder anderen Engine-Schichten verwendet werden müssen.

### Aktuelle Komponenten

* Plattform- und Window-Backends
* Input- und Cursor-Backends
* Image- und Graphics-Backend-Integrationen
* Adapter zu externen Bibliotheken und Compilern

### Externe Abhängigkeiten

* `Silk.NET`
    
### Aktuelle Engine-Abhängigkeiten

* `TKE.Graphics`
* `TKE.Internal`
    

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`) – mit einer Ausnahme: das handgeschriebene
Assembly-Attribut in `Configuration/InfrastructureConfigurationVisibility.cs`
(`InternalsVisibleTo("TKingEngine.Composition")`) besteht fort, solange Composition
die Infrastructure-Backend-Services direkt registriert. Es wird mit der Backend-Service-
Migration entfernt (Vertragsentwurf 4.3 A3). `TKE.Root` verwendet für die Logger-
Baseline weiterhin `TKingEngine.Infrastructure.Logger.Console` über eine direkte
Projektreferenz (gesondert zu begründen, Vertragsentwurf Abschnitt 2).

**Zentrale Fragestellung:**

> *„Wie bekommt die Engine Zugriff auf externe Systeme?“*

> **Grundsatz:** Infrastructure ist die **Schutzmauer zwischen der Engine und externen Technologien**.

---

## 📐 TKE.Mathematics

> Status: ✅ Stabil

Der **Mathematics-Layer** stellt grundlegende mathematische Datentypen und Berechnungen für Engine und Anwendung bereit.

Er ist vollständig unabhängig von anderen TKingEngine-Layern.

### Aktuelle Komponenten

* **Mathematics**
    
    * **Vector - 2**
        
        * [[Vec2]]
            
        * [[Vec2F]]
            
        * [[Vec2I]]
            
    * **Vector - 3**
        
        * [[Vec3]]
            
        * [[Vec3F]]
            
        * [[Vec3I]]
            
    * **Vector - 4**  
        
        * [[Vec4]]
            
        * [[Vec4F]]
            
        * [[Vec4I]]
            
    * **Quaternion**
        
        * [[Quat]]
            
    * **Matrix - 4x4**
        
        * [[Mat4x4]] 
            
* **Geometry**
    
    * [[Plane]]
        
    * [[Frustum]]
        
    * [[Aabb]]
        
* **Intersections**
    
    * [[Ray]]
        

**Zentrale Fragestellung:**

> *„Welche mathematischen Operationen und Datentypen benötigt die Engine?“*

### Aktuelle Abhängigkeiten

Keine.

### Sichtbarkeit

Mathematics besitzt keine Abhängigkeiten auf andere TKingEngine-Layer und kann dadurch sowohl von Engine als auch Game unabhängig verwendet werden.

> **Grundsatz:** Mathematics ist eine **isolierte Basisschicht** und darf nicht von höheren Engine-Layern abhängig werden.

---

## 🧩 TKE.Modules

> Status: ✅ Stabil

Der **Module-Layer** enthält die eigentlichen funktionalen Features der Engine. Module besitzen ihre Manager, Ressourcen, Provider-owned Verträge und ihre verpflichtenden Lifecycle-Implementierungen. Die Modulinstanzen werden durch Composition registriert.

Das modulare Konzept ermöglicht die Erweiterung der Engine, ohne den grundlegenden Runtime-Aufbau verändern zu müssen.

### Aktuelle Komponenten

* Window, Input und Cursor
* Graphics und Renderer
* Assets, Configuration und Time
* Mesh, Texture, Shader, Material und Camera
* User Interface


Jedes Modul besitzt die für seine Funktion benötigte interne Verwaltung und gibt Ressourcen selbst frei. Peer-Abhängigkeiten werden über provider-owned Verträge mit expliziten Provider-/Consumer-Policies deklariert; konkrete Peer-Implementierungen bleiben durch TKE001 verboten. Jeder Modultyp gibt seine lifecycle-ordering prerequisites über `IModule.Dependencies` an.

**Zentrale Fragestellung:**

> _„Welche Features stellt die Engine bereit?“_

### Aktuelle Abhängigkeiten

- `TKE.API`
- `TKE.Core`
- `TKE.Internal`
- `TKE.Graphics`
- `TKE.Infrastructure`

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`). `TKE.Modules` deklariert keine
`InternalsVisibleTo`-Freigaben mehr. Die Modul-Verträge mit
`ModuleContractPolicyAttribute` sind aktuell `internal` und für Composition damit
nicht mehr sichtbar; die Umstellung auf provider-owned, public Contracts folgt dem
Vertragsentwurf (4.3 A2/A3/A4).

> **Grundsatz:** Modules enthalten die **konkreten Engine-Features**, nicht deren zentrale Orchestrierung.

---

## 🚀 TKE.Root

> Status: ✅ Stabil

Der **Root-Layer** ist der öffentliche Engine-Einstieg und Igniter. Er kontrolliert den Startaufruf, delegiert den Aufbau an Composition und blockiert im Engine-Lauf. Root ist nicht die Assembly, die konkrete Module zusammensetzt.

Er führt die verschiedenen Engine-Schichten zusammen und stellt den kontrollierten Übergang zwischen Engine und Anwendung her.

### Aktuelle Komponenten

- `EngineIgniter` — öffentliche Implementierung von `IEngineStartup` und statischer `Ignite`-Einstieg.
- `EngineLoggingFactory` — Development-Logger-Baseline.
- `EngineCompositionBuilder` liegt in `TKE.Composition`; Root ruft dessen Build-Delegate auf.

**Zentrale Fragestellung:**

> _„Wie wird aus den einzelnen Engine-Komponenten eine laufende Engine?“_

Der Root-Layer besitzt keine konkreten Modul-, Graphics- oder Core-Typen. Die Modulregistrierung und Core-Verknüpfung finden in Composition statt; der Core-Orchestrator führt die Modulphasen aus.

Root darf keine konkreten Module instanziieren oder über Root-eigene Registrierungsgrenzen referenzieren. Composition hält die Modulregistrierung. Module geben ihre Ressourcen selbst frei, und Core koordiniert die thread-affine Ausführung. `TKingEngine.Keeper` prüft die Grenzen beim Kompilieren.

### Aktuelle Abhängigkeiten

- [[Engine Schichtensystem#🎮 TKE.API|TKE.API]]
- [[Engine Schichtensystem#📜 TKE.Composition|TKE.Composition]]
- [[Engine Schichtensystem#🔒 TKE.Internal|TKE.Internal]]
- `TKE.Infrastructure` (Logger-Baseline für den Igniter; gesondert zu begründen, Vertragsentwurf Abschnitt 2)

> **Hinweis (Stand `fe06dd3`):** Die direkte Referenz auf `TKingEngine.Assets`
> (Engine-Content, kein Code-Layer) wurde entfernt.

### InternalsVisibleTo

Entfernt (Stand Commit `f9643cd`). `TKE.Root` deklariert keine
`InternalsVisibleTo`-Freigaben mehr.

### Architekturprinzip

`TKE.Root` ist der öffentliche **Zünder**. Die fachliche und technische Engine-Zusammenführung liegt in Composition; der Runtime-Lifecycle liegt in Core.

Interne Komponenten wie `EngineLoop` bleiben dabei intern.

Beispiel:

```csharp
EngineIgniter.Ignite(game);
```

Der externe Consumer sieht somit den Startvertrag und Zündereinstieg:

```text
EngineIgniter
   └── Ignite(IGame, GameConfig?)
```

aber nicht:

```text
EngineCompositionBuilder
EngineLoop
EngineOrchestrator
ModuleRegistration
interne Modulverträge
```

> **Grundsatz:** Root ist der **Zünder und Composition Root der Engine**. Er macht interne Komponenten nutzbar, ohne sie selbst zur Public API zu machen.

---

# Abhängigkeitsdiagramm

```mermaid
graph TD

    %% ═══════════════════════════════════════
    %% Styles
    %% ═══════════════════════════════════════

    classDef app fill:#6a1b9a,stroke:#4a148c,stroke-width:3px,color:#fff;
    classDef stable fill:#2e7d32,stroke:#1b5e20,stroke-width:2px,color:#fff;
    classDef internal fill:#455a64,stroke:#263238,stroke-width:2px,color:#fff;
    classDef isolated fill:#546e7a,stroke:#37474f,stroke-width:2px,color:#fff;
    classDef documentation fill:#795548,stroke:#4e342e,stroke-width:2px,color:#fff;
    classDef external fill:#37474f,stroke:#263238,stroke-width:2px,color:#fff;
    classDef tooling fill:#ad1457,stroke:#880e4f,stroke-width:2px,color:#fff;

    %% ═══════════════════════════════════════
    %% Legend
    %% ═══════════════════════════════════════

    subgraph Legend["Legende"]
        P["→ ProjectReference"]:::stable
        I["-.-> Freigabe (Assembly-Attribut, Migration offen)"]:::internal
        A["-.-> Analyzer reference (Build only)"]:::tooling
    end

    %% ═══════════════════════════════════════
    %% Application
    %% ═══════════════════════════════════════

    CyA["🎮 CyA<br/>Game / Host"]:::app

    %% ═══════════════════════════════════════
    %% TKingEngine Layers
    %% ═══════════════════════════════════════

    API["🎮 TKE.API<br/>Public Contract"]:::stable
    Composition["📜 TKE.Composition"]:::stable
    Core["⚙️ TKE.Core"]:::stable
    Documentation["📚 TKE.Documentation"]:::documentation
    Graphics["🖌️ TKE.Graphics"]:::stable
    Internal["🔒 TKE.Internal"]:::internal
    Infrastructure["🛠️ TKE.Infrastructure"]:::stable
    Mathematics["📐 TKE.Mathematics"]:::isolated
    Modules["🧩 TKE.Modules"]:::stable
    Root["🚀 TKE.Root"]:::stable
    Assets["📦 TKE.Assets<br/>Content only"]:::documentation
    Keeper["🛡️ TKingEngine.Keeper<br/>Roslyn build analyzer"]:::tooling
    Test["🧪 TKE.Test"]:::external

    %% ═══════════════════════════════════════
    %% External Technologies
    %% ═══════════════════════════════════════

    SilkNet["Silk.NET"]:::external
    Roslyn["Roslyn (installed .NET SDK)"]:::external

    %% ═══════════════════════════════════════
    %% Application Dependencies
    %% ═══════════════════════════════════════

    %% Stand f9643cd: CyA referenziert API + Mathematics (+ Keeper als Analyzer).
    %% Die Root-Referenz wurde entfernt (Arbeitskopie); der Game-Start wird über
    %% einen separaten Host etabliert (Vertragsentwurf Abschnitt 5). Die
    %% Mathematics-Referenz entfällt mit der Entscheidung 4.3 A7.
    CyA --> API
    CyA --> Mathematics

    %% ═══════════════════════════════════════
    %% Public API
    %% ═══════════════════════════════════════

    API --> Mathematics
    
    %% ═══════════════════════════════════════
    %% Composition
    %% ═══════════════════════════════════════

    Composition --> API
    Composition --> Core
    Composition --> Infrastructure
    Composition --> Internal
    Composition --> Modules

    %% Composition → Graphics wurde entfernt (fe06dd3). Der transitiv verbleibende
    %% Symbolzugriff (GraphicsExtent2D in EngineCompositionBuilder) entfällt mit der
    %% Contract-Migration (Vertragsentwurf 4.3 A4), bis dahin ist die Kante bewusst
    %% nicht eingezeichnet.

    %% ═══════════════════════════════════════
    %% Core Runtime
    %% ═══════════════════════════════════════

    Core --> API
    Core --> Internal

    %% ═══════════════════════════════════════
    %% Graphics
    %% ═══════════════════════════════════════
    
    Graphics --> Mathematics
    Graphics --> Internal

    %% ═══════════════════════════════════════
    %% Internal
    %% ═══════════════════════════════════════

    Internal --> API
    Internal --> Mathematics

    %% ═══════════════════════════════════════
    %% Infrastructure
    %% ═══════════════════════════════════════

    Infrastructure --> Graphics
    Infrastructure --> Internal
    Infrastructure --> SilkNet

    %% ═══════════════════════════════════════
    %% Modules
    %% ═══════════════════════════════════════

    Modules --> API
    Modules --> Core
    Modules --> Graphics
    Modules --> Infrastructure
    Modules --> Internal

    %% ═══════════════════════════════════════
    %% Root / Composition Root
    %% ═══════════════════════════════════════

    Root --> API
    Root --> Composition
    Root --> Infrastructure
    Root --> Internal

    %% Root → Assets wurde entfernt (fe06dd3).

    %% Build-only architecture analysis; these are not runtime references.
    %% Alle Runtime-Engine-Assemblies binden Keeper als Analyzer ein (Stand f9643cd).
    API -.->|Analyzer reference| Keeper
    Composition -.->|Analyzer reference| Keeper
    Core -.->|Analyzer reference| Keeper
    Graphics -.->|Analyzer reference| Keeper
    Infrastructure -.->|Analyzer reference| Keeper
    Internal -.->|Analyzer reference| Keeper
    Modules -.->|Analyzer reference| Keeper
    Root -.->|Analyzer reference| Keeper
    Test --> Keeper
    Keeper -.->|Build-time SDK references| Roslyn

    %% ═══════════════════════════════════════
    %% InternalsVisibleTo (Stand f9643cd: entfernt)
    %% ═══════════════════════════════════════

    %% Alle IVT-Freigaben wurden am 19.12.2026 entfernt (Commit f9643cd).
    %% Fortbestehend: das handgeschriebene Assembly-Attribut in TKE.Infrastructure
    %% (Configuration/InfrastructureConfigurationVisibility.cs) → TKE.Composition.
    %% Entfernung geplant mit der Backend-Service-Migration (Vertragsentwurf 4.3 A3).
    Infrastructure -.->|Assembly-Attribut (Migration offen)| Composition

    %% ═══════════════════════════════════════
    %% Documentation
    %% ═══════════════════════════════════════

    Documentation
```

---

### Graphics-Abhängigkeitsgrenze

`TKE.Graphics` referenziert `TKE.Internal` und `TKE.Mathematics`, aber nicht `TKE.Infrastructure`, `TKE.Modules`, `TKE.Composition` oder `TKE.Root`. Konkrete API-Backends liegen in `TKE.Infrastructure`, das `TKE.Graphics` konsumiert; die Abhängigkeitsrichtung darf nicht umgekehrt werden.

`InternalsVisibleTo` ist weiterhin nicht mit einer `ProjectReference` gleichzusetzen. Die ehemaligen Freigaben an `TKE.Composition`, `TKE.Modules` und `TKE.Root` sind entfernt (Commit `f9643cd`); die Zusammenarbeit erfolgt über explizit freigegebene, contractsfähige Typen (Contract-Migration, Vertragsentwurf 4.3).
