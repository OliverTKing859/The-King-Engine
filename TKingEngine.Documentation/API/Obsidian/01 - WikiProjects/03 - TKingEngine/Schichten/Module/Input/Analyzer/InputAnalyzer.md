---
Datum: 29.07.2026
Aktualisiert: 28.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
  - "[[KeyboardAnalyzer]]"
  - "[[MouseAnalyzer]]"
  - "[[GamepadAnalyzer]]"
Tags:
  - Documentation
  - Module
  - Input
  - Analyzer
---

# 🧠 InputAnalyzer & IInputAnalyzer

Die Klasse `InputAnalyzer` und das zugehörige Interface `IInputAnalyzer` bilden die zentrale Fassade und den Auswertungsvertrag für die High-Level-Eingabeanalyse innerhalb der TKingEngine. Sie orchestrieren die gerätespezifischen Analyzer für Tastatur, Maus und Gamepad, evaluieren Einzeleingaben (`InputToken`), Tastenkombinationen (`InputChord`) sowie analoge Achsen und Sticks.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.Analyzer.IInputAnalyzer`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Analyzer.InputAnalyzer`
        
* **Verwendete Abstraktionen**:
    
    * `IInputAnalyzer`
        
    * `IInputState`
        
    * `ILogger`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als einheitlicher High-Level-Zugriffspunkt (Facade) für die Input-Analyse. Sie entkoppelt die geräteübergreifende Abfragelogik (z. B. "Ist diese Taste/Kombination gedrückt?") von den gerätespezifischen Implementierungen (`KeyboardAnalyzer`, `MouseAnalyzer`, `GamepadAnalyzer`, `AxisAnalyzer`).

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `KeyboardAnalyzer` – *Instanz für die Tastatur-Zustands- und Zeit-Analyse.*
        
    * `MouseAnalyzer` – *Instanz für die Mausbutton-Zustands- und Zeit-Analyse.*
        
    * `GamepadAnalyzer` – *Instanz für die Gamepad-Button-Zustands- und Zeit-Analyse.*
        
    * `AxisAnalyzer` – *Instanz für die Verarbeitung von Gamepad-Achsen und Analog-Sticks.*
        
    * `IInputState` – *Gemeinsam genutzter Eingabezustand.*
        
    * `ILogger` – *Engine-Logger für Log-Ausgaben.*
        
* **Verträge / Schnittstellen**:
    
    * `IInputAnalyzer` – *Definiert den öffentlichen Vertrag für die Input-Analyse (Token-, Chord- und Achsen-Abfragen).*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentation**

##### `IInputAnalyzer`
Definiert Methoden zur Aktualisierung des Frame-Lifecycle (`Update`), zur Auswertung von Akkorden/Kombinationen (`IsChordTriggered`, `IsComboHeld`, `IsComboPressed`, `IsComboReleased`, `IsComboDoublePressed`, `IsComboLongPressed`), zur Auswertung einzelner Tokens (`IsDown`, `IsPressed`, `IsReleased`, `IsDoublePressed`, `IsLongPressed`) sowie zur Berechnung analoger Werte (`GetAxis`, `GetLeftStick`, `GetRightStick`).

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese Umgesetzt?**: Die Architektur verwendet das **Facade-Muster**. Der `InputAnalyzer` bietet eine einheitliche, gameplay-orientierte Schnittstelle, während die konkrete Logik nach Geräten getrennt in spezialisierten Unter-Analyzern verbleibt.
    
* **Hätte es alternativen gegeben?**: Eine monolithische Klasse, die alle Geräte selbst auswertet. Dies hätte jedoch die Wartbarkeit verschlechtert und das Single Responsibility Principle verletzt.
    

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception Fehlern?**: Im Konstruktor wird über `ArgumentNullException.ThrowIfNull(state)` und `ArgumentNullException.ThrowIfNull(logger)` geprüft, ob die übergebenen Parameter `null` sind. Ist dies der Fall, wird eine `ArgumentNullException` geworfen.
    
