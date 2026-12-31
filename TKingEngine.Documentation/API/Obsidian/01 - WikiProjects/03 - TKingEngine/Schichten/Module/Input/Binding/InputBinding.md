---
Datum: 30.07.2026
Aktualisiert: 28.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
  - "[[KeyboardBinding]]"
  - "[[MouseBinding]]"
  - "[[GamepadBinding]]"
  - "[[AxisBinding]"
Tags:
  - Documentation
  - Module
  - Input
  - Binding
---

# 🧠 InputBinding & IInputBinding

Die abstrakte Klasse `InputBinding`, das zugehörige Interface `IInputBinding` sowie die Enumeration `BindingKind` bilden die zentrale Abstraktionsschicht für Eingabebindungen (digital und analog) im Input-System der Engine. Sie definieren den einheitlichen Vertrag zur Auswertung von Chords, Triggern, digitalen Zuständen und analogen Achsenwerten.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
* **Klasse**: 
  * Schnittstelle: `TKingEngine.Modules.Input.Bindings.IInputBinding`
  * Abstrakte Klasse: `TKingEngine.Modules.Input.Bindings.InputBinding`
  * Enum: `TKingEngine.Modules.Input.Bindings.Kind.BindingKind`
* **Verwendete Abstraktionen**:
  * `TKingEngine.API.Module.Input.Action.Type.InputActionType`
  * `TKingEngine.Modules.Input.Analyzer.IInputAnalyzer`
  * `TKingEngine.Modules.Input.Composition.Chord.InputChord`

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als gemeinsame Basis und Vertrag für alle konkreten Eingabebindungen (z. B. Tastatur, Maus, Gamepad-Buttons oder Achsen). Sie stellt sicher, dass digitale Zustände (gehalten, gedrückt, losgelassen, long-pressed, double-pressed), kontinuierliche analoge Werte und Trigger-Bedingungen über eine einheitliche Schnittstelle gegen einen `IInputAnalyzer` ausgewertet und serialisiert werden können.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
  * **Unterklassenabhängigkeiten**: Derived bindings include `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `AxisBinding`.
* **Verträge / Schnittstellen**:
  * `IInputBinding` – *Definiert den gemeinsamen Vertrag für die Auswertung digitaler und analoger Eingaben sowie deren Kinds und Serialisierung.*
* **Klasseneigenschaften**:
  * `IInputBinding`: `internal interface`
  * `InputBinding`: `internal abstract class`, implementiert `IInputBinding`
  * `BindingKind`: `internal enum`

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputBinding` kapselt einen `InputChord`, welcher die Eingabetokens bereitstellt und den `TriggerType` liefert. Die Auswertung von `IsTriggered` erfolgt durch Delegation des `Chord` an das übergebene `IInputAnalyzer`-Objekt. Digitale Zustandstests sowie die Serialisierung werden als abstrakte Methoden an die konkreten gerätespezifischen Unterklassen delegiert. Für analoge Achsenwerte stellt die Basisklasse eine `virtual`-Standardimplementierung bereit, die `0.0` zurückgibt.

### ❓ Welche Prozesse führt sie aus?

1. **Trigger-Auswertung (`IsTriggered`):** Valdiert das übergebene `IInputAnalyzer`-Objekt und prüft über `analyzer.IsChordTriggered(Chord)`, ob die Trigger-Bedingung erfüllt ist.
2. **Klassifizierung via `Kind`:** Stellt über die Eigenschaft `Kind` fest, ob es sich um eine `Button`- oder `Axis`-Bindung handelt.
3. **Analoge Wertabfrage (`GetAxis`):** Liefert standardmäßig `0.0`, sofern konkrete analoge Bindungen die Methode nicht überschreiben.

* **Was darf sie nicht tätigen?**: Sie darf gerätespezifische Details nicht selbst auswerten; dies obliegt den abgeleiteten Klassen bzw. dem `IInputAnalyzer`.
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt die Abstraktion und die gemeinsame Trigger-Delegationslogik für konkrete Bindungs-Klassen bereit.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
  * Bereitstellung des Vertrages für digitale/analoge Eingabeauswertung und Serialisierung.
  * Kapselung des `InputChord` und Bereitstellung des `TriggerType`.
  * Auswertung der Trigger-Bedingung über `IInputAnalyzer`.
