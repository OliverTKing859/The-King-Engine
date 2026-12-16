---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - Facade
---

# 🧠 InputFacade & IInputFacade

Die Klasse `InputFacade` und das zugehörige Interface `IInputFacade` bilden die primäre High-Level-Schnittstelle (Fassade) für das Input-Subsystem der Engine. Sie bündeln den Zugriff auf Action-Abfragen, Action-Map-Registrierungen, Input-Kontext-Verwaltungen sowie den direkten Runtime-Zugriff auf Zeiger- und Scroll-Zustände und koordinieren den Lebenszyklus interner Ressourcen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.Facade`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Facade`
        
    * **Verwendete Abstraktionen**: `IInputFacade`, `IInput`, `IInputRegisterMap`, `IDisposable`, `IInputBindingBuilder`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentrale High-Level-Zugriffsschicht zwischen den Konsumenten des Input-Subsystems und den internen Diensten (`IInputRegistry`, `IInputMapSetManager`, `IInputState`). Sie vereinfacht die Interaktion mit dem Subsystem, indem sie Registrierung, Fluent Binding, Kontext-Steuerung und Action-State-Abfragen über eine vereinheitlichte Schnittstelle bereitstellt und interne Caching-Mechanismen kapselt.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * **Unterklassenabhängigkeiten**:
        
        * `BindingBuilder` – *Private geschlossene Klasse (`private sealed class`) innerhalb von `InputFacade`, welche die `IInputBindingBuilder`-Schnittstelle implementiert und Bindungs-Operationen an die übergeordnete Fassade bzw. deren Registry delegiert.*
            
* **Verträge / Schnittstellen**:
    
    * `IInputFacade` – *Definiert den internen Lifecycle-Vertrag (`Dispose()`) zur Freigabe fassadeneigener Laufzeit-Ressourcen während des Subsystem-Teardowns.*
        
    * `IInput` – *Schnittstelle für Action-Zustandsabfragen (`IsActionPressed`, `IsActionHeld`, etc.) und Zeiger-/Scroll-Daten (`Position`, `MouseDelta`, `ScrollDelta`).*
        
    * `IInputRegisterMap` – *Schnittstelle zur Registrierung von Action-Maps, Actions und Kontexten (`CreateMap`, `Action`, `RegisterMapSet`, `SetActionMapSet`).*
        
    * `IDisposable` – *Standard-Schnittstelle zur Bereinigung von Ressourcen.*
        
    * `IInputRegistry` – *Dienst zur Verwaltung und Abfrage von Action-Maps, Actions und Bindings.*
        
    * `IInputMapSetManager` – *Dienst zur Registrierung und Aktivierung von Input-Map-Set-Kontexten.*
        
    * `IInputState` – *Dienst zur Bereitstellung des direkten, echtzeitbezogenen Maus- und Scroll-Zustands.*
        
    * `IInputAction` – *Schnittstelle für einzelne Input-Aktionen zur Abfrage von Trigger-Zuständen.*
        
    * `IInputBindingBuilder` – *Schnittstelle für das Fluent Binding von Eingabequellen.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputFacade`
Internes Interface im Namespace `TKingEngine.Modules.Input.Facade`. Definiert den Lebenszyklus-Vertrag für die Fassade des Input-Subsystems und stellt die Methode `Dispose()` bereit, um fassadeneigene Laufzeitressourcen beim Teardown freizugeben.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur verwendet das **Facade-Muster** in Kombination mit einem **lokalen Lookup-Cache** und dem **Builder-Muster** (`BindingBuilder`):

* **Warum wurde diese Umgesetzt?**:
    
    * **Entkopplung & Vereinfachung:** Entwickler und externe Subsysteme müssen nicht direkt mit `IInputRegistry`, `IInputMapSetManager` und `IInputState` interagieren, sondern nutzen eine einheitliche Anlaufstelle.
        
    * **Performance-Optimierung:** Durch das Caching aufgelöster `IInputAction`-Instanzen über `InputActionHandle` in `handleCache` werden wiederholte, kostenintensive Lookups in der Registry vermieden.
        
    * **Fluent API:** Die geschachtelte `BindingBuilder`-Klasse ermöglicht eine lesbare Verkettung von Eingabebindungen (Keyboard, Mouse, Gamepad, Axis).
        
* **Hätte es Alternativen gegeben?**:
    
    * Direkter Zugriff auf die einzelnen Sub-Services (`Registry`, `ContextManager`, `State`) durch den Konsumenten. Dies hätte jedoch zu starker Kopplung und redundantem Lookup-Code auf Konsumentenseite geführt.
        

### ❓ Fehlerverhalten?

* **Null-Prüfungen im Konstruktor**:
    
    * Wenn `registry`, `contextManager` oder `state` im Konstruktor von `InputFacade` `null` sind, wird jeweils eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(...)`).
        
    * Wenn im Konstruktor von `BindingBuilder` `facade` `null` ist, wird eine `ArgumentNullException` geworfen. Bei `null` oder Whitespace für `mapName` oder `actionName` wird eine `ArgumentException` geworfen (`ArgumentException.ThrowIfNullOrWhiteSpace(...)`).
        
