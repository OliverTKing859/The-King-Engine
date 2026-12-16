---
Datum: 28.08.2026
Siehe auch:
  - "[[InputAnalyzer]]"
  - "[[KeyboardAnalyzer]]"
  - "[[MouseAnalyzer]]"
Tags:
  - Documentation
  - Module
  - Input
  - Analyzer
  - Gamepad
---

# 🎮 GamepadAnalyzer

Die Klasse `GamepadAnalyzer` ist das spezialisierte Analyse-Modul für Gamepad-Tasteneingaben innerhalb der TKingEngine. Sie wertet bitmaskierte Frame-Zustände aus dem `IInputState` aus, verfolgt zeitbasierte Haltedauern und erkennt komplexe Eingabeereignisse wie _Long-Press_ oder _Double-Press_ für Gamepad-Buttons.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: `TKingEngine.Modules.Input.Analyzer.Gamepad.GamepadAnalyzer`
    
* **Verwendete Abstraktionen**:
    
    * `IInputState`
        
    * `ILogger`
        

### ❓ Warum existiert diese Klasse?

Die Klasse kapselt die logische Auswertung aller Gamepad-Buttonzustände. Sie entlastet den `InputAnalyzer` von der Bitmasken-Prüfung und Zeitverfolgung einzelner Gamepad-Tasten und stellt sicher, dass Flankenwechsel (Press/Release) sowie temporale Events (Double-Press, Long-Press) sauber isoliert verarbeitet werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `IInputState` – _Eingabespeicher für den Bitmasken-Zugriff auf den vorherigen und aktuellen Gamepad-Tastenzustand (`state.Gamepad.CurrentGamepadButtons` und `PreviousGamepadButtons`)._
        
    * `ILogger` – _Engine-Logger für die Protokollierung der Initialisierung._
        
    * `GamepadButton` – _Enum aller verarbeitbaren Gamepad-Tasten._
        
    * `InputToken` – _Struktur für generische Input-Abfragen (wird auf `GamepadButton` geparst)._
        
    * `InputConstants` – _Enthält Schwellenwerte für `MaxDeltaTime`, `DoublePressTime` und `LongPressThreshold`._
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese umgesetzt?**: Die Trennung nach Eingabegeräten (Single Responsibility) isoliert die gamepadspezifische Logik (wie Bitmasken-Operationen via Bit-Shifting `1UL << (int)button`). Die Array-basierten Lookups über den `(int)GamepadButton` ermöglichen O(1)-Zugriffe auf temporale Daten ohne GC-Allokationen im Frame-Loop.
    
* **Hätte es Alternativen gegeben?**: Wörterbücher (`Dictionary<GamepadButton, ...>`), was jedoch unnötige Allokationen und Cache-Misses erzeugt hätte.
    

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception-Fehlern?**: Der Konstruktor prüft `state` und `logger` mittels `ArgumentNullException.ThrowIfNull`. Ist einer der Parameter `null`, wird sofort eine `ArgumentNullException` geworfen.
    
* **Werden Fehler behandelt oder weitergegeben?**: Fehler bei der Konstruktion werden direkt an den Aufrufer weitergegeben. Bei Aufrufen von Methoden mit Tokens anderer Geräte (`token.Device != InputDeviceType.Gamepad`) bricht die Auswertung sicher ab und liefert `false` bzw. `0d` zurück.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse verwaltet intern vier native Arrays (`holdTimes`, `lastPressTime`, `everPressed`, `doublePressed`), deren Indizes direkt den Integer-Werten der `GamepadButton`-Enum entsprechen. Im täglichen Frame-Loop wird über `Update()` für jeden Gamepad-Button die Haltedauer aufsummiert und im Falle eines _Press_-Flankenwechsels geprüft, ob das Zeitfenster seit dem letzten Drücken klein genug für einen _Double-Press_ war.

  

### ❓ Welche Prozesse führt sie aus?

* **Was ist ihre Aufgabe?**:
    
    1. **Konstruktion**: Validierung der Parameter, Initialisierung aller Lookup-Arrays entsprechend der Anzahl der Gamepad-Buttons und Debug-Logging.
        
    2. **Update**: Begrenzung des Delays (`deltaTime = Math.Min(delta, MaxDeltaTime)`), Aktualisierung des Zeitstempels `currentTime` und Durchlauf aller Gamepad-Buttons via `UpdateButton()`.
        
    3. **Button-Update Logic (`UpdateButton`)**:
        
        * Rücksetzen von `doublePressed[index]` auf `false`.
            
        * Aufsummieren der Haltedauer bei gedrücktem Button (`IsDown`), sonst Zurücksetzen auf `0`.
            
        * Auswertung der Press-Flanke (`IsPressed`): War der Button innerhalb des `DoublePressTime`-Fensters bereits gedrückt, wird `doublePressed` gesetzt; andernfalls wird der Press-Zeitstempel aktualisiert.
            
    4. **State API**: Bereitstellung von Abfragen für `IsDown`, `IsPressed` und `IsReleased` mittels Bitmasken-Prüfung (`1UL << (int)button`) gegen `CurrentGamepadButtons` und `PreviousGamepadButtons`.
        
    5. **Token API**: Weiterleitung und Validierung von `InputToken`-Objekten.
        
* **Was darf sie nicht tätigen?**: Sie modifiziert nicht den Hardware- oder Frame-Zustand selbst (schreibgeschützter Zugriff auf `IInputState`). Sie verarbeitet keine Tastatur- oder Maus-Daten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie bereitet zeitbezogene Daten exklusiv für den `InputAnalyzer` auf.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Präzise Zeitverfolgung aller Gamepad-Buttondrücke.
        
    * Bitmasken-basierte Erkennung von Flankenwechseln (Just Pressed, Just Released) bei Gamepad-Buttons.
        
    * Zeitbasierte Auswertungen (Long-Press, Double-Press).
        
    * Sicheres Filtern von Fremd-Tokens (`InputDeviceType != Gamepad`).
        
