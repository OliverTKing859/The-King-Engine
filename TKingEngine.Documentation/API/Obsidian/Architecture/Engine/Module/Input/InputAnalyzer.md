---
Datum: 29.07.2026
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

Sie transformiert bereits normalisierte Eingabezustände aus `InputState` in ein einheitliches tokenbasiertes Abfragesystem für Gameplay-Logik.

Dabei werden verschiedene Eingabegeräte wie Tastatur, Maus und Gamepad über `InputToken` abstrahiert und gemeinsam verarbeitet.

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

Die Klasse existiert, um gespeicherte Gerätezustände aus `InputState` in höherwertige Gameplay-Abfragen umzuwandeln.

Dabei werden einzelne Eingaben über `InputToken` vereinheitlicht, wodurch Tastatur, Maus und Gamepad über dieselbe API abgefragt werden können.

Sie kapselt die Auswertung von:

* Tastatur-Eingaben.
    
* Maus-Eingaben.
    
* Gamepad-Eingaben.
    
* Zeitbasierte Eingabezustände.
    
* Kombinationseingaben (`InputChord`).
    
* Analoge Gamepad-Eingaben.
    

Ohne diese Klasse müssten andere Systeme direkt mit gerätespezifischen Zuständen arbeiten und jede Eingabequelle einzeln auswerten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `InputState`
        
        * Speichert den aktuellen und vorherigen normalisierten Gerätezustand.
            
        * Liefert die Grundlage für Press-, Release- und Hold-Erkennung.
            
    * `InputToken`
        
        * Repräsentiert eine einzelne atomare Eingabequelle.
            
    * `InputChord`
        
        * Definiert zusammengesetzte Eingaben aus einem Haupt-Token und optionalen Modifier-Tokens.
            
    * `InputConstants`
        
        * Liefert zentrale Zeit- und Analog-Eingabe-Konstanten.
            
    * `Vec2D<double>`
        
        * Wird für verarbeitete Analog-Stick-Vektoren verwendet.
            
* **Verträge / Interfaces**:
    
    * Keine Interfaces im bereitgestellten Quellcode vorhanden.
        
* **Gemeinsamkeiten mit anderen Klassen**:
    
    * `InputToken` und `InputChord` gehören gemeinsam zur tokenbasierten Input-Abstraktion.
        
    * Beide Strukturen stellen Daten bereit, während `InputAnalyzer` diese Daten verarbeitet.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur verwendet eine Trennung zwischen Speicherung und Interpretation.

`InputState` besitzt den aktuellen Zustand der Eingabegeräte, während `InputAnalyzer` daraus zeitliche und logische Zustände erstellt.

Dadurch bleibt die State-Schicht unabhängig von Gameplay-Regeln.

### ❓ Fehlerverhalten?

Es existiert keine explizite Fehlerbehandlung durch `try-catch`.

Fehler werden nicht innerhalb der Klasse behandelt.

Ausnahmen aus verwendeten Abhängigkeiten werden an den Aufrufer weitergegeben.

Bei ungültigen Gamepad-Achsen liefert `GetAxis()` den Wert `0` zurück.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputAnalyzer` hält eine Referenz auf einen `InputState` und analysiert dessen gespeicherte Eingabezustände.

Während eines Updates:

1. Wird die vergangene Framezeit begrenzt.
    
2. Wird die aktuelle Engine-Zeit gespeichert.
    
3. Werden alle bekannten Input-Tokens aktualisiert.
    
4. Werden zeitbasierte Zustände wie Haltezeit und Doppelklick-Erkennung berechnet.
    

Die Klasse stellt anschließend Abfragen bereit:

* gedrückt (`IsPressed`).
    
* gehalten (`IsDown`).
    
* losgelassen (`IsReleased`).
    
* lange gedrückt (`IsLongPressed`).
    
* doppelt gedrückt (`IsDoublePressed`).
    
* Kombination gedrückt (`IsComboPressed`).
    
* Kombination gehalten (`IsComboHeld`).
    

### ❓ Welche Prozesse führt sie aus?

1. **Update-Verarbeitung**
    
    * `Update(double delta, double time)` aktualisiert die interne Zeitbasis.
        
    * `UpdateAll()` verarbeitet alle vorhandenen Eingabegeräte.
        
2. **Token-Auswertung**
    
    * `UpdateToken()` aktualisiert:
        
        * Haltezeit.
            
        * letzten Tastendruck.
            
        * Doppeldruckstatus.
            
3. **Input-Abfrage**
    
    * Liest Zustände aus `InputState`.
        
    * Vergleicht aktuellen und vorherigen Zustand.
        
4. **Gamepad-Verarbeitung**
    
    * Liest analoge Achsen aus `InputState`.
        
    * Filtert Deadzones.
        
    * Verarbeitet speziell Stick-Eingaben mit radialer Deadzone und Response-Kurven.
        
* **Was darf sie nicht tätigen?**
    
    * Sie verändert keine Hardware-Zustände.
        
    * Sie erzeugt keine Eingaben.
        
    * Sie verwaltet keine Geräte.
        
    * Sie speichert keine Rohdaten außerhalb ihrer internen Analyse-Caches.
        
* **Macht sie Aufgaben für andere Klassen oder für sich?**
    
    * Sie führt Analyseaufgaben für andere Systeme aus.
        
    * Die eigentliche Hardware-Zustandsverwaltung bleibt bei `InputState`.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Vereinheitlichte Verarbeitung von Eingaben.
        
    * Zeitbasierte Input-Auswertung.
        
    * Erkennung von Press-, Release- und Hold-Zuständen.
        
    * Erkennung von Doppelpressen.
        
    * Verarbeitung von Input-Chords.
        
    * Verarbeitung von analogen Gamepad-Eingaben.
        
    * Spezialisierte Verarbeitung von Stick-Vektoren.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Hardware-Abfragen.
        
    * Speicherung des Rohzustandes.
        
    * Verwaltung von Eingabegeräten.
        
* **Andere Klassen sind verantwortlich für**:
    
    * `InputState`:
        
        * Speicherung des aktuellen und vorherigen Gerätezustands.
            
    * `InputToken`:
        
        * Beschreibung einzelner Eingaben.
            
    * `InputChord`:
        
        * Beschreibung kombinierter Eingaben.
            

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputState`
        
        * Aktuelle Tastatur-, Maus- und Gamepad-Zustände.
            
    * `InputToken`
        
        * Einzelne Eingabedefinition.
            
    * `InputChord`
        
        * Zusammengesetzte Eingabedefinition.
            
    * `delta`
        
        * Frame-Zeit in Sekunden.
            
    * `time`
        
        * Gesamte Engine-Zeit in Sekunden.
            

