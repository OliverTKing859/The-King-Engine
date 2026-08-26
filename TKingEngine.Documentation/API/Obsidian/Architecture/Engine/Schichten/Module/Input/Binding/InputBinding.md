---
Datum: 30.07.2026
Aktualisiert: 12.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# ⚙️ Input-Bindings System (`InputBinding`, `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding`)

Das Binding-System stellt die hardwareunabhängige Abstraktionsschicht für Eingaben innerhalb des Input-Moduls der TKingEngine dar. Es beschreibt, **welche Eingabekombination** eine logische Aktion repräsentiert und delegiert deren Auswertung an den `InputAnalyzer`.

Die zentrale Abstraktion bildet `InputBinding`. Jedes Binding besitzt einen `InputChord`, welcher sämtliche zugehörigen `InputToken` zusammenfasst. Dadurch können mehrere Eingaben als zusammengehörige Kombination behandelt werden, beispielsweise:

* `CTRL + SHIFT + A`
    
* `CTRL + Gamepad.A`
    
* `Mouse.Left + Keyboard.Shift`
    
* `Gamepad.LeftShoulder + Gamepad.A`
    

Der `InputChord` definiert dabei sowohl die enthaltenen Tokens als auch den `InputActionType` des Bindings. Über `TriggerType` kann der konfigurierte Trigger-Typ direkt vom Binding abgefragt werden.

Die eigentliche Zustands- und Zeitlogik verbleibt vollständig im `InputAnalyzer`. Das Binding selbst besitzt keine eigene Frame-Historie und speichert keine Hardwarezustände.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: Nicht vorhanden. Verweise auf Enums, Tokens und Chords befinden sich in  `TKingEngine.Composition.*`.
        
    * **Implementierung**:
        
        * `TKingEngine.Modules.Input.Bindings`
            
        * `TKingEngine.Modules.Input.Bindings.Keyboard`
            
        * `TKingEngine.Modules.Input.Bindings.Mouse`
            
        * `TKingEngine.Modules.Input.Bindings.Gamepad`
            

### ❓ Warum existiert diese Klasse?

Das Binding-System existiert, um physische Eingabegeräte von der eigentlichen Gameplay-Logik zu entkoppeln.

Ein Binding beschreibt eine konkrete Eingabekonfiguration. Die darin enthaltenen Eingaben werden als `InputToken` innerhalb eines `InputChord` repräsentiert. Der `InputAnalyzer` wertet diesen Chord anschließend anhand des aktuellen Hardware- und Zeitkontexts aus.

Dadurch können Eingabekombinationen unabhängig von ihrer späteren Verwendung als Gameplay-Aktion beschrieben und ausgewertet werden.

Das System bildet die Grundlage für:

* Hardwareunabhängige Eingabeauswertung
    
* Eingabekombinationen und Chords
    
* Trigger-Auswertung
    
* digitale Zustandsabfragen
    
* zeitbasierte Eingabeauswertungen
    
* analoge Eingaben
    
* Laufzeit-Remapping
    
* Serialisierung und Persistenz von Bindings
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen / Basisklassen**:
    
    * `InputBinding` – *Abstrakte Basisklasse aller Eingabe-Bindings.*
        
    * `KeyCodeBinding` ==> `InputBinding` – *Konkretes Binding für Keyboard-Keys.*
        
    * `MouseButtonBinding` ==> `InputBinding` – *Konkretes Binding für Maus-Buttons.*
        
    * `GamepadButtonBinding` ==> `InputBinding` – *Konkretes Binding für Gamepad-Buttons.*
        
    * `GamepadAxisBinding` ==> `InputBinding` – *Konkretes Binding für Gamepad-Achsen.*
        
* **Abhängigkeiten / Assoziationen**:
    
    * `InputChord` – _Enthält die zugehörigen Input-Tokens und den Trigger-Typ des Bindings._
        
    * `InputToken` – *Repräsentiert ein einzelnes Hardware-Input innerhalb eines Chords.*
        
    * `InputAnalyzer` – *Führt die eigentliche Zustands-, Trigger- und Zeit-Auswertung durch.*
        
    * `BindingKind` – *Klassifiziert das Binding funktional als Button oder Axis.*
        
    * `InputActionType` – *Definiert die Trigger-Auswertungsart des Chords.*
        
    * `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` – *Hardwarebezogene Typen zur Konfiguration der jeweiligen Bindings.*
        
