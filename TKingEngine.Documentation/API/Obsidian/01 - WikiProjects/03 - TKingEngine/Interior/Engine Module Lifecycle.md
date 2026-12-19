---
Datum: 30.08.2026
Aktualisiert: 19.12.2026 – Creation-Entries, owner-seitige Backend-Registrierung, IVT-Regel (nur Tests/Keeper)
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Lifecycle
Architektur: "6.0"
---

# 🔄 TKE Module Lifecycle

## 🧭 Überblick

Das **TKingEngine (TKE) Module-System** bildet das strukturelle Fundament für die Komposition der Engine-Domänen. Jede Domäne ist als eigenständiges Modul gekapselt; der `EngineOrchestrator` kontrolliert ihren gemeinsamen Lebenszyklus.

Das zentrale Prinzip lautet:

> **Module besitzen ihre eigene Domänenlogik und Ressourcen. Der Orchestrator besitzt die Kontrolle über ihren Lebenszyklus.**

Ein Modul ist nicht für die Gesamtarchitektur verantwortlich. Es stellt seine Funktionalität bereit, verwaltet seine internen Komponenten und bindet sich über definierte Phasen in die Engine ein.

Typische Aufgaben eines Moduls:

* Aufbau interner Komponenten und Manager
* Laden und Anwenden von Konfiguration
* Auflösung seiner Peer-Module und provider-owned Contracts über `IModuleContext`
* Validierung des eigenen Zustands
* Aktivierung nativer oder hardwareabhängiger Komponenten
* Registrierung seiner Runtime-Systeme
* Ruhigstellung eigener Aktivität beim Shutdown
* Freigabe eigener Ressourcen in ihrem Ausführungskontext

### 📦 Domänen

Die Modulmenge wächst mit der Engine. Aktuell deckt das Module-System diese Domänen ab: Konfiguration, Zeit, Fenster, Eingabe, Cursor, Shader, Grafik, Assets, Mesh, Textur, Material, Kamera, Darstellung und UI. Die konkrete Liste ergibt sich aus der Komposition und ist kein Bestandteil der Architekturregeln.

---

# 🧩 Module Architecture

## 🧱 `IModule`

**Namespace:** `TKingEngine.Core.Module`

`IModule` ist der **vollständige, verpflichtende Modulvertrag**. Jedes registrierte Modul nimmt an jeder Phase teil – Phasen sind nicht optional.

```csharp
string Name { get; }
ModuleDisposalAffinity DisposalAffinity { get; }
IReadOnlyCollection<string> Dependencies { get; }
```

| Mitglied | Bedeutung |
|---|---|
| `Name` | eindeutiger Modulbezeichner für Orchestrierung und Logging |
| `DisposalAffinity` | der Ausführungskontext, in dem die finale Freigabe-Phase des Moduls laufen muss |
| `Dependencies` | erforderliche Module, die der Dependency-Planner vor dem Modul ordnet |

Der Vertrag erbt alle acht Lifecycle-Contracts. Damit ist ein Modul immer vollständig integriert, auch wenn einzelne Phasen keine Arbeit verrichten.

---

## 🔄 Lifecycle-Interfaces

**Namespace:** `TKingEngine.Core.Module.Lifecycle`

| Phase | Interface | Signatur | Aufgabe |
|---|---|---|---|
| 🏗️ Build | `IBuildableModule` | `Build()` | Aufbau des internen Modulzustands |
| ⚙️ Configure | `IConfigurableModule` | `Configure()` | eigene Konfiguration anwenden; ohne Context-Lookup |
| 🔌 Wire | `IWireableModule` | `Wire(IModuleContext, IServiceContext)` | Modulverträge und Backend-Dienste verdrahten |
| ✅ Validate | `IValidatableModule` | `Validate()` | Zustand und Voraussetzungen prüfen |
| 🚀 Activate | `IActivatableModule` | `Activate()` | operative Ressourcen erzeugen oder binden |
| 🔁 Runtime | `IRuntimeableModule` | `Runtime(IRuntimeRegistry)` | Runtime-Systeme registrieren |
| 🧊 Shutdown | `IShutdownableModule` | `Shutdown()` | laufende Aktivität ruhigstellen, Besitz bleibt erhalten |
| 🧹 Disposed | `IDisposableModule` | `Disposed()` | eigene Ressourcen freigeben |

`Configure` ist parameterlos. `Wire` erhält den pro Consumer gebundenen `IModuleContext` für Peer-Module und Modul-Contracts sowie den `IServiceContext` für Engine-/Backend-Dienste. Kein Modul erhält den schreibenden `IModuleRegistry`.

---

## 🧩 Modulzugriff über Registry und Context

`ModuleRegistry` ist der schreibende Registrierungsweg während der Composition. `IModuleContext` ist der lesende, pro Consumer gebundene Zugriff, den Core dem Modul in `Wire` bereitstellt.

```mermaid
flowchart LR
    Composition["🧩 Composition"] -->|registers| Registry["IModuleRegistry / ModuleRegistry"]
    Registry --> Context["IModuleContext / ModuleContext"]
    Context -->|Get<Module>()| Consumer["📦 Consumer module"]
    Context -->|GetContract<T>()| Contract["🤝 Provider-owned module contract"]
    Contract --> Provider["📦 Provider module"]
    Services["🧺 Backend IServiceContext"] --> Consumer
```

