---
Datum: 30.08.2026
Aktualisiert: 07.09.2026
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
---

# 🔄 TKE Module Lifecycle

## 🧭 Überblick

Das **TKingEngine (TKE) Module-System** bildet das strukturelle Fundament für die Komposition und Verwaltung der zentralen Engine-Subsysteme. Dazu gehören aktuell unter anderem:

* `WindowModule`
    
* `InputModule`
    
* `CursorModule`
    
* `GraphicsModule`
    
* `RendererModule`


Jedes dieser Subsysteme ist als eigenständiges Modul gekapselt. Dadurch bleiben die einzelnen Bereiche der Engine voneinander getrennt, während der `EngineOrchestrator` ihren gemeinsamen Lebenszyklus kontrolliert.

Das zentrale Prinzip lautet:

> **Module besitzen ihre eigene Domänenlogik und Ressourcen. Der Orchestrator besitzt dagegen die Kontrolle über ihren Lebenszyklus.**

Ein Modul ist damit nicht für die Gesamtarchitektur der Engine verantwortlich. Es stellt seine Funktionalität bereit, verwaltet seine internen Komponenten und bindet sich über definierte Lifecycle-Phasen in die Engine ein.

Zu den typischen Aufgaben eines Moduls gehören:

* Aufbau interner Komponenten und Manager
    
* Laden und Anwenden von Konfigurationen
    
* Auflösung von Abhängigkeiten zu anderen Modulen
    
* Verbindung mit Plattform- und Backend-Services
    
* Validierung des eigenen Zustands
    
* Aktivierung nativer beziehungsweise hardwareabhängiger Komponenten
    
* Registrierung von Runtime-Managern im Engine-Loop
    
* Freigabe eigener Ressourcen beim Shutdown
    

---

# 🧩 Module Architecture

Das Module-System besteht aus mehreren Komponenten, die jeweils eine klar abgegrenzte Verantwortung besitzen.

## 🧱 `IModule`

**Namespace:** `TKingEngine.Internal.Composition.Module`

`IModule` bildet den grundlegenden Vertrag eines Moduls.

```csharp
string Name { get; }
```

Das Interface definiert lediglich die Identität des Moduls. Die eigentliche Lifecycle-Logik wird über spezialisierte Interfaces ergänzt.

Dadurch bleibt der grundlegende Modulvertrag klein, während die konkreten Lifecycle-Fähigkeiten separat beschrieben werden.

---

## 🔄 Lifecycle Interfaces

**Namespace:** `TKingEngine.Composition.Lifecycle`

Der Lebenszyklus wird in mehrere klar voneinander getrennte Phasen aufgeteilt:

|Phase|Interface|Aufgabe|
|---|---|---|
|🏗️ Build|`IBuildableModule`|Aufbau des internen Modulzustands|
|⚙️ Config|`IConfigurableModule`|Laden und Anwenden von Konfiguration|
|🔌 Wire|`IWireableModule`|Auflösen externer Abhängigkeiten|
|✅ Validate|`IValidatableModule`|Überprüfung des Modulzustands|
|🚀 Activate|`IActivatableModule`|Aktivierung nativer/operativer Komponenten|
|🏃 Runtime|`IRuntimeableModule`|Integration in den Engine-Loop|
|🧹 Dispose|`IDisposableModule`|Deterministischer Ressourcenabbau|

Der `EngineOrchestrator` kann dadurch jede Phase unabhängig ausführen und nur diejenigen Module ansprechen, die den entsprechenden Lifecycle-Vertrag implementieren.

---

## 🎛️ `EngineOrchestrator`

**Namespace:** `TKingEngine.Core.Orchestrator`

Der `EngineOrchestrator` ist die zentrale Instanz für die Kontrolle des Module-Lifecycles.

Er verwaltet die registrierten Module in einer definierten Reihenfolge und führt die Lifecycle-Phasen sequenziell aus.

Seine Verantwortung umfasst insbesondere:

* Registrierung der Module
    
* Verwaltung ihrer Reihenfolge
    
* Ausführung der einzelnen Lifecycle-Phasen
    
* Einhaltung der definierten Reihenfolge
    
* Reverse-Order beim Shutdown
    
* Kontrolle der Modul-Lifetime
    

Der Orchestrator ist damit **Lifecycle-Owner**, aber nicht automatisch der fachliche Owner der internen Komponenten eines Moduls.

---

## 🔗 `ModuleContext`

**Namespace:** `TKingEngine.Composition.Context.Modules`

Der `ModuleContext` stellt einen typisierten Zugriff auf andere registrierte Module bereit.

```csharp
var window = context.Get<WindowModule>();
```

Ein Modul kann dadurch während der Wire-Phase seine benötigten Abhängigkeiten beziehen, ohne diese selbst zu erzeugen.

Wichtig ist dabei die Trennung zwischen **Zugriff** und **Ownership**:

> Ein Modul darf eine Referenz auf ein anderes Modul besitzen, übernimmt dadurch aber nicht dessen Lifetime.

---

## ⚙️ `ServiceRegistry`

**Namespace:** `TKingEngine.Composition.Context.Services`

Der Service-Kontext übernimmt die Bereitstellung globaler Plattform- und Backend-Services.

Beispielsweise:

```csharp
var backend = services.Get<IInputBackendServices>();
```

Damit wird zwischen zwei unterschiedlichen Arten von Abhängigkeiten unterschieden:

* **Module:** über `IModuleContext`
    
* **Infrastruktur/Services:** über `IServiceContext`
    

Diese Trennung verhindert, dass Module ihre Plattform-Backends direkt selbst zusammensetzen müssen.

---

## 🚀 `EngineBootstrap`

**Namespace:** `TKingEngine.Root.Engine`

`EngineBootstrap` bildet die Composition Root der Engine.

Hier werden die grundlegenden Bestandteile der Engine zusammengesetzt und die Module in ihrer aktuellen Reihenfolge registriert.

Der Bootstrapper ist damit insbesondere für den Übergang von der **statischen Engine-Komposition** in den **aktiven Engine-Betrieb** verantwortlich.

---

## 🏃 `IRuntimeRegistry`

**Namespace:** `TKingEngine.Composition.Registry.Runtime`

Die `IRuntimeRegistry` bildet die Verbindung zwischen dem Module-System und dem zentralen Engine-Loop.

Während der Runtime-Initialisierung registrieren Module ihre internen Manager an den dafür vorgesehenen Hooks.

Beispiele:

```text
RegisterInitializable
RegisterPreUpdate
RegisterUpdate
RegisterPostUpdate
RegisterRender
```

Das Modul selbst muss dadurch nicht den Frame-Ablauf kontrollieren.

Stattdessen stellt es dem Engine-Loop seine Runtime-Komponenten zur Verfügung.

---

# 🔄 Der vollständige Lifecycle

Der Lifecycle eines TKE-Moduls besteht aus sieben Phasen.

```mermaid
flowchart LR
    A["🏗️ Build"] --> B["⚙️ Config"]
    B --> C["🔌 Wire"]
    C --> D["✅ Validate"]
    D --> E["🚀 Activate"]
    E --> F["🏃 Runtime"]
    F --> G["🧹 Dispose"]
```

Dabei gibt es eine wichtige zeitliche Unterteilung:

```mermaid
flowchart LR
    A["Pre-Runtime<br/>🏗️ Build → ⚙️ Config → 🔌 Wire → ✅ Validate"]
    B["Runtime Initialization<br/>🚀 Activate → 🏃 Runtime"]
    C["Shutdown<br/>🧹 Dispose"]

    A --> B
    B --> C
```

Die ersten vier Phasen werden synchron während des Engine-Aufbaus ausgeführt.

Danach wartet die Engine auf das erfolgreiche Laden des nativen Fensters. Erst dann können die operativen Komponenten aktiviert und in den Runtime-Loop integriert werden.

