---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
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

Der `InputManager` ist der zentrale Runtime-Koordinator des Input-Subsystems der TKingEngine. Er verbindet den `InputDevice`-Lifecycle mit der Verarbeitung von `InputState`, `InputAnalyzer`, `InputRegistry` und `InputFacade` und führt deren Verarbeitung innerhalb des Engine-Lifecycles in einer definierten Reihenfolge aus.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Manager`
        
    * **Implementierung**: `TKingEngine.Modules.Input`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Koordinator des Runtime-Input-Subsystems.

Sie verbindet die einzelnen Input-Komponenten zu einer definierten Verarbeitungspipeline, ohne deren interne Aufgaben selbst zu übernehmen.

Der `InputManager` übernimmt dabei insbesondere die Reihenfolge von:

* Initialisierung des `InputDevice`.
    
* Polling der Eingabegeräte.
    
* Aktualisierung des `InputAnalyzer`.
    
* Verarbeitung der registrierten Action Maps.
    
* Übernahme des aktuellen `InputState` in den vorherigen Frame.
    
* Abschluss der Frame-Verarbeitung.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputManager` – *Lifecycle-Vertrag für die Initialisierung, PreTick-, PostTick- und Dispose-Verarbeitung des Input-Subsystems.*
        
* **Interne Komponenten**:
    
    * `InputDevice` – *Verwaltet den Lifecycle und das Polling der konkreten Input-Geräte.*
        
    * `InputState` – *Stellt den aktuellen Input-Zustand für die Verarbeitung bereit und verwaltet Frame-Zustände.*
        
    * `InputAnalyzer` – *Analysiert den verarbeiteten Input anhand von Zustands- und Zeitinformationen.*
        
    * `InputRegistry` – *Verarbeitet die registrierten Input Action Maps.*
        
    * `InputFacade` – *Stellt die übergeordnete Input-Schnittstelle bereit und erhält die Delta-Control-Verbindung.*
        
* **Klasseneigenschaften**:
    
    * `sealed` – *Kann nicht vererbt werden.*
        

#### **Schnittstellen-Dokumentationen**

##### `IInputManager`

`IInputManager` erweitert die Lifecycle-Verträge `IInitializable`, `IPreTickable`, `IPostTickable` und `IDisposable`.

Dadurch wird der `InputManager` direkt in den Engine-Lifecycle integriert.

### ❓ Warum wurde diese Architektur entschieden?

Die Device-Verantwortung wurde aus dem `InputManager` herausgelöst und in `InputDevice` gekapselt.

Dadurch muss der `InputManager` weder konkrete Hardware-Geräte verwalten noch deren Lifecycle selbst implementieren.

Die Architektur trennt damit:

* **Device Management** – `InputDevice`
    
* **State Management** – `InputState`
    
* **Input Analysis** – `InputAnalyzer`
    
* **Action Map Processing** – `InputRegistry`
    
* **Public Input Access** – `InputFacade`
    
* **Runtime Orchestration** – `InputManager`
    

Der `InputManager` bleibt dadurch auf die Koordination der Verarbeitungsschritte konzentriert.

Eine alternative Architektur wäre gewesen, die Device-Verwaltung direkt im `InputManager` zu belassen. Diese wurde durch die Auslagerung in `InputDevice` ersetzt, wodurch die Verantwortlichkeiten innerhalb des Input-Subsystems getrennt werden.

### ❓ Fehlerverhalten?

Der Konstruktor validiert alle erforderlichen Abhängigkeiten mit `ArgumentNullException.ThrowIfNull`.

Dadurch kann der `InputManager` nicht mit einer fehlenden Kernkomponente erzeugt werden.

Während `Initialize`, `PreTick`, `PostTick` und `Dispose` enthält der bereitgestellte Quellcode keine eigene `try-catch`-Fehlerbehandlung.