**Mechanismus:**

* Composition registriert die geplanten Module beim Orchestrator; Core füllt damit die `ModuleRegistry`.
* `ModuleContext.Get<TModule>()` löst eine konkrete Modulinstanz auf. Der Consumer muss den Provider in `IModule.Dependencies` deklarieren; Planner und Keeper prüfen diese Lifecycle-Kante.
* `ModuleContext.GetContract<T>()` und `GetContracts<T>()` lösen provider-owned Modulverträge auf. Die Provider-/Consumer-Policy begrenzt den Zugriff auch zur Laufzeit.
* `IServiceContext` bleibt für Engine-/Backend-Dienste wie Window-, Image-, Graphics- und Shader-Compiler-Backends, Threading, Worker und Diagnostics.
* `IServiceRegistry` ist der Composition-Schreibweg für diese Backend-/Engine-Dienste. Module erhalten ihn nicht.

### 🧾 Deklaration von Provider und Consumer

Jeder provider-owned Modulvertrag trägt `ModuleContractPolicyAttribute` und erklärt **welches Modul ihn bereitstellt** und **welche Module ihn verbrauchen dürfen**. Die Policy liegt beim Contract im Modulbereich, nicht in einem zentralen `ModuleServiceContracts`-Sammelcontainer.

Damit ist die Abhängigkeitsrichtung einer Domäne **explizit deklarierter Teil der Architektur** und nicht eine implizite Laufzeitauflösung. Ein nicht deklarierter Zugriff ist ein Architekturverstoß.

```csharp
modules.GetContract<IGraphicsDebugState>();
services.Get<IGraphicsBackendServices>();
```

### 🎯 Warum Verträge statt Modulreferenzen

| Modell | Folge |
|---|---|
| Modul → konkretes Peer-Modul ohne `Dependencies` | ungeplante Lifecycle-Kante; wird von Context/Core und Keeper zurückgewiesen |
| Modul → konkretes Peer-Modul über `IModuleContext` mit `Dependencies` | explizite Lifecycle-Abhängigkeit und klarer Zugriff auf die Peer-Domäne |
| Modul → provider-owned Contract über `IModuleContext` | schmale Fähigkeitsgrenze, wenn keine konkrete Modul-API benötigt wird |
| Modul → Backend-Dienst über `IServiceContext` | technische Integration bleibt von Modul-Lifecycle und Peer-Zugriff getrennt |

> **Modulzugriff erfolgt über `IModuleContext`; Backend-Zugriff über `IServiceContext`.** Beide Kontexte sind lesend. Registrierung und Lifetime bleiben bei Core/Composition.

### 🧩 Contract-Arten

| Contract-Familie | Zweck |
|---|---|
| 🧭 **Modul-Contracts** | provider-owned API einer Domäne, etwa Graphics, Assets, Shader oder UI; Auflösung über `IModuleContext` |
| 🪟 **Backend-Services** | Fenster-, Eingabe-, Grafik- und Compiler-Integrationen; Auflösung über `IServiceContext` |
| 🖌️ **Render-Contracts** | Datenerfassung und Bindung von Mesh- und Texturdaten für die Darstellung; Auflösung über `IModuleContext` |
| ⚙️ **Engine-Services** | Worker-Pool, Diagnostics, Threading und spät gebundene Game-Thread-Rückrufe; Auflösung über `IServiceContext` |
| 🛠️ **Konfigurationsverträge** | Konfigurationszugriff, Persistierung und Änderungsdienst |

### 🧱 Spätbindung

Die Game-Thread-Rückrufe sind beim Modulbau noch nicht vorhanden. Core stellt über `Internal.Core.Threading.IEngineGameThreadServices` einen spät bindbaren Vertrag bereit; die Core-Implementierung bindet ihn an die Loop, sobald diese existiert.

Damit bleibt ein Modul unabhängig davon, wie die Laufzeit später aufgebaut wird.

---

## 🎛️ `EngineOrchestrator`

**Namespace:** `TKingEngine.Core.Orchestrator`

Der Orchestrator ist die zentrale Instanz für Lifecycle-Kontrolle. Er besitzt die **Phase**, nicht die Ressourcen.

Seine Verantwortung:

* 📦 Registrierung der Module – nur vor Beginn der Build-Phase
* 📊 Verwaltung der Ausführungsreihenfolge
* 🩷 Durchsetzung der Phasenreihenfolge über eine Zustandsmaschine
* 🧊 Rückwärtsabbau bei Shutdown
* 🧊 Rückwärtsabbau bei fehlgeschlagener Komposition
* 🧹 Einhaltung der Freigabe-Affinität der Module

Der Orchestrator führt jede Phase für **alle** Module aus, in Registrierungsreihenfolge; Shutdown und Freigabe laufen rückwärts.

### 🧠 Orchestration-Phasen

Die Orchestrierung besitzt eine eigene Zustandsmaschine. Eine Phase ist nur ab der erwarteten Vorphase ausführbar.

```text
Created → Built → Configured → Wired → Validated → Activated → Runtime → Shutdown → Disposed
                                                     ↘ Faulted
```

