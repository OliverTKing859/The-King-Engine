---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputChord]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - Action
---

# 🧠 InputAction & IInputAction

Die Klasse `InputAction` und die zugehörige Schnittstelle `IInputAction` bilden das zentrale Modell für logische Eingabe-Aktionen innerhalb des Input-Systems der Engine. Sie abstrahieren von konkreten Hardware-Geräten (Tastatur, Maus, Gamepad-Buttons und Gamepad-Achsen), verwalten die zugewiesenen Bindings und bewerten deren Laufzeitzustand über Frame-Zyklen hinweg.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.Action`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Action`
        
* **Verwendete Abstraktionen**:
    
    * `IInputAction` (Interface für Eingabe-Aktionen)
        
    * `IInputAnalyzer` (Schnittstelle zur Auswertung von Eingabezuständen)
        
    * `IInputBinding` / `IAxisBinding` (Abstraktionen für digitale und analoge Eingabe-Mappings)
        

### ❓ Warum existiert diese Klasse?

Die Klasse `InputAction` existiert, um physische Eingabesignale von Tastatur, Maus und Gamepad in semantische, logische Spielaktionen (wie z. B. "Springen", "Feuern" oder "Bewegen") zu überführen. Sie kapselt den aktuellen Auswertungszustand (`IsHeld`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`) sowie analoge Achsenwerte und trennt die Anwendungslogik von konkreten Hardware-Tasten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Erzeugt und verwaltet interne Instanzen von `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding` und `AxisBinding`.
        
    * Verwendet `IInputAnalyzer` zur Abfrage der aktuellen Hardware-Zustände.
        
* **Verträge / Schnittstellen**:
    
    * `IInputAction` – *Hauptvertrag zur Bereitstellung logischer Eingabeverhalten, Binding-Registrierung, Frame-Auswertung und State-Consumption.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputAction`
Definiert Eigenschaften für Metadaten und Zustände (`Name`, `Type`, `Consumed`, `IsHeld`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`) sowie Methoden zur Registrierung von Bindings (`AddKey`, `AddMouse`, `AddGamepad`, `AddAxis`), zur Verbrauchskennzeichnung (`Consume`), zum Zurücksetzen (`Reset`) und zur Frame-Auswertung (`Evaluate`).

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Command- und Abstraktions-Muster**: Eine Aktion bündelt mehrere Eingabequellen und transformiert rohe Geräte-Daten in einen logischen Zustand.

* **Gründe für das Design:**
    
    * **Entkopplung:** Spiellogik greift ausschließlich auf logische Aktionen zu, ohne die darunterliegenden Hardware-Mappings zu kennen.
        
    * **Flexible Auswertung:** Unterteilung der Auswertung nach `InputActionType` erlaubt sowohl digitale Tastenübergänge als auch akkumulierte, begrenzte Analogwert-Verarbeitungen (`-1` bis `1`).
        
    * **Multi-Binding-Aggregation:** Mehrere Bindings (z. B. Tastatur-Taste und Gamepad-Button) können derselben Aktion zugewiesen werden.
        

#### **Hätte es Alternativen gegeben?**

* Direct Polling von Hardware-Tasten in der Spiellogik: Hätte zu starker Kopplung geführt und Rebinding sowie Multi-Geräte-Unterstützung erschwert.
    

### ❓ Fehlerverhalten?

* **Parameter-Prüfungen im Konstruktor:**
    
    * Wenn `actionName` `null`, leer oder ein Whitespace-String ist, wirft der Konstruktor eine `ArgumentException` (`ArgumentException.ThrowIfNullOrWhiteSpace(actionName)`).
        
* **Parameter-Prüfungen in Methoden:**
    
    * Wenn bei `AddKey`, `AddMouse` oder `AddGamepad` das Array `keys` bzw. `buttons` `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(...)`).
        
    * Wenn in `Evaluate` die Instanz `analyzer` `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(analyzer)`).
        
* **Fehlerbehandlung:** In der Klasse existieren keine `try-catch`-Blöcke; invalidierte Parameter werden direkt durch Aufruf-Exceptions an den Aufrufer zurückgemeldet.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Nach der Instanziierung werden über `AddKey`, `AddMouse`, `AddGamepad` oder `AddAxis` konkrete Binding-Objekte in den internen Listen `buttonBindings` bzw. `axisBindings` abgelegt. Bei jedem Aufruf von `Evaluate(analyzer)` setzt die Aktion das `Consumed`-Flag zurück und wertet digitale und analoge Bindings gemeinsam aus: Die Aktion ist aktiv, wenn ein digitales Binding gemäß `Type` triggert oder die akkumulierte analoge Magnitude den Schwellenwert überschreitet. Die analoge Magnitude bleibt in `Value` erhalten.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert den Aktionsnamen und speichert Namen sowie Aktionstyp.
    
2. **Binding-Registrierung:** Erzeugt passende Binding-Klassen (`KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `AxisBinding`) und speichert sie in internen Listen.
    
3. **Button-Auswertung (`EvaluateButtons`):** Iteriert über alle registrierten Button-Bindings. Sobald ein Binding gemäß dem Aktions-`Type` getriggert wird, wird der Aktivitätszustand gesetzt, Zusatz-Zustände (`IsDoublePressed`, `IsLongPressed`) ausgewertet und der Schleifendurchlauf beendet. Für Aktionen vom Typ `Axis` werden digitale Bindings über ihren Held-Zustand ausgewertet, da ein `Axis`-Trigger keine Chord-Transition erzeugt.
    
4. **Achsen-Auswertung:** Akkumuliert in jedem `Evaluate`-Durchlauf die Werte aller registrierten Achsen-Bindings, begrenzt die Summe auf den Bereich `[-1.0, 1.0]` via `Math.Clamp`, sichert sie in `Value` (`lastAxisValue`) und prüft den Schwellenwert (`AxisChangeEpsilon = 0.001`) für Aktivität. Der finale Zustand ist `buttonActive || axisActive`; `wasActive` und `isActive` werden entsprechend aktualisiert.
    
5. **Consumption & Reset:** `Consume()` markiert die Aktion im aktuellen Frame als verbraucht. `Reset()` setzt sämtliche Laufzeit-Zustände zurück und leert die Binding-Listen.
    
* **Was darf sie nicht tätigen?**: Sie darf Hardware-Eingaben nicht direkt abfragen, sondern muss ausschließlich die Schnittstelle `IInputAnalyzer` nutzen. Sie darf Bindings nicht eigenständig verarbeiten, ohne den zugewiesenen `InputActionType` zu berücksichtigen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie kapselt den Zustand und die Auswertung für das übergeordnete Input-Subsystem und stellt diesen logischen Zustand für nachgelagerte Spielsysteme bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung und Verwaltung zugewiesener Bindings (`buttonBindings`, `axisBindings`).
        
    * Berechnung der Zustandstransitionen (`IsHeld`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`).
        
    * Akkumulation und Clamping von analogen Achsenwerten auf den Bereich `[-1, 1]`.
        
    * Verwaltung des `Consumed`-Status innerhalb des aktuellen Auswertungs-Frames.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Analyse des rohen Hardware-Zustands (obliegt `IInputAnalyzer`).
        
    * Die Erzeugung oder Verwaltung des globalen Frame-Lifecycles.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Konfigurationsdaten via Konstruktor: `actionName` (`string`), `actionType` (`InputActionType`).
        
    * Mappings via Binding-Methoden: `KeyCode[]`, `MouseButton[]`, `GamepadButton[]`, `GamepadAxis`.
        
    * Zustandsabfrage via `Evaluate`: `IInputAnalyzer analyzer`.
        
* **Output**:
    
    * Logische Auswertungszustände über Properties (`IsHeld`, `JustPressed`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`, `Consumed`).
        
* **Datenfluss**: Der `IInputAnalyzer` wird in `Evaluate` übergeben. `InputAction` reicht diesen an die internen Bindings weiter. Die Ergebnisse werden in den internen Feldern (`wasActive`, `isActive`, `lastAxisValue`) konsolidiert und über die öffentlichen Eigenschaften der Schnittstelle `IInputAction` bereitgestellt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**. Im Quellcode sind keine Synchronisationsmechanismen (z. B. Mutexe oder Locks) enthalten.
    
* **Warum ist dieses Verhalten so?**: Eingabeauswertung und Binding-Akkumulation finden im Engine-Lifecycle deterministisch auf dem Haupt-/Update-Thread statt.
    

### ❓ Hat es besondere Performance Regeln?

* Kapselung interner Listen mit vordefinierter Initialkapazität (`buttonBindings = new(4)`, `axisBindings = new(2)`), um Allokationen während der Binding-Registrierung zu minimieren.
    
* Early-Exit in `EvaluateButton`, sobald das erste aktive Binding ausgewertet wurde.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein gültiger `actionName` (nicht `null` oder Whitespace) muss beim Erzeugen der Klasse an den Konstruktor übergeben werden.
    
* Für die Funktionsfähigkeit der Methode `Evaluate` muss eine gültige Instanz von `IInputAnalyzer` übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `Name` ist nach erfolgreicher Konstruktion niemals `null` oder leer. Die internen Binding-Listen sind niemals `null`.
    
* **Invarianten**:
    
    * Achsenwerte werden stets strikt auf den Bereich `[-1.0, 1.0]` begrenzt.
        
    * `JustPressed` kann nur `true` sein, wenn `isActive` `true` und `wasActive` `false` ist.
        
    * `JustReleased` kann nur `true` sein, wenn `isActive` `false` und `wasActive` `true` ist.
        
* **Regeln**: `Consumed` wird zu Beginn jedes `Evaluate`-Aufrufs automatisch auf `false` zurückgesetzt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Auswertungs-Cycle umfasst:
    
    1. Registrierung der Bindings (`AddKey`, `AddMouse`, `AddGamepad`, `AddAxis`).
        
    2. Sequentielle Auswertung pro Frame via `Evaluate(analyzer)`.
        
    3. Abfrage der Zustände (`IsHeld`, `JustPressed`, etc.) oder Verbrauchs-Markierung via `Consume()`.
        
    4. Optionales Zurücksetzen über `Reset()`.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie wertet im Frame-Schritt `Evaluate` alle registrierten Bindings gegen den übergebenen `IInputAnalyzer` aus, bestimmt die Statusänderungen im Vergleich zum vorherigen Frame und hält diese Zustände für die Abfrage bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Evaluate` nicht pro Frame aufgerufen wird, finden keine Zustandsübergänge statt. `JustPressed` und `JustReleased` liefern veraltete oder falsche Werte, und analoge Achsenänderungen werden nicht aktualisiert.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm visualisiert den Fluss von der Registrierung und Auswertung bis zur Bereitstellung der Auswertungsergebnisse:

```mermaid
graph LR
    Input[Input Bindings & Hardware State] -->|IInputAnalyzer| Action[InputAction.Evaluate]
    
    subgraph Evaluation Process
        Action --> AxisEval[Axis accumulation + Value]
        Action --> ButtonEval[Button trigger check]
    end
    
    AxisEval -->|Math.Clamp| State[Runtime State]
    ButtonEval -->|Trigger Check| State
    State -->|buttonActive OR axisActive| Active[isActive]
    
    State --> Properties[IsHeld / JustPressed / JustReleased / Consumed]
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputAction {
        <<interface>>
    }
    
    class InputAction
    
    class IInputAnalyzer {
        <<interface>>
    }
    
    class IInputBinding {
        <<interface>>
    }
    
    class IAxisBinding {
        <<interface>>
    }
    
    class KeyCodeBinding
    class MouseButtonBinding
    class GamepadButtonBinding
    class AxisBinding
    
    IInputAction <|.. InputAction
    
    InputAction --> IInputAnalyzer : verwendet zur Auswertung
    
    InputAction *-- KeyCodeBinding : erzeugt & speichert
    InputAction *-- MouseButtonBinding : erzeugt & speichert
    InputAction *-- GamepadButtonBinding : erzeugt & speichert
    InputAction *-- AxisBinding : erzeugt & speichert
    
    IInputBinding <|.. KeyCodeBinding
    IInputBinding <|.. MouseButtonBinding
    IInputBinding <|.. GamepadButtonBinding
    IAxisBinding <|.. AxisBinding
```

* **Interfaces**:
    
    * `IInputAction`
        
    * `IInputAnalyzer`
        
    * `IInputBinding`
        
    * `IAxisBinding`
        
* **Enums**:
    
    * `InputActionType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Klassen**:
    
    * `InputAction`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `AxisBinding`
        
* **Systeme**:
    
    * `TKingEngine.Modules.Input.Analyzer`
        
    * `TKingEngine.Modules.Input.Bindings`
        

## 📄 Weitere relevante Dokumentation

* `IInputAction` API-Dokumentation
    
* `IInputAnalyzer` System-Spezifikation
    
* Engine Input Action Mapping Pipeline
    

---