Beim Schließen des Fensters beginnt der kontrollierte Abbau.

---

# 🏗️ Build

**Interface:** `IBuildableModule`

Die Build-Phase dient ausschließlich dem Aufbau des internen Modulzustands.

Hier werden beispielsweise Manager, State-Container und interne Hilfskomponenten erzeugt.

```text
EngineBootstrap.Build()
    └── EngineOrchestrator.RunBuildPhase()
```

Die Module werden dabei in ihrer Registrierungsreihenfolge verarbeitet.

### Erlaubt

* Erstellen eigener Manager
    
* Erstellen interner Datenstrukturen
    
* Initialisieren lokalen Zustands
    
* Allokieren eigener Ressourcen
    

### Nicht vorgesehen

* Zugriff auf andere Module
    
* Zugriff auf noch nicht registrierte Backend-Services
    
* Abhängigkeit von nativen Plattformressourcen
    

Die Build-Phase beantwortet damit im Wesentlichen die Frage:

> **„Was benötigt dieses Modul intern, um überhaupt aufgebaut zu sein?“**

Nach Abschluss aller Build-Aufrufe beginnt die Config-Phase.

---

# ⚙️ Config

**Interface:** `IConfigurableModule`

Die Config-Phase bereitet das Modul anhand seiner Konfiguration auf den späteren Betrieb vor.

Mögliche Quellen sind beispielsweise:

* XML
    
* JSON
    
* Startparameter
    
* Engine-Konfiguration
    

```text
EngineBootstrap.Build()
    └── EngineOrchestrator.RunConfigPhase()
```

Auch diese Phase läuft in Registrierungsreihenfolge.

Der wesentliche Unterschied zur Build-Phase besteht darin, dass nun nicht mehr nur der interne Aufbau, sondern dessen **Konfiguration** im Mittelpunkt steht.

Nach Abschluss der Config-Phase registriert die Engine die benötigten Plattform- und Backend-Services.

Anschließend kann die Wire-Phase beginnen.

---

# 🔌 Wire

**Interface:** `IWireableModule`

Die Wire-Phase verbindet das bereits aufgebaute Modul mit seiner Umgebung.

Hier werden insbesondere:

* andere Module über `IModuleContext`
    
* Plattform- und Backend-Services über `IServiceContext`
    

aufgelöst.

Beispiel:

```csharp
var window = context.Get<WindowModule>();
var backend = services.Get<IInputBackendServices>();
```

Die Wire-Phase ist damit die eigentliche **Dependency-Resolution-Phase** des Module-Systems.

Auch hier gilt die Registrierungsreihenfolge.

```mermaid
flowchart LR
    A["WindowModule"] --> B["InputModule"]
    A --> C["CursorModule"]
    A --> D["GraphicsModule"]
    B --> C
    D --> E["RendererModule"]
```

Ein Modul erhält dabei lediglich Zugriff auf bestehende Komponenten. Es übernimmt nicht deren Ownership.

Nach erfolgreichem Wiring folgt die Validierung.

---

# ✅ Validate

**Interface:** `IValidatableModule`

Die Validate-Phase stellt sicher, dass das Modul nach dem Wiring tatsächlich betriebsbereit ist.

Typische Prüfungen sind:

* Sind alle benötigten Abhängigkeiten vorhanden?
    
* Sind konfigurierte Werte gültig?
    
* Befindet sich das Modul in einem konsistenten Zustand?
    
* Sind alle Voraussetzungen für die Activation erfüllt?
    

Schlägt die Validierung fehl, wird eine Exception ausgelöst und der Engine-Start abgebrochen.

```mermaid
flowchart TD
    A["🔌 Wire"] --> B{"✅ Valid?"}
    B -->|Yes| C["Continue"]
    B -->|No| D["❌ Exception"]
    D --> E["Engine Startup Aborted"]
```

Damit stellt die Validate-Phase eine wichtige Grenze dar:

> **Nach erfolgreicher Validierung darf die Engine davon ausgehen, dass die statische Modul-Komposition konsistent ist.**

Danach endet der synchrone Pre-Runtime-Aufbau.

---

# 🚀 Activate

**Interface:** `IActivatableModule`

Die Activation-Phase beginnt erst, nachdem das native Betriebssystem-Fenster erfolgreich geladen wurde.

```text
window.Facade.Loaded
    └── EngineOrchestrator.RunActivatePhase()
```

Der Grund für diese Trennung liegt darin, dass bestimmte Ressourcen erst nach der tatsächlichen Erstellung der nativen Plattform verfügbar sind.

Dazu können beispielsweise gehören:

* native Backend-Instanzen
    
* GPU-Kontext
    
* Graphics Surface
    
* physische Eingabegeräte
    
* Hardware Hooks
    

Die Activation-Phase **aktiviert** damit die zuvor vorbereiteten Komponenten.

Die Registrierung der Runtime-Manager erfolgt dagegen erst in der folgenden Phase.

---

# 🏃 Runtime

**Interface:** `IRuntimeableModule`

Die Runtime-Phase verbindet die Module endgültig mit dem aktiven Engine-Loop.

```text
window.Facade.Loaded
    ├── RunActivatePhase()
    └── RunRuntimePhase()
```

Die Module registrieren ihre Manager über `IRuntimeRegistry`.

Beispielsweise:

```text
InputModule
    └── InputManager

CursorModule
    └── CursorManager

GraphicsModule
    └── GraphicsManager

RendererModule
    └── RendererManager
```

Die Manager werden anschließend durch die entsprechenden Runtime-Hooks des Engine-Loops aufgerufen.

Damit verschiebt sich die Verantwortung:

> **Das Module-System baut und registriert die Runtime-Komponenten. Der Engine-Loop führt sie aus.**

---

# 🔄 Runtime Lifecycle

Während des laufenden Spiels übernehmen die Module selbst nicht die direkte Orchestrierung jedes Frames.

Stattdessen arbeitet der Engine-Loop mit den zuvor registrierten Managern.

```mermaid
sequenceDiagram
    participant Engine as EngineLoop
    participant Cursor as CursorManager
    participant Input as InputManager
    participant Game as GameApplication
    participant Renderer as RendererManager
    participant Graphics as GraphicsManager
    
    loop Every Frame
        Engine->>Cursor: PreUpdate
        Engine->>Input: PreUpdate
        Engine->>Game: Update
        Engine->>Input: PostUpdate
        Engine->>Renderer: Render
        Renderer->>Graphics: GraphicsFrame
    end
```

Dadurch bleibt die Verantwortung klar getrennt:

```text
Module System
    ↓
stellt Komponenten bereit
    ↓
IRuntimeRegistry
    ↓
EngineLoop
    ↓
führt Komponenten aus
```

---

# 🧹 Dispose

**Interface:** `IDisposableModule`

Die Dispose-Phase wird durch das Schließen des nativen Fensters eingeleitet.

```text
window.Facade.OnClose
    └── EngineOrchestrator.RunDisposePhase()
```

Im Gegensatz zu allen vorherigen Phasen wird hier die **umgekehrte Registrierungsreihenfolge** verwendet.

```mermaid
flowchart LR
    A["RendererModule"] --> B["GraphicsModule"]
    B --> C["CursorModule"]
    C --> D["InputModule"]
    D --> E["WindowModule"]
```

Damit werden abhängige Systeme vor den grundlegenderen Systemen abgebaut.

### Aktuelle Reihenfolge

1. `RendererModule`
    
2. `GraphicsModule`
    
3. `CursorModule`
    
4. `InputModule`
    
5. `WindowModule`


Ein Modul darf dabei niemals ein Schwestermodul selbst entsorgen.

Die Lifetime der Module gehört ausschließlich zum `EngineOrchestrator`.

---

# 📋 Module Initialization Order

