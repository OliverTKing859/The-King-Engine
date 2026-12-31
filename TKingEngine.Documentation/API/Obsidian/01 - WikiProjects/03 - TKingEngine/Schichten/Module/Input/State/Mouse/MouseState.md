---
Datum: 28.08.2026
Siehe auch:
  - "[[InputState]]"
  - "[[KeyboardState]]"
  - "[[GamepadState]]"
  - "[[AxisState]]"
Tags:
  - Documentation
  - Module
  - Input
  - State
  - Mouse
---

# 🧠 MouseState & IMouseState

Die Klasse `MouseState` und das zugehörige Interface `IMouseState` bilden die Maus-Zustandshaltung innerhalb des Input-Systems der Engine. Sie verwalten die absolute Cursorposition, die Akkumulation von Bewegungs- und Scroll-Deltas pro Frame sowie die Bitmasken der Maustasten für den aktuellen und vorherigen Frame.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.State.Mouse`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State.Mouse`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um alle mausspezifischen Eingabedaten zentral zu verarbeiten, zu akkumulieren und abrufbar zu machen. Sie ermöglicht die Verfolgung von absoluten Positionen sowie relativen Frame-Veränderungen (Deltas für Bewegung und Scrollen) und unterstützt Flankenabfragen für Maustasten durch die Speicherung von aktuellem und historischem Tastenstatus über Bitmasken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IMouseState` – *Hauptvertrag zur Abfrage der Mausposition, Deltas, Tasten-Bitmasken und zur Steuerung des Frame-Lifecycles.*
        
    * `IMouseSink` – *Schnittstelle für Maus-Event-Callbacks (`OnMouseButtonDown`, `OnMouseButtonUp`, `OnMouseMove`, `OnScroll`). Wird von `IMouseState` geerbt und von `MouseState` implementiert.*
        
    * `IMouseDeltaReset` – *Schnittstelle zur Bereitstellung der gezielten Reset-Funktion für Bewegungs-Deltas (`MouseResetDelta`). Wird von `IMouseState` geerbt.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IMouseState`
Erbt von `IMouseSink` und `IMouseDeltaReset`. Stellt Eigenschaften für `MousePosition`, `MouseDelta`, `ScrollDelta`, `CurrentMouseButtons` und `PreviousMouseButtons` schreibgeschützt bereit und definiert `CommitFrame()` sowie `EndFrame()`.

##### `IMouseSink`
Definiert Callbacks zum Empfangen von Mausereignissen (`OnMouseButtonDown`, `OnMouseButtonUp`, `OnMouseMove`, `OnScroll`).

##### `IMouseDeltaReset`
Definiert die Methode `MouseResetDelta()` zum manuellen Zurücksetzen des Bewegungs-Deltas.

### ❓ Warum wurde diese Architektur entschieden?

Es wurde eine Kombination aus **Akkumulator-Muster** für Deltas und **Bitmasken-Technik** für Maustasten gewählt.

