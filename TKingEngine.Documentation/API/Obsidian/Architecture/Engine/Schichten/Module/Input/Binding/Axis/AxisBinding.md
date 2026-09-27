---
Datum: 28.08.2026
Siehe auch:
  - "[[InputBinding]]"
  - "[[KeyboardBinding]]"
  - "[[MouseBinding]]"
  - "[[GamepadBinding]]"
Tags:
  - Documentation
  - Module
  - Input
  - Binding
  - Axis
---

# 🧠 AxisBinding & IAxisBinding

Die Klasse `AxisBinding` und das zugehörige Interface `IAxisBinding` bilden die konkrete Implementierung sowie den Schnittstellenvertrag für analoge Achsenbindungen (z. B. Gamepad-Sticks oder Triggereingaben). Sie erbt von `InputBinding` und stellt im Gegensatz zu digitalen Button-Bindungen kontinuierliche Fließkommawerte unter Berücksichtigung eines konfigurierbaren Totbereichs (`Deadzone`) über den `IInputAnalyzer` bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: 
    
    * Schnittstelle: `TKingEngine.Modules.Input.Bindings.Axis.IAxisBinding`
        
    * Implementierung: `TKingEngine.Modules.Input.Bindings.Axis.AxisBinding`
        
* **Verwendete Abstraktionen**:
    
    * `TKingEngine.Modules.Input.Bindings.InputBinding`
        
    * `TKingEngine.API.Module.Input.Action.Type.InputActionType`
        
    * `TKingEngine.API.Module.Input.Mapping.Axis.GamepadAxis`
        
    * `TKingEngine.Modules.Input.Analyzer.IInputAnalyzer`
        
    * `TKingEngine.Modules.Input.Bindings.Kind.BindingKind`
        
    * `TKingEngine.Modules.Input.Constant.InputConstants`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um kontinuierliche analoge Eingaben von Gamepad-Achsen im Input-System der Engine abzubilden. Sie verbindet eine `GamepadAxis` mit einem konfigurierbaren `Deadzone`-Schwellenwert, klassifiziert die Bindung als `BindingKind.Axis` und stellt den geglätteten bzw. berechneten Analogwert über den `IInputAnalyzer` für das Gesamtsystem bereit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
* **Unterklassenabhängigkeiten**: Erbt direkt von der abstrakten Klasse `InputBinding`.
    
* **Verträge / Schnittstellen**:
    
    * Implementiert direkt `IAxisBinding`.
        
    * Implementiert indirekt `IInputBinding` (über `InputBinding`).
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht weiter vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IAxisBinding`
Definiert Eigenschaften für `Axis` (`GamepadAxis`), `Kind` (`BindingKind`) und `Deadzone` (`double`) sowie die Methoden `GetAxis(IInputAnalyzer)` und `Serialize()`.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Im Konstruktor nimmt `AxisBinding` den `InputActionType`, die Ziel-`GamepadAxis` sowie einen optionalen `Deadzone`-Wert (Standard: `InputConstants.DefaultDeadzone`) entgegen und validiert diese. Da es sich um eine analoge Bindung handelt, geben alle geerbten digitalen Zustandstests (`IsHeld`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`) ausnahmslos `false` zurück. Die Abfrage des analogen Werts erfolgt über `GetAxis(analyzer)`, welche die Auswertung direkt an `analyzer.GetAxis(Axis, Deadzone)` delegiert.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Validierung:** Prüft, ob `axis` ein gültiger Enum-Wert ist und ob `deadzone` im Bereich zwischen `0.0` und `1.0` liegt. Speichert `Axis` und `Deadzone`.
    
2. **Analoge Eingabe-Evaluierung (`GetAxis`):** Übergibt die Zielachse `Axis` und den Schwellenwert `Deadzone` an `analyzer.GetAxis(Axis, Deadzone)`.
    
3. **Digitale Auswertungsabnahme:** Liefert für alle digitalen Zustände (`IsHeld`, `IsPressed`, etc.) konstant `false`.
    
4. **Serialisierung:** Erzeugt über `Serialize()` den formatierten String `$"Axis:{(int)Axis}|Deadzone:{Deadzone}"`.
    
* **Was darf sie nicht tätigen?**: Sie darf keine digitalen Button-Zustände (Pressed, Held, Released etc.) auswerten oder zurückliefern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die Umwandlung und Weitergabe von analogen Achsen-Parametern an den `IInputAnalyzer` für das übergeordnete Input-System durch.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung und Bereitstellung der Zielachse (`Axis`) und des Totbereichs (`Deadzone`).
        
    * Rückgabe der Bindungsklassifizierung `BindingKind.Axis`.
        
    * Weiterleitung der analogen Wertabfrage an den `IInputAnalyzer`.
        
    * Rückgabe von `false` bei digitalen Button-Zustandsfragen.
        
    * Formattierte String-Serialisierung der Achsenbindung inklusive Totbereich.
        