| Regel | Verhalten |
|---|---|
| Registrierung | nur im Zustand `Created` |
| Phasenübergang | jede Phase verlangt ihren erwarteten Vorzustand |
| Phase fehlgeschlagen | Zustand `Faulted`, Rückwärtsabbau der bereits beteiligten Module |
| Shutdown | nur aus `Runtime` oder `Faulted`, einmalig |
| Freigabe | nur nach bestätigtem Runtime-Shutdown und im Zustand `Shutdown` |

---

## 🧩 `ModuleRegistry` und `IModuleContext`

**Contracts:** `TKingEngine.Core.Module.IModuleContext`, `TKingEngine.Core.Module.Registry.IModuleRegistry`

**Implementation:** `TKingEngine.Core.Module.Context.ModuleContext`, `TKingEngine.Core.Module.Registry.ModuleRegistry`

Composition registriert die geplanten Modulinstanzen im Core-Orchestrator. Core hält sie in der `ModuleRegistry` für Lifecycle und Read-Lookup. Jedes Modul erhält nur in `Wire` die beiden getrennten Read-Kontexte; `Configure` erhält keinen Context.

```csharp
var window = modules.Get<WindowModule>();
var graphics = modules.GetContract<IGraphicsDebugState>();
var contributors = modules.GetContracts<IAssetTypeContributor>();
```

Konkrete Modulzugriffe müssen als `IModule.Dependencies` deklariert sein. Provider-owned Modulverträge prüfen `ModuleContractPolicyAttribute` zur Laufzeit und durch TKE001/TKE007. Module bekommen nie `IModuleRegistry` und können keine Peer-Module registrieren.

---

## 🧺 `ServiceRegistry` und `IServiceContext`

**Contracts:** `TKingEngine.Core.Services`
**Implementation:** `TKingEngine.Core.Services`

Die `ServiceRegistry` ist der Schreibweg für Composition, der `IServiceContext` der Leseweg der Module **für Engine- und Backend-Dienste**. Core besitzt die generische Runtime-Implementierung; Composition füllt sie während des Engine-Aufbaus. Peer-Module und deren provider-owned Contracts werden ausschließlich über `IModuleContext` bezogen.

```csharp
services.Register<IEngineThreadingContext>(threading); // Composition
IEngineThreadingContext threading = services.Get<IEngineThreadingContext>(); // Modul
```

Die Registry enthält zwei Arten von Einträgen:

* ⚙️ **Engine-/Backend-Dienste** – Event-Bus, Threading-Kontext, Worker-Pool, Diagnostics, Game-Thread-Vermittler, Plattform- und Backend-Factories

Modulverträge und Peer-Kommunikation gehören nicht in diese Registry. Die Trennung hält Backend-Wiring und Modulabhängigkeiten sichtbar auseinander.

---

## 🏃 `IRuntimeRegistry`

**Vertrag:** `TKingEngine.Core.Module.IRuntimeRegistry`
**Adapter:** `TKingEngine.Composition.Runtime.Registry.RuntimeRegistry`

Die Runtime-Registry ist die Verbindung zwischen Module-System und Laufzeit. Module melden ihre Systeme an; sie kontrollieren den Frame-Ablauf nicht.

| Registrierung | Ausführungskontext |
|---|---|
| `RegisterInitializable` | 🪟 Platform |
| `RegisterRenderInitializable` | 🖥️ Render |
| `RegisterPreUpdate` | 🎮 Game |
| `RegisterUpdate` | 🎮 Game |
| `RegisterFixedUpdate` | 🎮 Game |
| `RegisterPostUpdate` | 🎮 Game |
| `RegisterFramePreparer` | 🎮 Game |
| `RegisterRender` | 🖥️ Render |

Die Registry leitet die Registrierungen an die Loop-Registry weiter. Module kennen die Loop-Struktur nicht.

---

## 🚀 `EngineCompositionBuilder`, `ModuleRegistration` und `ServiceRegistration`

**Assembly:** `TKingEngine.Composition`

Composition baut die Engine. `ModuleRegistration` ist die konkrete Modul-Instanziierungsgrenze: Module werden ausschließlich über ihre public Creation-Entries erzeugt; die Modulklassen bleiben `internal`. `ServiceRegistration` registriert die Runtime-Services; die **Backend-Services registriert jedes Modul owner-seitig** über `IBackendServiceRegistrar` (Composition ruft nur den Vertrag auf und referenziert keine Backend-Implementierungen). Root ruft Composition über die API-Fassade `EngineStartup` bzw. intern über `EngineIgniter` auf und referenziert keine Module-Implementierungen.

```text
🗝️ EngineStartup (API-Fassade) → 🚀 Root.EngineIgniter (intern)
   └── 🧩 EngineCompositionBuilder (nur Sequenz-Koordination)
          ├── 🖨️ Logger-Erzeugung + EngineLoggerVisible.toml
          ├── 🧭 ConfigurationBootstrap: Roots, Boot-Merge, Provider-Auswahl
          ├── ⚙️ EngineRuntimeCreation: Core-Runtime via IEngineRuntimeFactory
          ├── 📦 ModuleRegistration (Creation-Entries) / ServiceRegistration
          ├── 🧺 IBackendServiceRegistrar: owner-seitige Backend-Registrierung
          ├── 🔀 ModuleDependencyPlanner
          ├── 🩷 Build → Configure → Wire → Validate
          ├── 🏗️ EngineRuntimeWiring: Context + Loop + Game-Adapter
          └── 🧹 CompositionCleanup: Rollback bei Fehler
```

