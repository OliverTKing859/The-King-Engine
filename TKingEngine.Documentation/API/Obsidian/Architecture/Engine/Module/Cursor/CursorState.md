---
Datum: 30.07.2026
Siehe auch:
  - "[[CursorFacade]]"
  - "[[CursorManager]]"
  - "[[CursorSubsystem]]"
Tags:
  - Documentation
  - Module
  - Cursor
---

# 📦 CursorState

Die Klasse `CursorState` verwaltet den aktuellen Laufzeitzustand des Plattform-Cursors, koordiniert Moduswechsel und erzwingt bei Bedarf die Begrenzung des Mauszeigers innerhalb der Fenstergrenzen.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Modules.Cursor.State`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um die Nachverfolgung des aktuellen `CursorMode`, die Delegation von Low-Level-Hardwareaufrufen an `ICursorDevice` und die Begrenzung der Mauszeiger-Position innerhalb der Fenstergrenzen zu steuern. Zudem verhindert sie Bewegungsspitzen (`Delta Spikes`) bei Modusübergängen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputMouseState` – *Schnittstelle zur Bereitstellung des Echtzeit-Mausstatus.*
        
    * `IWindowHost` – *Fenster-Schnittstelle zur Abfrage der Fensterschranken (Metriken).*
        
    * `ICursorDevice` – *Low-Level-Plattform-Hardware-Geräteschnittstelle für Modus- und Positionsanpassungen.*
        
    * `IInput` – *Eingabesystem-Schnittstelle zum Zurücksetzen von Maus-Deltas.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Entkopplung trennt die allgemeine Cursor-Logik und Statusverwaltung von den plattformspezifischen Hardware-Implementierungen (`ICursorDevice`).

* **Gründe für das Design:**
    
    * **Kapselung & Hardware-Abstraktion:** Low-Level-Hardware-Aufrufe werden über das `ICursorDevice` isoliert.
        
    * **Delta-Spike-Prävention:** Direct Reset des Maus-Deltas beim Wechsel von Modi verhindert unerwünschte Kamera- oder Maussprünge.
        
    * **Plattformunabhängigkeit:** Die Klasse kennt ausschließlich Abstraktionen (`ICursorDevice`) und bleibt dadurch vollständig unabhängig von der verwendeten Fenster- oder Eingabebibliothek.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions werden direkt an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse speichert den aktuellen Modus in der Variable `currentMode`. Über `SetCursorMode` wird der neue Status an das `ICursorDevice` übergeben und gleichzeitig ein Delta-Reset über `IInput.DeltaPositionReset()` ausgelöst. Bei Aufruf von `ApplyConfinement` prüft die Klasse, ob ein begrenzender Modus aktiv ist, vergleicht die aktuelle Mausposition mit der Fenstergröße und beschränkt die Position bei Grenzüberschreitung über `ICursorDevice.ConstrainPosition`.

### ❓ Welche Prozesse führt sie aus?

1. **SetCursorMode:** Aktualisiert den aktiven `CursorMode`, delegiert die Modusänderung an `ICursorDevice.SetMode` und ruft `IInput.DeltaPositionReset()` auf.
    
2. **GetCursorMode:** Gibt den aktuell gesetzten `CursorMode` zurück.
    
3. **ApplyConfinement:** Prüft die Fenstergrenzen via `IWindowHost.Size` und erzwingt bei Bedarf die Positionseinschränkung des Cursors über `ICursorDevice.ConstrainPosition`. Die Position wird nur dann an das Backend übertragen, wenn sich der Cursor tatsächlich außerhalb der erlaubten Fenstergrenzen befindet.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Aufgaben der Statusnachverfolgung und Begrenzungslogik für das Cursor-System der Engine aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Nachverfolgung und Speicherung des aktuellen `CursorMode`.
        
    * Auslösen des Reset-Vorgangs für akkumulierte Maus-Deltas bei Moduswechseln.
        
    * Überprüfung der Mausposition gegen die Fenstergrenzen (`IWindowHost.Size`) und Durchsetzung von Confinement-Regeln.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte plattform- oder hardwarespezifische Implementierung des Cursors (liegt bei `ICursorDevice`).
        
    * Die direkte Fensterverwaltung oder Erstellung des Fensterkontexts (liegt bei `IWindowHost`).

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `CursorMode` über `SetCursorMode()`.
        
    * `Vec2D<double>` (Position) über `IInputMouseState.Position`.
        
    * `Vec2D<int>` / Dimensionsdaten über `IWindowHost.Size`.
        
* **Output**:
    
    * `CursorMode` über `CurrentMode` / `GetCursorMode()`.
        
    * Begrenzte Mausposition (`Vec2D<double>`) wird bei Bedarf an `ICursorDevice.ConstrainPosition()` übergeben.
        
* **Datenfluss**: Mauspositionen und Fenstergrößen fließen ein, werden über `Math.Clamp` abgeglichen und bei Überschreitung als begrenzte Koordinaten an `ICursorDevice` weitergeleitet.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* `ApplyConfinement` führt den Teleport-Aufruf (`ICursorDevice.ConstrainPosition`) nur aus, wenn die Mausposition tatsächlich außerhalb der Fenstergrenzen liegt.
    
* Außerhalb der Modi `Confined` und `ConfinedHidden` beendet sich die Methode sofort ohne weitere Berechnungen.
      

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `IInputMouseState`, `IWindowHost`, `ICursorDevice` und `IInput` müssen beim Erstellen über den Konstruktor übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: In den Modi `Confined` und `ConfinedHidden` wird die Cursorposition auf den von `IWindowHost.Size` definierten Bereich begrenzt.**
      

---

## 🩷 Cycle

* Nicht relevant.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[SetCursorMode] ➔ ICursorDevice.SetMode ➔ IInput.DeltaPositionReset

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    CursorState -->|steuert| ICursorDevice
    CursorState -->|setzt zurück| IInput
    CursorState -->|liest Position| IInputMouseState
    CursorState -->|liest Fenstergrenzen| IWindowHost
    CursorState -->|verwendet| CursorMode
````

* **Interfaces**:
    
    * `ICursorDevice`
        
    * `IInput`
        
    * `IInputMouseState`
        
    * `IWindowHost`
        
* **Enums**:
    
    * `CursorMode`
        

---