* **Gründe für das Design:**
    
    * **Frame-Akkumulation:** Da vom Betriebssystem oder Fenster-Framework mehrere Mausbewegungs- oder Scroll-Events innerhalb eines einzelnen Render-Frames eintreffen können, werden Deltas mittels Operator `+=` aufsummiert, anstatt vorherige Werte zu überschreiben.
        
    * **Effiziente Tastenspeicherung:** Der Zustand der Maustasten wird kompakt in einem 64-Bit-Ganzzahlwert (`ulong`) gehalten, was speichereffizient ist und schnelle bitweise Vergleiche ermöglicht.
        
    * **Kapselung:** `IMouseState` gibt Eigenschaften nur mit Read-Only-Zugriff frei, sodass interne Zustände nicht von außen manipuliert werden können.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebene `ILogger`-Instanz `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Event-Verarbeitung:** Die Event-Methoden (`OnMouseMove`, `OnScroll`, `OnMouseButtonDown`, `OnMouseButtonUp`) enthalten keine internen `try-catch`-Blöcke. Fehler bei Vektor-Operationen oder Bitshifts werden direkt weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Eingehende Mausereignisse aktualisieren die internen Felder direkt: `OnMouseMove` setzt die absolute Position und addiert das Delta zum `MouseDelta`. `OnScroll` addiert das Scroll-Delta auf. `OnMouseButtonDown` und `OnMouseButtonUp` setzen bzw. löschen Bits in `CurrentMouseButtons` mittels Bitshift (`1UL << (int)button`). Während `CommitFrame()` wird `CurrentMouseButtons` nach `PreviousMouseButtons` kopiert und die beiden Akkumulatoren `MouseDelta` sowie `ScrollDelta` werden auf `Vec2F<double>.Zero` zurückgesetzt.

### ❓ Welche Prozesse führt sie aus?

1. **Initialization:** Validiert das `ILogger`-Objekt und protokolliert die Initialisierung.
    
2. **OnMouseButtonDown / OnMouseButtonUp:** Manipuliert die `CurrentMouseButtons`-Bitmaske über bitweise Operationen (`|=` bzw. `&= ~`).
    
3. **OnMouseMove:** Aktualisiert `MousePosition` und akkumuliert `MouseDelta += delta`.
    
4. **OnScroll:** Akkumuliert `ScrollDelta += delta`.
    
5. **MouseResetDelta:** Setzt `MouseDelta` manuell auf `Vec2F<double>.Zero` zurück.
    
6. **CommitFrame Process:** Überträgt `CurrentMouseButtons` nach `PreviousMouseButtons` und setzt `MouseDelta` sowie `ScrollDelta` auf `Zero` zurück.
    
7. **EndFrame Process:** Reserviert für zukünftige Nachbearbeitungen (z. B. Glättung, Filterung, Raw-Input-Post-Processing).
    
* **Was darf sie nicht tätigen?**: Sie verarbeitet keine Eingaben von Tastatur oder Gamepad und führt keine direkte Betriebssystem-Mausabfrage durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwaltet die Mauszustände stellvertretend für das übergeordnete `InputState`-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verfolgung der absoluten Cursorposition `MousePosition`.
        
    * Akkumulieren von relativen Frame-Deltas für Bewegung und Scrollen.
        
    * Halten des aktuellen und vorherigen Tastenstatus via `CurrentMouseButtons` und `PreviousMouseButtons`.
        
    * Zurücksetzen der Frame-Akkumulatoren bei `CommitFrame()`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Fangen oder Einschränken des Mauscursors (Cursor Clipping/Locking).
        
    * Tastatur- oder Gamepad-Zustände.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * `MouseButton button` in `OnMouseButtonDown` und `OnMouseButtonUp`.
        
    * `Vec2F<double> position` und `Vec2F<double> delta` in `OnMouseMove`.
        
    * `Vec2F<double> delta` in `OnScroll`.
        
* **Output**:
    
    * `Vec2F<double>` für `MousePosition`, `MouseDelta` und `ScrollDelta`.
        
    * `ulong` für `CurrentMouseButtons` und `PreviousMouseButtons`.
        
* **Datenfluss**: Event-Aufrufe speisen Positionswerte, Deltas und Button-Signale ein. Deltas werden aufsummiert. Aufruf von `CommitFrame()` überträgt den aktuellen Tastenstatus in die Historie und löscht die Akkumulatoren. Externe Consumer lesen die aufbereiteten Daten über die Eigenschaften aus.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Um maximale Performance bei hochfrequenten Mausevents zu garantieren. Die Verarbeitung und Abfrage von Mauszuständen erfolgt deterministisch auf dem Input-/Haupt-Thread der Engine.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationsfreie Ausführung während des laufenden Frame-Betriebs durch Verwendung des Wertetyps `Vec2F<double>` und primitiver `ulong`-Bitmasken.
    
* Schnelles Zurücksetzen von Vektoren durch Vergabe von `Vec2F<double>.Zero`.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss beim Erzeugen der Klasse an den Konstruktor übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Nach einem `CommitFrame()`-Aufruf sind `MouseDelta` und `ScrollDelta` garantiert `Vec2F<double>.Zero`.
    
* **Invarianten**: `PreviousMouseButtons` spiegelt nach `CommitFrame()` exakt den Zustand wider, den `CurrentMouseButtons` vor dem Commit hatte.
    
* **Regeln**: `CommitFrame()` muss am Frame-Umschaltpunkt aufgerufen werden, damit Deltas nicht über mehrere Frames hinweg weiter akkumuliert werden.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lifecycle gliedert sich in folgende Schritte:
    
    1. Event Handling: Akkumulieren von `MouseDelta` / `ScrollDelta` und Aktualisieren von `MousePosition` sowie `CurrentMouseButtons` während des Frames.
        
    2. Synchronisation: `CommitFrame()` sichert den Tastenstatus in `PreviousMouseButtons` und setzt die Deltas auf Zero zurück.
        
    3. Finalisierung: `EndFrame()` für spätere Pipeline-Erweiterungen.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie sammelt und akkumuliert alle während eines Frames auftretenden Maus-Ereignisse und setzt die temporären Werte am Ende des Frames für den nächsten Zyklus zurück.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `CommitFrame()` nicht aufgerufen wird, werden `MouseDelta` und `ScrollDelta` kontinuierlich weiter aufsummiert, was zu verfälschten, übergroßen Bewegungswerten in Folge-Frames führt. Zudem bleiben Tasten-Flankenprüfungen wirkungslos, da `PreviousMouseButtons` nicht aktualisiert wird.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Daten- und Akkumulationsfluss innerhalb von `MouseState`:

```mermaid
graph LR
    MoveEvt[OnMouseMove] -->|position / delta| Pos[MousePosition = position]
    MoveEvt -->|+= delta| AccDelta[MouseDelta Accumulator]
    
    ScrollEvt[OnScroll] -->|+= delta| AccScroll[ScrollDelta Accumulator]
    
    BtnEvt[OnMouseButtonDown / Up] -->|Bitshift |= / &=| CurrentBtn[CurrentMouseButtons]
    
    subgraph CommitFrame Cycle
        AccDelta -->|CommitFrame| ResetDelta[MouseDelta = Zero]
        AccScroll -->|CommitFrame| ResetScroll[ScrollDelta = Zero]
        CurrentBtn -->|CommitFrame| PrevBtn[PreviousMouseButtons]
    end
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
classDiagram

    class IMouseSink {
        <<interface>>
    }
    
    class IMouseDeltaReset {
        <<interface>>
    }
    
    class IMouseState {
        <<interface>>
    }
    
    class MouseState
    
    class ILogger {
        <<interface>>
    }
    
    class Vec2F_double {
        <<value type>>
    }
    
    class MouseButton {
        <<enumeration>>
    }
    
    IMouseSink <|.. MouseState
    IMouseDeltaReset <|.. MouseState
    IMouseState <|.. MouseState
    
    MouseState --> ILogger : nutzt für Logging
    MouseState --> Vec2F_double : verwendet
    MouseState --> MouseButton : konvertiert
```

* **Interfaces**:
    
    * `IMouseState`
        
    * `IMouseSink`
        
    * `IMouseDeltaReset`
        
* **Enums**:
    
    * `MouseButton`
        
* **Klassen**:
    
    * `MouseState`
        
* **Systeme / Mathematik**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        

---

## 📄 Weitere relevante Dokumentation

* `InputState` Systemdokumentation
    
* `IMouseDeltaReset` Schnittstellen-Spezifikation
    

---