* **Nicht Verantwortlich für**:
    
    * Speicherung der Roheingaben oder Analogstick-/Trigger-Werte (liegt bei `IInputState`).
        
    * Verarbeitung anderer Input-Typen (z. B. Maus oder Tastatur).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IInputState state`, `ILogger logger` (Konstruktor).
        
    * `double delta`, `double time` (Frame-Loop in `Update`).
        
    * `GamepadButton` oder `InputToken` (in den Abfragemethoden).
        
* **Output**:
    
    * Boolsche Werte (`bool`) für Zustandsabfragen (`IsDown`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`).
        
    * Fließkommawerte (`double`) für Haltedauern (`GetHoldTime`).
        
* **Datenfluss**: `InputAnalyzer` -> `GamepadAnalyzer.Update()` -> Liest Bitmasken aus `IInputState.Gamepad` -> Aktualisiert interne Arrays. Abfragen an den `InputAnalyzer` werden transparent an den `GamepadAnalyzer` weitergereicht.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Arrays und interne Felder werden ohne Synchronisationsverriegelungen (Locks) gelesen und beschrieben. Die Instanz darf nur auf dem Haupt-/Render-Thread im Rahmen des Engine-Lifecycles aufgerufen werden.
    

### ❓ Hat es besondere Performance-Regeln?

* **Zero Allocation in Update**: Da die Arrays fest beim Erzeugen instanziiert werden und `Buttons` einmalig statisch gecached wird (`Enum.GetValues<GamepadButton>()`), verursacht das `Update()` keinerlei Heap-Allokationen (GC-free).
    
* **O(1) Lookups & Bitwise Ops**: Schnelle Bitmasken-Prüfungen über `1UL << (int)button` und direkte Array-Zugriffe.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `Update(delta, time)` muss regelmäßig pro Frame aufgerufen werden, damit Haltedauern und Double-Press-Zeitfenster korrekt berechnet werden.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: `holdTimes`, `lastPressTime`, `everPressed` und `doublePressed` haben garantiert die gleiche Länge wie die Anzahl der Werte in `GamepadButton`.
    
* **Invarianten**: Die Frame-Delta-Zeit wird immer auf maximal `InputConstants.MaxDeltaTime` gedeckelt, um Fehler bei Framedrops oder Lag-Spikes zu verhindern.
    
* **Welche Regeln**:
    
    * Ein `InputToken` mit einem Gerätetyp ungleich `Gamepad` gibt bei allen Prüfungen `false` oder `0d` zurück.
        

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Update-Phase**: Zu Beginn des Frames wird `Update(delta, time)` durch den `InputAnalyzer` aufgerufen.
    
2. **Abfrage-Phase**: Während des Logik/Gameplay-Updates werden die Abfragemethoden (`IsDown`, `IsPressed`, etc.) aufgerufen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie synchronisiert die Zeitzustände der Gamepad-Buttons mit dem Verstreichen der Engine-Zeit und beantwortet die Logikabfragen der aktuellen Frame-Iteration.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Update()` nicht aufgerufen wird, veralten die `holdTimes` und `doublePressed`-Signale werden nicht mehr ausgewertet, obwohl `IsDown`, `IsPressed` und `IsReleased` weiterhin den reinen Frame-Zustand über die Bitmasken aus `IInputState` auslesen können.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den internen Ablauf des `GamepadAnalyzer` während eines Frames:

```mermaid
graph LR
    IA[InputAnalyzer] -->|Update delta, time| GA[GamepadAnalyzer]
    GA -->|Liest Bitmasken| State[IInputState.Gamepad]
    
    subgraph Internal Processing per Button
        GA -->|1. Clamp Delta| Delta[Clamped Delta]
        GA -->|2. Reset DoublePress| DP[doublePressed = false]
        GA -->|3. Accumulate / Reset| Hold[holdTimes]
        GA -->|4. Detect Transition| LastPress[lastPressTime & everPressed]
    end

    Query[Input Query Token / GamepadButton] --> GA
    GA -->|Return Result| Caller[Caller / InputAnalyzer]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class InputAnalyzer
    class GamepadAnalyzer
    
    class IInputState {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    class GamepadButton {
        <<enumeration>>
    }
    
    class InputToken
    
    InputAnalyzer --> GamepadAnalyzer : erzeugt & steuert
    GamepadAnalyzer --> IInputState : liest Bitmasken
    GamepadAnalyzer --> ILogger : protokolliert über
    GamepadAnalyzer --> GamepadButton : wertet aus
    GamepadAnalyzer --> InputToken : akzeptiert
```

* **Enums**:
    
    * `GamepadButton`
        
    * `InputDeviceType`
        
    * `LogCategory`
        
* **Klassen & Interfaces**:
    
    * `GamepadAnalyzer`
        
    * `InputAnalyzer`
        
    * `IInputState`
        
    * `ILogger`
        
    * `InputToken`
        
    * `InputConstants`
        
* **Systeme**:
    
    * `TKingEngine.Modules.Input.Analyzer.Gamepad`
        
    * `TKingEngine.Modules.Input.State`
        
    * `TKingEngine.API.Infrastructure.Logger`
        

## 📄 Weitere relevante Dokumentation

* `InputAnalyzer` Dokumentation
    
* `IInputState` Dokumentation
    
* Engine Input Subsystem Architecture
    

---
