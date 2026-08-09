---
Datum: 29.07.2026
Aktualisiert: 09.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputBinding]]"
  - "[[InputContext]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---


# 🧠 InputAnalyzer

Die Klasse `InputAnalyzer` bildet das zentrale High-Level-Input-Analysesystem innerhalb des `TKingEngine.Modules.Input` Layers.

Sie stellt eine einheitliche tokenbasierte Abfrageebene über die spezialisierten Geräte-Analyzer für Tastatur, Maus und Gamepad bereit.

Dabei wird ein `InputToken` anhand seines `InputDeviceType` an den zuständigen Geräte-Analyzer weitergeleitet. Die gerätespezifische Interpretation des `Code`-Wertes erfolgt innerhalb des jeweiligen Geräte-Analyzers.

Zusätzlich verarbeitet `InputAnalyzer` kombinierte Eingaben (`InputChord`) sowie analoge Gamepad-Eingaben.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**:
    
    * `TKingEngine.Modules.Input.Analyzer`
        
* **Klasse**:
    
    * `InputAnalyzer`
        
* **Verwendete Abstraktionen**:
    
    * `InputToken`
        
    * `InputChord`
        
    * `InputDeviceType`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentrale High-Level-Fassade für die Auswertung von Eingaben.

Sie nimmt geräteunabhängige `InputToken`-Abfragen entgegen und entscheidet anhand von `InputToken.Device`, welcher spezialisierte Geräte-Analyzer die eigentliche Auswertung durchführen muss.

Dadurch können übergeordnete Systeme Tastatur, Maus und Gamepad über dieselbe tokenbasierte API abfragen, ohne direkt mit den jeweiligen Geräte-Analyzern arbeiten zu müssen.

Die gerätespezifische Interpretation des `InputToken.Code` bleibt dabei bewusst in den jeweiligen Geräte-Analyzern.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `InputState`
        
        * Wird beim Erzeugen der spezialisierten Geräte-Analyzer weitergereicht.
            
        * Enthält die aktuellen und vorherigen Gerätezustände.
            
    * `KeyboardAnalyzer`
        
        * Führt die konkrete Analyse von Tastatur-Inputs durch.
            
    * `MouseAnalyzer`
        
        * Führt die konkrete Analyse von Maus-Inputs durch.
            
    * `GamepadAnalyzer`
        
        * Führt die konkrete Analyse von Gamepad-Inputs und analogen Eingaben durch.
            
    * `InputToken`
        
        * Beschreibt eine einzelne Eingabe über `Device` und `Code`.
            
    * `InputChord`
        
        * Beschreibt eine Kombination mehrerer `InputToken`.
            
    * `InputConstants`
        
        * Liefert zentrale Konstanten für Deadzones und zeitbasierte Eingabeanalyse.
            
* **Verträge / Interfaces**:
    
    * Keine Interfaces im bereitgestellten Quellcode vorhanden.
        
* **Gemeinsamkeiten mit anderen Klassen**:
    
    * `InputToken` und `InputChord` bilden die Datenabstraktion der tokenbasierten Input-Schicht.
        
    * `InputAnalyzer` verarbeitet diese Abstraktionen.
        
    * `KeyboardAnalyzer`, `MouseAnalyzer` und `GamepadAnalyzer` übernehmen die gerätespezifische Interpretation.
        

#### Token-Delegation

Die Zuständigkeiten zwischen `InputAnalyzer` und den Geräte-Analyzern sind bewusst getrennt.

`InputAnalyzer` entscheidet anhand von `InputToken.Device`, wohin ein Token weitergeleitet wird.

Der jeweilige Geräte-Analyzer interpretiert anschließend `InputToken.Code` als gerätespezifischen Enum-Wert.

Beispiel:

```text
InputToken
    Device = Keyboard
    Code   = 65
        |
        v
InputAnalyzer
        |
        | InputDeviceType.Keyboard
        v
KeyboardAnalyzer
        |
        | (KeyCode)token.Code
        v
KeyCode
```

Dadurch muss `InputAnalyzer` weder `KeyCode`, `MouseButton` noch `GamepadButton` direkt interpretieren.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die geräteübergreifende Routing-Verantwortung von der gerätespezifischen Interpretation.

`InputAnalyzer` besitzt ausschließlich die Information, welches Gerät für einen `InputToken` zuständig ist.

