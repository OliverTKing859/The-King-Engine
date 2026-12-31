---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
  - "[[ModuleLifecycle]]"
  - "[[EngineLifecycle]]"
Tags:
  - Documentation
  - Module
  - Input
  - Cycle
  - Manager
---

# 🧠 InputManager & IInputManager

Die Klasse `InputManager` und das zugehörige Interface `IInputManager` bilden die zentrale Orchestrierungs- und Koordinationsschicht für das gesamte Input-Subsystem der TKingEngine. Sie verbinden Gerätesteuerung, Zustandshaltung, Input-Analyse, Action-Map-Verarbeitung und Facade-Lifecycle-Verwaltung mit dem frameweisen Lifecycle der Engine.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.Manager`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Manager`
        
* **Verwendete Abstraktionen**:
    
    * `IInitializable` (Lifecycle-Initialisierung)
        
    * `IPreTickable` (Verarbeitung vor dem Haupt-Engine-Tick)
        
    * `IPostTickable` (Finalisierung nach dem Haupt-Engine-Tick)
        
    * `IDisposable` (Ressourcenfreigabe beim Teardown)
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Koordinator und Mediator für die verschiedenen Sub-Dienste des Input-Moduls. Sie stellt sicher, dass Hardware-Polling, zeit- und musterbasierte Input-Analysen, Action-Map-Verarbeitungen sowie die Frame-Zustands-Commits in einer strikt deterministischen Reihenfolge innerhalb des Engine-Frame-Lifecycles ablaufen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `ILogger` – *Diagnose- und Logging-Dienst des Subsystems.*
        
    * `IInputDeviceManager` – *Verwaltung, Polling und Freigabe der physikalischen Eingabegeräte.*
        
    * `IInputState` – *Container zur Speicherung des aktuellen und vorherigen Frame-Zustands.*
        
    * `IInputAnalyzer` – *Auswertung zeitabhängiger Muster und Eingabe-Bedingungen.*
        
    * `IInputRegistry` – *Verarbeitung und Auswertung registrierter Action-Maps.*
        
    * `IInputFacade` – *Höherwertige Zugriffsschicht auf das Input-Subsystem.*
        
* **Verträge / Schnittstellen**:
    
    * `IInputManager` – *Hauptvertrag zur Einbindung des Input-Subsystems in den Engine-Lifecycle.*
        
    * `IInitializable` – *Vertrag für die Initialisierungsphase.*
        
    * `IPreTickable` – *Vertrag für die Pre-Tick-Phase (BeginFrame).*
        
        * `IPostTickable` – *Vertrag für die Post-Tick-Phase (EndFrame).*
        
    * `IDisposable` – *Vertrag für den Teardown und das Aufräumen von Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentation**

##### `IInputManager`
Definiert den Vertrag für den lifecycle-gesteuerten Input-Subsystem-Koordinator. Erbt von `IInitializable`, `IPreTickable`, `IPostTickable` und `IDisposable`. Bündelt die erforderlichen Integrationspunkte zur Anbindung von Eingabegeräten und zur Teilnahme am deterministischen Engine-Loop.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Mediator- und Facade-Pattern**: `InputManager` agiert als Mediator zwischen dem Core-Lifecycle der Engine (`IPreTickable`, `IPostTickable`) und den hochspezialisierten Sub-Diensten des Input-Systems (`DeviceManager`, `State`, `Analyzer`, `Registry`, `Facade`).

* **Gründe für das Design:**
    
    * **Entkopplung & Modul modularität:** Das System trennt Hardware-Polling (`device`), Zustandshaltung (`state`), Analyse (`analyzer`) und Action-Binding (`registry`) strikt voneinander.
        
    * **Deterministischer Execution Pipeline:** Durch das Kapseln der Ausführungsreihenfolge in `PreTick` wird garantiert, dass Input-Daten vor der Spiel- und Simulationslogik vollständig gepollt, analysiert und in Action-Signale umgewandelt werden.
        
    * **Injektion von Abhängigkeiten:** Sämtliche Sub-Komponenten werden über den Konstruktor injiziert, was die Testbarkeit und Austauschbarkeit der Teilsysteme garantiert.
        

### ❓ Fehlerverhalten?

* **Null-Prüfungen im Konstruktor:** Wenn ein beliebiger an den Konstruktor übergebener Parameter `null` ist, wirft die Klasse eine `ArgumentNullException` (z. B. `ArgumentNullException.ThrowIfNull(logger)`).
    
