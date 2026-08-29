---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Markdown Architektur]]"
  - "[[Markdown Formatierung]]"
  - "[[Markdown KI Regeln]]"
  - "[[Markdown Strukture]]"
tags:
  - Markdown
  - Reference
---

# Markdown Referenz

Die folgende Dokumentation dient als Referenz für die Umsetzung der definierten Markdown-Struktur.

## 🧩 Referenz

```markdown
---
Datum: 29.07.2026
Aktualisiert: 28.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
  - "[[InputRegistry]]"
  - "[[InputSubsystem]]"
  - "[[KeyboardState]]"
  - "[[MouseState]]"
  - "[[GamepadState]]"
  - "[[AxisState]]"
Tags:
  - Documentation
  - Module
  - Input
  - State
---

# 🧠 InputState & IInputState

Die Klasse `InputState` und das zugehörige Interface `IInputState` bilden den zentralen, framebasierten Zustandscontainer für das Input-System der Engine. Sie koordinieren und bündeln die verarbeiteten Eingabezustände für Tastatur, Maus, Gamepad-Buttons und analoge Achsen und steuern deren Lifecycle über Frames hinweg.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.State`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Aggregations- und Koordinationspunkt für alle gerätespezifischen Input-Zustände. Sie stellt sicher, dass eingehende Input-Events einheitlich an die entsprechenden Geräte-Subsysteme weitergeleitet werden und alle Eingabegeräte einen synchronen Lifecycle bezüglich Frame-Commitments und Frame-Finalisierungen durchlaufen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputState` – *Hauptvertrag zur Bereitstellung des Zugriffs auf alle Geräte-Zustände und Frame-Lifecycle-Operationen.*
        
    * `IInputSink` – *Bietet die vollständige Event-Empfangs-Oberfläche für Tastatur-, Maus- und Gamepad-Events (wird von IInputState geerbt).*
        
    * `IKeyboardState` – *Schnittstelle für den Tastatur-Zustand.*
        
    * `IMouseState` – *Schnittstelle für den Maus-Zustand.*
        
    * `IGamepadState` – *Schnittstelle für den Gamepad-Button-Zustand.*
        
    * `IAxisState` – *Schnittstelle für den Gamepad-Achsen-Zustand.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputState`
Erbt von `IInputSink`. Definiert schreibgeschützte Eigenschaften für `Keyboard`, `Mouse`, `Gamepad` und `Axis` sowie die Methoden `CommitFrame()` und `EndFrame()`.

##### `IInputSink`
Definiert Event-Verarbeitungs-Methoden wie `OnKeyDown`, `OnKeyUp`, `OnMouseButtonDown`, `OnMouseButtonUp`, `OnMouseMove`, `OnScroll`, `MouseResetDelta`, `OnGamepadButtonDown`, `OnGamepadButtonUp` und `OnGamepadAxis`.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Facade- und Composite-Muster**: Eingehende Input-Events werden über ein einzelnes Objekt (`InputState`) empfangen und direkt an die spezialisierten Sub-Klassen weitergeleitet.

* **Gründe für das Design:**
    
    * **Entkopplung & Kapselung:** Die gerätespezifische Zustandshaltung (Tastatur, Maus, Gamepad) ist sauber in eigene Instanzen getrennt, während das Gesamtsystem über eine einzige Schnittstelle angesteuert werden kann.
        
    * **Zentraler Lifecycle:** Das parallele Durchreichen von `CommitFrame()` und `EndFrame()` stellt sicher, dass alle Geräte synchron den gleichen Frame-Status besitzen.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebene `ILogger`-Instanz `null` ist, wirft die Klasse eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Event-Weiterleitung:** Im Quellcode der Methoden ist keine explizite Fehlerbehandlung (z. B. `try-catch`) vorhanden; Fehler innerhalb der Sub-Komponenten werden unbeeinflusst an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Instanziierung von `InputState` werden intern konkrete Instanzen von `KeyboardState`, `MouseState`, `GamepadState` und `AxisState` erzeugt. Sämtliche Methodenaufrufe der Schnittstelle `IInputSink` (z. B. `OnKeyDown`, `OnMouseMove`) leitet `InputState` direkt an die jeweilige Sub-Instanz weiter. Bei Frame-Aufrufen (`CommitFrame`, `EndFrame`) wird die Operation sequentiell für alle vier Sub-Komponenten ausgeführt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Prüft den `ILogger`, instanziiert die vier gerätespezifischen States (`KeyboardState`, `MouseState`, `GamepadState`, `AxisState`) und protokolliert die Initialisierung.
    
2. **Event Delegation (Input Sink):** Leitet empfangene Tastatur-, Maus- und Gamepad-Signale an die Sub-Objekte weiter.
    
3. **CommitFrame Process:** Ruft nacheinander `keyboard.CommitFrame()`, `mouse.CommitFrame()`, `gamepad.CommitFrame()` und `axis.CommitFrame()` auf.
    
4. **EndFrame Process:** Ruft nacheinander `keyboard.EndFrame()`, `mouse.EndFrame()`, `gamepad.EndFrame()` und `axis.EndFrame()` auf.
    
