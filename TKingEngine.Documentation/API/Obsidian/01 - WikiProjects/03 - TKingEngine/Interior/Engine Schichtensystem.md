---
Datum: 02.08.2026
Aktualisiert: 19.12.2026 –-neutral-Assembly `TKingEngine.Neutral`; IVT nur für Tests/Keeper; Hybrid-Testarchitektur; Backend-Verträge in `TKE.Infrastructure`
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Threading]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Layer
Architektur: "6.0"
---


# Layers

> **Verbindliche Regeln (19.12.2026):**
>
> - **Namensregel:** Das Neutral-Projekt und die Assembly heißen exakt
>   `TKingEngine.Neutral`; `Graphics` ist ausschließlich Ordner/Fachbereich
>   (`TKingEngine.Neutral/Graphics/…`). Projekt-/Assembly-Namen dürfen nicht durch den
>   Fachbereich erweitert werden (`TKingEngine.Neutral.Graphics` ist unzulässig).
>   Namespaces dürfen den Fachbereich ausdrücken (`TKingEngine.Neutral.Graphics.Device`),
>   beginnen aber mit dem Assembly-Namen (TKE020).
> - **IVT-Regel:** `InternalsVisibleTo` ist ausschließlich für `TKingEngine.Tests` und
>   `TKingEngine.Keeper` zulässig. Für sämtliche Hauptschichten gilt ein striktes
>   gegenseitiges IVT-Verbot; interne Produktionsimplementierungen bleiben intern und
>   werden nicht allein für Tests öffentlich gemacht.
> - **Hybrid-Testarchitektur:** Single-Assembly-Unit-Tests kompilieren in derselben
>   Produktions-Assembly (Ordner `InternalTests`, bedingte Kompilierung über
>   `IncludeInternalTests`; ohne IVT). Öffentliche API-, Contract-, Integrations- und
>   Architekturtests verbleiben in `TKingEngine.Tests` und nutzen die IVT-Ausnahme.
>   Testcode ist niemals Bestandteil des Produktions-/Release-Builds.

Die TKingEngine ist in klar voneinander getrennte Runtime- und Build-Bereiche organisiert. Jeder Runtime-Layer besitzt eine definierte Verantwortung, eigene Sichtbarkeitsgrenzen und eine nachvollziehbare Abhängigkeitsrichtung. Build-Werkzeuge wie `TKingEngine.Keeper` prüfen diese Grenzen, sind aber kein Bestandteil der laufenden Engine.

Mit **Architecture 4.0** wurde der bisherige `TKE.Abstraction`-Layer vollständig abgelöst und in zwei unterschiedliche Konzepte aufgeteilt:

- **`TKE.API`** – öffentliche Verträge für Anwendungen und Spiele
    
- **`TKE.Internal`** – interne Verträge für die Engine selbst
    

Damit wird zwischen **öffentlicher Nutzung** und **interner Engine-Kommunikation** unterschieden.

Die Modulregistrierung liegt in `TKE.Composition`, der einzigen Engine-Assembly mit direkter `ProjectReference` auf `TKE.Modules`. Der Game-Start erfolgt über die öffentliche API-Fassade `EngineStartup`; `TKE.Root` bleibt die interne Runtime-Implementierung des Startvertrags und besitzt keine direkte Module-, Graphics-, Core- oder Infrastructure-Abhängigkeit. Core und Modules referenzieren Composition nicht zurück. Module-zu-Modul-Abhängigkeiten werden als provider-owned Serviceverträge deklariert und durch den `ModuleDependencyPlanner` in eine Lifecycle-Reihenfolge gebracht.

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
* `EngineStartup` — öffentliche Start-Fassade (`Start(IGame, GameConfig?)`); löst den
  Engine-Start-Vertrag (`IEngineStartup`) zur Laufzeit aus der Engine-Runtime-Assembly
  auf, ohne compile-seitige Referenz auf `TKE.Root`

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

Composition besitzt keine Modul-Domänenimplementierungen. Sie referenziert die Modul-Lifecycle-, Module-Context/Registry- und Runtime-Verträge aus Core bzw. Internal und verbindet diese mit den Modulen. Module werden ausschließlich über ihre provider-owned Creation-Entries instanziert; Backend-Services registrieren die Module selbst über `IBackendServiceRegistrar`. Die Core-Runtime wird über die Factory `IEngineRuntimeFactory`/`EngineRuntimeFactory` (Core) erzeugt und nur als Vertrag konsumiert. `EngineCompositionBuilder` koordiniert die Composition-Sequenz; die Verantwortlichkeiten sind in klar abgegrenzte Komponenten ausgelagert.