`EngineOrchestrator` im Core führt die Modulphasen aus. `EngineRuntimeLifecycleBindings` verbindet Plattform-Loaded, Shutdown und Disposal mit dem Orchestrator. Modulressourcen werden weiterhin ausschließlich durch ihre Eigentümer freigegeben.

---

# 🛡️ Architektur-Erzwingung

Die Modulgrenzen werden nicht nur dokumentiert, sondern **werkzeugseitig durchgesetzt**.

## 🧱 `Keeper` — Architektur-Analyzer

**Projekt:** `TKingEngine.Keeper` · **Namespace:** `TKingEngine.Keeper`

Der Keeper besteht aus drei Analyzern: Modulgrenzen, allgemeine Architekturgrenzen und Assembly-/Namespace-Konkordanz. Verstöße werden als **Compile-Error** gemeldet; Composition, Modules und Root binden den Analyzer ein.

Der Keeper schützt die Regeln dieses Modulsystems: Modulgrenzen, die Registrierungsgrenze der Wurzel, Ownership und Freigabe, Facade-Grenzen und die Deklaration von Provider und Consumer eines Dienstvertrags.

**Zentrale Fragestellung:**

> *„Welche Architekturregeln erzwingt der Compiler bereits vor der Ausführung?"*

Das vollständige Regelwerk mit allen Diagnose-Nummern, ihren Verletzungen, Beispielen und den korrekten Vorgehensweisen ist ausschließlich in [[Engine Keeper]] dokumentiert. Dieses Moduldokument beschreibt nur das Konzept.

### 🎯 Bedeutung

Architekturregeln sind damit **Teil des Build-Prozesses**. Ein Verstoß verhindert den Build, statt erst zur Laufzeit aufzufallen. Eine Implementierung, die kompiliert und läuft, kann trotzdem architektonisch falsch sein.

## 🧪 Architekturtests

Zusätzliche, Analyzer-unabhängige Prüfungen:

* Composition-Verträge referenzieren das Modul-Assembly nicht
* Modul-Konstruktoren nehmen keine konkreten Schwestermodule als Parameter an
* Die Runtime-Koordinationswurzel greift nicht in Modulimplementierungen oder modulinterne Freigaben hinein
* Die Phasenreihenfolge ist verpflichtend
* Eine fehlgeschlagene Phase baut rückwärts ab
* Jedes Modul besitzt Manager und Facade, öffentliche Verträge werden nur von Facades implementiert
* Vertragsschicht und Infrastruktur referenzieren die Laufzeit nicht
* Die Grafikschicht referenziert die Infrastruktur nicht
* Technologie-Pakete und Integrations-Namespaces bleiben in der Infrastruktur
* Nur die Infrastruktur und Tests verwenden Technologie-Pakete
* Der Keeper ist als Analyzer eingebunden
* `InternalsVisibleTo` ist ausschließlich für `TKingEngine.Tests` und `TKingEngine.Keeper` zulässig; keine gegenseitige Freigabe zwischen den Hauptschichten (Architekturtest `InternalsVisibleToIsRestrictedToTestsAndKeeper`)

---

# 🔄 Der vollständige Lifecycle

```mermaid
flowchart LR
    A["🏗️ Build"] --> B["⚙️ Configure"]
    B --> C["🔌 Wire"]
    C --> D["✅ Validate"]
    D --> E["🚀 Activate"]
    E --> F["🔁 Runtime"]
    F --> G["🧊 Shutdown"]
    G --> H["🧹 Disposed"]
```

Zeitliche Unterteilung:

```mermaid
flowchart LR
    A["Pre-Runtime<br/>🏗️ Build → ⚙️ Configure → 🔌 Wire → ✅ Validate"]
    B["Runtime Initialisierung<br/>🚀 Activate → 🔁 Runtime"]
    C["Runtime Betrieb<br/>🎮 Game · 🖥️ Render · ⚙️ Worker"]
    D["Abbau<br/>🧊 Shutdown → 🧹 Disposed"]

    A --> B --> C --> D
```

Die ersten vier Phasen laufen synchron im Plattform-Kontext während des Engine-Aufbaus. Danach wartet die Engine auf das Laden des nativen Fensters. Erst dann werden operative Ressourcen aktiviert und Runtime-Systeme registriert.

---

# 🏗️ Build

**Contract:** `IBuildableModule` · **Kontext:** 🪟 Platform

Die Build-Phase dient ausschließlich dem Aufbau des internen Modulzustands: Manager, State-Container, interne Datenstrukturen, lokaler Zustand.

**Erlaubt**

* eigene Manager und Komponenten erzeugen
* internen Zustand initialisieren
* eigene Ressourcen allokieren

**Nicht vorgesehen**

