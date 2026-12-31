---
Datum: 01.08.2026
Aktualisiert: 19.12.2026 – API-Start-Fassade, Runtime-Contracts, IVT-Regel (nur Tests/Keeper), Neutral-Namensraum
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
Architektur: "6.0"
---

# 🏗️ TKE Engine Architecture

## 🧭 Overview

Die **TKE Engine Architecture** beschreibt den strukturellen Aufbau der _TKingEngine (TKE)_ – vom Einstieg einer Client-Anwendung über die Engine-Komposition und das Module-System bis hin zu Runtime, Plattform- und Grafik-Infrastruktur.

Dieses Dokument ist der **zentrale Einstieg** in die Engine-Architektur. Es erklärt das große Bild: welche Verantwortungsbereiche existieren, wie sie miteinander verbunden sind und welches Prinzip die Struktur trägt. Detailfragen einzelner Systeme werden in den spezialisierten Dokumenten beantwortet (siehe [[#🔗 12. Documentation References]]).

Das zentrale Architekturprinzip lautet:

> **Die Engine trennt Composition, Lifecycle-Orchestrierung und Runtime-Ausführung voneinander.**

Dadurch weiß jeder Bereich nur über die Verantwortlichkeiten, die er tatsächlich besitzt.

### 🗺️ Architektur auf einen Blick

```mermaid
flowchart TD
    App["🎮 Client Application"]
    Entry["🗝️ EngineStartup (TKE.API) — öffentliche Start-Fassade"]
    Root["🚀 TKE.Root — EngineIgniter (intern)"]
    Comp["🧩 TKE.Composition — Module Composition Root"]
    Modules["📦 Engine Modules"]
    Runtime["🏃 Engine Runtime"]
    Platform["🪟 Platform Infrastructure"]
    Graphics["🖌️ Graphics Infrastructure"]

    App --> Entry
    Entry --> Root
    Root --> Comp
    Comp --> Modules
    Comp --> Runtime
    Runtime --> Modules
    Modules --> Platform
    Modules --> Graphics
    Runtime --> App
```

Vier Verantwortungsbereiche, getrennt aber verbunden:

```text
🧩 Composition   →  was existiert und wie es verbunden wird
🎛️ Lifecycle     →  wann etwas aufgebaut, aktiviert, ausgeführt und abgebaut wird
🏃 Runtime       →  wann und auf welchem Ausführungskontext Arbeit stattfindet
📦 Modules       →  die Domänen selbst, mit eigener Logik und eigenen Ressourcen
```

---

# 🏛️ 1. Engine Architecture Philosophy

TKE ist keine Sammlung von Subsystemen, sondern eine **Schicht zwischen Spiel und Technologie**. Das Spiel arbeitet mit Engine-Konzepten; Plattform-, Eingabe- und Grafiktechnologien sind Implementierungen dieser Konzepte und bestimmen nicht die Architektur.

Die Struktur folgt drei Grundentscheidungen:

**🧩 Composition ist getrennt von Ausführung.**
Der Aufbau der Engine ist ein abgeschlossener Prozess. Er endet, bevor die Engine operative Ressourcen erzeugt und bevor Laufzeitarbeit beginnt.

**🎛️ Lifecycle ist getrennt von Domänenlogik.**
Module entscheiden, *was* sie tun. Die Orchestrierung entscheidet, *wann* es geschieht. Kein Modul koordiniert den Lebenszyklus anderer Module.

**🏃 Runtime ist getrennt von konkreten Systemen.**
Die Laufzeit arbeitet gegen Ausführungskontexte und Runtime-Verträge, nicht gegen konkrete Spiel- oder Subsystemimplementierungen. Ein neues System ändert den Runtime-Ablauf nicht.

### 🧩 Verantwortungsbereiche

| Bereich | Verantwortung | Bewusst nicht verantwortlich für |
|---|---|---|
| 🎮 **Client Application** | Spiellogik, Nutzung öffentlicher Engine-Verträge | Engine-Aufbau, Ressourcenverwaltung, Lifecycle |
| 🚀 **TKE.Root / EngineIgniter** | Öffentlicher Einstieg, Default-Logger und Startanforderung | direkte Module-, Graphics- oder Core-Implementierungen |
| 🧩 **TKE.Composition** | Modulinstanziierung/-registrierung, allgemeine Services, Dependency-Plan und Core/Module-Wiring | Domänenlogik, Modulpayloads und GameContext-Implementierung |
| 🔒 **TKE.Internal** | neutrale Engine-interne Daten und Architektur-Metadaten | Modul-Lifecycle und generische Service-Registry |
| ⚙️ **TKE.Core** | Modul-Lifecycle, `ModuleRegistry`/`ModuleContext`, Backend-Service-Registry, Orchestrierung und EngineLoop | Modulimplementierungen und Composition-Abhängigkeit |
| 📦 **Engine Modules** | je eine Engine-Domäne, eigene Manager, eigene Ressourcen | Lifecycle anderer Module |
| 🏃 **Engine Runtime** | Ausführung der registrierten Runtime-Systeme auf ihren Kontexten | konkrete Systeme, Backend-Auswahl |
| 🪟 **Platform Infrastructure** | Fenster, Eingabe, Cursor, native Plattformkontakte | Engine-Konzepte, Rendering |
| 🖌️ **Graphics Infrastructure** | Backend-neutrale Grafikabstraktion und konkrete GPU-Backends | Spiellogik, Modul-Lifecycle |

Ein Modul ist dabei mehr als ein Container:

> **Ein Modul ist der Composition Root seiner eigenen Domäne.**

Es baut seine internen Komponenten selbst und kapselt sie nach außen über eine Facade. Die Engine kennt nur die Domäne, nicht ihre Internals.

---

# 🚀 2. Engine Entry & Startup

Der Einstieg liegt in der Client-Anwendung. Das Spiel übergibt seine Spielimplementierung an die **öffentliche API-Start-Fassade** `EngineStartup`; die Engine übernimmt ab diesem Punkt die Kontrolle über Aufbau und Betrieb.

```text
🎮 Application Main
      ↓
🗝️ EngineStartup.Start(game, config?)          (TKE.API — öffentliche Fassade)
      ↓
🚀 EngineIgniter.Start(game, config)            (TKE.Root — interne Runtime-Implementierung
      ↓                                          von IEngineStartup, zur Laufzeit aufgelöst)
🧩 EngineComposition.Compose(game, config)
      ↓
🏗️ EngineCompositionBuilder.Build(game, config)
      ├── 🖨️ Logger-Erzeugung (ConsoleLoggerFactory) + EngineLoggerVisible.toml
      ├── 🧭 ConfigurationBootstrap (Roots, Boot-Merge, Provider-Auswahl)
      ├── ⚙️ EngineRuntimeCreation (Core-Factory: IEngineRuntimeFactory)
      ├── 📦 ModuleRegistration + ModuleDependencyPlanner
      ├── 🧺 ServiceRegistration (Backend-Registrierung owner-seitig)
      ↓
⚙️ Core.EngineOrchestrator + EngineLoop
      ↓
🪟 Plattformbetrieb bis Shutdown
```

Die API-Fassade referenziert Root **nicht** compile-seitig: Sie löst den öffentlichen
Startvertrag `IEngineStartup` zur Laufzeit aus der deployten Engine-Runtime-Assembly
(`TKingEngine.Root`) auf. Das Spiel kennt damit weder Root noch interne
Bootstrap-Implementierungen; `TKE.Root` bleibt interne Engine-Schicht.

### Verantwortlichkeiten

**🗝️ `EngineStartup` (TKE.API)**
Öffentliche Start-Fassade. Sie nimmt `IGame` (optional `GameConfig`) entgegen und
reicht sie an die Runtime-Implementierung des Startvertrags weiter. Sie ist bewusst
implementierungsfrei: keine Modul-, Logger- oder Runtime-Logik in der API.

**🚀 `EngineIgniter` / `IEngineStartup` (TKE.Root, intern)**
`EngineIgniter` ist die interne Root-Implementierung und implementiert den API-Vertrag
`IEngineStartup`. Ein Spiel kann optional `IGameConfigurable` vor der Composition
erhalten; der Igniter baut keine Module selbst und erzeugt keinen Logger mehr.

**🧩 `TKE.Composition`**
`EngineCompositionBuilder` koordiniert die Composition-Sequenz: Logger-Erzeugung und
Boot-Sichtbarkeit (`EngineLoggerVisible.toml`), Configuration-Bootstrap, Runtime-
Erzeugung über die Core-Factory, Modulregistrierung über die Modul-Entries,
Service-Registrierung (Backend-Services owner-seitig via `IBackendServiceRegistrar`),
Core-Orchestrator-Phasen und Runtime-/Shutdown-Handoff. Root referenziert keine
Core-, Graphics-, Module- oder Infrastructure-Implementierungen.

**🎮 Spielübergabe**
Core erzeugt den `GameContext` als Implementierung des API-Vertrags. Das Spiel erhält zur Initialisierung die öffentlichen Facades, nicht Lifecycle-Verträge, Registries oder Backends. `GameLifecycleAdapter` bindet Game-Phasen an den Core-Loop.

> **Start ist ein einmaliger, deterministischer Prozess.** Er endet mit einem validierten Zustand, nicht mit laufender Runtime-Arbeit.

---

# 🧩 3. Composition & Initialization

Die Engine wird in `TKE.Composition` aus Modulen zusammengesetzt. Composition stellt die Modulmenge bereit; Module deklarieren ihre Lifecycle-Prerequisites selbst. `ModuleDependencyPlanner` prüft fehlende Abhängigkeiten, doppelte Namen und Zyklen und erzeugt eine deterministische Reihenfolge.

Die Anzahl der Module wächst mit der Engine. Dieses Dokument beschreibt deshalb **nicht** die einzelne Module, sondern das Kompositionsprinzip. Die aktuelle Modulmenge und ihre genaue Reihenfolge ergeben sich aus der Komposition selbst.

### 📋 Kompositionsprinzip

```text
🗝️ EngineStartup (API-Fassade) → 🚀 Root.EngineIgniter (intern)
      ↓
🧩 EngineCompositionBuilder (koordiniert nur die Sequenz)
      ├── 🖨️ Logger-Erzeugung + EngineLoggerVisible.toml (Boot-Sichtbarkeit)
      ├── 🧭 ConfigurationBootstrap: Roots, Boot-Merge, Provider-Auswahl
      ├── ⚙️ EngineRuntimeCreation: Core-Runtime über IEngineRuntimeFactory
      ├── 📦 ModuleRegistration (Modul-Entries) → ModuleDependencyPlanner
      ├── 🧺 ServiceRegistration (Runtime-Services; Backend owner-seitig)
      ├── 🏗️ Pre-Runtime-Phasen (Build → Configure → Wire → Validate)
      ├── 🏗️ EngineRuntimeWiring: Context + Loop + Game-Kontext
      └── 🧹 CompositionCleanup: Rollback bei Fehler (AggregateException-Semantik)
      ↓
⚙️ Core.EngineOrchestrator
      ↓
🏗️ Pre-Runtime Initialization
```

Module werden ausschließlich über ihre provider-owned **Creation-Entries**
(`<Domain>ModuleEntry.Create`) instanziert; die Modulklassen bleiben internal.
Backend-Services registriert jedes Modul **selbst** über `IBackendServiceRegistrar`
(owner-seitig); Composition ruft nur den Vertrag auf und referenziert keine
Backend-Implementierungen. Die Core-Runtime (Orchestrator, Loop, Threading, Worker)
wird über die **Runtime-Factory** (`IEngineRuntimeFactory`/`EngineRuntimeFactory`,
Core) erzeugt und nur als Vertrag konsumiert; Lifecycle-, Threading-, Disposal- und
Rollback-Semantik bleiben unverändert.

Die Lifecycle-Prerequisites folgen einer Abhängigkeitskette von Grundlagen zu Verbrauchern:

```text
Grundlagen  →  Plattform  →  Eingabe  →  Grafik  →  Inhalte  →  Darstellung
```

Grundlagen (Konfiguration, Zeit) stehen vorn, weil sie von allen Domänen benötigt werden. Plattform und Eingabe folgen vor der Grafik, weil die Grafik den nativen Fensterkontext braucht. Inhaltsdomänen folgen vor der Darstellung, weil die Darstellung ihre Daten verwendet.

> Module deklarieren Lifecycle-Prerequisites; Composition plant daraus eine deterministische Reihenfolge. Provider-/Consumer-Service-Edges bleiben über Vertragspolicies explizit. `GameRequirements` filtert den derzeit fest registrierten Vollbestand nicht (TKE009 bleibt zurückgestellt).

### 🏗️ Pre-Runtime Initialization

Die Module durchlaufen gemeinsam vorbereitende Phasen, ohne operative Ressourcen zu erzeugen:

| Phase | Zweck |
|---|---|
| 🏗️ **Build** | Das Modul erstellt seine internen Komponenten und seinen eigenen Zustand. |
| ⚙️ **Config** | Das Modul übernimmt Konfiguration aus Engine-, Datei- und Startquellen. |
| 🔗 **Wire** | Das Modul löst Abhängigkeiten über Kontexte und Services. |
| ✅ **Validate** | Der entstandene Zustand wird geprüft; Fehler brechen den Start ab. |

Erst nach erfolgreicher Validierung erreicht die Engine die architektonische Grenze von reinem Aufbau zur nativen Plattform- und Hardware-Interaktion.

---

# 🔄 4. Lifecycle Overview

Der Engine-Lifecycle besteht aus zwei Ebenen, die getrennt dokumentiert sind: dem **Modul-Lifecycle** und dem **Runtime-Lifecycle**.

### 📦 Modul-Lifecycle

Module durchlaufen acht Phasen:

```mermaid
flowchart LR
    Build["🏗️ Build"] --> Config["⚙️ Config"]
    Config --> Wire["🔗 Wire"]
    Wire --> Validate["✅ Validate"]
    Validate --> Activate["🚀 Activate"]
    Activate --> Runtime["🔁 Runtime"]
    Runtime --> Shutdown["🧊 Shutdown"]
    Shutdown --> Dispose["🧹 Dispose"]
```

Die Phasen haben klar getrennte Bedeutungen:

* **Aufbau und Vorbereitung** – interner Zustand, Konfiguration, Abhängigkeiten
* **Aktivierung** – operative Ressourcen werden erzeugt oder gebunden, noch keine Frame-Arbeit
* **Runtime-Registrierung** – das Modul meldet seine Systeme der Laufzeit an
* **Shutdown** – laufende Aktivität wird ruhiggestellt, Ressourcen bleiben erhalten
* **Dispose** – Besitz wird freigegeben

Abbau erfolgt **rückwärts zur Aufbauordnung**, damit unterliegende Ressourcen so lange verfügbar bleiben, wie höherliegende Systeme sie benötigen.

→ Details: [[Engine Module Lifecycle]]

### 🏃 Runtime-Lifecycle

Registrierte Runtime-Systeme werden gegen Ausführungskontexte dispatcht. Die Laufzeit kennt nur Verträge, nicht konkrete Implementierungen:

```text
🟢 Initialisierung   →  einmalige Vorbereitung eines Systems
🔄 Simulationsphasen →  vorbereitende, variable und deterministische Schritte
🎨 Darstellung       →  Rendering des vorbereiteten Zustands
🧹 Freigabe          →  registrierte Systeme werden rückwärts entsorgt
```

Die Initialisierung ist nach Ausführungskontext getrennt: Systeme, die plattformgebundene Ressourcen vorbereiten, werden im Plattform-Kontext initialisiert; Systeme, die GPU-Ressourcen besitzen, im Render-Kontext.

→ Details: [[Engine Lifecycle]] und [[Engine Schichtensystem]]

---

# 🧵 5. Threading Overview

Die Engine verteilt Arbeit bewusst auf **vier Ausführungskontexte**. Neben dem Plattform-Kontext sind drei weitere Kontexte etabliert: **Game**, **Render** und **Worker**. Jeder Kontext besitzt eine klare Verantwortung; Arbeit wird an den zuständigen Kontext übergeben, nicht überall ausgeführt.

| Kontext | Verantwortung |
|---|---|
| 🪟 **Platform** | Native Plattformkontakte: Fensterbetrieb, Fenster- und Resize-Ereignisse, Eingabeabholung, Plattformkommandos. Startet und koordiniert die Engine. |
| 🎮 **Game** | Spielsimulation: Zeitfortschritt, Eingabeauswertung, Simulationsschritte, Vorbereitung des darzustellenden Zustands. |
| 🖥️ **Render** | Darstellung: GPU-Ressourcen, Kommandoaufbau, Swapchain-Betrieb, Präsentation. |
| ⚙️ **Worker** | Hintergrundarbeit, die die Laufzeit nicht blockieren darf, etwa Shader-Kompilierung. Dieser Kontext ist nicht exklusiv: ein Pool betreibt mehrere Threads derselben Rolle. |

### 🧠 Grundprinzipien

**Der Plattform-Kontext führt keine Simulation und kein Rendering aus.**
Er nimmt native Ereignisse entgegen und übergibt die Arbeit an den zuständigen Kontext. Damit bleibt der native Fensterbetrieb unabhängig von der Dauer der Engine-Arbeit.

**Simulation und Darstellung laufen getrennt und mit unterschiedlicher Rate.**
Die Engine betreibt zwei unabhängige Takte: einen für die Simulation und einen für die Darstellung. Beide haben eigene Zeitbasis und eigene Frequenz.

**Jede Phase kennt ihren Kontext.**
Lifecycle-Phasen sind an ihren Ausführungskontext gebunden. Arbeit, die im falschen Kontext stattfindet, wird als Architekturverstoß erkannt statt still toleriert.

**Ressourcen gehören zu ihrem Kontext.**
Plattform-Ressourcen leben im Plattform-Kontext, GPU-Ressourcen im Render-Kontext. Freigabe erfolgt dort, wo die Ressource lebt.

→ Ausführungskontexte im Detail – Kontexte, Übergaben, Worker-Pool, Kontextgebundenheit der Phasen, Threading beim Abbau und die Threading-Kennzeichnungen: [[Engine Threading]]

---

# 🏃 6. Runtime & Frame Overview

Ein Frame besteht aus zwei getrennten Hälften: **Simulation** und **Darstellung**. Sie laufen auf verschiedenen Kontexten und treffen nur an einem klar definierten Punkt aufeinander.

```mermaid
flowchart LR
    Platform["🪟 Platform — native Ereignisse"]
    Game["🎮 Game Runtime — Simulation"]
    State["📦 Vorbereiteter Frame-Zustand"]
    Render["🖥️ Render Runtime — Darstellung"]
    Screen["🖌️ Präsentation"]

    Platform -->|"Übergabe"| Game
    Game -->|"prepared state"| State
    State -->|"Abholung"| Render
    Render --> Screen
    Platform -->|"Presentation-Änderungen"| Render
```

### 🎮 Simulationshälfte

Der Game-Kontext schreibt die Zeit fort, wertet Eingaben aus und führt die registrierten Simulationsphasen aus: vorbereitende Phase, variable Simulation, deterministische Schritte und Nachbearbeitung. Danach wird der darzustellende Zustand vorbereitet und als aktueller Frame-Zustand hinterlegt.

Die deterministischen Schritte sind von der variablen Simulation getrennt: Systeme mit festem Zeitschritt laufen in einer festen Schrittweite und in begrenzter Anzahl pro Frame.

### 🖥️ Darstellungshälfte

Der Render-Kontext arbeitet in seinem eigenen Takt. Er holt den aktuell vorbereiteten Frame-Zustand ab, baut die Darstellung auf und übergibt sie an die Grafik-Infrastruktur zur Präsentation. Ist der Zustand nicht neuer als der zuletzt dargestellte, wird die Darstellung übersprungen statt erneut ausgeführt.

Änderungen des Darstellungskontextes – etwa eine neue Fenstergröße – laufen nicht durch die Simulation, sondern vom Plattform-Kontext direkt in den Render-Kontext.

### 🧭 Architektonische Bedeutung

> **Die Simulation produziert Zustände. Die Darstellung verbraucht Zustände.**

Beide Seiten sind über den Frame-Zustand gekoppelt, aber nicht übereinander abhängig. Die Darstellungsrate kann steigen oder fallen, ohne die Simulation zu verändern; die Simulation kann langsamer oder schneller laufen, ohne die Präsentation zu blockieren.

→ Ablauf im Detail: [[Engine Lifecycle]] und [[Engine Schichtensystem]]

---

# 📡 7. Runtime Communication

Die Engine verwendet unterschiedliche Kommunikationswege für unterschiedliche Lebensphasen. Jeder Weg ist einer Phase zugeordnet und überschneidet sich bewusst nicht mit den anderen.

| Mechanismus | Lebensphase | Zweck |
|---|---|---|
| 🔗 **Module Context** | Komposition | Module beziehen andere Module ihrer Domäne. Bezug bedeutet nicht Besitz. |
| 🧭 **Service Context** | Komposition | Zugriff auf Plattform- und Backend-Services, ohne dass Module Backends selbst auswählen. |
| 📜 **Runtime Registry** | Runtime-Registrierung | Module melden ihre Systeme der Laufzeit an; die Laufzeit kennt nur Verträge. |
| 🎆 **Event Communication** | Runtime | Entkoppelte Signale zwischen Systemen, ohne direkte Abhängigkeiten. |
| 🧰 **Facades** | Runtime | Öffentliche Zugänge einer Domäne für das Spiel, ohne Zugriff auf Modulinternals. |

Das Grundmuster:

```text
Komposition  →  Kontexte und Registries
Runtime      →  Verträge, Facades und Ereignisse
```

> **Module instanziieren ihre Peers nicht selbst.** Jedes Modul deklariert seine benötigten Peer-Services und Lifecycle-Prerequisites; Composition löst die Verträge und plant die Registrierung.

---

# 🧠 8. Architecture Layers

Die Engine ist in klar getrennte Schichten organisiert. Jede Schicht besitzt eine eigene Verantwortung und eine eigene Sichtbarkeitsgrenze.

```mermaid
flowchart TD
    App["🎮 Spiel / Client"]
    API["🗝️ API — öffentliche Verträge"]
    Root["🚀 Root — EngineIgniter (intern)"]
    Modules["📦 Modules — Engine-Domänen"]
    Core["🧠 Core — Orchestrierung & Runtime"]
    Comp["🧩 Composition — Module Assembly"]
    Internal["🧱 Internal — interne Engine-Verträge"]
    Neutral["🖌️ Neutral — backend-neutrale Graphics (Fachbereich Graphics)"]
    Infra["⚙️ Infrastructure — Plattform- & GPU-Backends"]
    Math["📐 Mathematics — Grundlagen"]

    App --> API
    App --> Math
    API --> Math
    Root --> API
    Root --> Comp
    Root --> Internal
    Comp --> API
    Comp --> Core
    Comp --> Infra
    Comp --> Internal
    Comp --> Modules
    Modules --> API
    Modules --> Core
    Modules --> Neutral
    Modules --> Infra
    Modules --> Internal
    Infra --> Neutral
    Infra --> Internal
    Core --> Internal
    Core --> API
    Internal --> Math
    Internal --> API
    Neutral --> Math
    Neutral --> Internal
```

| Schicht | Verantwortung |
|---|---|
| 🗝️ **API** | Öffentliche Verträge für Spiele und externe Consumer, inkl. Start-Fassade `EngineStartup`. Besitzt keine Behaviour und referenziert Root nicht. |
| 🧱 **Internal** | Interne Verträge der Engine selbst; trennt öffentliche Nutzung von Engine-interner Kommunikation. |
| 📐 **Mathematics** | Mathematische Grundlagen ohne Engine-Bezug; bewusst freigegebene Fachassembly, die Spiele direkt referenzieren dürfen. |
| 🖌️ **Neutral** | Backend-neutrale Grafikabstraktion (Fachbereich `Graphics`): Geräte, Ressourcen, Kommandos, Pipelines, Präsentation. Projekt/Assembly heißen exakt `TKingEngine.Neutral`. |
| ⚙️ **Infrastructure** | Konkrete Plattform- und GPU-Backends sowie Technologie-Wrapper; auch die Backend-Verträge und -Dienste (`Graphics.Backend`) und die Logger-Infrastruktur. |
| 🧩 **Composition** | Obere Integrationsschicht: Modulregistrierung über Modul-Entries, Service-Registrierung, Dependency-Planung und Runtime-Aufbau über die Core-Factory. Referenziert Neutral nicht direkt. |
| 🧠 **Core** | Orchestrierung, Runtime-Ausführung, Zeit, Ereignisse, Threading; Runtime-Contracts und Factory; referenziert Internal und API, nicht Composition. |
| 📦 **Modules** | Engine-Domänen, provider-owned Service-Verträge, Creation-Entries, Manager und Ressourcen; owner-seitige Backend-Registrierung; referenziert nicht Composition. |
| 🚀 **Root** | `EngineIgniter` als interne Runtime-Implementierung des Startvertrags; nutzt Composition und referenziert nicht Modules, Neutral, Core oder Infrastructure. |

Die Richtung der Abhängigkeiten ist Teil der Architektur: höhere Schichten verwenden niedrigere, nie umgekehrt. Technologie entscheidet nicht über Engine-Konzepte; Backends implementieren sie. Die Compile-Richtung zwischen Neutral und Infrastructure ist `Infrastructure → Neutral` (Infrastructure implementiert die neutralen Abstraktionen); die Schichtlinie `Modules → Neutral → Infrastructure` beschreibt die Integrationsreihenfolge, keinen Zyklus.

→ Schichten, Namespaces, Assembly-Grenzen und Referenzgraph: [[Engine Schichtensystem]]

## 🔐 Sichtbarkeit & Vertragsarchitektur

Die Sichtbarkeitsgrenzen sind verbindliche Architektur und werden technisch erzwungen:

* **`InternalsVisibleTo` ist ausschließlich für `TKingEngine.Tests` und
  `TKingEngine.Keeper` zulässig.** Sämtliche Hauptschichten haben ein striktes
  gegenseitiges IVT-Verbot; interne Produktionsimplementierungen bleiben `internal`.
* **Assembly-übergreifende Zusammenarbeit läuft über explizite Verträge:**
  public Modul-Contracts mit `ModuleContractPolicyAttribute`, public Creation-Entries
  (`<Domain>ModuleEntry.Create`), `IBackendServiceRegistrar` (owner-seitige
  Backend-Registrierung) und die Core-Runtime-Contracts
  (`IEngineRuntimeFactory`, `IEngineOrchestratorContract`, `IEngineLoopContract`).
* **Die öffentliche API exponiert keine Implementierungsdetails.** Die Shader-API ist
  interfacebasiert (`IShaderProgram`/`IShaderProgramVariant`); mutable Runtime-Objekte
  liegen modular intern.
* **Standard-Testarchitektur:** Alle Tests liegen in `TKingEngine.Tests`; Unit-Tests
  interner Typen greifen über die freigegebene `InternalsVisibleTo`-Ausnahme
  (nur `TKingEngine.Tests`/`TKingEngine.Keeper`) zu. Es gibt keine bedingte
  Kompilierung von Testcode in Produktionsassemblys; Testcode ist niemals Teil des
  Produktions-Builds.

→ Details und Regelwerk: [[Engine Schichtensystem]] und [[Engine Keeper]]

---

# 🧹 9. Ownership & Resource Management

Das Ownership-Modell ist eine der tragenden Regeln der Engine.

### 🎯 Grundprinzipien

**📦 Jedes Modul besitzt seine eigenen Ressourcen.**
Manager, Backends und interne Komponenten gehören dem Modul, das sie erzeugt.

**📦 Kein Modul übernimmt Besitz eines Schwestermoduls.**
Ein Modul darf ein anderes Modul beziehen, aber niemals dessen Lifetime verwalten.

```text
Module A
   ├── owns     → eigene Manager
   ├── owns     → eigene Backends
   ├── accesses → Module B
   ✕            → darf Module B nicht freigeben
```

**🧠 Der Orchestrator besitzt Lifecycle-Kontrolle, nicht Ressourcen.**
Er entscheidet, wann Phasen ausgeführt werden. Er ist nicht der Besitzer modulinterner Freigabe-Implementierungen.

**🧩 Besitz und Ausführungskontext sind getrennte Fragen.**
Wer eine Ressource besitzt, ist eine andere Frage als wo sie lebt und wo sie freigegeben werden muss. Eine Ressource wird in dem Kontext freigegeben, in dem sie existiert – nicht im Kontext, der den Abbau anstößt.

> **Ownership folgt der Domäne, Freigabe folgt dem Kontext.**

Der zentrale Abbau koordiniert deshalb nur die Reihenfolge und die Fehlerbehandlung. Die eigentliche Freigabe bleibt in den zuständigen Systemen.

→ Konkrete Freigabereihenfolgen und Ressourcenverwaltung: [[Engine Lifecycle]]

---

# 🧊 10. Shutdown Overview

Der Abbau ist bewusst in zwei getrennte Schritte zerlegt.

```mermaid
flowchart TD
    Close["🪟 Plattform: Shutdown-Anfrage"]
    Quiesce["🧊 Shutdown — laufende Aktivität ruhigstellen"]
    Stop["🏃 Runtime-Betrieb beenden"]
    Proof["✅ Beendigung bestätigt"]
    Dispose["🧹 Dispose — Besitz freigeben"]

    Close --> Quiesce
    Quiesce --> Stop
    Stop --> Proof
    Proof --> Dispose
```

**🧊 Shutdown** beendet laufende Aktivität, ohne Ressourcen freizugeben. Systeme werden ruhiggestellt, damit nichts mehr arbeitet, während Besitz und Zusammenhänge noch intakt sind.

**🏃 Beenden des Runtime-Betriebs** stoppt die Ausführungskontexte in einer festen Reihenfolge, damit kein Kontext Ressourcen freigibt, während ein anderer sie noch verwendet.

**🧹 Dispose** gibt Besitz frei, und zwar erst, wenn der Runtime-Betrieb nachweislich beendet ist. Ein nicht bestätigter Abbau verhindert den Freigabe-Phase, statt sie zu riskieren.

Der Abbau wird durch die Kompositionswurzel koordiniert und läuft rückwärts zur Aufbauordnung. Fehler einzelner Schritte verhindern die übrigen Schritte nicht.

→ Vollständiger Ablauf: [[Engine Lifecycle]] und [[Engine Module Lifecycle]]

---

# 🏛️ 11. Architectural Principles

| Prinzip | Bedeutung |
|---|---|
| 🎯 **Separation of Responsibilities** | Einstieg, Komposition, Orchestrierung, Runtime und Domänen besitzen jeweils genau eine Verantwortung. |
| 📦 **Modular Architecture** | Jede Domäne ist ein Modul und der Composition Root ihrer selbst. |
| 🔌 **Loose Coupling** | Module beziehen einander über deklarierte Dienstverträge; Runtime-Kommunikation läuft über Verträge, Facades und Ereignisse. |
| 🧭 **Explicit Composition** | Aufbau erfolgt in definierter Reihenfolge, ohne automatische Sortierung oder Reflexion. |
| 🩷 **Lifecycle Separation** | Aufbau, Aktivierung, Ausführung, Ruhigstellung und Freigabe sind getrennte Phasen mit getrennten Bedeutungen. |
| 🧹 **Resource Ownership** | Besitz folgt der Domäne; Freigabe folgt dem Ausführungskontext; Schwestermodule bleiben unberührt. |
| 🧵 **Thread-Aware Execution** | Arbeit ist an Ausführungskontexte gebunden; Phasen kennen ihren Kontext, Verstöße werden erkannt. |
| 🔄 **Runtime Abstraction** | Die Laufzeit arbeitet gegen Verträge, nicht gegen konkrete Spiel- oder Subsystemimplementierungen. |
| 🔒 **Visibility Boundaries** | Die Architektur bestimmt die Sichtbarkeit: IVT ist nur für Tests/Keeper zulässig, Hauptschichten bleiben ohne gegenseitige Freigaben, assemblyübergreifende Zusammenarbeit läuft über explizite Verträge. |
| 🧩 **Extensibility** | Neue Domänen und Backends integrieren über Registrierung und Verträge, ohne Grundprinzipien zu ändern. |
| 🛡️ **Architektur-Erzwingung** | Architekturgrenzen werden technisch geprüft: Verstöße verhindern den Build oder schlagen zur Laufzeit fehl. Das Regelwerk ist in [[Engine Keeper]] dokumentiert. |

### ⚠️ Offene Architekturpunkte

Diese Punkte sind **keine etablierte Architektur**, sondern bekannte Grenzen des aktuellen Standes:

* **Explizite Komposition ohne automatische Abhängigkeitsordnung.** Die Reihenfolge wird manuell gepflegt; wachsende Modulzahlen erhöhen die Pflegelast.
* **Lifecycle-Verträge sind vollständig obligatorisch.** Jedes Modul implementiert alle Phasen, auch wenn einzelne Phasen leer sind.
* **Der Einstieg ist an einen Fensterkontext gekoppelt.** Mehrere Fenster oder mehrere unabhängige Runtime-Kontexte sind im Lifecycle nicht als gleichwertige Konzepte modelliert.
* **Fehlerisolation ist ungleichmäßig verteilt.** Modul-Phasen sind einzeln isoliert; die Freigabe registrierter Runtime-Systeme ist es nicht.
* **Darstellungs- und Simulationsübergabe ist ein aktueller Zustand, kein gepufferter Austausch.** Die Engine übergibt den jeweils neuesten Zustand, ohne Mehrfach-Pufferung.
* **`EngineDiagnosticsSink`/`EngineDiagnosticsStore` liegen als konkrete Klassen in `TKE.Internal`.** Der Owner der Implementierung ist zu klären (Vorschlag: Core); der Vertrag bleibt in Internal.
* **Composition referenziert Infrastructure übergangsweise** für die Logger-Erzeugung (`ConsoleLoggerFactory`/`LoggerBootVisibility`); eine Contract-Lösung ist offen.
* **`EngineCompositionBuilder`** koordiniert zwar nur noch die Sequenz (ausgelagerte Komponenten), die geplante gründliche Strukturbereinigung ist jedoch separates Vorhaben.

---

# 🔗 12. Documentation References

Die spezialisierten Dokumente beantworten Detailfragen. Dieses Dokument dupliziert sie nicht.

| Dokument | Inhalt |
|---|---|
| [[Engine Lifecycle]] | Vollständiger Engine-Lebenszyklus: Start, Komposition, Initialisierung, Runtime-Betrieb, Abbau. |
| [[Engine Module Lifecycle]] | Modul-Lifecycle, Lifecycle-Verträge, Registrierung und Ownership eines Moduls. |
| [[Engine Schichtensystem]] | Schichten, Namespaces, Assembly-Grenzen, Sichtbarkeit und Referenzgraph. |
| [[Engine Keeper]] | Vollständiges Architektur-Regelwerk: alle TKE-Diagnosen, ihre Verletzungen, Beispiele und Durchsetzung. |
| [[Engine Threading]] | Ausführungskontexte Platform, Game, Render, Worker; Übergaben, Worker-Pool, Kontextgebundenheit der Phasen, Threading beim Abbau und die Threading-Kennzeichnungen. |
| [[Engine Emoji Vokabular]] | Semantisches Emoji-Vokabular der Dokumentation. |
| [[EngineLoop]] · [[EngineLifecycle]] · [[EngineOrchestrator]] · [[EngineFrameCycle]] | Core-Komponenten im Detail. |
| [[Engine Module Lifecycle]] · [[Engine Composition Builder]] · [[RuntimeRegistry]] | Modul-Context/Registry und Composition-Mechanismen im Detail. |
| [[EngineEventBus]] · [[EngineTimeManager]] | Runtime-Kommunikation und Zeitmodell. |
| [[Graphics Layer (WIP)]] · [[GraphicsBackend]] · [[ADR Graphics Backend Resolution]] · [[VulkanBackend]] | Grafikschicht und Backend-Auflösung. |
| [[Shader Architecture Responsibility Wall]] · [[Shader Public API]] | Shader-Domäne und ihre API-Grenzen. |
| [[EngineCompositionBuilder]] | Modul- und Runtime-Composition im Detail. |
| [[WindowSubsystem]] · [[InputAPI]] · [[CursorAPI]] · [[RenderSubsystem]] | Plattform- und Darstellungs-APIs. |

### 🧭 Noch nicht vorhanden

Folgende Themen haben derzeit kein eigenes Architekturdokument und wären sinnvolle Ergänzungen:

* **Shader-Pipeline** – Quelle, Kompilierung, Reflexion, Artefakte, Laufzeit-Rekomposition.
* **Asset- und Resource-Pipeline** – Mounts, Loader, Typ-Registrierung, datengetriebene Ressourcen.
* **Konfigurationssystem** – Konfigurationsroots, Startkonfiguration, Persistierung, Änderungsdienst.
* **UI-Schicht** – Overlay-Domäne und ihre Anbindung an die Darstellung.

---

# 🧭 13. Wartungsmodell der Dokumentation

Dieses Dokument ist bewusst hochlevelig und strukturell stabil.

**Dieses Dokument ändert sich nur, wenn:**

* ein Grundprinzip der Architektur sich ändert
* eine große Schicht eingeführt oder entfernt wird
* sich das Verhältnis zwischen großen Systemen ändert
* sich der Einstieg oder die Gesamtorganisation der Runtime ändert

**Dieses Dokument ändert sich nicht, wenn:**

* ein neues Modul hinzukommt
* ein bestehendes System mehr Implementierungsdetails erhält
* sich interne Abläufe, Typen oder Reihenfolgen innerhalb eines Systems ändern

Solche Änderungen gehören in das zuständige Spezialdokument. Die Hauptarchitektur bleibt damit über Architekturversionen hinweg gültig.

> **Die Hauptarchitektur erklärt das große Bild. Spezialdokumente erklären die Details.**

---