### Aktuelle Komponenten

* `EngineComposition` — public Composition-Entry für Root (`Compose(IGame, GameConfig)`)
* `EngineCompositionBuilder` — koordiniert nur die Composition-Sequenz
* `EngineRuntimeCreation` — Runtime Creation über die Core-Factory
* `ConfigurationBootstrap` — Config-Roots, Boot-Merge, Provider-Auswahl
* `ModuleRegistration` / `ServiceRegistration` — Registrierungsadapter (Modul-Entries;
  Backend-Registrierung owner-seitig via `IBackendServiceRegistrar`)
* `EngineRuntimeWiring` — Context Creation und Loop-Konfiguration
* `EngineRuntimeLifecycleBindings` — Loaded-, Shutdown- und Disposal-Bindings
* `CompositionCleanup` — Rollback und Fehleraggregation
* `ModuleDependencyPlanner` für explizite `IModule.Dependencies`-Voraussetzungen
* `RuntimeRegistry` als Adapter von Core-Loop-Registrierung auf `Core.Module.IRuntimeRegistry`

**Zentrale Fragestellung:**

> *„Wie bringe ich verschiedene Engine-Komponenten zusammen?“*

### Aktuelle Abhängigkeiten

* `TKE.API`
* `TKE.Core`
* `TKE.Infrastructure`
* `TKE.Internal`
* `TKE.Modules`

> **Hinweis:** Die direkte Referenz auf `TKE.Neutral` (Graphics) wurde entfernt
> (Commit `fe06dd3`); der früher transitiv verbleibende Symbolzugriff
> (`GraphicsExtent2D`) ist entfallen — die Resize-Übergabe ist neutral
> (`IGraphicsPlatformContract.Resize(uint, uint)`). Die verbleibende Referenz auf
> `TKE.Infrastructure` dient ausschließlich der Logger-Erzeugung
> (`ConsoleLoggerFactory`, `LoggerBootVisibility`); sie ist eine dokumentierte
> Übergangslösung und wird mit einer späteren Logger-Vertragslösung wieder entfernt.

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

* Modul-Lifecycle-Verträge, `IModuleRegistry`/`IModuleContext` sowie Backend-Service-Verträge (`IService`, `IServiceContext`, `IServiceRegistry`, `IBackendServiceRegistrar`)

* Runtime-Contracts und Factory (`TKingEngine.Core.Runtime`): `IEngineRuntimeFactory`,
  `IEngineOrchestratorContract`, `IEngineLoopContract`, `EngineRuntimeFactory` —
  Composition erzeugt die Core-Runtime ausschließlich über diese Contracts; die
  konkreten Implementierungen (`EngineOrchestrator`, `EngineLoop`, …) bleiben internal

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

`TKE.Core` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel). Keine Freigabe an eine andere Hauptschicht. Der Zugriff von
Composition auf Core-Runtime-Komponenten läuft über die public Runtime-Contracts und
die Factory (`TKingEngine.Core.Runtime`); Root kommuniziert mit Core nicht direkt.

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

Der Analyzer verwendet die Roslyn-Assemblies des installierten .NET-SDKs und hat keine Engine-Runtime-Abhängigkeiten. Alle Runtime-Engine-Assemblies binden ihn als Analyzer ein (`TKE.API`, `TKE.Composition`, `TKE.Core`, `TKE.Neutral`, `TKE.Infrastructure`, `TKE.Internal`, `TKE.Modules`, `TKE.Root`); `TKE.Tests` prüft seine Diagnosen mit positiven und negativen Compiler-Tests.

`TKingEngine.Keeper` wird nicht als Runtime-Assembly in die Engine geladen und stellt keine Laufzeitdienste bereit.

> **Grundsatz:** Keeper bewacht die Architektur beim Build; die Engine-Runtime kennt und benötigt Keeper nicht.

---

## 🖌️ TKE.Neutral (Graphics-Fachbereich)

> Status: ✅ Aktiv