Die aktuelle Modulreihenfolge wird explizit durch `EngineBootstrap` vorgegeben:

```text
1. WindowModule
2. InputModule
3. CursorModule
4. GraphicsModule
5. RendererModule
```

Die Reihenfolge bildet gleichzeitig einen Teil der aktuellen Dependency-Struktur.

```mermaid
flowchart TD
    Window["🪟 WindowModule"]
    Input["🎮 InputModule"]
    Cursor["🖱️ CursorModule"]
    Graphics["🎨 GraphicsModule"]
    Renderer["🖥️ RendererModule"]

    Window --> Input
    Window --> Cursor
    Input --> Cursor
    Window --> Graphics
    Graphics --> Renderer
```

Das `WindowModule` bildet die fundamentale Plattformbasis.

Das `InputModule` benötigt den Window-Kontext.

Das `CursorModule` benötigt Informationen aus Window- und Input-System.

Das `GraphicsModule` benötigt den Window-Kontext für seine Graphics-Surface.

Das `RendererModule` benötigt den neutralen Frame-Sink des `GraphicsManager`, übernimmt jedoch nicht dessen Lifetime.

### ⚠️ Wichtige Eigenschaft

Die Reihenfolge ist aktuell **deterministisch, aber hartcodiert**.

Eine automatische Ermittlung der Reihenfolge anhand einer Dependency-Graph-Struktur beziehungsweise ein Topological Sort ist derzeit nicht ersichtlich.

---

# 🎯 Dependency & Ownership

Das Ownership-Modell folgt einer klaren Hierarchie.

```mermaid
classDiagram
    class EngineBootstrap
    class EngineOrchestrator
    class ModuleRegistry
    class ModuleContext
    class InputModule
    class IInputManager

    EngineBootstrap --> EngineOrchestrator : creates
    EngineOrchestrator --> ModuleRegistry : owns
    ModuleRegistry --> ModuleContext : populates
    EngineOrchestrator --> InputModule : manages lifetime
    InputModule --> IInputManager : owns
```

### 🎛️ Engine Ownership

Der `EngineOrchestrator` kontrolliert die Lifetime der registrierten Module.

### 📦 Module Ownership

Ein Modul verwaltet seine eigenen internen Komponenten.

Beispielsweise:

```text
InputModule
    └── owns → InputManager
```

### 🔗 Dependency Access

Module können über den `ModuleContext` auf andere Module zugreifen.

Dabei gilt:

> **Access ≠ Ownership**

Eine Referenz auf ein anderes Modul bedeutet nicht, dass das zugreifende Modul dessen Lifetime kontrolliert.

---

# ⚠️ Error Handling

## Pre-Runtime

Fehler während `Wire` oder `Validate` verhindern den Übergang in den Runtime-Betrieb.

```mermaid
flowchart TD
    A["Wire / Validate"] --> B{"Successful?"}
    B -->|Yes| C["Continue Lifecycle"]
    B -->|No| D["Exception"]
    D --> E["Abort Engine Startup"]
```

Dadurch gelangt kein Modul in den aktiven Betrieb, dessen Abhängigkeiten oder Zustand nicht korrekt vorbereitet wurden.

## Dispose

Der Shutdown besitzt eine andere Fehlercharakteristik.

Ein Fehler während des Ressourcenabbaus darf möglichst nicht verhindern, dass weitere Module ebenfalls entsorgt werden.

Die Kernmodule behandeln Dispose-Fehler daher lokal und protokollieren sie über das `ILogger`-Subsystem.

---

# 🔌 Module Interaction

Die Kommunikation zwischen Modulen hängt von der jeweiligen Phase ab.

## Während der Initialisierung

In der Wire-Phase erfolgt der Zugriff direkt und typisiert:

```csharp
var window = context.Get<WindowModule>();
```

Diese direkte Beziehung ist für den Aufbau der Modulstruktur vorgesehen.

## Während der Runtime