* **Nicht Verantwortlich für**:
  * Konkrete gerätespezifische Zustandsprüfungen (z. B. `IsHeld`, `IsPressed`).
  * Low-Level-Eingabeverarbeitung der Hardware.

### ❓ Welche IO-Daten (Input & Output) Daten fließen durch?

* **Input**:
  * `IInputAnalyzer analyzer` über die Auswertungsmethoden.
* **Output**:
  * `bool` bei Trigger- und digitalen Zustandstests (`IsTriggered`, `IsHeld`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`).
  * `double` bei der Achsenabfrage (`GetAxis`).
  * `string` bei der Serialisierung (`Serialize`).
  * `InputChord`, `InputActionType`, `BindingKind` über Properties.
* **Datenfluss**: Der Aufrufer übergibt einen `IInputAnalyzer` an die Auswertungsmethoden von `InputBinding`. `InputBinding` gibt bei `IsTriggered` den `Chord` an den `analyzer` weiter und liefert das Ergebnis an den Aufrufer zurück.

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **⚠️ Einschränkungen & Warnungen**: In den Schnittstellen und der abstrakten Klasse sind keine Synchronisationsmechanismen enthalten.
* **Warum ist dieses Verhalten so?**: Die Auswertung der Bindungen erfolgt deterministisch im Rahmen des Input-Processing-Backends der Engine.

### ❓ Hat es besondere Performance Regeln?

* Die Trennung von `BindingKind` (`Button` vs. `Axis`) ermöglicht eine gezielte Verarbeitung in backend-seitigen Iterationen, um polymorphe Dispatches auf Hot-Paths zu reduzieren und Cache-Freundlichkeit zu unterstützen.

### ❓ Gibt es bestimmte Voraussetzungen?

* Beim Aufruf von `IsTriggered` muss eine gültige `IInputAnalyzer`-Instanz übergeben werden.

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: `IsTriggered` prüft den Parameter `analyzer` auf `null`.
* **Invarianten**: `TriggerType` ist stets an den `TriggerType` des enthaltenen `Chord` gebunden.
* **Welche Regeln**:
  * Der `analyzer` darf bei Aufruf von `IsTriggered` nicht `null` sein, andernfalls wird eine `ArgumentNullException` geworfen.

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Die Klasse wird während der Frame-Eingabeauswertung von Systemen aufgerufen, um Zustand, Trigger und Achsenwerte des aktuellen Frames abzufragen.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie dient als Schnittstelle und Evaluator, um abzufragen, ob Bindungen getriggert, gehalten, gedrückt oder losgelassen wurden oder welchen Achsenwert sie besitzen.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Eingabeverarbeitende Systeme erhalten keine Auswertung der konfigurierten Chords und Trigger, wodurch Aktionen nicht ausgelöst werden.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Datenfluss bei der Trigger-Auswertung einer `InputBinding`:

```mermaid
graph LR
    Caller[Input System / Backend] -->|IsTriggered analyzer| Binding[InputBinding]
    Binding -->|IsChordTriggered Chord| Analyzer[IInputAnalyzer]
    Analyzer -->|return bool| Binding
    Binding -->|return bool| Caller
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IBinding {
        <<interface>>
    }
    
    class InputBinding
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class InputChord
    
    class BindingKind {
        <<enumeration>>
    }
    
    class InputActionType {
        <<enumeration>>
    }
    
    IBinding <|.. InputBinding
    
    InputBinding --> InputChord : besitzt
    InputBinding --> BindingKind : nutzt
    InputBinding --> InputActionType : exponiert
    InputBinding --> IInputAnalyzer : wertet aus via
```

* **Interfaces**:
    
    * `IInputBinding`
        
    * `IInputAnalyzer`
        
* **Enums**:
    
    * `BindingKind`
        
    * `InputActionType`
        
* **Klassen**:
    
    * `InputBinding`
        
    * `InputChord`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `AxisBinding`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputAnalyzer` API-Dokumentation
    
* `InputChord` Dokumentation
    

---