* **Fehler bei fehlender Action-Map**:
    
    * Ruft man `Action(mapName, actionName, actionType)` auf und die angeforderte Map existiert nicht in der Registry (`registry.GetMap(mapName) == null`), wirft die Methode eine `InvalidOperationException` mit der Meldung `"Input map '{mapName}' does not exist."`.
        
* **Fehlerbehandlung bei Abfragen**:
    
    * Es sind keine expliziten `try-catch`-Blöcke implementiert. Ausnahmen aus den unterlagerten Services werden direkt an den Aufrufer weitergereicht.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Erzeugung werden die benötigten Abhängigkeiten (`IInputRegistry`, `IInputMapSetManager`, `IInputState`) injiziert und validiert. Über die Methode `Action(...)` wird eine Action in einer bestehenden Map registriert und eine Instanz des internen `BindingBuilder` zurückgegeben, über den per Method-Chaining Tasten oder Achsen gebunden werden. Bei Abfragen wie `IsActionPressed(...)` wird die entsprechende `IInputAction` über ein `InputActionHandle` aus dem internen Cache `handleCache` bezogen (oder bei Erstaufruf aus der `IInputRegistry` geladen und gecacht) und deren Zustand abgefragt. Mauseigenschaften (`Position`, `MouseDelta`, `ScrollDelta`) werden ohne Aktionsevaluierung direkt von `IInputState.Mouse` durchgereicht.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Validierung:** Prüft die injizierten Services auf `null` und speichert sie in privaten Feldern.
    
2. **Action-Map & Action Registrierung:** Erstellt Maps via Registry oder fügt Aktionen zu bestehenden Maps hinzu und gibt einen `BindingBuilder` zurück.
    
3. **Eingabebindung (via `BindingBuilder`):** Delegiert das Hinzufügen von Keyboard-Keys, Maus-Buttons, Gamepad-Buttons und Analog-Achsen direkt an die `IInputRegistry`.
    
4. **Kontext-Verwaltung:** Leitet `RegisterMapSet` und `SetActionMapSet` an den `IInputMapSetManager` weiter.
    
5. **Action State Resolution:** Wandelt ein `InputActionHandle` in eine `IInputAction` um, indem zuerst `handleCache` geprüft und bei einem Cache-Miss die `IInputRegistry` abgefragt wird.
    
6. **Direct Hardware State Pass-through:** Greift für `Position`, `MouseDelta` und `ScrollDelta` direkt auf den Zustand von `IInputState.Mouse` zu.
    
7. **Disposal / Cache Cleanup:** Leert beim Aufruf von `Dispose()` das interne Wörterbuch `handleCache`.
    