Der `Code` eines Tokens besitzt dagegen erst innerhalb des jeweiligen Geräte-Kontexts eine konkrete Bedeutung.

Dadurch gilt:

* `InputAnalyzer` entscheidet **welcher Analyzer** zuständig ist.
    
* `KeyboardAnalyzer` entscheidet **welcher `KeyCode`** gemeint ist.
    
* `MouseAnalyzer` entscheidet **welcher `MouseButton`** gemeint ist.
    
* `GamepadAnalyzer` entscheidet **welcher Gamepad-Code** gemeint ist.
    

Diese Trennung verhindert, dass `InputAnalyzer` selbst gerätespezifische Enum-Konvertierungen durchführen muss.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung durch `try-catch` vorhanden.

Exceptions aus verwendeten Abhängigkeiten werden an den Aufrufer weitergegeben.

Ein unbekannter `InputDeviceType` wird bei den tokenbasierten Abfragen über den `_`-Fallback behandelt.

Dabei liefern die Methoden:

* `false` für boolesche Zustandsabfragen.
    
* `0d` für `GetHoldTime()`.
    

Die Geräte-Analyzer prüfen zusätzlich, ob ein empfangenes `InputToken` zum jeweiligen Gerät gehört.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputAnalyzer` besitzt jeweils einen spezialisierten Analyzer für Tastatur, Maus und Gamepad.

Während `Update(double delta, double time)` werden alle drei Geräte-Analyzer aktualisiert.

Bei einer tokenbasierten Abfrage wird `token.Device` ausgewertet:

```text
InputToken
    |
    v
InputAnalyzer
    |
    +--> KeyboardAnalyzer
    |
    +--> MouseAnalyzer
    |
    +--> GamepadAnalyzer