* **Werden Fehler behandelt oder weitergegeben?**: Bei ungültigen Gerätetypen (`InputDeviceType`) in den Switch-Ausdrücken wird ein Fallback-Wert (`false`) zurückgegeben. Exceptions bei der Konstruktion werden an den Aufrufer weitergereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputAnalyzer` nimmt Anfragen für Tokens oder Chords entgegen. Anhand des im `InputToken` hinterlegten `InputDeviceType` routet er die Anfrage an den passenden spezialisierten Sub-Analyzer (`keyboard`, `mouse`, `gamepad`). Bei Akkorden (`InputChord`) prüft er zuerst, ob alle Modifier-Tokens gehalten werden (`IsDown`), und wertet anschließend den `PrimaryToken` gemäß des `InputActionType` aus. Achsen- und Stick-Abfragen werden direkt an den `AxisAnalyzer` weitergeleitet.

### ❓ Welche Prozesse führt sie aus?

* **Was ist seine Aufgabe?**: 
    
    1. **Konstruktion**: Validierung von `state` und `logger`, Instanziierung der Sub-Analyzer (`KeyboardAnalyzer`, `MouseAnalyzer`, `GamepadAnalyzer`, `AxisAnalyzer`) und Ausführung einer Debug-Logmeldung.
        
    2. **Update**: Synchronisation des temporalen Zustands der Sub-Analyzer (`keyboard`, `mouse`, `gamepad`) pro Frame via `Update(delta, time)`.
        
    3. **Token Routing**: Weiterleitung von Token-Zustandsabfragen basierend auf `token.Device`.
        
    4. **Chord Evaluation**: Validierung von Modifiern und Primary-Token bezüglich Trigger-Typen (`Pressed`, `Held`, `Released`, `LongPress`, `DoublePress`).
        
    5. **Axis Delegation**: Weitergabe von Achsen- und Stick-Berechnungen an den `AxisAnalyzer`.
        
* **Was darf sie nicht tätigen?**: Sie besitzt den Eingabezustand (`IInputState`) nicht selbst und führt für Achsen keine zeitbasierten Updates aus. Sie führt keine gerätespezifischen Eigenberechnungen durch, wenn diese in die Sub-Analyzer gehören.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie erfüllt Koordinations- und Routing-Aufgaben für die gesamte Input-Analyse-Pipeline der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Koordinierung der spezialisierten Analyzer.
        
    * Weiterleiten des zeitbasierten Updates an Tastatur-, Maus- und Gamepad-Analyzer.
        
    * Routing von Token-Abfragen nach Eingabegerätetyp (`InputDeviceType`).
        
    * Auswertung von Tastenkombinationen (`InputChord`) und Modifier-Zuständen.
        
    * Bereitstellung von verarbeiteten Gamepad-Achsen- und Analog-Stick-Werten.
        
* **Nicht Verantwortlich für**:
    
    * Speicherung und Verwaltung des direkten Hardware- oder Frame-Zustands (liegt bei `IInputState`).
        
    * Direkte gerätespezifische Detailauswertung (liegt bei `KeyboardAnalyzer`, `MouseAnalyzer`, `GamepadAnalyzer`, `AxisAnalyzer`).
        
* **Andere Klassen sind verantwortlich für**:
    
    * `IInputState`: Speichert aktuelle und vorherige Tastenzustände sowie Achsenwerte.
        
    * `AxisAnalyzer`: Konkrete Berechnung von Deadzones und Response-Kurven für Achsen und Sticks.
        

### ❓ Welche IO-Daten (Input & Output) Daten fließen durch?

* **Input**:
    
    * `IInputState state`, `ILogger logger` (Konstruktor).
        
    * `double delta`, `double time` (Methodenaufruf `Update`).
        
    * `InputToken`, `InputChord`, `GamepadAxis`, Deadzone- und Curve-Parameter (`double`).
        
* **Output**:
    
    * Boolsche Zustände (`bool`) für Token- und Chord-Abfragen.
        
    * Verarbeitete Skalarwerte (`double`) für Achsen.
        
    * 2D-Vektoren (`Vec2F<double>`) für Analog-Sticks.
        
* **Datenfluss**: Anfragen gelangen über die Methoden von `IInputAnalyzer` in den `InputAnalyzer`, welcher die Parameter an die Unter-Analyzer weitergibt. Diese lesen die Daten aus dem injizierten `IInputState` aus und geben das Ergebnis über den `InputAnalyzer` an den Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Der `InputAnalyzer` nutzt keine internen Synchronisationsmechanismen (wie Locks). Die Eingabeverarbeitung und -analyse erfolgt innerhalb des Engine-Lifecycles deterministisch auf dem dafür vorgesehenen Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Minimierung von Allokationen während der Laufzeit. Die Sub-Analyzer werden einmalig bei der Konstruktion instanziiert. Token- und Chord-Prüfungen greifen direkt auf Arrays und Switch-Ausdrücke zu. `AxisAnalyzer` benötigt kein explizites Update, da Werte direkt bei Abfrage berechnet werden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Beim Erzeugen müssen gültige (nicht-null) Instanzen von `IInputState` und `ILogger` übergeben werden.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: `keyboard`, `mouse`, `gamepad` und `axis` sind nach der Konstruktion niemals `null`.
    
* **Invarianten**: `Update(delta, time)` hält die zeitbasierten Zustände von Tastatur, Maus und Gamepad synchron zum aktuellen Frame.
    
* **Welche Regeln**: 
    
    * Ein `InputChord` ohne Tokens (`chord.Count == 0`) wird immer als `false` ausgewertet.
        
    * Bei Akkorden müssen alle Modifier-Tokens gedrückt sein (`IsDown`), damit der Haupt-Token ausgewertet wird.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Cycle umfasst:
    
    1. Synchronisation über `Update(delta, time)` zu Beginn oder während des Frames.
        
    2. Abfrage von Token-, Chord- und Achsenzuständen durch Engine-/Gameplay-Systeme während des Frames.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie reicht das `Update`-Signal an die zeitabhängigen Sub-Analyzer weiter und beantwortet eingehende Abfragen auf Basis des aktuellen Frames.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Werden die `Update`-Aufrufe ausgelassen, veralten zeitbasierte Auswertungen (z. B. Long-Press- oder Double-Press-Erkennungen) in den gerätespezifischen Analyzern.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Datenfluss innerhalb des `InputAnalyzer`:

```mermaid
graph LR
    Engine[Engine Frame Lifecycle] -->|Update delta, time| IA[InputAnalyzer]
    IA -->|Update| KB[KeyboardAnalyzer]
    IA -->|Update| MS[MouseAnalyzer]
    IA -->|Update| GP[GamepadAnalyzer]
    
    Query[Input Query Token / Chord / Axis] --> IA
    IA -->|Read State| State[IInputState]
    IA -->|Delegate Axis / Stick| AX[AxisAnalyzer]
    AX -->|Read State| State
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class InputAnalyzer
    
    class IInputState {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    class KeyboardAnalyzer
    class MouseAnalyzer
    class GamepadAnalyzer
    class AxisAnalyzer
    
    IInputAnalyzer <|.. InputAnalyzer
    
    InputAnalyzer --> IInputState : nutzt
    InputAnalyzer --> ILogger : nutzt
    
    InputAnalyzer --> KeyboardAnalyzer : erzeugt & nutzt
    InputAnalyzer --> MouseAnalyzer : erzeugt & nutzt
    InputAnalyzer --> GamepadAnalyzer : erzeugt & nutzt
    InputAnalyzer --> AxisAnalyzer : erzeugt & nutzt
```

* **Interfaces**:
    
    * `IInputAnalyzer`
        
    * `IInputState`
        
    * `ILogger`
        
* **Enums**:
    
    * `InputDeviceType`
        
    * `InputActionType`
        
    * `GamepadAxis`
        
    * `LogCategory`
        
* **Klassen**:
    
    * `InputAnalyzer`
        
    * `KeyboardAnalyzer`
        
    * `MouseAnalyzer`
        
    * `GamepadAnalyzer`
        
    * `AxisAnalyzer`
        
    * `InputToken`
        
    * `InputChord`
        
    * `Vec2F<T>`
        
    * `InputConstants`
        
* **Systeme**:
    
    * `TKingEngine.Modules.Input.Analyzer`
        
    * `TKingEngine.Modules.Input.State`
        
    * `TKingEngine.API.Infrastructure.Logger`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputState` Dokumentation
    
* Engine Input Subsystem Architecture
    

---
