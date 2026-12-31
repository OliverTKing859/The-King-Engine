---
Datum: 28.08.2026
Siehe auch:
  - "[[InputBinding]]"
  - "[[MouseBinding]]"
  - "[[GamepadBinding]]"
  - "[[AxisBinding]]"
Tags:
  - Documentation
  - Module
  - Input
  - Binding
  - Keyboard
---

# 🧠 KeyCodeBinding

Die Klasse `KeyCodeBinding` stellt die konkrete Implementierung einer Tastatur-Eingabebindung dar. Sie erbt von `InputBinding` und kapselt eine oder mehrere Tastaturtasten (`KeyCode`), die zusammen einen `InputChord` bilden, um digitale Tastaturzustände (wie Pressed, Held, Released, LongPressed, DoublePressed) über den `IInputAnalyzer` auszuwerten.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: `TKingEngine.Modules.Input.Bindings.Keyboard.KeyCodeBinding`
    
* **Verwendete Abstraktionen**:
    
    * `TKingEngine.Modules.Input.Bindings.InputBinding`
        
    * `TKingEngine.API.Module.Input.Action.Type.InputActionType`
        
    * `TKingEngine.API.Module.Input.Mapping.Keyboard.KeyCode`
        
    * `TKingEngine.Modules.Device.Type.InputDeviceType`
        
    * `TKingEngine.Modules.Input.Analyzer.IInputAnalyzer` 
        
    * `TKingEngine.Modules.Input.Bindings.Kind.BindingKind`
        
    * `TKingEngine.Modules.Input.Composition.Chord.InputChord`
        
    * `TKingEngine.Modules.Input.Composition.Token.InputToken`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um spezifische Tastatureingaben (einzelne Tasten oder Tasten-Kombinationen/Modifikatoren) in das universelle Binding- und Chord-System der Engine zu übersetzen. Sie wandelt `KeyCode`-Werte in gerätespezifische `InputToken` für das Gerät `InputDeviceType.Keyboard` um und macht diese als `BindingKind.Button` für das Input-System auswertbar.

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

Im Konstruktor nimmt `KeyCodeBinding` einen `InputActionType` sowie ein Array von `KeyCode`-Werten entgegen. Aus den `KeyCode`-Werten erzeugt sie ein Array von `InputToken`-Objekten (jeweils verknüpft mit `InputDeviceType.Keyboard` und dem Integer-Wert des jeweiligen `KeyCode`). Daraus wird die geerbte Eigenschaft `Chord` instanziiert. Auswertungsmethoden wie `IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed` und `IsLongPressed` leiten die Prüfung direkt über spezifische Combo-Methoden (`IsComboHeld`, `IsComboPressed`, etc.) an das übergebene `IInputAnalyzer`-Objekt weiter.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Token-Generierung:** Valdiert die Tasten-Eingabe, konvertiert jeden `KeyCode` in einen `InputToken` mit `InputDeviceType.Keyboard` und instanziiert den `InputChord`.
    
2. **Eingabe-Evaluierung:** Delegiert die digitalen Zustandstests (`IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed`, `IsLongPressed`) an die entsprechenden `IsCombo...`-Methoden des `IInputAnalyzer`.
    
3. **Serialisierung:** Erzeugt über `Serialize()` eine Zeichenkette der Tastaturtasten, getrennt durch ein `+`-Zeichen.
    
* **Was darf sie nicht tätigen?**: Sie darf keine analogen Achsenwerte verarbeiten (liefert über die Basisklasse `InputBinding.GetAxis` standardmäßig `0.0`) und keine Eingaben von anderen Gerätetypen (z. B. Mouse, Gamepad) verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die spezifische Umwandlung und Auswertungsdelegation von Tastatureingaben für das übergeordnete Input-System durch.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung der zugehörigen Tastaturtasten (`Keys`).
        
    * Konvertierung von `KeyCode`-Eingaben in ein Array von `InputToken` für den Gerätetyp `InputDeviceType.Keyboard`.
        
    * Initialisierung des `InputChord`.
        
    * Weiterleitung digitaler Zustandstests an den `IInputAnalyzer` mittels Combo-Methoden.
        
    * Formattierte String-Serialisierung der Tastenverbindung.
        
* **Nicht Verantwortlich für**:
    
    * Auswertung von Nicht-Tastatur-Geräten.
        
    * Die konkrete Low-Level-Zustandsberechnung der Tasten (obliegt dem `IInputAnalyzer`).
        

### ❓ Welche IO-Daten (Input & Output) Daten fließen durch?