* **Nicht Verantwortlich für**:
    
    * Auswertung digitaler Button-Zustände.
        
    * Berechnung von Tastatur- oder Mauseingaben.
        
    * Low-Level-Filterung oder Deadzone-Mathematik (obliegt dem `IInputAnalyzer`).
        

### ❓ Welche IO-Daten (Input & Output) Daten fließen durch?

* **Input**:
    
    * `InputActionType triggerType`, `GamepadAxis axis` und `double deadzone` via Konstruktor.
        
    * `IInputAnalyzer analyzer` über die Methode `GetAxis`.
        
* **Output**:
    
    * `GamepadAxis Axis` über die Property.
        
    * `double Deadzone` über die Property.
        
    * `BindingKind.Axis` über die Eigenschaft `Kind`.
        
    * `double` (Analogwert der Achse) bei Aufruf von `GetAxis(analyzer)`.
        
    * `bool` (`false`) bei allen digitalen Zustandstests (`IsHeld`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`).
        
    * `string` (z. B. `"Axis:0|Deadzone:0.15"`) bei Aufruf von `Serialize()`.
        
* **Datenfluss**: Die Achse `Axis` und der Schwellenwert `Deadzone` fließen über `GetAxis` in den `IInputAnalyzer`, welcher den gemessenen analogen Wert ermittelt und an den Aufrufer zurückgibt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Es sind keine expliziten Thread-Synchronisationsmechanismen vorhanden.
    
* **Warum ist dieses Verhalten so?**: Die Auswertung von Eingabebindungen erfolgt im Rahmen des deterministischen Engine-Lifecycle auf dem dedizierten Input-/Update-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Overhead-Kosten durch direkte Werteweitergabe an den `IInputAnalyzer` ohne Allokationen während der Auswertung auf dem Hot-Path.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `axis` muss ein definierter Wert der `GamepadAxis`-Enumeration sein.
    
* `deadzone` muss im Bereich von `0.0` bis `1.0` (inklusive) liegen.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**:
    
    * `Kind` gibt ausnahmslos `BindingKind.Axis` zurück.
        
    * Alle digitalen Zustandstests (`IsHeld`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`) geben garantiert immer `false` zurück.
        
* **Invarianten**:
    
    * Der Wert für `Deadzone` liegt stets zwischen `0.0` und `1.0`.
        
* **Welche Regeln**:
    
    * Wenn `axis` kein definierter Wert von `GamepadAxis` ist, wird eine `ArgumentOutOfRangeException` geworfen.
        
    * Wenn `deadzone` kleiner als `0.0` oder größer als `1.0` ist, wird eine `ArgumentOutOfRangeException` geworfen.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Wird während der Input-Evaluierungsphase des Frame-Cycles aufgerufen, wenn kontinuierliche analoge Eingaben (z. B. Bewegungsachsen, Triggerwerte) abgefragt werden.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie liefert über `GetAxis(analyzer)` den aktuellen analogen Signalwert der zugewiesenen Gamepad-Achse unter Berücksichtigung der definierten Deadzone.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Analoge Eingabewerte werden nicht für das entsprechende Binding abgefragt, wodurch Achsensteuerung (z. B. Charakterbewegung oder Kameraführung) im aktuellen Frame keine Aktualisierung erhält.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Datenfluss bei der Abfrage von `AxisBinding`:

```mermaid
graph LR
    Caller[Input Subsystem] -->|GetAxis analyzer| AB[AxisBinding]
    AB -->|GetAxis Axis, Deadzone| Analyzer[IInputAnalyzer]
    Analyzer -->|double analogValue| AB
    AB -->|double analogValue| Caller
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class InputBinding
    class IAxisBinding {
        <<interface>>
    }
    
    class AxisBinding
    
    class GamepadAxis {
        <<enumeration>>
    }
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class BindingKind {
        <<enumeration>>
    }
    
    class InputConstants
    
    InputBinding <|-- AxisBinding
    IAxisBinding <|.. AxisBinding
    
    AxisBinding --> GamepadAxis : nutzt
    AxisBinding --> InputConstants : verwendet Default
    AxisBinding --> BindingKind : liefert
    AxisBinding --> IInputAnalyzer : delegiert an
```

* **Interfaces**:
    
    * `IAxisBinding`
        
    * `IInputBinding`
        
    * `IInputAnalyzer`
        
* **Enums**:
    
    * `GamepadAxis`
        
    * `BindingKind`
        
    * `InputActionType`
        
* **Klassen**:
    
    * `AxisBinding`
        
    * `InputBinding`
        
    * `GamepadButtonBinding`
        
    * `InputConstants`
        

---

## 📄 Weitere relevante Dokumentation

* `InputBinding` Dokumentation
    
* `GamepadButtonBinding` Dokumentation
    
* `IInputAnalyzer` API-Dokumentation
    
* Engine Input Composition & Token Specification
    

---