* **Laufzeit-Fehlerbehandlung:** Während der Methodenaufrufe in `Initialize`, `PreTick`, `PostTick` und `Dispose` ist keine explizite `try-catch`-Fehlerbehandlung enthalten; auftretende Ausnahmen in den Sub-Komponenten (z. B. beim Device-Polling) werden direkt an den aufrufenden Engine-Lifecycle weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Erzeugung werden alle benötigten Dienste injiziert und gespeichert. Beim Aufruf von `Initialize()` übergibt die Klasse die `IInputState`-Instanz an den `IInputDeviceManager`. In jeder Frame-Ausführung steuert der Engine-Loop `PreTick(delta)` an. Hier akkumuliert der `InputManager` die Laufzeit, veranlasst das Polling aller Geräte, aktualisiert den Analyzer, evaluiert die Action-Maps und committet den Frame-Zustand. In `PostTick(delta)` wird das Frame-Ende am State signalisiert. Beim Abfahren der Engine gibt `Dispose()` alle Ressourcen geordnet frei.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert alle injizierten Abhängigkeiten mittels `ArgumentNullException.ThrowIfNull` und speichert sie in privaten schreibgeschützten Feldern.
    
2. **Initialisierung (`Initialize`):** Verbindet das Device-Subsystem mit dem shared `IInputState` über `device.Initialize(state)`.
    
3. **Pre-Tick Execution (`PreTick`):**
    
    1. Akkumuliert die Engine-Zeit (`elapsedTime += delta`).
        
    2. Pollt Hardware-Geräte via `device.Poll()`.
        
    3. Aktualisiert Eingabe-Analysen via `analyzer.Update(delta, elapsedTime)`.
        
    4. Verarbeitet Action-Maps via `registry.Process(analyzer)`.
        
    5. Committet den aktuellen State via `state.CommitFrame()`.
        
4. **Post-Tick Execution (`PostTick`):**
    
    1. Beendet die transienten Zustände des Frames via `state.EndFrame()`.
        
5. **Teardown (`Dispose`):**
    
    1. Gibt die Facade frei (`facade.Dispose()`).
        
    2. Leert die Action-Registrierung (`registry.Clear()`).
        
    3. Gibt die Hardware-Geräte frei (`device.Dispose()`).
        
    4. Protokolliert den Teardown-Vorgang über den `ILogger`.
        
