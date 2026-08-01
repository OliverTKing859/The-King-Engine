---
Datum: 30.07.2026
Siehe auch:
  - "[[CursorFacade]]"
  - "[[CursorState]]"
  - "[[CursorSubsystem]]"
  - "[[ModuleLifecycle]]"
  - "[[EngineLifecycle]]"
Tags:
  - Documentation
  - Module
  - Cursor
---

# 🧠 CursorManager

Der `CursorManager` integriert die Cursor-Confinement-Verarbeitung in den Engine-Lifecycle und delegiert die eigentliche Logik an `CursorState`.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
      
* **Namespace**:
      
    * **Schnittstelle**: `TKingEngine.Abstractions.Core.Lifecycle.IPreTickable`
          
    * **Implementierung**: `TKingEngine.Modules.Cursor.CursorManager`
          

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um die Cursor-Confinement-Verarbeitung während der `PreTick`-Phase des Engine-Lifecycles auszuführen. Die eigentliche Logik verbleibt vollständig in `CursorState`. Dadurch wird sichergestellt, dass Cursor-Grenzwerte angewendet werden, bevor nachgelagerte Gameplay-Systeme den Frame-Input verarbeiten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
      
    * `IPreTickable` – *Schnittstelle für Komponenten, die in der PreTick-Phase der Engine ausgeführt werden.*
          
* **Klasseneigenschaften**:
      
    * `sealed` (Kann nicht vererbt werden).
          
* **Felder / Abhängigkeiten**:
      
    * `CursorState` – *Enthält den Cursorzustand und implementiert die eigentliche Confinement-Logik.*
          

### ❓ Warum wurde diese Architektur entschieden?

Die Ausführung wird in die `IPreTickable`-Phase verlagert, damit die Begrenzung des Cursors vorbereitend vor der Hauptaktualisierung des Frames stattfindet und nachgelagerte Systeme konsistente Input-Daten erhalten.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions werden an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `CursorManager` enthält bewusst keine eigene Confinement-Logik. Seine Aufgabe besteht ausschließlich darin, die Verarbeitung in den Engine-Lifecycle einzubinden und an `CursorState` weiterzuleiten.

### ❓ Welche Prozesse führt sie aus?

1. **PreTick:** Erhält das Zeitdelta (`delta`) der verstrichenen Frame-Zeit und ruft `state.ApplyConfinement()` auf.
      
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
      
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie delegiert die Begrenzungslogik an die Klasse `CursorState` und fungiert als Bindeglied zum Lifecycle der Engine.
      

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
      
    * Einbindung der Cursor-Logik in die `PreTick`-Phase des Engine-Lifecycles.
          
    * Bereitstellung des zugrundeliegenden `CursorState`-Objekts über die Eigenschaft `State`.
          

* **Ausdrücklich nicht verantwortlich für**:
      
    * Die konkrete mathematische oder plattformspezifische Berechnung und Durchsetzung der Confinement-Regeln (diese Verantwortung liegt bei `CursorState`).
          
    * Berechnung der Cursorposition
          
    * Speicherung des Cursorzustands
          
    * Plattformabhängige Cursorsteuerung
          
    * Implementierung der Confinement-Regeln
          

### ❓ Welche IO-Daten(Input & Output) Daten fließen durch?

* **Input**:
      
    * `CursorState state` im Konstruktor.
          
    * `double delta`(aktuell ungenutzt) in der Methode `PreTick(double delta)`.
          
* **Output**:
      
    * `CursorState State` über das Property.
          
* **Datenfluss**: Das `CursorState`-Objekt wird bei der Instanziierung injiziert. Während jedes `PreTick`-Aufrufs fließt der Impuls an `CursorState.ApplyConfinement()` weiter.
      

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit im Quellcode dokumentiert.
      

### ❓ Hat es besondere Performance Regeln?

* Nicht im Quellcode spezifiziert.
      

### ❓ Gibt es bestimmte Vorraussetzungen?

* Ein gültiges, nicht-nulles `CursorState`-Objekt muss dem Konstruktor übergeben werden. 
      
* ApplyConfinement() muss jederzeit sicher aufrufbar sein.
      

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Der CursorManager garantiert, dass CursorState.ApplyConfinement() genau einmal pro PreTick-Aufruf ausgeführt wird.
      

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse nimmt am **Lifecycle** der Engine teil:

* `PreTick`
      

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

In der `PreTick`-Phase führt sie `state.ApplyConfinement()` aus, um den Cursor-Zustand für den kommenden Frame abzusichern.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `PreTick` nicht ausgeführt wird, werden die Confinement-Regeln des Cursors nicht vor der Verarbeitung der Gameplay-Eingaben angewendet, was zu unkontrollierten Cursor-Bewegungen außerhalb der definierten Grenzen führen kann.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

EngineLoop ➔ IPreTickable.PreTick(delta) ➔ CursorManager ➔ CursorState.ApplyConfinement()

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    EngineLoop[Engine Lifecycle] -->|1 PreTick| CursorManager[CursorManager]
    CursorManager -->|2 ApplyConfinement| CursorState[CursorState]
```

* **Interfaces**:
    
    * `IPreTickable`
        
* **Klassen / Komponenten**:
    
    * `CursorState`
        

---