* Auflösung von Modul- oder Backend-Abhängigkeiten
* Abhängigkeit von nativen Plattformressourcen

> **„Was benötigt dieses Modul intern, um überhaupt aufgebaut zu sein?"**

---

# ⚙️ Configure

**Contract:** `IConfigurableModule` · **Kontext:** 🪟 Platform

`Configure(IServiceContext)` wendet die Konfiguration des Moduls an. Quellen sind Engine-Konfiguration, Konfigurationsdateien, Startwerte und Domänenkonfiguration.

Das Modul erhält hier bereits den Dienstkontext, darf aber noch keine operative Ressource erzeugen.

---

# 🔌 Wire

**Contract:** `IWireableModule` · **Kontext:** 🪟 Platform

Die Wire-Phase ist die eigentliche **Dependency-Resolution-Phase**. Das Modul löst seine benötigten **Verträge** über den Dienstkontext und verbindet seine internen Komponenten damit.

```csharp
services.TryGet<IGraphicsManagerProvider>(out IGraphicsManagerProvider graphics);
services.TryGet<IEngineThreadingContext>(out IEngineThreadingContext threading);
```

**Nicht vorgesehen**

* Erzeugung fremder Module
* Übernahme fremder Lifetime
* Erzeugung nativer Hardware-Ressourcen

### 🧭 Abhängigkeitsrichtung

Die Abhängigkeiten folgen der Domänenkette:

```mermaid
flowchart TD
    Config["🛠️ Konfiguration"] --> Platform["🪟 Fenster"]
    Platform --> Input["🎮 Eingabe"]
    Input --> Cursor["🖱️ Cursor"]
    Platform --> Graphics["🖌️ Grafik"]
    Graphics --> Shader["🧩 Shader"]
    Shader --> Material["🎨 Material"]
    Graphics --> Mesh["📐 Mesh"]
    Graphics --> Texture["🖼️ Textur"]
    Mesh --> Renderer["🖥️ Darstellung"]
    Texture --> Renderer
    Shader --> Renderer
    Renderer --> UI["🧰 UI"]
```

Die Richtung ergibt sich aus den Verträgen, nicht aus Modulreferenzen.

---

# ✅ Validate

**Contract:** `IValidatableModule` · **Kontext:** 🪟 Platform

Die Validate-Phase prüft, dass das Modul nach dem Wiring tatsächlich betriebsbereit ist:

* sind alle benötigten Verträge vorhanden?
* sind Konfigurationswerte gültig?
* ist der interne Zustand konsistent?
* sind die Voraussetzungen für die Aktivierung erfüllt?

```mermaid
flowchart TD
    A["🔌 Wire"] --> B{"✅ Valid?"}
    B -->|Yes| C["🚀 Activate möglich"]
    B -->|No| D["💥 Phase fehlgeschlagen"]
    D --> E["🧊 Rückwärtsabbau der Komposition"]
```

> **Nach erfolgreicher Validierung gilt die statische Komposition als konsistent.**

Ein Fehler hier beendet den Start und löst den Rückwärtsabbau aus – die Engine gelangt nicht in den Runtime-Betrieb.

---

# 🚀 Activate

**Contract:** `IActivatableModule` · **Kontext:** 🪟 Platform

Die Activation beginnt erst nach dem Laden des nativen Fensters. Sie erzeugt oder bindet operative Ressourcen, die native Plattformkontakte brauchen:

* native Backend-Instanzen
* Grafik-Backend und Surface
* physische Eingabegeräte
* Änderungsdienst und Hintergrundüberwachung

**Regel:** Die Registrierung von Runtime-Systemen ist in dieser Phase **verboten**. Dafür existiert die Runtime-Phase.

Die Aktivierung führt noch keine regelmäßige Frame-Arbeit aus.

---

# 🔁 Runtime

**Contract:** `IRuntimeableModule` · **Kontext:** 🪟 Platform

Die Runtime-Phase verbindet Module mit der Laufzeit. Module registrieren ihre Systeme über die Runtime-Registry.

| Modul | Registrierung |
|---|---|
| 🎮 Eingabe | `Initializable`, `PreUpdate`, `PostUpdate` |
| 🖱️ Cursor | `PreUpdate` |
| 📐 Kamera | `FramePreparer` |
| 🖌️ Grafik | `RenderInitializable` |
| 📐 Mesh | `RenderInitializable` |
| 🖼️ Textur | `RenderInitializable` |
| 🖥️ Darstellung | `Render`, `FramePreparer` |
| 🧰 UI | `Render` |
| 🛠️ Konfiguration · ⏱️ Zeit · 🧩 Shader · 🎨 Material · 📦 Assets | keine Runtime-Registrierung |

> **Das Module-System stellt Komponenten bereit. Die Laufzeit führt sie aus.**

Module ohne Runtime-Registrierung arbeiten über Verträge, Ereignisse oder Hintergrundarbeit, nicht über den Frame-Takt.

### 🎮 Das Spiel ist kein Modul

Die Spiellogik wird nicht über die Runtime-Registry registriert, sondern von der Kompositionswurzel über einen **Adapter** an die Laufzeit angebunden. Das Spiel erhält dadurch keine Lifecycle-Verträge und bleibt unabhängig vom Module-Lifecycle.