Der **Neutral-Layer** (Projekt/Assembly exakt `TKingEngine.Neutral`, Fachbereich
`Graphics`) bildet die fundamentale, backend-neutrale Graphics-Schicht der TKingEngine
aka **Neutral-Graphics-Gate**. Er besitzt die backend-neutralen Graphics-Verträge,
Datenstrukturen und Ressourcenabstraktionen. Die Anbindung konkreter Grafik-APIs liegt
in `TKE.Infrastructure`.

Der Fachbereich ist ausschließlich ein Ordner/Verzeichnis innerhalb der Assembly
(`TKingEngine.Neutral/Graphics/…`); Projekt- und Assembly-Name werden nicht durch den
Fachbereich erweitert. Die Backend-Verträge (`IGraphicsBackend`,
`IGraphicsBackendResolver`, `IGraphicsBackendServices`, `GraphicsBackendContext`) liegen
**nicht** in Neutral, sondern in `TKingEngine.Infrastructure.Graphics.Backend` — dort,
wo auch `GraphicsBackendResolver` liegt (Korrektur 19.12.2026).

Engine-Lifecycle und Feature-Orchestrierung gehören nicht in diesen Layer. Diese Verarbeitung erfolgt in `TKE.Modules.Graphics`.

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

`TKE.Neutral` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel). Die ehemalige Freigabe-Oberfläche an `TKE.Composition`,
`TKE.Modules` und `TKE.Root` ist entfallen; die Zusammenarbeit läuft über public,
contractsfähige Typen.

> **Grundsatz:** Graphics kennt weder Infrastructure noch Window- oder Engine-Lifecycle-Typen. Native Window-Daten gelangen ausschließlich als neutrale Surface-Daten in den Layer. Die Compile-Richtung bleibt `Infrastructure → Neutral` (Infrastructure implementiert die neutralen Abstraktionen).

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

`TKE.Internal` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel). Die Verträge sind public, damit die Engine-Assemblies sie
ohne IVT verwenden können; Implementierungen verbleiben in den zuständigen Layern.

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
* Image- und Graphics-Backend-Integrationen (Vulkan/OpenGL)
* Graphics-Backend-Verträge und -Dienste (`Graphics.Backend`: `IGraphicsBackend`,
  `IGraphicsBackendResolver`, `IGraphicsBackendServices`, `GraphicsBackendContext`,
  `GraphicsBackendResolver`, `GraphicsBackendServices`) — dort, wo der Resolver liegt
* Logger-Infrastruktur (`ConsoleLoggerFactory`, `LoggerBootVisibility` für die TOML-
  Boot-Konfiguration `EngineLoggerVisible.toml`)
* Adapter zu externen Bibliotheken und Compilern

### Externe Abhängigkeiten

* `Silk.NET`
    
### Aktuelle Engine-Abhängigkeiten

* `TKE.Neutral`
* `TKE.Internal`
    

### InternalsVisibleTo

`TKE.Infrastructure` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel). Das ehemalige handgeschriebene Assembly-Attribut für
`TKE.Composition` (`InfrastructureConfigurationVisibility.cs`) ist entfernt; die
Backend-Services werden owner-seitig von den Modulen registriert
(`IBackendServiceRegistrar`). Die Logger-Factory wird von Composition aufgerufen
(`ConsoleLoggerFactory`, dokumentierte Übergangslösung).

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

Der **Module-Layer** enthält die eigentlichen funktionalen Features der Engine. Module besitzen ihre Manager, Ressourcen, Provider-owned Verträge und ihre verpflichtenden Lifecycle-Implementierungen. Die Modulinstanzen werden durch Composition über die public Creation-Entries (`<Domain>ModuleEntry.Create`) registriert; die Modulklassen selbst bleiben internal.

Das modulare Konzept ermöglicht die Erweiterung der Engine, ohne den grundlegenden Runtime-Aufbau verändern zu müssen.

### Aktuelle Komponenten

* Window, Input und Cursor
* Graphics und Renderer
* Assets, Configuration und Time
* Mesh, Texture, Shader, Material und Camera
* User Interface
* Creation-Entries (`<Domain>ModuleEntry.Create`) als einzige public Instanziierungsgrenze
* `IBackendServiceRegistrar` — jedes Modul registriert seine eigenen Backend-Services
  owner-seitig; Composition ruft nur den Vertrag auf