Während des aktiven Betriebs stehen insbesondere zwei Kommunikationswege zur Verfügung.

### 🔗 Facade Interfaces

Ein Modul kann gezielt eine öffentliche Facade eines anderen Moduls verwenden.

Beispielsweise:

```mermaid
flowchart LR
    Cursor["CursorModule"]
    Facade["IInput Facade"]
    Input["InputModule"]

    Cursor --> Facade
    Facade --> Input
```

Dadurch muss das `CursorModule` nicht die vollständige Implementierung des `InputModule` kennen.

### 📡 Event Bus

Für stärker entkoppelte Kommunikation kann das globale `IEventBus`-System verwendet werden.

```mermaid
flowchart LR
    Window["WindowModule"]
    Bus["IEventBus"]
    Consumers["Event Consumers"]

    Window -->|Publish Event| Bus
    Bus -->|Event| Consumers
```

Hier kennen die beteiligten Systeme nicht zwingend die konkrete Implementierung des jeweils anderen.

---

# ⚠️ Architectural Observations

## 1. Hartcodierte Modulreihenfolge

Die aktuelle Reihenfolge wird direkt im `EngineBootstrap` definiert.

Das macht das Verhalten einfach nachvollziehbar und deterministisch.

Gleichzeitig ist die Dependency-Struktur dadurch teilweise implizit.

Eine falsche Reihenfolge kann dazu führen, dass ein Modul seine Abhängigkeiten während der Wire-Phase nicht wie erwartet vorfindet.

---

## 2. Schnittstellen-Inflation

Aktuell implementieren Module offenbar alle sieben Lifecycle-Interfaces, selbst wenn einzelne Phasen keine tatsächliche Arbeit benötigen.

Dadurch können leere Methoden entstehen:

```csharp
public void Build()
{
}
```

Das sorgt zwar für einen einheitlichen Modulvertrag, erzeugt aber zusätzlichen Boilerplate-Code.

---

## 3. Main-Thread-Affinität

Das Lifecycle-Modell ist auf einen deterministischen, sequenziellen Ablauf ausgelegt.

Die Lifecycle-Phasen werden aktuell auf dem Main-Thread ausgeführt.

Multithreaded Arbeit kann innerhalb einzelner Phasen grundsätzlich gekapselt werden, müsste jedoch so synchronisiert werden, dass die definierten Lifecycle-Grenzen erhalten bleiben.

---

## 4. Fehlende automatische Dependency-Sortierung

Die aktuelle Architektur verwendet die explizite Registrierungsreihenfolge als Grundlage für die Modulreihenfolge.

Eine automatische Ermittlung der korrekten Reihenfolge anhand eines Dependency-Graphen ist derzeit nicht ersichtlich.

Dies ist insbesondere für eine zukünftig größere Anzahl von Modulen relevant.

---

# ❓ Open Questions

## 🔄 Zyklische Abhängigkeiten

Es ist derzeit zu klären, ob das `ModuleContext`-System zirkuläre Abhängigkeiten explizit erkennt.

Beispiel:

```mermaid
flowchart LR
    A["Module A"] --> B["Module B"]
    B --> A
```

Offen ist, ob ein solcher Zustand mit einer kontrollierten Fehlermeldung erkannt wird oder ob daraus ein anderer Fehlerzustand entstehen kann.

---

## 📦 Dynamische Module

Es ist zu klären, ob Module nach Beginn der Runtime dynamisch registriert oder entfernt werden können.

Insbesondere stellt sich die Frage, ob die Modul-Pipeline nach der Runtime-Initialisierung als unveränderlich betrachtet wird.

---

## 🧹 Dispose-Fehlerisolierung

Es sollte überprüft werden, ob ein Fehler in einem einzelnen Modul garantiert nicht verhindert, dass nachfolgende Module ebenfalls entsorgt werden.

Für einen robusten Shutdown sollte der Fehler eines einzelnen Moduls möglichst isoliert bleiben.

---

# 📚 Relevant Code References