---

# 🧊 Shutdown

**Contract:** `IShutdownableModule` · **Kontext:** 🪟 Platform

Shutdown stellt eigene Aktivität ruhig und **gibt nichts frei**.

Typische Aufgaben:

* Hintergrundarbeit und Änderungsdienst beenden
* eigene Runtime-Aktivität abschalten
* Plattformkontakte abmelden

Darstellungsgebundene Module lassen diese Phase meist leer: ihre Aktivität gehört zum Render-Kontext und wird von der Laufzeit vor dieser Phase beendet.

Reihenfolge: **rückwärts zur Registrierung**, einmalig, Fehler einzelner Module verhindern die übrigen nicht.

---

# 🧹 Disposed

**Contract:** `IDisposableModule` · **Kontext:** 🪟 Platform oder 🖥️ Render, bestimmt durch `DisposalAffinity`

Die finale Freigabe-Phase gibt ausschließlich **eigene** Ressourcen frei.

### 🧊 Freigabe-Affinität

`ModuleDisposalAffinity` erklärt, in welchem Kontext die Freigabe laufen muss:

| Affinität | Bedeutung |
|---|---|
| `Platform` | Das Modul besitzt plattform- oder CPU-seitige Ressourcen. |
| `Render` | Das Modul besitzt darstellungsgebundene Ressourcen, die im Render-Kontext freigegeben werden müssen. |

Die Affinität wird **vom Modul selbst erklärt**, typischerweise abhängig davon, ob sein Manager darstellungsgebundene Ressourcen besitzt.

### 🔄 Zwei Freigabeläufe

```mermaid
flowchart TD
    S["🧊 Shutdown im Plattform-Kontext"]
    G["🎮 Game-Kontext beendet"]
    R["🖥️ Render-Kontext beendet<br/>dabei Render-affine Freigabe, Render-Kontext noch alive"]
    W["⚙️ Worker-Pool beendet"]
    P["🪟 Plattform-Freigabe<br/>verbleibende Module, rückwärts"]

    S --> G --> R --> W --> P
```

| Lauf | Kontext | Teilnehmer |
|---|---|---|
| Render-Freigabe | 🖥️ Render | nur Module mit `Render`-Affinität, solange der Render-Kontext lebt |
| Plattform-Freigabe | 🪟 Platform | alle noch nicht freigegebenen Module, rückwärts zur Registrierung |

Ein Modul wird **nur einmal** freigegeben. Die Orchestrierung führt eine Freigabeliste und überspringt bereits freigegebene Module.

### 🧹 Regeln

* Ein Modul gibt nur eigene Ressourcen frei.
* Ein Modul darf kein Schwestermodul freigeben.
* Die Lifetime der Module gehört zur Orchestrierung.
* Die Wurzel ruft keine modulinterne Freigabe auf.
* Freigabe erfolgt im Kontext, in dem die Ressource lebt.

---

# 🧱 Rückwärtsabbau bei fehlgeschlagener Komposition

Eine fehlgeschlagene Phase vor der Aktivierung baut die Komposition kontrolliert ab.

```mermaid
flowchart TD
    A["🩷 Phase schlägt fehl"] --> B["💥 Orchestrierung → Faulted"]
    B --> C["🧊 Shutdown rückwärts"]
    C --> D{"Komposition noch nicht aktiviert?"}
    D -->|Yes| E["🧹 Freigabe rückwärts"]
    D -->|No| F["🏃 Runtime-Koordinatoren übernehmen den Abbau"]
    E --> G["🧊 Render-affine Module werden nicht freigegeben"]
```

### 🧊 Affinität während des Rückbaus

Ein darstellungsgebundenes Modul wird beim Rückbau **nicht** freigegeben, wenn der Render-Kontext noch nicht existiert. Die Orchestrierung meldet diesen Fall als Fehler, statt die Affinität zu verletzen.

### 🏃 Aktivierung als Grenze

Nach der Aktivierung können Runtime-Koordinatoren bereits Hintergrundarbeit gestartet haben. Die finale Freigabe wird dann von der Runtime-Koordination übernommen, nicht vom sofortigen Rückbau.

---

# 🎯 Dependency & Ownership

```mermaid
classDiagram
    class EngineIgniter
    class EngineCompositionBuilder
    class ModuleRegistration
    class ModuleDependencyPlanner
    class ServiceRegistration
    class EngineOrchestrator
    class ModuleRegistry
    class IModuleContext
    class ServiceRegistry
    class IServiceContext
    class Module
    class Manager

    EngineIgniter --> EngineCompositionBuilder : starts composition
    EngineCompositionBuilder --> ModuleRegistration : creates modules
    EngineCompositionBuilder --> ServiceRegistration : registers runtime services
    ModuleRegistration --> ModuleDependencyPlanner : plans prerequisites
    ModuleRegistration --> EngineOrchestrator : registers modules
    EngineOrchestrator --> ModuleRegistry : owns registered instances
    EngineOrchestrator --> IModuleContext : supplies per-consumer lookup
    ServiceRegistration --> ServiceRegistry : publishes backend contracts
    EngineOrchestrator --> Module : manages lifetime
    Module --> Manager : owns
    Module --> IModuleContext : resolves peer modules/contracts
    Module --> IServiceContext : resolves engine/backend services
    IServiceContext --> ServiceRegistry : reads
```