* **Was darf sie nicht tätigen?**: Sie darf Eingabedaten nicht selbst verarbeiten, interpretieren oder Zustandshistorien eigenständig verwalten, sondern muss dies ausschließlich an die Sub-States delegieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Koordinations- und Delegationsaufgaben für das gesamte Input-Subsystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Aggregation und Bereitstellung aller gerätespezifischen Input-States (`Keyboard`, `Mouse`, `Gamepad`, `Axis`).
        
    * Weiterleitung aller über `IInputSink` eingehenden Events an die Ziel-Komponenten.
        
    * Synchrones Weitergeben der Frame-Management-Phasen (`CommitFrame`, `EndFrame`) an alle Geräte.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Speicherung oder Logik der Eingabezustände (z. B. Tasten-Historie, Delta-Berechnungen).
        
    * Das Abfragen von Hardware-Eingaben vom Betriebssystem.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * Input-Events via `IInputSink`-Methoden: `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis`, Positionen/Deltas (`Vec2F<double>`), Analogwerte (`double`).
        
* **Output**:
    
    * Instanzen von `IKeyboardState`, `IMouseState`, `IGamepadState`, `IAxisState` über die Properties.
        
* **Datenfluss**: Input-Events fließen über die `IInputSink`-Schnittstelle in `InputState` hinein, werden unverändert an die Sub-States weitergereicht und dort verarbeitet. Über die Properties der Klasse können die aktuellen Zustände schreibgeschützt abgefragt werden.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**. Im bereitgestellten Quellcode sind keine Synchronisationsmechanismen (z. B. Locks) vorhanden.
    
* **Warum ist dieses Verhalten so?**: Input-Verarbeitung findet im Engine-Lifecycle typischerweise deterministisch auf einem festgelegten Thread statt.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Overhead-Kosten durch direkte Methoden-Delegation an die inneren Geräte-Zustände ohne zusätzliche Allokationen während der Event-Verarbeitung oder Frame-Zyklen.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss beim Erzeugen der Klasse an den Konstruktor übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `Keyboard`, `Mouse`, `Gamepad` und `Axis` sind nach erfolgreicher Konstruktion niemals `null`.
    
* **Invarianten**: Alle Sub-States befinden sich stets in der gleichen Lifecycle-Phase (`CommitFrame` / `EndFrame`).
    
* **Regeln**: `CommitFrame` und `EndFrame` müssen im Frame-Verlauf aufgerufen werden, um die Zustände aller Eingabegeräte konsistent zu halten.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Frame-Cycle der Klasse umfasst:
    
    1. Event-Empfang via `IInputSink` (während des Frames)
        
    2. `CommitFrame()` (Übernahme der aktuellen Zustände für den Frame)
        
    3. `EndFrame()` (Finalisierung der Zustände des aktuellen Frames)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie leitet die Aufrufe `CommitFrame()` und `EndFrame()` synchron an alle vier internen Zustands-Objekte (`keyboard`, `mouse`, `gamepad`, `axis`) weiter.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn der Cycle nicht abgearbeitet wird, werden Frame-Wechsel der Eingaben nicht vollzogen. Das führt dazu, dass Tasten-Deltas, Relativbewegungen und Frame-Zustände (z. B. JustPressed/JustReleased) veralten oder unvollständig bleiben.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Durchfluss von Events und Lifecycle-Signalem durch `InputState`:
```
```mermaid
graph LR
    Sub[Input Events / Lifecycle] -->|OnKey / OnMouse / OnGamepad| State[InputState]
    State -->|CommitFrame / EndFrame| Lifecycle[Frame Propagation]
    
    subgraph Event Delegation
        State -->|OnKey...| KB[KeyboardState]
        State -->|OnMouse...| MS[MouseState]
        State -->|OnGamepadButton...| GP[GamepadState]
        State -->|OnGamepadAxis...| AX[AxisState]
    end
```
```markdown

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?
```
```mermaid
classDiagram
    
    class IInputSink {
        <<interface>>
    }
    
    class IInputState {
        <<interface>>
    }
    
    class InputState
    
    class KeyboardState
    class MouseState
    class GamepadState
    class AxisState
    
    class IKeyboardState {
        <<interface>>
    }
    
    class IMouseState {
        <<interface>>
    }
    
    class IGamepadState {
        <<interface>>
    }
    
    class IAxisState {
        <<interface>>
    }
    
    IInputSink <|.. InputState
    IInputState <|.. InputState
    
    InputState --> KeyboardState : erzeugt & nutzt
    InputState --> MouseState : erzeugt & nutzt
    InputState --> GamepadState : erzeugt & nutzt
    InputState --> AxisState : erzeugt & nutzt
    
    KeyboardState ..|> IKeyboardState
    MouseState ..|> IMouseState
    GamepadState ..|> IGamepadState
    AxisState ..|> IAxisState
```
```markdown
* **Interfaces**:
    
    * `IInputState`
        
    * `IInputSink`
        
    * `IKeyboardState`
        
    * `IMouseState`
        
    * `IGamepadState`
        
    * `IAxisState`
        
* **Enums**:
    
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen**:
    
    * `InputState`
        
    * `KeyboardState`
        
    * `MouseState`
        
    * `GamepadState`
        
    * `AxisState`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        

---

## 📄 Weitere relevante Dokumentation

* `IInputSink` API-Dokumentation
    
* Engine Input Lifecycle Specification
    

---

```