* **Was darf sie nicht tätigen?**: Sie darf Tastatur-, Maus- oder Gamepad-Daten nicht direkt abfragen, Rohdaten nicht selbst auswerten, Action-Mappings nicht selbst speichern und keine Grafik- oder Simulationslogik ausführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie erfüllt Koordinations- und Orchestrierungsaufgaben für das gesamte Engine-Input-Subsystem im Auftrag der Engine-Core-Lifecycle-Pipeline.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Sequenzielle Orchestrierung der Input-Pipeline im `PreTick`- und `PostTick`-Lifecycle.
        
    * Akkumulation der Gesamtlaufzeit für zeitabhängige Input-Muster.
        
    * Verbindung des `IInputDeviceManager` mit dem `IInputState` während der Initialisierung.
        
    * Geordnete Freigabe aller Input-Sub-Dienste im Teardown (`Dispose`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Implementierung des Hardware-Pollings (Verantwortung von `IInputDeviceManager`).
        
    * Die konkrete Speicherung von Tastatur/Maus/Gamepad-Zuständen (Verantwortung von `IInputState`).
        
    * Das Interpretieren von Gesten oder Zeitfenstern (Verantwortung von `IInputAnalyzer`).
        
    * Das Mappen von Tasten auf Actions (Verantwortung von `IInputRegistry`).
        
* **Andere Klassen sind verantwortlich für**:
    
    * `IInputDeviceManager`: Geräte-Initialisierung, Hardware-Polling und Device-Teardown.
        
    * `IInputState`: Speicherung, Snapshot-Erstellung (`CommitFrame`) und Reset (`EndFrame`) von Eingabezuständen.
        
    * `IInputAnalyzer`: Auswertung zeitabhängiger Eingabemuster.
        
    * `IInputRegistry`: Speicherung und Evaluierung von Action-Maps.
        
    * `IInputFacade`: Bereitstellung des High-Level-Zugriffs für Entwickler.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Injektion von `ILogger`, `IInputDeviceManager`, `IInputState`, `IInputAnalyzer`, `IInputRegistry`, `IInputFacade` über den Konstruktor.
        
    * `double delta` (Frame-Zeitabstand in Sekunden) über `PreTick` und `PostTick`.
        
* **Output**:
    
    * Steuerungssignale an Sub-Dienste (`device.Poll()`, `analyzer.Update()`, `registry.Process()`, `state.CommitFrame()`, `state.EndFrame()`).
        
    * Logging-Ausgaben über `logger.Debug(...)`.
        
* **Datenfluss**: `delta` gelangt via `PreTick` in die Klasse, wird zur internen `elapsedTime` aufsummiert und zusammen mit den Steuerungssignalen strikt sequenziell an `device`, `analyzer`, `registry` und `state` weitergereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **⛔ Nur Haupt-Thread (Main Thread)**.
    
* **Warum ist dieses Verhalten so?**: Der Lifecycle der Engine (`PreTick`, `PostTick`) und die Kommunikation mit Low-Level-Eingabegeräten erfordern eine strikt deterministische, einthreadige Ausführung im Kontext des Haupt-Simulationsthreads.
    

### ❓ Hat es besondere Performance Regeln?

* `PreTick` ist ein kritischer Runtime-Pfad, der einmal pro Frame ausgeführt wird. Die Methode verzichtet auf eigene Allokationen und leitet Daten direkt über Schnittstellen-Aufrufe weiter.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Sämtliche Abhängigkeiten (`ILogger`, `IInputDeviceManager`, `IInputState`, `IInputAnalyzer`, `IInputRegistry`, `IInputFacade`) müssen gültig (nicht `null`) beim Aufruf des Konstruktors bereitgestellt werden.
    
* Die Methoden `Initialize`, `PreTick`, `PostTick` und `Dispose` müssen in der von der Engine vorgegebenen Lifecycle-Reihenfolge aufgerufen werden.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**:
    
    * Nach der Erzeugung sind alle internen Dienst-Referenzen garantiert ungleich `null`.
        
* **Invarianten**:
    
    * `elapsedTime` spiegelt stets die kumulierte Summe aller bisherigen `delta`-Werte aus `PreTick` wider.
        
* **Regeln**:
    
    * `Initialize()` muss vor dem ersten `PreTick()` aufgerufen werden.
        
    * Die Abfolge innerhalb von `PreTick()` (`Time accumulation` ➔ `Device polling` ➔ `Input analysis` ➔ `Action processing` ➔ `Frame commit`) ist strikt einzuhalten und invariant.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Cycle des `InputManager` gliedert sich wie folgt:
    
    1. **Initialization Cycle**: Einmaliger Aufruf von `Initialize()`.
        
    2. **Frame Cycle**: Wiederholter Aufruf pro Frame bestehend aus `PreTick(delta)` und anschließendem `PostTick(delta)`.
        
    3. **Teardown Cycle**: Einmaliger Aufruf von `Dispose()`.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie orchestriert die Teilsysteme des Input-Moduls in den jeweiligen Phasen des Engine-Lifecycles und stellt das korrekte Sequencing sicher.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `PreTick` oder `PostTick` nicht aufgerufen werden, werden keine Hardware-Geräte gepollt, Action-Maps nicht evaluiert und der `IInputState` verharrt in einem veralteten Frame-Zustand, wodurch das gesamte Input-System der Engine einfriert.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Daten- und Aufruffluss der `PreTick`-Pipeline innerhalb von `InputManager`:

```mermaid
graph LR
    Engine[Engine Lifecycle] -->|PreTick delta| Mgr[InputManager]
    Mgr -->|1. accumulate| Time[elapsedTime]
    Mgr -->|2. Poll| Dev[IInputDeviceManager]
    Mgr -->|3. Update delta, elapsedTime| Analyzer[IInputAnalyzer]
    Mgr -->|4. Process Analyzer| Reg[IInputRegistry]
    Mgr -->|5. CommitFrame| State[IInputState]
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInitializable {
        <<interface>>
    }
    
    class IPreTickable {
        <<interface>>
    }
    
    class IPostTickable {
        <<interface>>
    }
    
    class IDisposable {
        <<interface>>
    }
    
    class IInputManager {
        <<interface>>
    }
    
    class InputManager
    
    class IInputDeviceManager {
        <<interface>>
    }
    
    class IInputState {
        <<interface>>
    }
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class IInputRegistry {
        <<interface>>
    }
    
    class IInputFacade {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    IInitializable <|-- IInputManager
    IPreTickable <|-- IInputManager
    IPostTickable <|-- IInputManager
    IDisposable <|-- IInputManager
    
    IInputManager <|.. InputManager
    
    InputManager --> IInputDeviceManager : verwendet
    InputManager --> IInputState : verwendet
    InputManager --> IInputAnalyzer : verwendet
    InputManager --> IInputRegistry : verwendet
    InputManager --> IInputFacade : verwendet
    InputManager --> ILogger : verwendet
```

* **Interfaces**:
    
    * `IInputManager`
        
    * `IInitializable`
        
    * `IPreTickable`
        
    * `IPostTickable`
        
    * `IDisposable`
        
    * `IInputDeviceManager`
        
    * `IInputState`
        
    * `IInputAnalyzer`
        
    * `IInputRegistry`
        
    * `IInputFacade`
        
    * `ILogger`
        
* **Enums**:
    
    * `LogCategory`
        
* **Klassen**:
    
    * `InputManager`
        
* **Systeme**:
    
    * `TKingEngine.Internal.Core.Lifecycle.Cycles`
        
    * `TKingEngine.API.Infrastructure.Logger`
        
    * `TKingEngine.Modules.Input`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputDeviceManager` API-Dokumentation
    
* `IInputState` Lifecycle & Frame Transition Specification
    
* TKingEngine Core Lifecycle Pipeline Guide
    

---
