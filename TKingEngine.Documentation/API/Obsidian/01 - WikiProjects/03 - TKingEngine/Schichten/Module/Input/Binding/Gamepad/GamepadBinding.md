---
Datum: 28.08.2026
Siehe auch:
  - "[[InputBinding]]"
  - "[[KeyboardBinding]]"
  - "[[MouseBinding]]"
  - "[[AxisBinding]]"
Tags:
  - Documentation
  - Module
  - Input
  - Binding
  - Gamepad
---

# 🧠 GamepadButtonBinding

Die Klasse `GamepadButtonBinding` stellt die konkrete Implementierung einer Gamepad-Button-Eingabebindung dar. Sie erbt von `InputBinding` und kapselt einen oder mehrere Gamepad-Buttons (`GamepadButton`), die zusammen einen `InputChord` bilden, um digitale Gamepad-Button-Zustände (wie `Pressed`, `Held`, `Released`, `LongPressed`, `DoublePressed`) über den `IInputAnalyzer` auszuwerten.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: `TKingEngine.Modules.Input.Bindings.Gamepad.GamepadButtonBinding`
    
* **Verwendete Abstraktionen**:
    
    * `TKingEngine.Modules.Input.Bindings.InputBinding`
        
    * `TKingEngine.API.Module.Input.Action.Type.InputActionType`
        
    * `TKingEngine.API.Module.Input.Mapping.Gamepad.GamepadButton`
        
    * `TKingEngine.Modules.Device.Type.InputDeviceType`
        
    * `TKingEngine.Modules.Input.Analyzer.IInputAnalyzer`
        
    * `TKingEngine.Modules.Input.Bindings.Kind.BindingKind`
        
    * `TKingEngine.Modules.Input.Composition.Chord.InputChord`
        
    * `TKingEngine.Modules.Input.Composition.Token.InputToken`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um spezifische Gamepad-Button-Eingaben (einzelne Knöpfe oder Kombinationen) in das universelle Binding- und Chord-System der Engine zu übersetzen. Sie wandelt `GamepadButton`-Werte in gerätespezifische `InputToken` für das Gerät `InputDeviceType.Gamepad` um und macht diese als `BindingKind.Button` für das Input-System auswertbar.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
* **Unterklassenabhängigkeiten**: Erbt direkt von der abstrakten Klasse `InputBinding`.
    
* **Verträge / Schnittstellen**:
    
    * Implementiert indirekt `IInputBinding` (über `InputBinding`).
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht weiter vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Im Konstruktor nimmt `GamepadButtonBinding` einen `InputActionType` sowie ein Array von `GamepadButton`-Werten entgegen. Aus den `GamepadButton`-Werten erzeugt sie ein Array von `InputToken`-Objekten (jeweils verknüpft mit `InputDeviceType.Gamepad` und dem Integer-Wert des jeweiligen `GamepadButton`). Daraus wird die geerbte Eigenschaft `Chord` instanziiert. Auswertungsmethoden wie `IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed` und `IsLongPressed` leiten die Prüfung direkt über spezifische Combo-Methoden (`IsComboHeld`, `IsComboPressed`, etc.) an das übergebene `IInputAnalyzer`-Objekt weiter.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Token-Generierung:** Validiert die Buttons-Eingabe, konvertiert jeden `GamepadButton` in einen `InputToken` mit `InputDeviceType.Gamepad` und instanziiert den `InputChord`.
    
2. **Eingabe-Evaluierung:** Delegiert die digitalen Zustandstests (`IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed`, `IsLongPressed`) an die entsprechenden `IsCombo...`-Methoden des `IInputAnalyzer`.
    
3. **Serialisierung:** Erzeugt über `Serialize()` eine Zeichenkette der Gamepad-Buttons, getrennt durch ein `+`-Zeichen.
    
* **Was darf sie nicht tätigen?**: Sie darf keine analogen Achsenwerte verarbeiten (liefert über die Basisklasse `InputBinding.GetAxis` standardmäßig `0.0`) und keine Eingaben von anderen Gerätetypen (z. B. Keyboard, Mouse) verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die spezifische Umwandlung und Auswertungsdelegation von Gamepad-Button-Eingaben für das übergeordnete Input-System durch.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung der zugehörigen Gamepad-Buttons (`Buttons`).
        
    * Konvertierung von `GamepadButton`-Eingaben in ein Array von `InputToken` für den Gerätetyp `InputDeviceType.Gamepad`.
        
    * Initialisierung des `InputChord`.
        
    * Weiterleitung digitaler Zustandstests an den `IInputAnalyzer` mittels Combo-Methoden.
        
    * Formattierte String-Serialisierung der Gamepad-Button-Verbindung.
        
* **Nicht Verantwortlich für**:
    
    * Auswertung von Nicht-Gamepad-Geräten.
        
    * Auswertung von analogen Gamepad-Achsen.
        
    * Die konkrete Low-Level-Zustandsberechnung der Gamepad-Buttons (obliegt dem `IInputAnalyzer`).
        