* **Output**:
    
    * `bool`
        
        * Ergebnis von Eingabeabfragen.
            
    * `double`
        
        * Haltezeiten.
            
    * `double`
        
        * Gamepad-Achsenwerte.
            
    * `Vec2D<double>`
        
        * Verarbeitete Stick-Vektoren.
            

* **Datenfluss**:

```text
InputState
    |
    v
InputAnalyzer
    |
    +--> InputToken Auswertung
    |
    +--> InputChord Prüfung
    |
    +--> Timing Analyse
    |
    +--> Gamepad Verarbeitung
    |
    v
Gameplay Input Queries
```

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Die Klasse besitzt veränderliche interne Analyse-Caches (`holdTimes`, `doublePressed`, `lastPressTime`) und ist daher nicht thread-safe.

Der Aufruf von `Update()` und alle Abfragen müssen aus demselben Input-Lifecycle-Kontext erfolgen.

### ❓ Hat es besondere Performance Regeln?

Ja.

Die Klasse verwendet mehrere Optimierungen:

* Token-Arrays werden statisch vorab erstellt.
    
* Enum-Werte werden gecached.
    
* Interne Arrays werden einmalig im Konstruktor angelegt.
    
* `ReadOnlySpan<InputToken>` wird durch `InputChord.Modifiers` verwendet.
    
* Token-Definitionen werden statisch gecached.
    
* Laufzeit-Abfragen verwenden vorhandene Speicherstrukturen.
    
* Neue Token werden nicht während normaler Input-Abfragen erzeugt.
    

### ❓ Gibt es bestimmte Voraussetzungen?

Die Klasse benötigt:

* Eine gültige `InputState` Instanz.
    
* Einen gültigen `ILogger`.
    
* Vorhandene Eingabe-Enums für Keyboard, Mouse und Gamepad.
    

Zusätzlich muss `Update(delta, time)` einmal pro Frame vor zeitabhängigen Abfragen ausgeführt werden.

### ❓ Welche Garantien bzw. Invarianten gelten?

* Jede Eingabe wird über einen eindeutigen Token-Index gespeichert.
    
* Doppeldruck-Zustände gelten nur für den aktuellen Frame.
    
* Haltezeiten werden in Sekunden geführt.
    
* Delta-Zeit wird auf `InputConstants.MaxDeltaTime` begrenzt.
    
* Ungültige Gamepad-Achsen liefern `0` zurück.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse besitzt keinen eigenen Orchestrator-Lifecycle.

Es existiert ein eigener Update-Cycle:

Typischer Input-Lifecycle:

1. `InputState.CommitFrame`
    
    * Historischen Zustand aktualisieren
    
2. Backend Events
    
    * Neue Eingaben schreiben
    
3. `InputAnalyzer.Update()`
    
    * Zeitbasierte Analyse aktualisieren
    
4. Gameplay Queries
    
    * Systeme fragen Eingaben ab
    
5. `InputState.EndFrame()`
    
    * Optionaler Erweiterungspunkt
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Die Klasse aktualisiert pro Frame interne Eingabezustände und stellt danach analysierte Eingabeinformationen bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Update()` nicht ausgeführt wird:

* Werden Zeitwerte nicht aktualisiert.
    
* Werden Haltezeiten nicht berechnet.
    
* Werden Doppeldruck-Erkennungen nicht aktualisiert.
    
* Können Input-Abfragen veraltete Zustände verwenden.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD
    InputState --> InputAnalyzer
    
    InputAnalyzer --> InputToken
    InputAnalyzer --> InputChord
    
    InputToken .-> InputDeviceType
    
    InputAnalyzer --> Timing[Timing Evaluation]
    InputAnalyzer --> Axis[Gamepad Axis Processing]
    
    Timing --> Gameplay[Gameplay Input Queries]
    Axis --> Gameplay
```

### ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt den Datenfluss von den gespeicherten Hardware-Zuständen über die tokenbasierte Analyse bis zu den Gameplay-orientierten Eingabeabfragen.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen**:
    
    * `InputState`
        
    * `InputToken`
        
    * `InputChord`
        
    * `InputConstants`
        
* **Strukturen**:
    
    * `Vec2D<double>`
        
* **Enums**:
    
    * `InputDeviceType`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
* **Weitere Dokumentationen**:
    
    * Nicht vorhanden im bereitgestellten Quellcode.
        

---