```

Der `InputAnalyzer` selbst interpretiert den numerischen `Code` nicht.

Die Konvertierung vom allgemeinen `InputToken` in den gerätespezifischen Enum-Typ erfolgt im jeweiligen Geräte-Analyzer.

### ❓ Welche Prozesse führt sie aus?

1. **Update-Verarbeitung**
    
    * `Update(double delta, double time)` reicht Delta-Zeit und Engine-Zeit an alle spezialisierten Geräte-Analyzer weiter.
        
2. **Token-Routing**
    
    * `InputToken.Device` bestimmt den zuständigen Geräte-Analyzer.
        
3. **Gerätespezifische Token-Auswertung**
    
    * Der jeweilige Geräte-Analyzer prüft den Token.
        
    * Der `Code` des Tokens wird dort in den gerätespezifischen Enum-Typ interpretiert.
        
4. **Zustandsabfrage**
    
    * `IsDown()` prüft den aktuellen Zustand.
        
    * `IsPressed()` prüft die steigende Zustandsflanke.
        
    * `IsReleased()` prüft die fallende Zustandsflanke.
        
5. **Timing-Auswertung**
    
    * `GetHoldTime()` liefert die aktuelle Haltezeit.
        
    * `IsLongPressed()` prüft den Long-Press-Schwellenwert.
        
    * `IsDoublePressed()` prüft den im aktuellen Frame erkannten Doppeldruck.
        
6. **Chord-Auswertung**
    
    * `IsComboPressed()` prüft alle Tokens eines `InputChord`.
        
    * `IsComboHeld()` prüft, ob alle Tokens aktuell gehalten werden.
        
7. **Gamepad-Verarbeitung**
    
    * `GetAxis()` delegiert die Verarbeitung analoger Achsen an den `GamepadAnalyzer`.
        
    * `GetLeftStick()` und `GetRightStick()` delegieren die Stick-Verarbeitung ebenfalls an den `GamepadAnalyzer`.
        
* **Was darf sie nicht tätigen?**
    
    * Sie darf keine Hardwarezustände direkt abfragen.
        
    * Sie darf keine gerätespezifische Token-Konvertierung selbst durchführen.
        
    * Sie verwaltet keine einzelnen Tastatur-, Maus- oder Gamepad-Codes.
        
    * Sie erzeugt keine Eingaben.
        
    * Sie verändert `InputState` nicht direkt.
        
* **Macht sie Aufgaben für eine andere Klasse oder für sich?**
    
    * Sie führt Routing- und Koordinationsaufgaben für die spezialisierten Geräte-Analyzer aus.
        
    * Die konkrete Eingabeanalyse erfolgt innerhalb der jeweiligen Geräte-Analyzer.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Zentrale High-Level-Input-Abfragen.
        
    * Routing von `InputToken` anhand von `InputDeviceType`.
        
    * Koordination der spezialisierten Geräte-Analyzer.
        
    * Aktualisierung aller Geräte-Analyzer.
        
    * Auswertung von `InputChord`.
        
    * Bereitstellung der Gamepad-Achsen- und Stick-Abfragen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Interpretation eines `InputToken.Code` als gerätespezifischer Enum.
        
    * Direkte Keyboard-, Mouse- oder Gamepad-Zustandsauswertung.
        
    * Speicherung des Eingabestatus.
        
    * Hardware-Abfragen.
        
    * Verwaltung der Geräte.
        
* **Andere Klassen sind verantwortlich für**:
    
    * `InputState`:
        
        * Speicherung des aktuellen und vorherigen Gerätezustands.
            
    * `KeyboardAnalyzer`:
        
        * Konkrete Tastaturzustands- und Timing-Auswertung.
            
        * Konvertierung von `InputToken.Code` nach `KeyCode`.
            
    * `MouseAnalyzer`:
        
        * Konkrete Mausauswertung.
            
        * Konvertierung von `InputToken.Code` nach `MouseButton`.
            
    * `GamepadAnalyzer`:
        
        * Konkrete Gamepadauswertung.
            
        * Verarbeitung analoger Gamepad-Daten.
            
    * `InputToken`:
        
        * Beschreibung einer einzelnen Eingabe.
            
    * `InputChord`:
        
        * Beschreibung einer Kombination mehrerer Eingaben.
            

### ❓ Welche IO-Daten (`Input & Output`) Daten fließen durch?

* **Input**:
    
    * `InputState`
        
        * Wird beim Aufbau der Geräte-Analyzer verwendet.
            
    * `InputToken`
        
        * Einzelne geräteunabhängige Eingabedefinition.
            
    * `InputChord`
        
        * Kombination mehrerer `InputToken`.
            
    * `delta`
        
        * Frame-Zeit in Sekunden.
            
    * `time`
        
        * Akkumulierte Engine-Zeit in Sekunden.
            
    * `GamepadAxis`
        
        * Ziel einer analogen Gamepad-Achsenabfrage.
            
* **Output**:
    
    * `bool`
        
        * Ergebnis von Zustands- und Chord-Abfragen.
            
    * `double`
        
        * Haltezeit.
            
    * `double`
        
        * Verarbeiteter Gamepad-Achsenwert.
            
    * `Vec2F<double>`
        
        * Verarbeiteter analoger Stick-Vektor.
            
* **Datenfluss**:
    

```text
InputState
    |
    v
Device Analyzers
    |
    v
InputAnalyzer
    |
    +--> InputToken Routing
    |
    +--> InputChord Evaluation
    |
    +--> Timing Queries
    |
    +--> Gamepad Axis / Stick Queries
    |
    v