* **Klasseneigenschaften**:
    
    * `InputBinding`: `abstract`
        
    * `KeyCodeBinding`: `sealed`
        
    * `MouseButtonBinding`: `sealed`
        
    * `GamepadButtonBinding`: `sealed`
        
    * `GamepadAxisBinding`: `sealed`
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur verwendet eine abstrakte Basisklasse mit spezialisierten, als `sealed` deklarierten Implementierungen. Die konkrete Hardwarebeschreibung wird beim Erstellen eines Bindings in `InputToken` und anschließend in einem `InputChord` abgebildet.

Der zentrale Vorteil besteht darin, dass die Bindings selbst keine gerätespezifische Zustandslogik implementieren müssen. Sie stellen lediglich die Konfiguration bereit und delegieren die Auswertung an den `InputAnalyzer`.

* **Gründe für das Design:**
    
    * **Zentrale Chord-Repräsentation:** Mehrere Hardware-Inputs werden einheitlich als `InputToken[]` innerhalb eines `InputChord` repräsentiert.
        
    * **Hardware-Abstraktion:** Das Binding muss die eigentliche Hardwarezustandslogik nicht kennen.
        
    * **Zentrale Zustandsanalyse:** Zustands- und Zeitinformationen verbleiben im `InputAnalyzer` und dessen Device-Analyzern.
        
    * **Trigger-Zentralisierung:** Der `InputActionType` wird am `InputChord` hinterlegt und über `InputBinding.TriggerType` bereitgestellt.
        
    * **Direkte Chord-Auswertung:** `IsTriggered()` kann den vollständigen `InputChord` direkt an den Analyzer übergeben.
        
    * **Klassifizierung:** `BindingKind` ermöglicht eine funktionale Unterscheidung zwischen Button- und Axis-Bindings.
        
    * **Flache Vererbung:** Die konkreten Bindings sind `sealed`, wodurch die Vererbungshierarchie bewusst begrenzt wird.
        
    * **Keine lokale Zustandsverwaltung:** Bindings speichern weder Frame-Historien noch zeitliche Eingabezustände.
        

### ❓ Fehlerverhalten?

Die Auswertungsmethoden setzen eine gültige `InputAnalyzer`-Instanz voraus.

Wird `null` übergeben, führt der Zugriff auf den Analyzer zu einer `NullReferenceException`. Das Binding-System führt keine separate Fehlerbehandlung für einen ungültigen Analyzer durch.

Bei der Konstruktion eines `KeyCodeBinding` werden `null`-Arrays über `Array.Empty<KeyCode>()` abgefangen.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* **`InputBinding`**:
    
    * Besitzt einen `InputChord`.
        
    * Stellt dessen `TriggerType` bereit.
        
    * Definiert den abstrakten Vertrag für digitale Zustände.
        
    * Definiert `IsTriggered()` für die Trigger-Auswertung des vollständigen Chords.
        
    * Stellt mit `GetAxis()` einen analogen Vertrag bereit.
        
    * Definiert `Serialize()` zur Persistierung der Binding-Konfiguration.
        
* **`KeyCodeBinding`**:
    
    * Speichert die enthaltenen `KeyCode`-Werte im `Keys`-Array.
        
    * Wandelt jeden Key in einen `InputToken` um.
        
    * Alle Tokens werden anschließend in einem `InputChord` zusammengefasst.
        
    * Digitale Zustandsabfragen werden an die entsprechenden `IsCombo...`-Methoden des `InputAnalyzer` delegiert.
        
    * Die Serialisierung verbindet die enthaltenen Keys mit `+`.
        

Der entscheidende Unterschied zur vorherigen Architektur besteht darin, dass Bindings nicht mehr selbst zwischen einem primären Input und einem separaten `Modifiers`-Array unterscheiden. **Die gesamte Eingabekombination wird durch den `InputChord` repräsentiert.**

Der `InputActionType` befindet sich ebenfalls am `InputChord` und bestimmt die konfigurierte Trigger-Auswertung.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**:
    
    * Hardwarewerte werden in `InputToken` umgewandelt.
        
    * Die Tokens werden zu einem `InputChord` zusammengefasst.
        
    * Der konfigurierte `InputActionType` wird am Chord hinterlegt.
        