Jedes Modul besitzt die für seine Funktion benötigte interne Verwaltung und gibt Ressourcen selbst frei. Peer-Abhängigkeiten werden über provider-owned Verträge mit expliziten Provider-/Consumer-Policies deklariert; konkrete Peer-Implementierungen bleiben durch TKE001 verboten. Jeder Modultyp gibt seine lifecycle-ordering prerequisites über `IModule.Dependencies` an.

**Zentrale Fragestellung:**

> _„Welche Features stellt die Engine bereit?“_

### Aktuelle Abhängigkeiten

- `TKE.API`
- `TKE.Core`
- `TKE.Internal`
- `TKE.Neutral`
- `TKE.Infrastructure`

### InternalsVisibleTo

`TKE.Modules` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel). Die Modul-Verträge mit `ModuleContractPolicyAttribute` sind
public (provider-owned Contracts); Composition konsumiert sie über `IModule` und die
öffentlichen Modul-Verträge, nicht über konkrete Modulklassen.

> **Grundsatz:** Modules enthalten die **konkreten Engine-Features**, nicht deren zentrale Orchestrierung.

---

## 🚀 TKE.Root

> Status: ✅ Stabil

Der **Root-Layer** ist der interne Engine-Einstieg und Igniter. Er kontrolliert den Startaufruf, delegiert den Aufbau an Composition und blockiert im Engine-Lauf. Root ist nicht die Assembly, die konkrete Module zusammensetzt. Der Game-Start erfolgt für Spiele über die öffentliche API-Fassade `EngineStartup`; Root ist die interne Runtime-Implementierung des öffentlichen Startvertrags `IEngineStartup`.

Er führt die verschiedenen Engine-Schichten zusammen und stellt den kontrollierten Übergang zwischen Engine und Anwendung her.

### Aktuelle Komponenten

- `EngineIgniter` — interne Implementierung von `IEngineStartup` und statischer
  `Ignite`-Einstieg (wird von der API-Fassade `EngineStartup` zur Laufzeit aufgelöst).
- `EngineBootstrap` — übergibt Spiel und Konfiguration an Composition
  (`EngineComposition.Compose`).
- Die Logger-Erzeugung liegt nicht mehr in Root; sie erfolgt in Composition über
  `ConsoleLoggerFactory` (Infrastructure) mit Sichtbarkeit aus
  `EngineLoggerVisible.toml`.

**Zentrale Fragestellung:**

> _„Wie wird aus den einzelnen Engine-Komponenten eine laufende Engine?“_

Der Root-Layer besitzt keine konkreten Modul-, Graphics-, Core- oder Infrastructure-Typen. Die Modulregistrierung und Core-Verknüpfung finden in Composition statt; der Core-Orchestrator führt die Modulphasen aus.

Root darf keine konkreten Module instanziieren oder über Root-eigene Registrierungsgrenzen referenzieren. Composition hält die Modulregistrierung. Module geben ihre Ressourcen selbst frei, und Core koordiniert die thread-affine Ausführung. `TKingEngine.Keeper` prüft die Grenzen beim Kompilieren.

### Aktuelle Abhängigkeiten