| Ebene | Besitz |
|---|---|
| 🚀 Root | öffentlicher Einstieg und Lauf-Anforderung über Composition |
| 🎛️ Composition | Modulerzeugung, Backend-Service-Registrierung und Dependency-Planung |
| ⚙️ Core | `ModuleRegistry`/`ModuleContext`, Lifecycle-Kontrolle, Runtime-Orchestrierung und EngineLoop |
| 📦 Modul | eigene Manager, eigene Backends, eigene Ressourcen |

> **Access ≠ Ownership.** `ModuleContext` gibt lesenden Zugriff, aber keine Schreib- oder Lifetime-Verantwortung für Schwestermodule.

---

# ⚠️ Error Handling

## Pre-Runtime

Fehler in `Configure`, `Wire` oder `Validate` verhindern den Übergang in den Runtime-Betrieb. Die Orchestrierung geht in `Faulted` und baut rückwärts ab; Fehler des Rückbaus werden gesammelt und zusätzlich gemeldet.

## Shutdown und Freigabe

Jede Modulphase ist einzeln isoliert. Ein Fehler eines einzelnen Moduls verhindert die übrigen Module nicht; die Fehler werden gesammelt und als gebündelter Fehler gemeldet.

## Runtime-Freigabe

Die Freigabe registrierter Runtime-Systeme ist **nicht** pro System isoliert. Ein fehlgeschlagener Abbau eines registrierten Systems bricht die übrigen registrierten Systeme.

---

# 🔌 Module Interaction

| Lebensphase | Kommunikationsweg |
|---|---|
| ⚙️ Configure | Backend-Dienste über `IServiceContext`; keine Peer-Modul-Auflösung |
| 🔌 Wire | Peer-Module und Modul-Contracts über `IModuleContext`; Backend-Dienste über `IServiceContext` |
| 🚀 Aktivierung | eigene Ressourcen, Plattformkontakte |
| 🔁 Runtime-Registrierung | Runtime-Registry |
| 🏃 Runtime | Facades für das Spiel, Verträge zwischen Domänen, Ereignisbus |
| 🧊 Abbau | eigene Freigabe im erklärten Kontext |

### 🧰 Facades

Die öffentliche Zugangsseite einer Domäne richtet sich an das Spiel. Module verwenden untereinander Verträge, das Spiel verwendet Facades.

### 🎆 Ereignisbus

Für entkoppelte Signale steht der Ereignisbus zur Verfügung. Er ist kein Ersatz für die Kompositionsverträge und wird nicht für Aufbau oder Abhängigkeitsauflösung verwendet.

---

# ⚠️ Architectural Observations

## 1. Hartcodierte Modulreihenfolge

Composition stellt die bekannte Modulmenge bereit; jedes Modul deklariert seine Lifecycle-Prerequisites über `IModule.Dependencies`. `ModuleDependencyPlanner` topologisch sortiert die Module deterministisch und wirft bei fehlenden Modulen, doppelten Namen oder Zyklen vor dem Build. Provider-/Consumer-Serviceverträge deklarieren zusätzlich late-bound Kommunikationskanten, die nicht zwangsläufig eine Lifecycle-Order-Kante darstellen.

## 2. Vollständig verpflichtender Modulvertrag

Jedes Modul implementiert alle acht Phasen. Phasen ohne Arbeit bleiben leer. Das erzeugt einen einheitlichen Vertrag, aber zusätzlichen Boilerplate.

## 3. Plattformgebundener Lifecycle

Aufbau, Aktivierung, Runtime-Registrierung und Plattformfreigabe laufen im Plattform-Kontext. Darstellungsgebundene Initialisierung und Freigabe laufen im Render-Kontext, Simulation im Game-Kontext. Der Lifecycle ist damit nicht vollständig sequenziell.

## 4. Uneinheitliche Fehlerisolation

Modulphasen sind isoliert, die Freigabe registrierter Runtime-Systeme ist es nicht.

## 5. Freigabe-Affinität ist nicht testseitig erzwungen

Die Affinität wird vom Orchestrator angewendet, aber kein Architekturtest prüft die deklarierten Werte der Module. Eine falsch erklärte Affinität fällt daher erst zur Laufzeit auf.

## 6. Kontextprüfung ist ungleich verteilt

Die Freigabe-Phasen prüfen ihren Kontext, die Shutdown-Phase nicht. Der Plattform-Kontext der Shutdown-Phase ergibt sich aus der Runtime-Koordination, nicht aus einer eigenen Prüfung.

---

# 📚 Relevant Code References

### 🧩 Modulvertrag und Lifecycle

```text
TKingEngine.Core/Module/IModule.cs
TKingEngine.Core/Module/Lifecycle/
TKingEngine.Core/Module/Lifecycle/ModuleDisposalAffinity.cs
```

Enthält: `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IShutdownableModule`, `IDisposableModule`.

### 🔗 Modul-Contracts und Backend-Services