2. **Digitale Auswertung**:
    
    * Das Binding übergibt seinen `InputChord` an den `InputAnalyzer`.
        
    * Je nach Abfrage wird `IsComboHeld`, `IsComboPressed`, `IsComboReleased`, `IsComboLongPressed` oder `IsComboDoublePressed` verwendet.
        
3. **Trigger-Auswertung**:
    
    * `IsTriggered()` übergibt den vollständigen Chord an `analyzer.IsChordTriggered(Chord)`.
        
    * Der konfigurierte `TriggerType` wird dabei über den Chord berücksichtigt.
        
4. **Analoge Auswertung**:
    
    * `GetAxis()` stellt einen virtuellen Standardwert von `0.0` bereit.
        
    * Spezialisierte Axis-Bindings können diese Methode überschreiben und einen tatsächlichen Achsenwert liefern.
        
5. **Serialisierung**:
    
    * Das konkrete Binding erzeugt eine String-Repräsentation seiner Konfiguration.
        
    * Bei `KeyCodeBinding` werden die Keys mit `+` verbunden.
        
* **Was darf sie nicht tätigen?**
    
    * Bindings dürfen keine eigenen Hardwarezustände, Frame-Historien oder zeitlichen Eingabezustände verwalten.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    * Das Binding beschreibt die Eingabekonfiguration und delegiert deren Auswertung an den `InputAnalyzer`. Der Analyzer besitzt die Verantwortung für die tatsächliche Zustands- und Zeitlogik.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Repräsentation einer hardwareunabhängigen Eingabekonfiguration.
        
    * Aufbau des zugehörigen `InputChord`.
        
    * Bereitstellung des konfigurierten `TriggerType`.
        
    * Definition des Evaluierungsvertrags.
        
    * Delegation der Zustands- und Trigger-Auswertung an den `InputAnalyzer`.
        
    * Bereitstellung einer Serialisierungsrepräsentation.
        
    * Klassifizierung des Bindings über `BindingKind`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erfassung roher Hardwarezustände.
        
    * Aktualisierung von Keyboard-, Mouse- oder Gamepad-Zuständen.
        
    * Speicherung von Frame-Historien.
        
    * Speicherung zeitlicher Eingabehistorien.
        
    * Eigenständige Berechnung von Long-Press- oder Double-Press-Zuständen.
        
    * Verwaltung des globalen Input-Lifecycles.
        
    * Interpretation einer Binding-Konfiguration als konkrete Gameplay-Aktion.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input bei der Instanziierung**:
    
    * `InputActionType`
        
    * `KeyCode[]`, `MouseButton[]`, `GamepadButton[]` oder entsprechende Hardwaretypen.
        
    * Bei Axis-Bindings zusätzlich die konfigurierte Achse bzw. deren Parameter.
        
* **Input bei der Auswertung**:
    
    * `InputAnalyzer analyzer`
        
* **Interne Repräsentation**:
    
    * `InputToken[]`
        
    * `InputChord`
        
* **Output**:
    
    * `bool` bei `IsHeld`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed` und `IsTriggered`.
        
    * `double` bei `GetAxis`.
        
    * `string` bei `Serialize`.
        
* **Datenfluss**: Der `InputAnalyzer` stellt den aktuellen Zustands- und Zeitkontext bereit. Das Binding kombiniert den primären Trigger mit den gehaltenen Modifiern und gibt das Ergebnis als primitives Datenformat zurück.
    

```text
Hardware-Konfiguration
        │
        ▼
   InputToken[]
        │
        ▼
   InputChord
        │
        ▼
 InputBinding
        │
        ▼
 InputAnalyzer
        │
        ▼
