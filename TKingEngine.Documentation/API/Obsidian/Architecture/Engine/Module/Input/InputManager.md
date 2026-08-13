---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputMaps]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputMapContext]]"
  - "[[InputFacade]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
  - "[[ModuleLifecycle]]"
  - "[[EngineLifecycle]]"
Tags:
  - Documentation
  - Module
  - Input
  - Cycle
---

# 🧠 Input-Manager

Die Klasse `InputManager` bildet den zentralen Laufzeit-Manager des Input-Subsystems innerhalb der TKingEngine. Sie orchestriert das Abfragen von Hardware-Eingabegeräten (Polling), das Puffern von Zuständen, die Gesten- und Musteranalyse sowie die Ausführung von Action-Maps innerhalb einer framebasierten Engine-Pipeline.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` / `Modules`
    
  
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Manager`
        
    * **Implementierung**: `TKingEngine.Modules.Input`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentrale Laufzeit-Koordinationsstelle des Input-Subsystems. Sie verbindet Hardware-Eingabegeräte mit den internen Verarbeitungskomponenten (`InputState`, `InputAnalyzer`, `InputRegistry` und `InputFacade`). Der `InputManager` übernimmt dabei ausschließlich die zeitliche Orchestrierung innerhalb des Engine-Lifecycles.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputManager` – *Zentraler Vertrag für den lifecyclegesteuerten Input-Manager.*
        
    * `IInitializable` – *Lifecycle-Schnittstelle für die Initialisierungsphase.*
        
    * `IPreTickable` – *Lifecycle-Schnittstelle für Ausführungen vor dem Haupt-Tick.*
        
    * `IPostTickable` – *Lifecycle-Schnittstelle für Nachbereitungen nach dem Haupt-Tick.*
        
    * `IDisposable` – *Standard-Schnittstelle für das Freigeben von Ressourcen und Teardown.*
        
* **Interne Subsystem-Abhängigkeiten**:
    
    * `InputState` – *Zustands-Puffer zur Erfassung von Roh- und Frame-Zuständen der Eingabegeräte.*
        
    * `InputAnalyzer` – *Analyse-Komponente für Muster- und Gestenerkennung.*
        
    * `InputRegistry` – *Registrierungs- und Ausführungseinheit für aktive Action-Maps.*
        
    * `InputFacade` – *Abstraktionsschicht für externe Input-Zugriffe und optionale Backend-spezifische Steuerungen.*
        
* **Eingabegeräte & Backend**:
    
    * `IInputDevice` – *Schnittstelle für einzubindende Hardware-Eingabegeräte.*
        
    * `IInputMouseDeltaResetControl` – *Optionale Steuerung zum Zurücksetzen von Maus-Deltas im Backend.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputManager`

Vertrag für den zentralen lifecyclegesteuerten Manager, der das Input-Subsystem orchestriert. Definiert die primäre Schnittstelle für Low-Level-Geräteverwaltung, framebasierte Polling-Pipelines und High-Level Action Dispatching.

* `void AttachDevices(IReadOnlyList<IInputDevice> devices)`: Registriert eine Sammlung aktiver Hardware-Eingabegeräte am Manager vor dem Aufruf von `Initialize()`.
    

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur teilt die Eingabeverarbeitung strikt in getrennte Phasen auf (Polling, Analyse, Action-Processing, Frame-Commit, Delta-Reset). 

Durch die Kapselung über `InputState`, `InputAnalyzer`, `InputRegistry` und `InputFacade` bleiben die fachlichen Verantwortlichkeiten isoliert. Der InputManager übernimmt die Orchestrierung des Input-Subsystems und verwaltet zusätzlich den Lifecycle der registrierten Hardware-Geräte. Die eigentliche Verarbeitung bleibt jedoch in spezialisierten Komponenten wie InputState, InputAnalyzer und InputRegistry gekapselt.
### ❓ Fehlerverhalten?

* **Fehlende Geräte bei Initialisierung**: Wird `Initialize()` aufgerufen, ohne dass zuvor Geräte über `AttachDevices()` übergeben wurden (`devices.Count == 0`), wirft der Manager eine `InvalidOperationException`.
    