* **Input**:
    
    * `InputActionType triggerType` und `KeyCode[] keys` via Konstruktor.
        
    * `IInputAnalyzer analyzer` über die digitalen Auswertungsmethoden.
        
* **Output**:
    
    * `KeyCode[] Keys` über die Property.
        
    * `BindingKind.Button` über die Eigenschaft `Kind`.
        
    * `bool` bei den Auswertungsmethoden (`IsHeld`, `IsPressed`, `IsReleased`, `IsDoublePressed`, `IsLongPressed`).
        
    * `string` (z. B. `"Control+C"`) bei Aufruf von `Serialize()`.
        
* **Datenfluss**: Die übergebenen `KeyCode`-Daten fließen beim Instanziieren in `InputToken` und den `InputChord`. Bei der Auswertung wird der `Chord` an das übergebene `IInputAnalyzer`-Objekt weitergereicht und dessen `bool`-Ergebnis an den Aufrufer zurückgegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Es sind keine expliziten Thread-Synchronisationsmechanismen vorhanden.
    
* **Warum ist dieses Verhalten so?**: Die Auswertung von Eingabebindungen erfolgt im Rahmen des deterministischen Engine-Lifecycle auf dem dedizierten Input-/Update-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Das Array von `InputToken` wird einmalig bei der Konstruktion erzeugt, um spätere Allokationen während der Auswertung auf dem Hot-Path des Frame-Updates zu vermeiden.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* An den Konstruktor muss mindestens ein `KeyCode` übergeben werden.
    
* Das Parameter-Array `keys` darf weder `null` noch leer sein.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**:
    
    * `Kind` gibt ausnahmslos `BindingKind.Button` zurück.
        
    * Nach erfolgreicher Konstruktion ist `Keys` niemals `null` und enthält mindestens ein Element.
        
* **Invarianten**:
    
    * Der generierte `InputChord` basiert ausschließlich auf `InputDeviceType.Keyboard`.
        
* **Welche Regeln**:
    
    * Wenn `keys` den Wert `null` hat, wird eine `ArgumentNullException` geworfen.
        
    * Wenn `keys` eine Länge von `0` hat, wird eine `ArgumentException` geworfen.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Wird während der Input-Evaluierungsphase des Frame-Cycles aufgerufen, wenn Aktionen oder Bindungen auf Tastatureingaben geprüft werden.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt den spezifischen `InputChord` für Tastaturtasten bereit und prüft via `IInputAnalyzer`, ob die definierte Tastenkombination im aktuellen Frame den angeforderten digitalen Zustand aufweist.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Tastatureingaben werden nicht für das entsprechende Binding ausgewertet, sodass darauf reagierende Action-Events oder Spiel-Logiken unbeeinflusst bleiben.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt die Initialisierung und den Auswertungsfluss von `KeyCodeBinding`:

```mermaid
graph LR
    subgraph Construction
        KC[KeyCode Array] -->|Convert to InputToken| Tokens[InputToken Array Keyboard]
        Tokens -->|Create| Chord[InputChord]
    end
    
    subgraph Evaluation Process
        Caller[Input Subsystem] -->|IsPressed / IsHeld| KCB[KeyCodeBinding]
        KCB -->|IsCombo... Chord| Analyzer[IInputAnalyzer]
        Analyzer -->|bool result| KCB
        KCB -->|bool result| Caller
    end
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class InputBinding
    class KeyCodeBinding
    
    class KeyCode {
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
    
    InputBinding <|-- KeyCodeBinding
    
    KeyCodeBinding --> KeyCode : nutzt
    KeyCodeBinding --> InputToken : erzeugt
    InputToken --> InputDeviceType : verwendet
    
    KeyCodeBinding *-- InputChord : erzeugt und hält
    
    KeyCodeBinding --> BindingKind : liefert
    KeyCodeBinding --> IInputAnalyzer : delegiert an
```

* **Interfaces**:
    
    * `IInputBinding`
        
    * `IInputAnalyzer`
        
* **Enums**:
    
    * `KeyCode`
        
    * `InputDeviceType`
        
    * `BindingKind`
        
    * `InputActionType`
        
* **Klassen**:
    
    * `KeyCodeBinding`
        
    * `InputBinding`
        
    * `InputChord`
        
    * `InputToken`
        

---

## 📄 Weitere relevante Dokumentation

* `InputBinding` Dokumentation
    
* `IInputAnalyzer` API-Dokumentation
    
* Engine Input Composition & Token Specification
    

---
