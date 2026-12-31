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
  - "[[InputMapSet]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - API
  - TKE
---

# 🧠 Input API & Interfaces

Das Input-API-Modul definiert die High-Level-Schnittstellen, Handle-Strukturen und Aufzählungen zur Laufzeitabfrage, Validierung, Bindungskonfiguration und Kontextverwaltung des Input-Systems der Engine. Es entkoppelt die konkrete Input-Verarbeitung von der Nutzung in Systemen und ermöglicht eine performante, typsichere Interaktion über lightweight Handles.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `API.Module.Input`
    
* **Namespace**: 
    
    * **Haupt-Schnittstellen**: `TKingEngine.API.Module.Input`
        
    * **Action-Handles & Enums**: `TKingEngine.API.Module.Input.Action.Handle`, `TKingEngine.API.Module.Input.Action.Type`
        
    * **Map-Handles**: `TKingEngine.API.Module.Input.Map.Handle`
        

### ❓ Warum existiert diese Klasse?

Das Modul stellt Verträge und abstrakte Bezeichner (Handles) bereit, um Eingabeabfragen (`IsActionPressed`, `IsActionHeld` etc.), Mauszustände, Scroll-Deltas, Context-Mappings sowie die Fluent-Registrierung von Action-Maps und Bindungen bereitzustellen. Es dient als primärer API-Abstraktionslayer für Entwickler, ohne interne Implementierungsdetails oder konkrete Instanzen offenzulegen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInput` – *Komponierte Haupt-Schnittstelle; vereint `IInputQuery`, `IInputContext`, `IInputMouseState`, `IMouseDeltaControl` und `IInputScrollState`.*
        
    * `IInputQuery` – *Vertrag für handle-basierte Action-Zustandsabfragen.*
        
    * `IInputContext` – *Vertrag für Registrierung und Aktivierung von Input-Map-Sets via Handle.*
        
    * `IInputMouseState` – *Schreibgeschützter Zugriff auf Mausposition und Maus-Delta.*
        
    * `IMouseDeltaControl` – *Steuerung und Zurücksetzen des akkumulierten Maus-Deltas.*
        
    * `IInputScrollState` – *Schreibgeschützter Zugriff auf das 2D-Scroll-Delta.*
        
    * `IInputRegisterMap` – *Schnittstelle zur Erstellung von Action-Maps und Registrierung von Actions.*
        
    * `IInputBindingBuilder` – *Fluent-Interface zur Zuweisung von Keyboard, Mouse, Gamepad und Achsen zu Actions.*
        
* **Klasseneigenschaften**:
    
    * `InputActionHandle` – *`readonly record struct` zur allokationsfreien Referenzierung von Actions über Map- und Action-Namen.*
        
    * `InputMapSetHandle` – *`readonly record struct` zur unveränderlichen Identifikation von Input-Kontexten.*
        

#### **Schnittstellen-Dokumentationen**

##### `IInput`
Haupt-Composite-Interface der API. Erbt von `IInputQuery`, `IInputContext`, `IInputMouseState`, `IMouseDeltaControl`, `IInputScrollState` und bietet über die Eigenschaft `Register` Zugriff auf `IInputRegisterMap`.

##### `IInputQuery`
Definiert Abfragemethoden auf Basis von `InputActionHandle`: `IsActionPressed`, `IsActionHeld`, `IsActionReleased`, `IsActionDoublePressed`, `IsActionLongPressed`.

##### `IInputContext`
Bietet Methoden zur Kontext-Verwaltung: `RegisterMapSet` (Verknüpfung von `InputMapSetHandle` mit Map-Namen) und `SetActionMapSet` (Aktivierung eines Map-Sets).

##### `IInputMouseState` & `IInputScrollState` & `IMouseDeltaControl`
Stellen Vektordaten (`Vec2F<double>`) für `Position`, `MouseDelta` und `ScrollDelta` bereit und bieten `MouseDeltaControl()` zum Zurücksetzen des Bewegungs-Deltas.

##### `IInputRegisterMap` & `IInputBindingBuilder`
`IInputRegisterMap` stellt `CreateMap` und `Action` bereit, welches einen `IInputBindingBuilder` zurückgibt. Dieser erlaubt Fluent-Chaining mittels `AddKey`, `AddMouse`, `AddGamepad` und `AddAxis`.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur basiert auf den Entwurfsmustern **Composite**, **Facade** und **Fluent Builder** unter Nutzung des **Handle-Pattern**:

* **Gründe für das Design:**
    
    * **Entkopplung & Typsicherheit:** Durch Verwendung von `InputActionHandle` und `InputMapSetHandle` (readonly record structs) werden String-Lookups und Laufzeit-Allokationen in Systemen vermieden.
        
    * **Kapselung:** Subsysteme greifen ausschließlich über feingranulare oder aggregierte Schnittstellen (`IInput`) auf Funktionen zu.
        
    * **Fluent Configuration:** `IInputBindingBuilder` ermöglicht eine lesbare und erweiterbare Deklaration von Eingabe-Bindungen.
        

### ❓ Fehlerverhalten?

* **Validierung in Instanziierung (`InputMapSetHandle`):** Ruft `ArgumentException.ThrowIfNullOrWhiteSpace(name)` im Konstruktor auf. Wenn `name` `null`, leer oder nur aus Whitespace besteht, wird sofort eine `ArgumentException` geworfen.
    
* **Schnittstellen & Handles:** Da es sich vorwiegend um Interfaces und immutable Structs handelt, enthalten die Methodensignaturen selbst keine `try-catch`-Blöcke. Fehler bei ungültigen Übergabewerten werden direkt an den Aufrufer weitergegeben oder durch das aufrufende System validiert.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Interfaces definieren die Interaktionsmuster für das Gesamtsystem: Über `IInputRegisterMap` und `IInputBindingBuilder` werden Maps, Actions und Bindungsquellen deklariert. Über `InputMapSetHandle` steuert `IInputContext` aktivierte Map-Sets. Während der Laufzeit fragt die Engine oder das Gameplay-Skript über `IInputQuery` mittels `InputActionHandle` die aggregierten Zustände ab oder liest direkte Vektordaten aus `IInputMouseState` und `IInputScrollState`.

### ❓ Welche Prozesse führt sie aus?

1. **Kontext- & Map-Registrierung:** `CreateMap` erstellt Action-Maps; `Action` verknüpft Actions mit Eingabequellen über `IInputBindingBuilder`.
    
2. **Context Activation:** `SetActionMapSet` aktiviert spezifische Map-Sets basierend auf `InputMapSetHandle`.
    
3. **Zustandsabfrage:** Abfrage frame-basierter Action-Gestus-Zustände (`Pressed`, `Held`, `Released`, `DoublePress`, `LongPress`) via `IInputQuery`.
    
4. **Vektor-Ausgabe & Control:** Bereitstellung von Positionen/Deltas und Zurücksetzen des Maus-Deltas (`MouseDeltaControl`).
    
* **Was darf sie nicht tätigen?**: Das API-Layer führt selbst keine Zustandsspeicherung, Frame-Finalisierung oder direkte Hardware-Abfragen durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt Verträge und Wert-Objekte für die Laufzeit-Subsysteme der Engine und deren Konsumenten bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Definition der High-Level-Zugriffsschnittstelle (`IInput`).
        
    * Bereitstellung unveränderlicher, allokationsfreier Handles (`InputActionHandle`, `InputMapSetHandle`).
        
    * Definition des Fluent-Interfaces zur Registrierung von Maps und Bindungen.
        
    * Bereitstellung schreibgeschützter Vektor-Zustandsdefinitionen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Frame-Verarbeitungs-Logik, Event-Aggregation oder Hardware-Anbindung.
        
    * Die Verwaltung interner Datenstrukturen der Engine.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * String-Namen für Maps und Actions.
        
    * `InputActionHandle`, `InputMapSetHandle`.
        
    * Enums: `InputActionType`, `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis`.
        
    * `int priority`.
        
* **Output**:
    
    * `bool`-Werte bei Abfragen in `IInputQuery`.
        
    * `Vec2F<double>` für Maus-Position, Maus-Delta und Scroll-Delta.
        
    * Instanzen von `IInputRegisterMap` und `IInputBindingBuilder`.
        
* **Datenfluss**: Parameter fließen über Registrierungs- und Abfragemethoden in die Schnittstellen hinein. Abfrageergebnisse (`bool`, `Vec2F<double>`) sowie Fluent-Builder-Referenzen fließen an den Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)** / **Einschränkungen & Warnungen**.
    
* **Warum ist dieses Verhalten so?**: Schnittstellenaufrufe und Registrierungen sind für den deterministischen Haupt- bzw. Engine-Thread ausgelegt. Structs (`InputActionHandle`, `InputMapSetHandle`) sind immutable und somit im Lesezugriff thread-sicher.
    

### ❓ Hat es besondere Performance Regeln?

* `InputActionHandle` und `InputMapSetHandle` sind als `readonly record struct` ausgelegt, um GC-Allokationen bei häufigen Abfragen pro Frame zu vermeiden.
    
* Direct Struct-Vergleiche dienen der schnellen Lookup-Evaluierung in interne Dictionaries.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `InputMapSetHandle` erfordert einen nicht-leeren String, der nicht nur aus Whitespace besteht.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `InputMapSetHandle.Name` ist nach erfolgreicher Konstruktion niemals `null` oder leer.
    
* **Invarianten**: `InputActionHandle` und `InputMapSetHandle` sind unveränderlich (immutable). Zwei Handles mit identischen Werten sind äquivalent.
    
* **Regeln**: `InputActionHandle` verwendet die Kombination aus `Map` und `Action` zur Eindeutigkeit.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Registrierungsphase:** Erstellung von Maps und Bindungen über `IInputRegisterMap` / `IInputBindingBuilder`.
    
2. **Konfiguration:** Verknüpfung und Aktivierung von Kontexten via `IInputContext`.
    
3. **Laufzeit-Frame-Cycle:** Frame-basierte Evaluierung von Actions über `IInputQuery` sowie Auslesen von Deltas.
    
4. **Frame-Ende / Control:** Zurücksetzen des akkumulierten Maus-Deltas über `IMouseDeltaControl`.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die vertraglichen Methoden für jede Phase des Lebenszyklus bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne Einhaltung der Reihenfolge (z. B. Abfrage vor Map-Registrierung oder ohne aktivierte Map-Sets) liefern Zustandsabfragen standardmäßig `false` oder greifen ins Leere.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph LR
    Setup[Register Maps & Bindings] -->|IInputRegisterMap / IInputBindingBuilder| Config[Input Context Setup]
    Config -->|IInputContext / InputMapSetHandle| Runtime[Runtime Execution]
    
    subgraph Action Abfrage
        Runtime -->|InputActionHandle| Query[IInputQuery]
        Query -->|Bool Result| System[Engine / Gameplay System]
    end

    subgraph Vector Abfrage
        Runtime --> State[IInputMouseState / IInputScrollState]
        State -->|Vec2F| System
    end
````

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class IInput {
        <<interface>>
        +Register: IInputRegisterMap
    }
    
    class IInputQuery {
        <<interface>>
        +IsActionPressed(handle) bool
        +IsActionHeld(handle) bool
        +IsActionReleased(handle) bool
        +IsActionDoublePressed(handle) bool
        +IsActionLongPressed(handle) bool
    }
    
    class IInputContext {
        <<interface>>
        +RegisterMapSet(handle, mapNames)
        +SetActionMapSet(handle)
    }
    
    class IInputMouseState {
        <<interface>>
        +Position: Vec2F
        +MouseDelta: Vec2F
    }
    
    class IMouseDeltaControl {
        <<interface>>
        +MouseDeltaControl()
    }
    
    class IInputScrollState {
        <<interface>>
        +ScrollDelta: Vec2F
    }
    
    class IInputRegisterMap {
        <<interface>>
        +CreateMap(name, priority)
        +Action(mapName, actionName, actionType) IInputBindingBuilder
    }
    
    class IInputBindingBuilder {
        <<interface>>
        +AddKey(keys) IInputBindingBuilder
        +AddMouse(buttons) IInputBindingBuilder
        +AddGamepad(buttons) IInputBindingBuilder
        +AddAxis(axis) IInputBindingBuilder
    }
    
    class InputActionHandle {
        <<struct>>
        +Map: string
        +Action: string
    }
    
    class InputMapSetHandle {
        <<struct>>
        +Name: string
    }
    
    IInput --|> IInputQuery
    IInput --|> IInputContext
    IInput --|> IInputMouseState
    IInput --|> IMouseDeltaControl
    IInput --|> IInputScrollState
    IInput --> IInputRegisterMap : Register
    IInputRegisterMap ..> IInputBindingBuilder : creates
    IInputQuery ..> InputActionHandle : uses
    IInputContext ..> InputMapSetHandle : uses
```

* **Interfaces**:
    
    * `IInput`
        
    * `IInputQuery`
        
    * `IInputContext`
        
    * `IInputMouseState`
        
    * `IMouseDeltaControl`
        
    * `IInputScrollState`
        
    * `IInputRegisterMap`
        
    * `IInputBindingBuilder`
        
* **Enums**:
    
    * `InputActionType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen / Structs**:
    
    * `InputActionHandle`
        
    * `InputMapSetHandle`
        
* **Systeme**:
    
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        

## 📄 Weitere relevante Dokumentation

* `IInput` Composite API Specification
    
* TKingEngine Input Action Mapping & Context Architecture
    

---