* **Verhalten bei PreTick ohne Geräte**: Wenn in `PreTick()` keine Geräte vorhanden sind, wird beim ersten Durchlauf eine Warnung ausgegeben und die Ausführung der Phase ohne Exception abgebrochen.
    
* **Fehlerbehandlung bei Teardown**: Exceptions beim Entsorgen einzelner Geräte in `Dispose()` werden gefangen und protokolliert, um sicherzustellen, dass verbleibende Geräte dennoch geordnet freigegeben werden.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputManager` nimmt über `AttachDevices` und `AttachDeltaControl` die erforderlichen Hardware-Geräte und Steuerungselemente entgegen. Während der `Initialize`-Phase initialisiert er die Geräte und bindet deren Ereignisse an den `InputState`. 

Im `PreTick` fragt er die Hardware sequentiell ab, aktualisiert den `InputAnalyzer`, verarbeitet die Action-Maps über die `InputRegistry` und schließt den Frame-Zustand ab. Im `PostTick` werden finale Pufferbereinigungen durchgeführt. Beim Beenden (`Dispose`) werden Facade und Registry bereinigt sowie Geräte-Abonnements aufgehoben.

### ❓ Welche Prozesse führt sie aus?

1. **AttachDevices:** Speichert die übergebene Liste an Eingabegeräten und setzt Warn-Flags zurück.
    
2. **AttachDeltaControl:** Verbindet bei Existenz die Maus-Delta-Steuerung mit der `InputFacade`.
    
3. **Initialize:** Prüft das Vorhandensein von Geräten, initialisiert jedes `IInputDevice` und registriert Event-Handler am `InputState`.
    
4. **PreTick:** Akkumuliert die verstrichene Zeit (`elapsedTime`), führt Polling auf allen Geräten durch (`Poll(state)`), aktualisiert die Gestenanalyse (`analyzer.Update`), wertet Action-Maps aus (`registry.Process`) und führt ein Snapshot der Zustände durch (`state.CommitFrame`).
    
5. **PostTick:** Beendet den Frame im Zustandspuffer (`state.EndFrame`) und setzt temporäre Frame-Deltas zurück.
    
6. **Dispose:** Entsorgt die `InputFacade`, leert die `InputRegistry` und hebt Event-Registrierungen aller Geräte vor deren Freigabe auf.
    
* **Was darf sie nicht tätigen?**: Sie darf im performancekritischen `PreTick`-Loop keine Heap-Allokationen (z. B. Enumeratoren-Allokationen) oder unnötiges Logging durchführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Orchestrierungsaufgaben für das gesamte Input-Subsystem und die eingebundenen Geräte aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:

Der InputManager besitzt zwei Hauptverantwortungen:

1. Orchestrierung:
    
    * Reihenfolge der Input-Verarbeitung
        
    * Lifecycle Integration
        
    * Kommunikation zwischen Subsystemen
        
2. Ressourcenverwaltung:
    
    * Registrierung von Geräten
        
    * Event Subscription Management
        
    * kontrolliertes Freigeben der Geräte
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Low-Level-Implementierung der Hardware-Abfrage einzelner Geräte (Verantwortung von `IInputDevice`).
        
    * Die interne Speicherung von Eingabezuständen (Verantwortung von `InputState`).
        
    * Die Auswertung konkreter Eingabemuster und Gesten (Verantwortung von `InputAnalyzer`).
        
    * Die Verwaltung und Zuordnung von Action-Maps (Verantwortung von `InputRegistry`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IReadOnlyList<IInputDevice>` über `AttachDevices()`.
        
    * `IInputMouseDeltaResetControl` über `AttachDeltaControl()`.
        
    * Frame-Deltazeit `delta` (`double`) in `PreTick()` und `PostTick()`.
        
    * Hardware-Zustände beim Polling der Geräte.
        
* **Output**:
    
    * Eigenschaft `Devices` (`IReadOnlyList<IInputDevice>`).
        
    * Snapshots und aktualisierte Zustände im `InputState`.
        