Exceptions aus den aufgerufenen Komponenten werden daher grundsätzlich an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputManager` koordiniert die Verarbeitung des Input-Subsystems über vier Lifecycle-Operationen:

* `Initialize()` initialisiert den `InputDevice` und überträgt dessen vorhandene `DeltaControl` an die `InputFacade`.
    
* `PreTick(double delta)` führt die eigentliche Input-Verarbeitung des Frames aus.
    
* `PostTick(double delta)` beendet die Frame-Verarbeitung des `InputState`.
    
* `Dispose()` beendet die beteiligten Input-Komponenten.
    

Der Manager führt dabei die interne Logik der einzelnen Komponenten nicht selbst aus, sondern bestimmt deren Ausführungsreihenfolge.

### ❓ Welche Prozesse führt sie aus?

1. **Initialize**
    
    * Initialisiert `InputDevice` mit dem `InputState`.
        
    * Prüft, ob ein `DeltaControl` durch `InputDevice` bereitgestellt wird.
        
    * Übergibt ein vorhandenes `DeltaControl` an `InputFacade`.
        
2. **PreTick**
    
    * Akkumuliert die vergangene Engine-Zeit in `elapsedTime`.
        
    * Fordert `InputDevice` zum Polling der Eingabegeräte auf.
        
    * Aktualisiert `InputAnalyzer` mit `delta` und der akkumulierten Zeit.
        
    * Übergibt den aktualisierten Analyzer an `InputRegistry`.
        
    * Commitet den aktuellen `InputState` für die nächste Frame-Verarbeitung.
        
3. **PostTick**
    
    * Beendet den aktuellen Frame über `InputState.EndFrame()`.
        
4. **Dispose**
    
    * Disposed `InputFacade`.
        
    * Leert `InputRegistry`.
        
    * Disposed `InputDevice`.
        
    * Schreibt anschließend eine Debug-Meldung.
        
* **Was darf sie nicht tätigen?**
    
    * Die konkrete Verwaltung einzelner Hardware-Geräte.
        
    * Das direkte Initialisieren oder Disposen einzelner Backend-Geräte.
        
    * Die eigentliche Analyse von Input-Daten.
        
    * Die eigentliche Verarbeitung von Action Maps.
        
    * Die Bereitstellung der öffentlichen Input-API.
        
Diese Aufgaben werden von den jeweils zuständigen Komponenten übernommen.

* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    * Der `InputManager` führt Orchestrierungsaufgaben für das Input-Subsystem aus.
        
    * Die konkrete Verarbeitung wird an `InputDevice`, `InputAnalyzer`, `InputRegistry`, `InputState` und `InputFacade` delegiert.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die deterministische Reihenfolge der Input-Verarbeitung.
        
    * Die Integration des Input-Subsystems in den Engine-Lifecycle.
        
    * Die Weitergabe des `InputState` an den `InputDevice`.
        
    * Die zeitliche Aktualisierung des `InputAnalyzer`.
        
    * Die Übergabe des analysierten Inputs an den `InputRegistry`.
        
    * Die Koordination des Frame-Commit und Frame-Endes.
        
    * Die Weitergabe des vorhandenen `DeltaControl` an die `InputFacade`.
        
    * Die geordnete Beendigung der beteiligten Input-Komponenten.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Verwaltung konkreter Input-Geräte.
        
    * Die Initialisierung einzelner Hardware-Backends.
        
    * Das Polling einzelner Hardware-Geräte.
        
    * Die Analyse von Input-Mustern.
        
    * Die Verarbeitung einzelner Action Maps.
        
    * Die Verwaltung des eigentlichen Input-Zustands.
        
    * Die Bereitstellung der öffentlichen Input-API.
        

Diese Aufgaben gehören den jeweils spezialisierten Komponenten des Input-Subsystems.

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputDevice` – liefert den gepollten Hardware-Input über `InputState`.
        
    * `delta` – liefert die vergangene Frame-Zeit für `PreTick` und `PostTick`.
        
    * `InputState` – stellt den aktuellen Input-Zustand für Analyse und Verarbeitung bereit.
        
* **Output**:
    
    * Aktualisierter `InputState`.
        
    * Aktualisierter `InputAnalyzer`.
        
    * Verarbeitete Action Maps über `InputRegistry`.
        
    * Übergebenes `DeltaControl` an `InputFacade`.
        
* **Datenfluss**:
    
```text
InputDevice
     ↓
InputState
     ↓
InputAnalyzer
     ↓
InputRegistry
     ↓
InputState.CommitFrame()
     ↓
InputState.EndFrame()
```

Der `InputManager` steuert dabei ausschließlich die Reihenfolge dieses Datenflusses.

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**
    

Im bereitgestellten Quellcode ist keine Synchronisation oder Thread-Sicherheit implementiert.

Die Verarbeitung erfolgt sequenziell über die Lifecycle-Methoden.

### ❓ Hat es besondere Performance Regeln?

`PreTick()` liegt im Performance-kritischen Runtime-Pfad des Input-Subsystems.

Die Methode führt die Verarbeitung ohne zusätzliche Datenstrukturen oder explizite Allokationen aus.

Die Reihenfolge der Operationen ist dabei fest definiert:

```text
Time Accumulation
    ↓
Device Polling
    ↓
Input Analysis
    ↓
Action Map Processing
    ↓
State Commit
```

### ❓ Gibt es bestimmte Vorraussetzungen?

* Alle im Konstruktor benötigten Komponenten müssen gültige Instanzen sein:
    
    * `ILogger`
        
    * `InputDevice`
        
    * `InputState`
        
    * `InputAnalyzer`
        
    * `InputRegistry`
        
    * `InputFacade`
        
* `InputDevice` muss für die Initialisierung verfügbar sein.
    
* `InputState` muss für die Verarbeitung verfügbar sein.
  
### ❓ Welche Garantien bzw. Invarianten gelten?

* Der `InputManager` besitzt immer gültige Referenzen auf seine erforderlichen Kernkomponenten, sofern der Konstruktor erfolgreich abgeschlossen wurde.
    
* `InputDevice.Initialize()` wird vor der Runtime-Verarbeitung aufgerufen.
    
* Ein vorhandenes `DeltaControl` wird während der Initialisierung an `InputFacade` weitergegeben.
    
* `PreTick()` verarbeitet die Input-Pipeline immer in der definierten Reihenfolge.
    
* `InputState.CommitFrame()` erfolgt nach der Verarbeitung von Analyzer und Registry.
    
* `InputState.EndFrame()` wird erst in `PostTick()` ausgeführt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Der `InputManager` nimmt nicht am vollständigen Orchestrator-Cycle teil.

Er ist direkt Bestandteil des **Engine-Lifecycle-Cycles**:

1. `Initialize` (`IInitializable`)
    
2. `PreTick` (`IPreTickable` – pro Frame)
    
3. `PostTick` (`IPostTickable` – pro Frame)
    
4. `Dispose` (`IDisposable` – Teardown)
    

Die Orchestrator-Phasen `Create`, `Build`, `Config`, `Wire`, `Validate`, `Activate` und `Runtime` werden nicht durch den `InputManager` selbst implementiert.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

* **Initialization**:
    
    * Initialisiert `InputDevice`.
        
    * Bindet ein vorhandenes `DeltaControl` an `InputFacade`.
        
* **PreTick**:
    
    * Führt die vollständige Input-Verarbeitung des aktuellen Frames aus.
        
* **PostTick**:
    
    * Beendet die Frame-Verarbeitung des `InputState`.
        
* **Dispose**:
    
    * Beendet die beteiligten Input-Komponenten.
        

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Initialize()` nicht ausgeführt wird, wird `InputDevice` nicht initialisiert und ein vorhandenes `DeltaControl` nicht an die `InputFacade` gebunden.

Wenn `PreTick()` nicht ausgeführt wird, werden Input-Geräte nicht gepollt, der `InputAnalyzer` nicht aktualisiert und die registrierten Action Maps nicht verarbeitet.

Wenn `PostTick()` nicht ausgeführt wird, wird der Frame des `InputState` nicht abgeschlossen.

Wenn `Dispose()` nicht ausgeführt wird, werden die beteiligten Input-Komponenten nicht über den vorgesehenen Manager-Lifecycle beendet.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt die Runtime-Verarbeitung eines Input-Frames. Der `InputManager` koordiniert die einzelnen Komponenten, während die konkrete Verarbeitung durch die jeweiligen spezialisierten Klassen erfolgt.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD

    InputDevice[InputDevice]
    State[InputState]
    Analyzer[InputAnalyzer]
    Registry[InputRegistry]
    Facade[InputFacade]
    Manager[InputManager]

    Manager --> InputDevice
    InputDevice --> State
    State --> Analyzer
    Analyzer --> Registry
    Registry --> State
    State --> Facade
```

Die zeitliche Runtime-Pipeline wird durch `InputManager.PreTick()` bestimmt:

```text
InputDevice.Poll()
    ↓
InputAnalyzer.Update()
    ↓
InputRegistry.Process()
    ↓
InputState.CommitFrame()
    ↓
InputState.EndFrame()
```

* **Klassen**:
    
    * `InputDevice`
        
    * `InputState`
        
    * `InputAnalyzer`
        
    * `InputRegistry`
        
    * `InputFacade`
        
* **Interfaces**:
    
    * `IInputManager`
        
    * `IInitializable`
        
    * `IPreTickable`
        
    * `IPostTickable`
        
* **Weitere Dokumentation**:
    
    * `InputDevice`
        
    * `InputState`
        
    * `InputAnalyzer`
        
    * `InputRegistry`
        
    * `InputFacade`
        

---