```text
TKingEngine.Modules/<Module>/Contracts/*Contracts.cs
TKingEngine.Internal/Assets/
TKingEngine.Internal/Mesh/Data/
TKingEngine.Internal/Texture/Data/
TKingEngine.Internal/Shader/Binary/IShaderBinarySource.cs
TKingEngine.Internal/Composition/ModuleArchitectureAttributes.cs
```

Die Modul-Contracts (provider-owned, mit `ModuleContractPolicyAttribute`) sind public;
sie sind die einzige Surface, über die Composition auf Modul-Funktionalität zugreift.
Die Modulklassen selbst bleiben `internal` (Instanziierung nur über die
Creation-Entries `<Domain>ModuleEntry.Create`).

### 🧺 Services

```text
TKingEngine.Core/Services/IService.cs
TKingEngine.Core/Services/IServiceRegistry.cs
TKingEngine.Core/Services/IServiceContext.cs
TKingEngine.Core/Services/ServiceRegistry.cs
TKingEngine.Core/Services/ServiceContext.cs
TKingEngine.Core/Services/IBackendServiceRegistrar.cs
```

`IBackendServiceRegistrar` ist der owner-seitige Registrierungsvertrag: jedes Modul,
das Backend-Services benötigt, registriert sie selbst; Composition ruft nur den
Vertrag auf.

### 🏃 Runtime

```text
TKingEngine.Core/Module/IRuntimeRegistry.cs
TKingEngine.Composition/Runtime/Registry/RuntimeRegistry.cs
TKingEngine.Core/Loop/Registry/EngineLoopRegistry.cs
```

### 🎛️ Orchestrierung

```text
TKingEngine.Core/Orchestrator/EngineOrchestrator.cs
```

### 🚀 Kompositionswurzel

```text
TKingEngine.API/Core/Engine/EngineStartup.cs
TKingEngine.Root/EngineIgniter.cs
TKingEngine.Composition/EngineComposition.cs
TKingEngine.Composition/EngineCompositionBuilder.cs
TKingEngine.Composition/Registration/ModuleRegistration.cs
TKingEngine.Composition/Registration/ServiceRegistration.cs
TKingEngine.Composition/Bootstrap/ConfigurationBootstrap.cs
TKingEngine.Composition/Runtime/EngineRuntimeCreation.cs
TKingEngine.Composition/Runtime/EngineRuntimeWiring.cs
TKingEngine.Composition/Runtime/EngineRuntimeLifecycleBindings.cs
TKingEngine.Composition/Runtime/CompositionCleanup.cs
TKingEngine.Core/Loop/EngineGameThreadServices.cs
```

### 📦 Module

```text
TKingEngine.Modules/<Domäne>/<Domäne>Module.cs
TKingEngine.Modules/UserInterface/UIModule.cs
```

### 🛡️ Architektur-Erzwingung

```text
TKingEngine.Keeper/ModuleBoundaryAnalyzer.cs
TKingEngine.Keeper/ArchitectureBoundaryAnalyzer.cs
TKingEngine.Tests/Architecture/
```

---

# 🧭 Lifecycle Summary

```mermaid
flowchart TD
    A["🚀 EngineIgniter"] --> B["🧩 Composition: Module + Services registrieren"]
    B --> C["⚙️ Infrastruktur-Dienste registrieren"]
    C --> D["🏗️ Build"]
    D --> E["⚙️ Configure"]
    E --> F["🔌 Wire"]
    F --> G["✅ Validate"]
    G --> H["🪟 Fenster geladen"]
    H --> I["🚀 Activate"]
    I --> J["🔁 Runtime-Registrierung"]
    J --> K["🖥️ Render- und 🎮 Game-Kontext gestartet"]
    K --> L["🧊 Shutdown"]
    L --> M["🖥️ Render-affine Freigabe"]
    M --> N["🏃 Runtime-Kontexte beendet"]
    N --> O["🪟 Plattform-Freigabe, rückwärts"]
    O --> P["🏁 Engine Shutdown"]
```

### 🎯 Die wichtigsten Architekturregeln

**Die Orchestrierung kontrolliert den Lifecycle, nicht die Ressourcen.**

**Nur Composition instanziiert konkrete Module; Root referenziert keine Module-Implementierungen.**

**Module besitzen ihre internen Manager und Ressourcen.**

**Module beziehen Verträge, keine konkreten Schwestermodule.**

**Build und Configure bereiten das Modul vor, Wire löst Abhängigkeiten, Validate sichert Konsistenz.**

**Activate bindet operative Ressourcen, Runtime registriert Systeme.**

**Shutdown stellt Aktivität ruhig, Disposed gibt Besitz frei.**

**Freigabe läuft im vom Modul erklärten Kontext.**

**Architekturverstöße sind Compile-Fehler, nicht Laufzeitfehler.**

### 🧱 Das Lifecycle-Modell in einem Satz

> **TKE baut Module isoliert auf, konfiguriert und verdrahtet Peer-Abhängigkeiten über `IModuleContext` und Backend-Dienste über `IServiceContext`, validiert ihre Konsistenz, aktiviert sie nach dem Laden der Plattform, übergibt ihre Runtime-Systeme an die Laufzeit, stellt ihre Aktivität ruhig und gibt ihren Besitz in dem Kontext frei, den das Modul erklärt.**

---