* **Datenfluss**: Hardware-Eingabedaten werden von `IInputDevice.Poll()` in den `InputState` geschrieben, vom `InputAnalyzer` ausgewertet, von der `InputRegistry` verarbeitet und am Ende des Frames im `InputState` committed.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Ausgelegt für die sequentielle Ausführung im Haupt-Laufzeit-Thread der Engine (Engine Loop).
    

### ❓ Hat es besondere Performance Regeln?

* In der Methode `PreTick()` (Performance Critical Path) Index-basierte Schleifen werden verwendet, um eine vorhersehbare Iteration ohne Enumerator-Abhängigkeit im Performance-kritischen Frame-Pfad sicherzustellen.
    
* Während der Frame-Verarbeitung dürfen keine Speicherallokationen oder Log-Ausgaben stattfinden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Vor dem Aufruf von `Initialize()` MUSS `AttachDevices()` mit mindestens einem gültigen Eingabegerät aufgerufen worden sein.
    
* Erfordert bei der Instanziierung gültige Referenzen auf `InputState`, `InputAnalyzer`, `InputRegistry` und `InputFacade`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Reihenfolge-Garantie**: Hardware-Polling erfolgt immer vor der Analyse und Action-Map-Verarbeitung.
    
* **Snapshot-Garantie**: Am Ende von `PreTick()` wird `state.CommitFrame()` ausgeführt, um konsistente Flankenerkennungen für den nachfolgenden Frame zu gewährleisten.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse durchläuft folgende Lifecycle-Phasen im Rahmen der Engine-Pipeline:
    
    1. `AttachDevices` / `AttachDeltaControl` (Vorbereitung / Wiring)
        
    2. `Initialize` (`IInitializable`)
        
    3. `PreTick` (`IPreTickable` – pro Frame)
        
    4. `PostTick` (`IPostTickable` – pro Frame)
        
    5. `Dispose` (`IDisposable` – Teardown)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie steuert die zeitliche Abfolge der Eingabeverarbeitung pro Frame und stellt sicher, dass alle Sub-Systeme und Geräte in der exakten Reihenfolge aufgerufen und bereinigt werden.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird der Cycle nicht eingehalten (z. B. `Initialize()` ohne `AttachDevices()`), schlägt die Ausführung mit einer Exception fehl. Wird `PreTick` oder `PostTick` nicht aufgerufen, werden keine Eingaben gepollt, Gesten nicht analysiert und Frame-Deltas nicht zurückgesetzt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

`AttachDevices` ➔ `AttachDeltaControl` (optional) ➔ `Initialize` ➔ `PreTick` (Poll ➔ Update ➔ Process ➔ Commit) ➔ `PostTick` (`EndFrame`) ➔ Dispose

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    InputManager[InputManager] .-> IInputManager[IInputManager]
    IInputManager .-> IInitializable[IInitializable]
    IInputManager .-> IPreTickable[IPreTickable]
    IInputManager .-> IPostTickable[IPostTickable]
    IInputManager .-> IDisposable[IDisposable]

    InputManager -->|steuert| InputState[InputState]
    InputManager -->|aktualisiert| InputAnalyzer[InputAnalyzer]
    InputManager -->|verarbeitet| InputRegistry[InputRegistry]
    InputManager -->|konfiguriert/entsorgt| InputFacade[InputFacade]
    InputManager -->|pollt & entsorgt| Devices[IInputDevice]
    InputManager -->|bindet ein| DeltaControl[IInputMouseDeltaResetControl]
```

* **Interfaces**:
    
    * `IInputManager`
        
    * `IInitializable`
        
    * `IPreTickable`
        
    * `IPostTickable`
        
    * `IDisposable`
        
    * `IInputDevice`
        
    * `IInputMouseDeltaResetControl`
        
* **Klassen / Komponenten**:
    
    * `InputState`
        
    * `InputAnalyzer`
        
    * `InputRegistry`
        
    * `InputFacade`
          

---