* **Was darf sie nicht tätigen?**: Sie darf registrierte Action-Maps oder Aktionen beim `Dispose()` nicht selbst zerstören oder entladen (deren Lebensdauer wird weiterhin von `IInputRegistry` verwaltet). Sie darf Hardware-Eingaben nicht selbst verarbeiten, sondern ruft diese nur ab.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Fassaden-, Delegations- und Caching-Aufgaben für das gesamte Input-Subsystem und dessen Konsumenten aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung einer High-Level-Schnittstelle zur Registrierung von Maps, Actions und Map-Sets.
        
    * Bereitstellung eines Fluent Binding Builders (`BindingBuilder`) für Eingabequellen.
        
    * Caching und Auflösung von `IInputAction`-Instanzen basierend auf `InputActionHandle`.
        
    * Durchreichen von Abfragen zum Aktionszustand (`IsActionPressed`, `IsActionHeld`, `IsActionReleased`, `IsActionDoublePressed`, `IsActionLongPressed`).
        
    * Bereitstellung des direkten Zugriffs auf Zeigerposition, Bewegung-Delta und Scroll-Delta.
        
    * Bereinigung des eigenen Cache-Zustands bei Freigabe (`Dispose`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Lebensdauerverwaltung der Action-Maps und Actions in der Registry.
        
    * Die direkte Verwaltung der Hardware-Eingabezustände (wird von `IInputState` übernommen).
        
    * Die Aktivierungslogik der Map-Sets (wird von `IInputMapSetManager` übernommen).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Injizierte Instanzen von `IInputRegistry`, `IInputMapSetManager`, `IInputState` im Konstruktor.
        
    * Parameter zur Map- und Action-Erstellung: `string name`, `int priority`, `string mapName`, `string actionName`, `InputActionType actionType`.
        
    * Handles: `InputActionHandle`, `InputMapSetHandle`.
        
    * Bindungs-Daten: `KeyCode[]`, `MouseButton[]`, `GamepadButton[]`, `GamepadAxis`.
        
* **Output**:
    
    * `IInputRegisterMap` über die Property `Register`.
        
    * `IInputBindingBuilder` bei Aufruf von `Action(...)` sowie bei den `Add*`-Methoden des `BindingBuilder`.
        
    * Boolscher Status von Aktionen (`bool`) für Pressed, Held, Released, DoublePressed, LongPressed.
        
    * Vektordaten `Vec2F<double>` für `Position`, `MouseDelta` und `ScrollDelta`.
        
* **Datenfluss**: Registrierungs- und Bindungsaufrufe fließen von der Fassade bzw. dem `BindingBuilder` in die `IInputRegistry` bzw. den `IInputMapSetManager`. Zustand-Abfragen lösen über `handleCache`/`IInputRegistry` eine `IInputAction` auf und geben deren Eigenschaften zurück. Mauseingaben fließen direkt von `IInputState` an den Aufrufer heraus.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗ Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Das interne `Dictionary<InputActionHandle, IInputAction>` (`handleCache`) verwendet keine Thread-Synchronisationsmechanismen (wie Locks oder `ConcurrentDictionary`). Der Zugriff auf das Input-System ist für die synchrone Ausführung im Haupt-/Engine-Thread ausgelegt.
    

### ❓ Hat es besondere Performance Regeln?

* Minimierung von Lookup-Overhead bei wiederholten Action-Abfragen durch Speicherung aufgelöster Actions in `handleCache`.
    
* Overhead-freier Zugriff auf Maus- und Scroll-Daten durch direkten Durchgriff auf den Shared Snapshot in `IInputState` ohne Evaluation von Input-Actions.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Gültige, nicht-null Instanzen von `IInputRegistry`, `IInputMapSetManager` und `IInputState` müssen bei der Instanziierung übergeben werden.
    
* Eine Action-Map muss existieren, bevor über `Action(...)` eine Action darin registriert werden kann.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * `Register` liefert immer die aktuelle Fassadeninstanz (`this`) als `IInputRegisterMap` zurück.
        
    * Beim Aufruf von `Dispose()` wird der lokale Cache `handleCache` geleert.
        
* **Invarianten**:
    
    * Ein in `handleCache` gespeichertes Handle verweist stets auf die von der `IInputRegistry` aufgelöste `IInputAction`-Instanz.
        
* **Welche Regeln**:
    
    * `Action(...)` darf nicht mit dem Namen einer nicht-existierenden Map aufgerufen werden.
        
    * Parameter für Map- und Action-Namen im `BindingBuilder` dürfen weder `null` noch leere/nur aus Whitespace bestehende Zeichenketten sein.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* **Lifecycle-Phasen der Klasse**:
    
    1. **Initialisierung:** Erzeugung der Fassade und Injektion aller Core-Services.
        
    2. **Konfiguration (Setup):** Erstellung von Maps, Registrierung von Actions und Aufbau von Bindings über den `BindingBuilder`. Registrierung von Map-Sets.
        
    3. **Laufzeit (Update/Frame Cycle):** Umschalten von Map-Sets (`SetActionMapSet`), Abfragen von Aktions-Zuständen (`IsActionPressed`, etc.) und Abrufen von Maus-/Scroll-Daten im Frame.
        
    4. **Teardown (Disposal):** Aufruf von `Dispose()` beim Herunterfahren des Subsystems zum Leeren von `handleCache`.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

In der Konfigurationsphase stellt sie die Fluent-Schnittstelle zur Verfügung. In der Laufzeitphase löst sie Handles effizient auf, liefert Zustände und Mauseingaben. In der Teardown-Phase gibt sie fassadeneigene Caches frei.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Dispose()` beim Teardown nicht aufgerufen wird, bleiben die Verweise auf `IInputAction`-Instanzen im `handleCache` bestehen, was zu unbereinigtem Speicher führen kann. Wenn Konfigurationsschritte übergangen werden (z.B. Action-Registrierung ohne vorherige Map-Erstellung), schlagen Laufzeit-Abfragen mit Exceptions fehl.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Daten- und Aufruffluss durch `InputFacade`:

```mermaid
graph LR
    Consumer[Consumer / Engine] -->|Register Maps & Actions| Facade[InputFacade]
    Consumer -->|Query Action State| Facade
    Consumer -->|Read Mouse/Scroll| Facade
    
    Facade -->|CreateMap / Register Action / Add Binding| Registry[IInputRegistry]
    Facade -->|RegisterMapSet / SetActiveMapSet| ContextMgr[IInputMapSetManager]
    Facade -->|Read MousePosition / Deltas| State[IInputState]
    
    subgraph Action Resolution & Caching
        Facade -->|1. Check Cache| Cache[(handleCache)]
        Cache -.->|Cache Hit| ActionInst[IInputAction]
        Facade -.->|2. Cache Miss: GetAction| Registry
        Registry -.->|Return Action| ActionInst
        ActionInst -.->|Store in Cache| Cache
    end
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputFacade {
        <<interface>>
    }
    
    class IInput {
        <<interface>>
    }
    
    class IInputRegisterMap {
        <<interface>>
    }
    
    class IDisposable {
        <<interface>>
    }
    
    class InputFacade
    
    class InputFacade_BindingBuilder {
        <<nested class>>
    }
    
    class IInputBindingBuilder {
        <<interface>>
    }
    
    class IInputRegistry {
        <<interface>>
    }
    
    class IInputMapSetManager {
        <<interface>>
    }
    
    class IInputState {
        <<interface>>
    }
    
    class IInputAction {
        <<interface>>
    }
    
    IInputFacade <|.. InputFacade
    IInput <|.. InputFacade
    IInputRegisterMap <|.. InputFacade
    IDisposable <|.. InputFacade
    
    IInputBindingBuilder <|.. InputFacade_BindingBuilder
    
    InputFacade *-- InputFacade_BindingBuilder : enthält privat
    
    InputFacade --> IInputRegistry : nutzt & delegiert
    InputFacade --> IInputMapSetManager : nutzt & delegiert
    InputFacade --> IInputState : liest Zustand
    InputFacade --> IInputAction : cacht & fragt ab
    
    InputFacade_BindingBuilder --> InputFacade : delegiert Bindings
```

* **Interfaces**:
    
    * `IInputFacade`
        
    * `IInput`
        
    * `IInputRegisterMap`
        
    * `IDisposable`
        
    * `IInputBindingBuilder`
        
    * `IInputRegistry`
        
    * `IInputMapSetManager`
        
    * `IInputState`
        
    * `IInputAction`
        
* **Enums**:
    
    * `InputActionType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen**:
    
    * `InputFacade`
        
    * `InputFacade.BindingBuilder`
        
    * `InputActionHandle`
        
    * `InputMapSetHandle`
        
    * `Vec2F<double>`
        
* **Systeme**:
    
    * `TKingEngine.Modules.Input.Registry`
        
    * `TKingEngine.Modules.Input.ActionMap.Set.Manager`
        
    * `TKingEngine.Modules.Input.State`
        
    * `TKingEngine.Mathematics.Albredo.Vector2`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputRegistry` API-Dokumentation
    
* `IInputMapSetManager` Architektur-Dokumentation
    
* `IInputState` State Management Spezifikation
    

---