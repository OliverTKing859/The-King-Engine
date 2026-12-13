---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Markdown Architektur]]"
  - "[[Markdown Formatierung]]"
tags:
  - Markdown
  - Reference
---

# Markdown Referenz

Die folgende Dokumentation dient als Referenz für die Umsetzung der definierten Markdown-Struktur.

## 🧩 Referenz

```markdown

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

## 1.0 🏗️ Architektur

### 1.1 Technische Einordnung

|Merkmal|Beschreibung|
|---|---|
|**Engine Layer**|`Modules.Input`|
|**Namespace**|`TKingEngine.Modules.Input.State`|
|**Schnittstelle**|`IInputState`|
|**Implementierung**|`InputState`|
|**Klasseneigenschaften**|`internal`, `sealed`|

### 1.2 Architektur und Beziehungen

Die Klasse `InputState` bildet den zentralen Aggregations- und Koordinationspunkt für alle gerätespezifischen Input-Zustände. Über `IInputState` stellt sie den Zugriff auf die einzelnen Zustände sowie deren Frame-Lifecycle-Operationen bereit.

Dabei implementiert `InputState` den Vertrag von `IInputState`, welcher wiederum von `IInputSink` erbt. Die gerätespezifischen Schnittstellen `IKeyboardState`, `IMouseState`, `IGamepadState` und `IAxisState` beschreiben die jeweiligen Zustandskomponenten.

### 1.3 Schnittstellen

|Schnittstelle|Bedeutung|
|---|---|
|`IInputState`|Definiert den Zugriff auf alle Geräte-Zustände sowie `CommitFrame()` und `EndFrame()`.|
|`IInputSink`|Definiert die Event-Empfangs-Methoden für Tastatur, Maus und Gamepad.|
|`IKeyboardState`|Vertrag für den Tastatur-Zustand.|
|`IMouseState`|Vertrag für den Maus-Zustand.|
|`IGamepadState`|Vertrag für den Gamepad-Button-Zustand.|
|`IAxisState`|Vertrag für den Gamepad-Achsen-Zustand.|

### 1.4 Architekturentscheidung

Die Architektur kombiniert die Vorteile des Facade- und Composite-Musters. Eingehende Input-Events werden über ein einzelnes Objekt empfangen und an die spezialisierten Zustandskomponenten weitergeleitet. Dadurch bleiben die gerätespezifischen Implementierungen voneinander getrennt, während das übergeordnete System eine einheitliche Zugriffsschnittstelle erhält.

Der zentrale Frame-Lifecycle sorgt zusätzlich dafür, dass alle Geräte-Zustände gemeinsam aktualisiert und finalisiert werden können.

### 1.5 Fehlerverhalten

Wenn dem Konstruktor eine ungültige `ILogger`-Instanz übergeben wird, löst `ArgumentNullException.ThrowIfNull(logger)` eine `ArgumentNullException` aus. Die Event- und Lifecycle-Methoden besitzen keine eigene explizite Fehlerbehandlung. Fehler aus den Sub-Komponenten werden daher an den jeweiligen Aufrufer weitergegeben.

---

## 2.0 ⚙️ Funktionsmechanismus

### 2.1 Funktionsweise

Bei der Instanziierung von `InputState` werden konkrete Instanzen von `KeyboardState`, `MouseState`, `GamepadState` und `AxisState` erzeugt. Eingehende Events werden direkt an die jeweils zuständige Komponente delegiert.

Auch die Frame-Operationen werden zentral koordiniert. `CommitFrame()` und `EndFrame()` rufen die entsprechenden Methoden aller vier Zustandskomponenten nacheinander auf.

### 2.2 Interne Prozesse

|Prozess|Beschreibung|
|---|---|
|**Konstruktion**|Prüft die `ILogger`-Instanz, erzeugt die vier gerätespezifischen States und protokolliert die Initialisierung.|
|**Event-Delegation**|Leitet Tastatur-, Maus- und Gamepad-Events über `IInputSink` an die zuständigen Sub-States weiter.|
|**CommitFrame**|Ruft nacheinander `CommitFrame()` für Keyboard, Mouse, Gamepad und Axis auf.|
|**EndFrame**|Ruft nacheinander `EndFrame()` für Keyboard, Mouse, Gamepad und Axis auf.|

### 2.3 Verantwortlichkeiten

|Bereich|Verantwortung|
|---|---|
|**Aggregation**|Stellt alle gerätespezifischen Input-States zentral bereit.|
|**Event-Weiterleitung**|Leitet eingehende Events an die jeweils zuständigen Komponenten weiter.|
|**Frame-Management**|Koordiniert die Frame-Operationen aller Geräte-Zustände.|
|**Zustandsspeicherung**|Nicht verantwortlich. Die Speicherung und Verwaltung der Eingabehistorie erfolgt in den jeweiligen Sub-States.|
|**Hardware-Abfrage**|Nicht verantwortlich. Das direkte Abfragen von Eingabegeräten über das Betriebssystem gehört nicht zu dieser Klasse.|
|**Eingabeinterpretation**|Nicht verantwortlich. Die Klasse interpretiert oder verarbeitet Eingabedaten nicht eigenständig.|

### 2.4 Ein- und Ausgabedaten

|Richtung|Daten|Beschreibung|
|---|---|---|
|**Input**|`ILogger logger`|Wird beim Konstruktor übergeben.|
|**Input**|`KeyCode`, `MouseButton`|Tastatur- und Maus-Events.|
|**Input**|`GamepadButton`, `GamepadAxis`|Gamepad-Buttons und analoge Achsen.|
|**Input**|`Vec2F<double>`, `double`|Positionen, Bewegungsdeltas und Analogwerte.|
|**Output**|`IKeyboardState`|Zugriff auf den aktuellen Tastatur-Zustand.|
|**Output**|`IMouseState`|Zugriff auf den aktuellen Maus-Zustand.|
|**Output**|`IGamepadState`|Zugriff auf den aktuellen Gamepad-Button-Zustand.|
|**Output**|`IAxisState`|Zugriff auf den aktuellen Achsen-Zustand.|

Die eingehenden Events werden über `IInputSink` entgegengenommen und unverändert an die zuständigen Sub-States weitergereicht. Dort erfolgt die eigentliche Verarbeitung. Der Zugriff auf die resultierenden Zustände erfolgt über die schreibgeschützten Properties von `InputState`.

---

## 3.0 ⚠️ Verhalten

### 3.1 Thread-Sicherheit

`InputState` ist nicht thread-sicher. Die Implementierung verwendet keine expliziten Synchronisationsmechanismen wie Locks. Das Verhalten setzt voraus, dass die Input-Verarbeitung innerhalb des vorgesehenen Engine-Lifecycles auf einem festgelegten Thread stattfindet.

### 3.2 Performance

Die Event-Weiterleitung erfolgt über direkte Methodenaufrufe an die jeweiligen Sub-Komponenten. Dadurch entsteht nur geringer zusätzlicher Verwaltungsaufwand. Während der Event-Verarbeitung und der Frame-Operationen werden durch die Delegation selbst keine zusätzlichen Objekte erzeugt.

### 3.3 Voraussetzungen

Für die erfolgreiche Instanziierung muss eine gültige `ILogger`-Instanz übergeben werden. Die gerätespezifischen Zustandskomponenten werden intern durch `InputState` erzeugt.

### 3.4 Garantien und Invarianten

|Kategorie|Beschreibung|
|---|---|
|**Garantie**|`Keyboard`, `Mouse`, `Gamepad` und `Axis` sind nach erfolgreicher Konstruktion nicht `null`.|
|**Invariante**|Alle Sub-States durchlaufen die zentral weitergegebenen Lifecycle-Operationen in derselben Reihenfolge.|
|**Lifecycle-Regel**|`CommitFrame()` und `EndFrame()` müssen entsprechend dem vorgesehenen Frame-Ablauf aufgerufen werden.|
|**Zugriffsregel**|Die Zustände werden über die Schnittstellen schreibgeschützt bereitgestellt.|

---

## 4.0 🩷 Cycle

### 4.1 Frame-Cycle

Der Lifecycle von `InputState` ist direkt an den Frame-Ablauf der Engine gekoppelt. Während eines Frames empfängt die Klasse die eingehenden Input-Events und leitet sie an die jeweiligen Geräte-Zustände weiter.

Anschließend übernimmt `CommitFrame()` die zentrale Weitergabe der Frame-Übernahme. Mit `EndFrame()` werden die Zustände aller Geräte für den Abschluss des aktuellen Frames finalisiert.

Der Ablauf besteht somit aus drei aufeinanderfolgenden Phasen:

1. **Event-Empfang:** Eingehende Events werden während des Frames entgegengenommen und delegiert.
    
2. **CommitFrame:** Die Frame-Übernahme wird an alle Sub-States weitergegeben.
    
3. **EndFrame:** Die Finalisierung des aktuellen Frames wird an alle Sub-States weitergegeben.
    

### 4.2 Rolle im Lifecycle

`InputState` koordiniert die Lifecycle-Aufrufe und stellt sicher, dass alle vier gerätespezifischen Zustandskomponenten dieselben zentralen Frame-Operationen erhalten.

Werden diese Aufrufe ausgelassen oder in falscher Reihenfolge ausgeführt, können Frame-abhängige Zustände wie `JustPressed`, `JustReleased` oder Bewegungsdeltas veraltet oder inkonsistent bleiben.

---

## 5.0 🐍 Pipeline

### 5.1 Event- und Lifecycle-Fluss

Das folgende Diagramm zeigt, wie Input-Events über `InputState` an die gerätespezifischen Zustandskomponenten weitergeleitet werden. Zusätzlich ist die zentrale Verteilung der Frame-Lifecycle-Aufrufe dargestellt.

```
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

---

## 6.0 📂 Verweise

### 6.1 Komponentenbeziehungen

Das Klassendiagramm zeigt die Implementierungs- und Abhängigkeitsbeziehungen zwischen `InputState`, den zugehörigen Schnittstellen und den gerätespezifischen Zustandskomponenten.

```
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

### 6.2 Zugehörige Komponenten

|Kategorie|Komponenten|
|---|---|
|**Interfaces**|`IInputState`, `IInputSink`, `IKeyboardState`, `IMouseState`, `IGamepadState`, `IAxisState`|
|**Enums**|`KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis`|
|**Klassen**|`InputState`, `KeyboardState`, `MouseState`, `GamepadState`, `AxisState`|
|**Systeme**|`TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)|
|**Mathematics**|`TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)|

### 6.3 Weiterführende Dokumentation

- `IInputSink` API-Dokumentation
    
- Engine Input Lifecycle Specification
    

---

```

---