- [[Engine Schichtensystem#🎮 TKE.API|TKE.API]]
- [[Engine Schichtensystem#📜 TKE.Composition|TKE.Composition]]
- [[Engine Schichtensystem#🔒 TKE.Internal|TKE.Internal]]

### InternalsVisibleTo

`TKE.Root` gewährt `InternalsVisibleTo` ausschließlich an `TKingEngine.Tests`
(verbindliche IVT-Regel).

### Architekturprinzip

`TKE.Root` ist der interne **Zünder**. Die fachliche und technische Engine-Zusammenführung liegt in Composition; der Runtime-Lifecycle liegt in Core.

Interne Komponenten wie `EngineLoop` bleiben dabei intern.

Beispiel (aus Spielersicht nur die API-Fassade):

```csharp
EngineStartup.Start(game);
```

Der externe Consumer sieht somit den Startvertrag über die öffentliche API:

```text
EngineStartup (TKE.API)
   └── Start(IGame, GameConfig?)
```

und löst intern die Runtime-Implementierung auf:

```text
EngineIgniter (TKE.Root, interne Runtime-Implementierung von IEngineStartup)
```

aber nicht:

```text
EngineCompositionBuilder
EngineLoop
EngineOrchestrator
ModuleRegistration
interne Modulverträge
```

> **Grundsatz:** Root ist der **interne Zünder der Engine**. Er macht die Engine über die API-Fassade nutzbar, ohne selbst Teil der öffentlichen Game-API zu sein.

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
        I["-.-> InternalsVisibleTo (nur an TKE.Tests/Keeper)"]:::internal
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
    Graphics["🖌️ TKE.Neutral<br/>(Graphics)"]:::stable
    Internal["🔒 TKE.Internal"]:::internal
    Infrastructure["🛠️ TKE.Infrastructure"]:::stable
    Mathematics["📐 TKE.Mathematics"]:::isolated
    Modules["🧩 TKE.Modules"]:::stable
    Root["🚀 TKE.Root"]:::stable
    Assets["📦 TKE.Assets<br/>Content only"]:::documentation
    Keeper["🛡️ TKingEngine.Keeper<br/>Roslyn build analyzer"]:::tooling
    Test["🧪 TKE.Tests"]:::external

    %% ═══════════════════════════════════════
    %% External Technologies
    %% ═══════════════════════════════════════

    SilkNet["Silk.NET"]:::external
    Roslyn["Roslyn (installed .NET SDK)"]:::external

    %% ═══════════════════════════════════════
    %% Application Dependencies
    %% ═══════════════════════════════════════

    %% Compile-Oberfläche des Spiels: nur API + Mathematics (freigegebene Fachassembly).
    %% Der Game-Start erfolgt über die API-Fassade EngineStartup; die Engine-Runtime
    %% (Root) und die Engine-Content-Assets (Assets) werden als Runtime-Deployment in
    %% die Game-Ausgabe bereitgestellt, sind aber NICHT compile-sichtbar
    %% (ReferenceOutputAssembly=false). Keeper bleibt build-time Analyzer.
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

    %% Composition → Neutral (Graphics) wurde entfernt; Graphics wird über Modules
    %% integriert. Die verbleibende Kante Composition → Infrastructure dient nur der
    %% Logger-Erzeugung (ConsoleLoggerFactory/LoggerBootVisibility, Übergangslösung).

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
    Root --> Internal

    %% Root → Assets und Root → Infrastructure wurden entfernt; Root referenziert
    %% keine Infrastructure-/Modul-/Graphics-/Core-Implementierungen.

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
    %% InternalsVisibleTo (verbindliche Regel)
    %% ═══════════════════════════════════════

    %% IVT-Regel: Jede Produktions-Assembly gewährt InternalsVisibleTo AUSSCHLIEßLICH
    %% an TKE.Tests (und Keeper). Keine gegenseitige Freigabe zwischen Hauptschichten.
    %% Die Freigaben sind hier nicht als Einzelkanten eingezeichnet, sondern gelten
    %% für alle Produktions-Assemblies → TKE.Tests (Architekturtest
    %% InternalsVisibleToIsRestrictedToTestsAndKeeper erzwingt die Regel).

    %% ═══════════════════════════════════════
    %% Documentation
    %% ═══════════════════════════════════════

    Documentation
```

---

### Graphics-Abhängigkeitsgrenze

`TKE.Neutral` (Graphics-Fachbereich) referenziert `TKE.Internal` und `TKE.Mathematics`, aber nicht `TKE.Infrastructure`, `TKE.Modules`, `TKE.Composition` oder `TKE.Root`. Konkrete API-Backends liegen in `TKE.Infrastructure`, das `TKE.Neutral` konsumiert; die Abhängigkeitsrichtung darf nicht umgekehrt werden. Die Backend-Verträge (`IGraphicsBackend`, `IGraphicsBackendResolver`, `IGraphicsBackendServices`, `GraphicsBackendContext`) liegen in `TKingEngine.Infrastructure.Graphics.Backend` — dort, wo auch `GraphicsBackendResolver` liegt.

`InternalsVisibleTo` ist weiterhin nicht mit einer `ProjectReference` gleichzusetzen. Die verbindliche Regel: jede Produktions-Assembly gewährt IVT ausschließlich an `TKingEngine.Tests` (und Keeper); keine gegenseitige Freigabe zwischen Hauptschichten. Die Zusammenarbeit erfolgt über explizit freigegebene, contractsfähige Typen.