### 🧠 Core

**`EngineBootstrap`**

```text
TKingEngine.Root/Engine/EngineBootstrap.cs
```

Composition Root und Lifecycle-Ansteuerung.

**`EngineOrchestrator`**

```text
TKingEngine.Core/Orchestrator/EngineOrchestrator.cs
```

Zentrale Lifecycle-Orchestrierung.

### 🧩 Module Contract

**`IModule`**

```text
TKingEngine.Internal/Composition/Module/IModule.cs
```

Basisvertrag aller Module.

### 🔄 Lifecycle

```text
TKingEngine.Composition/Lifecycle/
```

Enthält:

* `IBuildableModule`
    
* `IConfigurableModule`
    
* `IWireableModule`
    
* `IValidatableModule`
    
* `IActivatableModule`
    
* `IRuntimeableModule`
    
* `IDisposableModule`
    

### 🔗 Context

```text
TKingEngine.Composition.Context.Modules
```

* `ModuleContext`
    
* `IModuleContext`
    

```text
TKingEngine.Composition.Context.Services
```

* `ServiceRegistry`
    
* `IServiceContext`
    

### 🏃 Runtime

```text
TKingEngine.Composition.Registry.Runtime
```

* `IRuntimeRegistry`
    

### 📦 Reference Module

**`InputModule`**

```text
TKingEngine.Root/Engine/Modules/InputModule.cs
```

Referenzimplementierung eines vollständig integrierten Moduls.

---

# 🧭 Lifecycle Summary

Das TKE Module-System basiert auf einem **deterministischen, phasenbasierten Lifecycle**.

```mermaid
flowchart TD
    A["🚀 EngineBootstrap"] --> B["📋 Module Registration"]
    B --> C["🏗️ Build"]
    C --> D["⚙️ Config"]
    D --> E["⚙️ Service Registration"]
    E --> F["🔌 Wire"]
    F --> G["✅ Validate"]
    G --> H["🪟 Window Loaded"]
    H --> I["🚀 Activate"]
    I --> J["🏃 Runtime"]
    J --> K["🔄 Engine Loop"]
    K --> L["❌ Window Close"]
    L --> M["🧹 Dispose"]
    M --> N["🏁 Engine Shutdown"]
```

### 🎯 Die wichtigsten Architekturregeln

**Der `EngineOrchestrator` kontrolliert den Lifecycle.**

**`EngineBootstrap` kontrolliert die Composition und aktuelle Modulreihenfolge.**

**Module besitzen ihre internen Manager und Ressourcen.**

**Module dürfen andere Module verwenden, übernehmen aber nicht deren Lifetime.**

**Build und Config bereiten das Modul vor.**

**Wire verbindet das Modul mit seiner Umgebung.**

**Validate stellt die Konsistenz sicher.**

**Activate bindet native und hardwareabhängige Ressourcen.**

**Runtime registriert die Manager im Engine-Loop.**

**Dispose gibt ausschließlich die eigenen Ressourcen frei und läuft in umgekehrter Modulreihenfolge.**

---

## 🧱 Aktuelles Lifecycle-Modell in einem Satz

> **TKE baut Module zunächst isoliert auf, konfiguriert und verdrahtet sie anschließend, validiert ihre Konsistenz, aktiviert sie nach dem Laden der Plattform, übergibt ihre Runtime-Komponenten an den Engine-Loop und baut sie beim Shutdown deterministisch rückwärts wieder ab.**

### ⚠️ Aktuell bekannte Punkte

* Modulreihenfolge ist hartcodiert.
    
* Automatische Dependency-Sortierung ist nicht vorhanden beziehungsweise nicht ersichtlich.
    
* Expliziter Schutz gegen zyklische Modulabhängigkeiten ist nicht ersichtlich.
    
* Lifecycle-Interfaces können zu Boilerplate durch leere Implementierungen führen.
    
* Das Modell ist auf einen deterministischen, sequenziellen Lifecycle ausgelegt.

---