Zustands-/Trigger-Auswertung
```


---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht explizit thread-sicher**.
    
* Bindings besitzen selbst keine Frame- oder Zeit-Historie.
    
* Zustands- und Zeitinformationen werden vom `InputAnalyzer` bereitgestellt.
    
* Eine gleichzeitige Veränderung der Binding-Konfiguration während einer Auswertung ist nicht vorgesehen.
    

### ❓ Hat es besondere Performance Regeln?

* `InputToken` werden bei der Konstruktion des Bindings erzeugt und im `InputChord` hinterlegt.
    
* Die Auswertung wird an den zentralen `InputAnalyzer` delegiert.
    
* Das Binding erzeugt für die eigentliche Zustandsabfrage keine eigene Eingabehistorie.
    
* Die konkrete Binding-Implementierung kann durch `sealed` zusätzliche Optimierungsmöglichkeiten für den JIT bieten.
    
* `BindingKind` erlaubt der übergeordneten Pipeline eine funktionale Klassifizierung von Button- und Axis-Bindings.
    
* Die Serialisierung erfolgt abhängig vom konkreten Binding anhand seiner gespeicherten Konfiguration.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Für jede Auswertung muss eine gültige `InputAnalyzer`-Instanz vorhanden sein.
    
* Der `InputAnalyzer` muss zuvor mit den aktuellen Device-Zuständen aktualisiert worden sein.
    
* Die im `InputChord` enthaltenen Tokens müssen gültige Hardware-Inputs repräsentieren.
    
* Bei zeitbasierten Abfragen müssen die entsprechenden zeitlichen Informationen vom Analyzer verfügbar sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante:** Ein Digital-Binding (`KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`) besitzt `BindingKind.Button`.
    
* **Invariante:** Ein Axis-Binding (`GamepadAxisBinding`) besitzt `BindingKind.Axis`.
    
* **Garantie:** `InputBinding.Chord` enthält die für das Binding definierten Eingabetokens.
    
* **Garantie:** `TriggerType` entspricht immer `Chord.TriggerType`.
    
* **Garantie:** Die digitale Auswertung eines Bindings wird auf Grundlage seines vollständigen `InputChord` durchgeführt.
    
* **Garantie:** Zeitbasierte Auswertungen werden durch den `InputAnalyzer` bestimmt und nicht im Binding selbst gespeichert.
    
* **Garantie:** Ein `null`-Array von `KeyCodeBinding` wird auf `Array.Empty<KeyCode>()` abgebildet.
    
* **Abhängigkeit:** Eine korrekte Auswertung setzt einen gültigen und aktuellen `InputAnalyzer` voraus.
    

---

## 🩷 Cycle (Nicht relevant)

Nicht relevant.

Die Bindings besitzen keinen eigenen Orchestrator- oder Lifecycle-Cycle.

Sie werden innerhalb des Input-Systems abgefragt, während der `InputAnalyzer` die aktuellen Hardware-, Zustands- und Zeitinformationen bereitstellt.

---

## 🐍 Pipeline (Nicht relevant)

Nicht relevant.

Die Bindings besitzen keine eigenständige Verarbeitungspipeline.

Der relevante Datenfluss erfolgt über:

```text
InputBinding
      │
      ▼
InputChord
      │
      ▼
InputAnalyzer
      │
      ├── KeyboardAnalyzer
      ├── MouseAnalyzer
      └── GamepadAnalyzer
```

Die konkrete Binding-Klasse definiert dabei hauptsächlich die Struktur und Weiterleitung der Eingabekonfiguration.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    InputBinding ==> KeyCodeBinding
    InputBinding ==> MouseButtonBinding
    InputBinding ==> GamepadButtonBinding
    InputBinding ==> GamepadAxisBinding

    InputBinding --> InputChord
    InputChord --> InputToken
    InputChord --> InputActionType

    KeyCodeBinding --> InputToken
    MouseButtonBinding --> InputToken
    GamepadButtonBinding --> InputToken

    InputBinding --> InputAnalyzer

    InputAnalyzer --> KeyboardAnalyzer
    InputAnalyzer --> MouseAnalyzer
    InputAnalyzer --> GamepadAnalyzer

    KeyboardAnalyzer --> InputState
    MouseAnalyzer --> InputState
    GamepadAnalyzer --> InputState

    InputBinding --> BindingKind
```

* **Klassen**:
    
    * `InputBinding`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `GamepadAxisBinding`
        
    * `InputAnalyzer`
        
    * `KeyboardAnalyzer`
        
    * `MouseAnalyzer`
        
    * `GamepadAnalyzer`
        
    * `InputState`
        
    * `InputToken`
        
* **Enums**:
    
    * `BindingKind`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `InputDeviceType`
        

---
