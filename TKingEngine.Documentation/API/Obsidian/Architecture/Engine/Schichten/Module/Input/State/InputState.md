---
Datum: 29.07.2026
Aktualisiert: 09.08.2026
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
Tags:
  - Documentation
  - Module
  - Input
---

# 📦 Input State System

Das **Input State System** bildet die Low-Level-Zustandsschicht des Input-Moduls innerhalb der TKingEngine.

Es trennt die Verarbeitung von Keyboard-, Mouse- und Gamepad-Zuständen in spezialisierte State-Klassen und stellt gleichzeitig über `IInputSink` einen gemeinsamen Eingangspunkt für normalisierte Input-Events bereit.

Die Architektur besteht aus:

* `IInputSink` als gebündelte Abstraktion für alle Input-Events.
    
* `IKeyboardSink` als spezialisierte Abstraktion für Keyboard-Events.
    
* `IMouseSink` als spezialisierte Abstraktion für Mouse-Events.
    
* `IGamepadSink` als spezialisierte Abstraktion für Gamepad-Events.
    
* `InputState` als zentralem State-Container und Delegationspunkt.
    
* `KeyboardState` als Besitzer des Keyboard-Zustands.
    
* `MouseState` als Besitzer des Mouse-Zustands.
    
* `GamepadState` als Besitzer des Gamepad-Zustands.
    

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` / `Modules`
    
* **Abstractions**:
    
    * `TKingEngine.Abstractions.Module.Input.State.IInputSink`
        
    * `TKingEngine.Abstractions.Module.Input.State.Keyboard.IKeyboardSink`
        
    * `TKingEngine.Abstractions.Module.Input.State.Mouse.IMouseSink`
        
    * `TKingEngine.Abstractions.Module.Input.State.Gamepad.IGamepadSink`
        
* **Implementierung**:
    
    * `TKingEngine.Modules.Input.State.InputState`
        
    * `TKingEngine.Modules.Input.State.KeyboardState`
        
    * `TKingEngine.Modules.Input.State.MouseState`
        
    * `TKingEngine.Modules.Input.State.GamepadState`
        

### ❓ Warum existiert diese Klasse?

Das Input State System existiert, um normalisierte Eingabeereignisse entgegenzunehmen und daraus einen persistenten, framebasierten Eingabezustand für die Engine bereitzustellen.

Die Zustandsverantwortung ist dabei nach Eingabegerät getrennt:

* `KeyboardState` verwaltet ausschließlich den Keyboard-Zustand.
    
* `MouseState` verwaltet ausschließlich den Mouse-Zustand.
    
* `GamepadState` verwaltet ausschließlich den Gamepad-Zustand.
    
* `InputState` verbindet diese drei Zustände und stellt einen gemeinsamen `IInputSink`-Einstiegspunkt bereit.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputSink` – Bündelt die spezialisierten Input-Sink-Verträge.
        
    * `IKeyboardSink` – Definiert Keyboard-Input-Events.
        
    * `IMouseSink` – Definiert Mouse-Input-Events.
        
    * `IGamepadSink` – Definiert Gamepad-Input-Events.
        
* **State-Komponenten**:
    
    * `KeyboardState` – Zustandsverwaltung der Tastatur.
        
    * `MouseState` – Zustandsverwaltung der Maus.
        
    * `GamepadState` – Zustandsverwaltung des Gamepads.
        
* **Weitere Abhängigkeiten**:
    
    * `KeyCode` – Enum für Tastaturtasten.
        
    * `MouseButton` – Enum für Maustasten.
        
    * `GamepadButton` – Enum für Gamepad-Buttons.
        
    * `GamepadAxis` – Enum für analoge Gamepad-Achsen.
        
    * `Vec2F<double>` – Vektorstruktur für Mausposition, Mausbewegung und Scrollwerte.
        
* **Klasseneigenschaften**:
    
    * `InputState` ist `sealed`.
        
    * `KeyboardState` ist `sealed`.
        
    * `MouseState` ist `sealed`.
        
    * `GamepadState` ist `sealed`.
        

#### **Schnittstellen-Dokumentationen**

##### `IInputSink`

`IInputSink` bündelt die drei spezialisierten Input-Sink-Interfaces:

```mermaid
graph TD
    InputSink[IInputSink] ==> KeyboardSink[IKeyboardSink]
    InputSink ==> MouseSink[IMouseSink]
    InputSink ==> GamepadSink[IGamepadSink]
```

##### `IKeyboardSink`

Definiert die Events:

* `OnKeyDown(KeyCode key)`
    
* `OnKeyUp(KeyCode key)`
    

##### `IMouseSink`

Definiert die Events:

* `OnMouseMove(Vec2F<double> position, Vec2F<double> delta)`
    
* `OnMouseButtonDown(MouseButton button)`
    
* `OnMouseButtonUp(MouseButton button)`
    
* `OnScroll(Vec2F<double> delta)`
    

##### `IGamepadSink`

Definiert die Events:

* `OnGamepadAxis(GamepadAxis axis, float value)`
    
* `OnGamepadButtonDown(GamepadButton button)`
    
* `OnGamepadButtonUp(GamepadButton button)`
    

### ❓ Warum wurde diese Architektur entschieden?

Die Zustandsverantwortung wurde von einem gemeinsamen `InputState` auf spezialisierte Device States aufgeteilt.

Dadurch besitzt jedes Eingabegerät seine eigene Zustandsverwaltung, während `InputState` weiterhin einen gemeinsamen Eingangspunkt für das Input-System bereitstellt.

Die Architektur trennt damit:

* die Abstraktion eingehender Events über die spezialisierten Sink-Interfaces.
    
* die eigentliche Zustandsverwaltung innerhalb der jeweiligen Device States.
    
* die zentrale Delegation und den Frame-Lifecycle innerhalb von `InputState`.
    

#### **Warum wurde diese umgesetzt?**

Die Aufteilung verhindert, dass `InputState` gleichzeitig für Keyboard-, Mouse- und Gamepad-spezifische Datenstrukturen und Logik verantwortlich sein muss.

Die Device States können dadurch unabhängig voneinander erweitert werden, ohne die Zustandsverantwortung der anderen Eingabegeräte in `InputState` zu vergrößern.

#### **Hätte es Alternativen gegeben?**

Eine alternative Architektur ist in der vorhandenen Dokumentation nicht beschrieben.

### ❓ Fehlerverhalten?

`InputState` selbst besitzt keine explizite Fehlerbehandlung für die Weiterleitung der Input-Events.

`GamepadState` führt bei `OnAxis()` eine Bereichsprüfung des Achsen-Indexes durch.

Bei einem ungültigen Index wird der Vorgang abgebrochen.

Andere Input-Operationen verwenden direkte Zustandsänderungen und besitzen keine explizite Exception-Behandlung.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputState` empfängt Input-Events über `IInputSink` und delegiert diese an den jeweils zuständigen Device State.

Der Datenfluss innerhalb des Systems ist:

```text
IInputSink
    │
    ▼
InputState
    │
    ├──> KeyboardState
    │
    ├──> MouseState
    │
    └──> GamepadState
```

`InputState` besitzt dadurch keine direkte Verantwortung mehr für die Speicherung der einzelnen Device-Daten.

### ❓ Welche Prozesse führt sie aus?

1. **Input-Delegation**
    
    `InputState` nimmt Events über `IInputSink` entgegen und leitet sie an den entsprechenden Device State weiter.
    
2. **State-Verarbeitung**
    
    `KeyboardState`, `MouseState` und `GamepadState` verändern ihre jeweils eigenen Zustände.
    
3. **Frame-Commit**
    
    `InputState` ruft `CommitFrame()` für alle drei Device States auf.
    
4. **Frame-Ende**
    
    `InputState` ruft `EndFrame()` für die Device States auf.
    
* **Was darf sie nicht tätigen?**
    
    `InputState` darf keine gerätespezifische Zustandslogik an sich ziehen, die zur Verantwortung eines spezialisierten Device States gehört.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    `InputState` führt die zentrale Delegation und Koordination der Device States aus.
    
    Die eigentliche Zustandsverarbeitung erfolgt innerhalb der jeweiligen Device State-Klasse.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung eines gemeinsamen `IInputSink`-Einstiegspunkts.
        
    * Delegation von Keyboard-, Mouse- und Gamepad-Events.
        
    * Koordination von `CommitFrame()`.
        
    * Koordination von `EndFrame()`.
        
    * Verwaltung der drei Device States.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Speicherung der Keyboard-Bitmasken.
        
    * Speicherung der Mouse-Buttons und Mouse-Deltas.
        
    * Speicherung der Gamepad-Buttons und Gamepad-Achsen.
        
    * Auslesen von Betriebssystem- oder Hardware-Events.
        
    * Input Binding oder Action Mapping.
        
* **Aufgaben der Device States**:
    
    * `KeyboardState` besitzt die Keyboard-Zustände.
        
    * `MouseState` besitzt die Mouse-Zustände.
        
    * `GamepadState` besitzt die Gamepad-Zustände.
        

### ❓ Welche `IO-Daten` (`Input & Output`) Daten fließen durch?

* **Input**:
    
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `Vec2F<double>`
        
    * `float` für Gamepad-Achsenwerte.
        
* **Output / interner Zustand**:
    
    * Keyboard-Bitmasken innerhalb von `KeyboardState`.
        
    * Mouse-Zustände innerhalb von `MouseState`.
        
    * Gamepad-Zustände und Achsenwerte innerhalb von `GamepadState`.
        
* **Datenfluss**:
    

```text
Input Backend
    │
    ▼
IInputSink
    │
    ▼
InputState
    │
    ├──> KeyboardState
    │
    ├──> MouseState
    │
    └──> GamepadState