Gameplay Input Queries
```

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Die Klasse ist nicht thread-safe.

Sie besitzt veränderliche Referenzen auf die spezialisierten Geräte-Analyzer, deren interne Analysezustände während `Update()` verändert werden.

`Update()` und die darauf aufbauenden Abfragen müssen daher innerhalb desselben Input-Lifecycle-Kontexts verwendet werden.

### ❓ Hat es besondere Performance Regeln?

Die Klasse verwendet eine delegierende Architektur.

Die Geräte-Analyzer werden einmalig im Konstruktor erzeugt und anschließend wiederverwendet.

Während normaler Token-Abfragen werden keine neuen Geräte-Analyzer erzeugt.

`InputChord` verwendet intern ein einmalig erzeugtes und sortiertes `InputToken[]`, auf das über `ReadOnlySpan<InputToken>` zugegriffen werden kann.

Die eigentlichen zeitabhängigen Caches befinden sich in den spezialisierten Geräte-Analyzern.

### ❓ Gibt es bestimmte Voraussetzungen?

Die Klasse benötigt:

* Eine gültige `InputState`-Instanz.
    
* Einen gültigen `ILogger`.
    
* Die benötigten spezialisierten Geräte-Analyzer.
    

Zusätzlich muss `Update(delta, time)` pro Frame ausgeführt werden, bevor zeitabhängige Analyseabfragen sinnvoll verwendet werden.

### ❓ Welche Garantien bzw. Invarianten gelten?

* Ein `InputToken` wird anhand von `InputToken.Device` genau einem Geräte-Analyzer zugeordnet.
    
* Die Interpretation von `InputToken.Code` erfolgt ausschließlich innerhalb des zugehörigen Geräte-Analyzers.
    
* `IsComboPressed()` verlangt, dass alle Tokens des Chords gehalten werden und mindestens eines davon im aktuellen Frame gedrückt wurde.
    
* `IsComboHeld()` verlangt, dass alle Tokens des Chords aktuell gehalten werden.
    
* Ein unbekannter `InputDeviceType` führt bei den tokenbasierten Abfragen zu einem definierten Fallback-Ergebnis.
    
* Zeitbasierte Zustände werden durch die jeweiligen Geräte-Analyzer verwaltet.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse besitzt keinen eigenen Orchestrator-Lifecycle.

Sie ist Bestandteil des laufenden Input-Lifecycles.

Der relevante Runtime-Cycle besteht aus:

1. `InputState` stellt die aktuellen und vorherigen Zustände bereit.
    
2. `InputAnalyzer.Update(delta, time)` aktualisiert die spezialisierten Geräte-Analyzer.
    
3. Gameplay-Systeme führen anschließend ihre Input-Abfragen aus.
    
4. `InputAnalyzer` delegiert Token-Abfragen an den zuständigen Geräte-Analyzer.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`InputAnalyzer` bildet die zentrale Abfrageebene zwischen dem gespeicherten Input-Zustand und den Gameplay-Systemen.

Während des Updates sorgt sie dafür, dass alle spezialisierten Geräte-Analyzer auf den aktuellen Frame vorbereitet werden.

Anschließend stellt sie die einheitliche High-Level-Abfrage über `InputToken` und `InputChord` bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Update()` nicht ausgeführt wird:

* Werden die spezialisierten Geräte-Analyzer nicht auf den aktuellen Frame aktualisiert.
    
* Zeitabhängige Zustände können veraltet bleiben.
    
* Haltezeiten können nicht korrekt fortgeschrieben werden.
    
* Doppeldruck-Erkennungen können nicht korrekt aktualisiert werden.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD
    InputState --> Keyboard[KeyboardAnalyzer]
    InputState --> Mouse[MouseAnalyzer]
    InputState --> Gamepad[GamepadAnalyzer]

    Keyboard --> InputAnalyzer
    Mouse --> InputAnalyzer
    Gamepad --> InputAnalyzer

    InputToken --> InputAnalyzer
    InputChord --> InputAnalyzer

    InputAnalyzer --> Timing[Timing Queries]
    InputAnalyzer --> Chord[Chord Evaluation]
    InputAnalyzer --> Axis[Gamepad Axis / Stick Queries]

    Timing --> Gameplay[Gameplay Input Queries]
    Chord --> Gameplay
    Axis --> Gameplay
```

### ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt die Trennung zwischen gespeicherten Eingabezständen, gerätespezifischer Analyse und der zentralen High-Level-Abfrage.

`InputAnalyzer` übernimmt dabei das Routing der `InputToken`.

Die konkrete Interpretation des Token-Codes erfolgt erst im jeweiligen Geräte-Analyzer.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen**:
    
    * `InputState`
        
    * `InputAnalyzer`
        
    * `KeyboardAnalyzer`
        
    * `MouseAnalyzer`
        
    * `GamepadAnalyzer`
        
    * `InputToken`
        
    * `InputChord`
        
    * `InputConstants`
        
* **Strukturen**:
    
    * `Vec2F<double>`
        
* **Enums**:
    
    * `InputDeviceType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Weitere Dokumentationen**:
    
    * `[[InputState]]`
        
    * `[[InputToken]]`
        
    * `[[InputChord]]`
        
    * `[[InputActions]]`
        
    * `[[InputBinding]]`
        
    * `[[InputContext]]`
        
    * `[[InputFacade]]`
        
    * `[[InputManager]]`
        
    * `[[InputRegistry]]`
        
    * `[[InputSubsystem]]`
          

---