### ❓ Welche IO-Daten (Input & Output) Daten fließen durch?

* **Input**:
    
    * `InputActionType triggerType` und `GamepadButton[] buttons` via Konstruktor.
        
    * `IInputAnalyzer analyzer` über die digitalen Auswertungsmethoden.
        
* **Output**:
    
    * `GamepadButton[] Buttons` über die Property.
        
    * `BindingKind.Button` über die Eigenschaft `Kind`.
        
    * `bool` bei den Auswertungsmethoden (`IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed`, `IsLongPressed`).
        
    * `string` (z. B. `"ActionDown+LeftTrigger"`) bei Aufruf von `Serialize()`.
        
* **Datenfluss**: Die übergebenen `GamepadButton`-Daten fließen beim Instanziieren in `InputToken` und den `InputChord`. Bei der Auswertung wird der `Chord` an das übergebene `IInputAnalyzer`-Objekt weitergereicht und dessen `bool`-Ergebnis an den Aufrufer zurückgegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Es sind keine expliziten Thread-Synchronisationsmechanismen vorhanden.
    
* **Warum ist dieses Verhalten so?**: Die Auswertung von Eingabebindungen erfolgt im Rahmen des deterministischen Engine-Lifecycle auf dem dedizierten Input-/Update-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Das Array von `InputToken` wird einmalig bei der Konstruktion erzeugt, um spätere Allokationen während der Auswertung auf dem Hot-Path des Frame-Updates zu vermeiden.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* An den Konstruktor muss mindestens ein `GamepadButton` übergeben werden.
    
* Das Parameter-Array `buttons` darf weder `null` noch leer sein.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**:
    
    * `Kind` gibt ausnahmslos `BindingKind.Button` zurück.
        
    * Nach erfolgreicher Konstruktion ist `Buttons` niemals `null` und enthält mindestens ein Element.
        
* **Invarianten**:
    
    * Der generierte `InputChord` basiert ausschließlich auf `InputDeviceType.Gamepad`.
        
* **Welche Regeln**:
    
    * Wenn `buttons` den Wert `null` hat, wird eine `ArgumentNullException` geworfen.
        
    * Wenn `buttons` eine Länge von `0` hat, wird eine `ArgumentException` geworfen (Hinweis: Die Exception-Nachricht lautet intern *"At least one keyboard key is required."*).
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Wird während der Input-Evaluierungsphase des Frame-Cycles aufgerufen, wenn Aktionen oder Bindungen auf Gamepad-Button-Eingaben geprüft werden.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt den spezifischen `InputChord` für Gamepad-Buttons bereit und prüft via `IInputAnalyzer`, ob die definierte Button-Kombination im aktuellen Frame den angeforderten digitalen Zustand aufweist.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Gamepad-Button-Eingaben werden nicht für das entsprechende Binding ausgewertet, sodass darauf reagierende Action-Events oder Spiel-Logiken unbeeinflusst bleiben.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt die Initialisierung und den Auswertungsfluss von `GamepadButtonBinding`:

```mermaid
graph LR
    subgraph Construction
        GB[GamepadButton Array] -->|Convert to InputToken| Tokens[InputToken Array Gamepad]
        Tokens -->|Create| Chord[InputChord]
    end
    
    subgraph Evaluation Process
        Caller[Input Subsystem] -->|IsPressed / IsHeld| GBB[GamepadButtonBinding]
        GBB -->|IsCombo... Chord| Analyzer[IInputAnalyzer]
        Analyzer -->|bool result| GBB
        GBB -->|bool result| Caller
    end
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class InputBinding
    class GamepadButtonBinding
    
    class GamepadButton {
        <<enumeration>>
    }
    
    class InputDeviceType {
        <<enumeration>>
    }
    
    class InputToken
    class InputChord
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class BindingKind {
        <<enumeration>>
    }
    
    InputBinding <|-- GamepadButtonBinding
    
    GamepadButtonBinding --> GamepadButton : nutzt
    GamepadButtonBinding --> InputToken : erzeugt
    InputToken --> InputDeviceType : verwendet
    
    GamepadButtonBinding *-- InputChord : erzeugt und hält
    
    GamepadButtonBinding --> BindingKind : liefert
    GamepadButtonBinding --> IInputAnalyzer : delegiert an
```

* **Interfaces**:
    
    * `IInputBinding`
        
    * `IInputAnalyzer`
        
* **Enums**:
    
    * `GamepadButton`
        
    * `InputDeviceType`
        
    * `BindingKind`
        
    * `InputActionType`
        
* **Klassen**:
    
    * `GamepadButtonBinding`
        
    * `InputBinding`
        
    * `InputChord`
        
    * `InputToken`
        

---

## 📄 Weitere relevante Dokumentation

* `InputBinding` Dokumentation
    
* `KeyCodeBinding` Dokumentation
    
* `MouseButtonBinding` Dokumentation
    
* `IInputAnalyzer` API-Dokumentation
    
* Engine Input Composition & Token Specification
    

---