```

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Das Input State System ist nicht Thread-Safe.

Es existiert keine interne Synchronisierung für gleichzeitige Zugriffe auf die Zustände.

Der Besitzer des Input-Lifecycles muss sicherstellen, dass konkurrierende Zugriffe verhindert werden.

### ❓ Hat es besondere Performance Regeln?

* Keyboard-Zustände werden über vier `ulong`-Werte als 128-Bit-Current-/Previous-Bitmasken gespeichert.
    
* Mouse-Buttons werden über `ulong`-Bitmasken gespeichert.
    
* Gamepad-Buttons werden über `ulong`-Bitmasken gespeichert.
    
* Gamepad-Achsen werden in einem einmalig erzeugten `float[]` gespeichert.
    
* `KeyboardState.GetCurrentKey()` und `KeyboardState.GetPreviousKey()` verwenden `AggressiveInlining`.
    
* Die normale Verarbeitung der Input-Events verwendet keine neu erzeugten State-Objekte.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `InputState` benötigt eine gültige `ILogger`-Instanz.
    
* `GamepadState` benötigt den Logger für die Behandlung ungültiger Gamepad-Achsen.
    
* `CommitFrame()` muss entsprechend dem Input-Lifecycle einmal pro Frame ausgeführt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* `KeyboardState` verwendet ein fest definiertes 128-Bit-Layout.
    
    * Index `0–63` befindet sich im Low-Segment.
        
    * Index `64–127` befindet sich im High-Segment.
        
* `MouseState.Delta` und `MouseState.ScrollDelta` repräsentieren ausschließlich die akkumulierten Werte des aktuellen Frames.
    
* `MouseState.Position` bleibt über den Frame-Wechsel erhalten.
    
* `GamepadState.Axes` verwendet ein fest erzeugtes Array.
    
* Ein ungültiger Gamepad-Achsenindex darf den gespeicherten Zustand nicht verändern.
    
* Current- und Previous-State werden über den Frame-Commit synchronisiert.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Das Input State System arbeitet innerhalb des Runtime-Lifecycles des Input-Systems.

Für den konkreten Frame-Lifecycle sind insbesondere folgende Phasen relevant:

1. `PreTick` / Frame-Vorbereitung
    
2. `CommitFrame()`
    
3. `Tick` / Verarbeitung neuer Input-Events
    
4. Abfragen des aktuellen Input-Zustands durch die Engine
    
5. `PostTick` / `EndFrame()`
    

Die Zuordnung zu den übergeordneten Engine-Lifecycle-Phasen ist durch den hier betrachteten Quellcode nicht weiter spezifiziert.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`InputState` koordiniert innerhalb des Frame-Lifecycles die drei Device States.

Zu Beginn des neuen Frames werden die historischen Zustände über `CommitFrame()` aktualisiert.

Während des Frames werden neue Input-Events an die jeweiligen Device States delegiert.

Am Ende des Frames wird `EndFrame()` an die Device States weitergeleitet.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `CommitFrame()` nicht ausgeführt, werden die Previous-States nicht aktualisiert.

Dadurch können Zustandsübergänge zwischen Frames nicht korrekt ausgewertet werden.

Bei der Maus werden außerdem `Delta` und `ScrollDelta` nicht zurückgesetzt und würden über mehrere Frames hinweg weiter akkumulieren.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD
    Backend[Input Backend] -->|Events| Sink[IInputSink]

    Sink -->|Keyboard| InputState[InputState]
    Sink -->|Mouse| InputState
    Sink -->|Gamepad| InputState

    InputState -->|Delegation| Keyboard[KeyboardState]
    InputState -->|Delegation| Mouse[MouseState]
    InputState -->|Delegation| Gamepad[GamepadState]

    Keyboard -->|State| KeyboardData[Keyboard State]
    Mouse -->|State| MouseData[Mouse State]
    Gamepad -->|State| GamepadData[Gamepad State]

    InputManager[InputManager] -->|CommitFrame| InputState
    InputManager -->|EndFrame| InputState
```

### ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt den Datenfluss von den normalisierten Input-Events über den zentralen `IInputSink` und `InputState` zu den jeweils zuständigen Device States.

`InputManager` steuert dabei den Frame-Lifecycle von `InputState`.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen**:
    
    * `InputState`
        
    * `KeyboardState`
        
    * `MouseState`
        
    * `GamepadState`
        
    * `InputManager`
        
* **Interfaces**:
    
    * `IInputSink`
        
    * `IKeyboardSink`
        
    * `IMouseSink`
        
    * `IGamepadSink`
        
* **Enums / Strukturen**:
    
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `Vec2F<double>`
        
* **Weitere Dokumentation**:
    
    * `[[InputActions]]`
        
    * `[[InputBinding]]`
        
    * `[[InputContext]]`
        
    * `[[InputFacade]]`
        
    * `[[InputManager]]`
        
    * `[[InputRegistry]]`
        
    * `[[KeyboardState]]`
        
    * `[[MouseState]]`
        
    * `[[GamepadState]]`
        
    * `[[InputSubsystem]]`
        

---
