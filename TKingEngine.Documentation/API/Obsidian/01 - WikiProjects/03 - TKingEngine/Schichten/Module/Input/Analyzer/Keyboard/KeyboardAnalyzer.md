---
Datum: 28.08.2026
Siehe auch:
  - "[[InputAnalyzer]]"
  - "[[MouseAnalyzer]]"
  - "[[GamepadAnalyzer]]"
Tags:
  - Documentation
  - Module
  - Input
  - Analyzer
  - Keyboard
---

# ⌨️ KeyboardAnalyzer

Die Klasse `KeyboardAnalyzer` ist das spezialisierte Analyse-Modul für Tastatureingaben innerhalb der TKingEngine. Sie wertet Frame-Zustände aus dem `IInputState` aus, verfolgt zeitbasierte Haltedauern und erkennt komplexe Eingabeereignisse wie *Long-Press* oder *Double-Press*.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Klasse**: `TKingEngine.Modules.Input.Analyzer.Keyboard.KeyboardAnalyzer`
    
* **Verwendete Abstraktionen**:
    
    * `IInputState`
        
    * `ILogger`
        

### ❓ Warum existiert diese Klasse?

Die Klasse kapselt die gesamte logische Auswertung des Tastaturzustands. Sie entlastet den `InputAnalyzer` von der manuellen Zeitverfolgung für einzelne Tasten und stellt sicher, dass Flankenwechsel (Press/Release) sowie temporale Events (Double-Press, Long-Press) sauber isoliert verarbeitet werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `IInputState` – *Eingabespeicher für den Zugriff auf den vorherigen und aktuellen Tastaturzustand (`state.Keyboard`).*
        
    * `ILogger` – *Engine-Logger für die Protokollierung der Initialisierung.*
        
    * `KeyCode` – *Enum aller verfügbaren Tastaturtasten.*
        
    * `InputToken` – *Struktur für generische Input-Abfragen (wird auf `KeyCode` geparst).*
        
    * `InputConstants` – *Enthält Schwellenwerte für `MaxDeltaTime`, `DoublePressTime` und `LongPressThreshold`.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese umgesetzt?**: Die Trennung nach Eingabegeräten (Single Responsibility) verhindert eine Überlastung des Haupt-Input-Analyzers. Array-basierte Lookups über den `(int)KeyCode` ermöglichen O(1)-Zugriffe auf Zustand und Zeitwerte ohne GC-Allokationen während des Frame-Updates.
    
* **Hätte es Alternativen gegeben?**: Wörterbücher (`Dictionary<KeyCode, ...>`), was jedoch unnötige Allokationen und Cache-Misses erzeugt hätte.
    

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception-Fehlern?**: Der Konstruktor prüft `state` und `logger` mittels `ArgumentNullException.ThrowIfNull`. Ist einer der Parameter `null`, wird sofort eine `ArgumentNullException` geworfen.
    
* **Werden Fehler behandelt oder weitergegeben?**: Fehler bei der Konstruktion werden direkt an den Aufrufer weitergegeben. Bei Aufrufen von Methoden mit Tokens anderer Geräte (`token.Device != InputDeviceType.Keyboard`) bricht die Auswertung sicher ab und liefert `false` bzw. `0d` zurück.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse verwaltet intern vier native Arrays (`holdTimes`, `lastPressTime`, `everPressed`, `doublePressed`), deren Indizes direkt den Integer-Werten der `KeyCode`-Enum entsprechen. Im täglichen Frame-Loop wird über `Update()` für jede Taste die Haltedauer aufsummiert und im Falle eines *Press*-Flankenwechsels geprüft, ob das Zeitfenster seit dem letzten Druck klein genug für einen *Double-Press* war.

### ❓ Welche Prozesse führt sie aus?

* **Was ist ihre Aufgabe?**:
    
    1. **Konstruktion**: Validierung der Parameter, Initialisierung aller Lookup-Arrays entsprechend der Anzahl der Tastaturtasten und Debug-Logging.
        
    2. **Update**: Begrenzung des Delays (`deltaTime = Math.Min(delta, MaxDeltaTime)`), Aktualisierung des Zeitstempels `currentTime` und Durchlauf aller Tasten via `UpdateKey()`.
        
    3. **Key-Update Logic (`UpdateKey`)**:
        
        * Rücksetzen von `doublePressed[index]` auf `false`.
            
        * Aufsummieren der Haltedauer bei gedrückter Taste (`IsDown`), sonst Zurücksetzen auf `0`.
            
        * Auswertung der Press-Flanke (`IsPressed`): War die Taste innerhalb des `DoublePressTime`-Fensters bereits gedrückt, wird `doublePressed` gesetzt; andernfalls wird der Press-Zeitstempel aktualisiert.
            
    4. **State API**: Bereitstellung von Abfragen für `IsDown`, `IsPressed` und `IsReleased` (direkter Abgleich zwischen aktuellem und letztem Frame-Zustand).
        
    5. **Token API**: Weiterleitung und Validierung von `InputToken`-Objekten.
        
* **Was darf sie nicht tätigen?**: Sie modifiziert nicht den Hardware- oder Frame-Zustand selbst (schreibgeschützter Zugriff auf `IInputState`). Sie verarbeitet keine Maus- oder Gamepad-Daten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie bereitet zeitbezogene Daten exklusiv für den `InputAnalyzer` auf.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Präzise Zeitverfolgung aller Tastendrücke auf der Tastatur.
        
    * Erkennung von Flankenwechseln (Just Pressed, Just Released).
        
    * Zeitbasierte Auswertungen (Long-Press, Double-Press).
        
    * Sicheres Filtern von Fremd-Tokens (`InputDeviceType != Keyboard`).
        
* **Nicht Verantwortlich für**:
    
    * Speicherung der Roheingaben der Tastatur (liegt bei `IInputState`).
        
    * Verarbeitung anderer Input-Typen (z. B. Gamepad oder Maus).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IInputState state`, `ILogger logger` (Konstruktor).
        
    * `double delta`, `double time` (Frame-Loop in `Update`).
        
    * `KeyCode` oder `InputToken` (in den Abfragemethoden).
        
* **Output**:
    
    * Boolsche Werte (`bool`) für Zustandsabfragen (`IsDown`, `IsPressed`, `IsReleased`, `IsLongPressed`, `IsDoublePressed`).
        
    * Fließkommawerte (`double`) für Haltedauern (`GetHoldTime`).
        
* **Datenfluss**: `InputAnalyzer` -> `KeyboardAnalyzer.Update()` -> Liest `IInputState` -> Aktualisiert interne Arrays. Abfragen an den `InputAnalyzer` werden transparent an den `KeyboardAnalyzer` weitergereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Arrays und interne Felder werden ohne Synchronisationsverriegelungen (Locks) gelesen und beschrieben. Die Instanz darf nur auf dem Haupt-/Render-Thread im Rahmen des Engine-Lifecycles aufgerufen werden.
    

### ❓ Hat es besondere Performance-Regeln?

* **Zero Allocation in Update**: Da die Arrays fest beim Erzeugen instanziiert werden und `Keys` einmalig statisch gecached wird (`Enum.GetValues<KeyCode>()`), verursacht das `Update()` keinerlei Heap-Allokationen (GC-free).
    
* **O(1) Lookups**: Direkter Array-Zugriff über den Cast `(int)key` bzw. `token.Code`.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `Update(delta, time)` muss regelmäßig pro Frame aufgerufen werden, damit Haltedauern und Double-Press-Zeitfenster korrekt berechnet werden.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: `holdTimes`, `lastPressTime`, `everPressed` und `doublePressed` haben garantiert die gleiche Länge wie die Anzahl der Werte in `KeyCode`.
    
* **Invarianten**: Die Frame-Delta-Zeit wird immer auf maximal `InputConstants.MaxDeltaTime` gedeckelt, um Fehler bei Framedrops oder Lag-Spikes zu verhindern.
    
* **Welche Regeln**:
    
    * Ein `InputToken` mit einem Gerätetyp ungleich `Keyboard` gibt bei allen Prüfungen `false` oder `0d` zurück
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Update-Phase**: Zu Beginn des Frames wird `Update(delta, time)` durch den `InputAnalyzer` aufgerufen.
    
2. **Abfrage-Phase**: Während des Logik/Gameplay-Updates werden die Abfragemethoden (`IsDown`, `IsPressed`, etc.) aufgerufen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie synchronisiert die Zeitzustände der Tasten mit dem Verstreichen der Engine-Zeit und beantwortet die Logikabfragen der aktuellen Frame-Iteration.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Update()` nicht aufgerufen wird, veralten die `holdTimes` und `doublePressed`-Signale werden nicht mehr ausgewertet, obwohl `IsDown`, `IsPressed` und `IsReleased` weiterhin den reinen Frame-Zustand aus `IInputState` auslesen können.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den internen Ablauf des `KeyboardAnalyzer` während eines Frames:

```mermaid
graph LR
    IA[InputAnalyzer] -->|Update delta, time| KA[KeyboardAnalyzer]
    KA -->|Liest KeyStates| State[IInputState.Keyboard]
    
    subgraph Internal Processing per Key
        KA -->|1. Clamp Delta| Delta[Clamped Delta]
        KA -->|2. Reset DoublePress| DP[doublePressed = false]
        KA -->|3. Accumulate / Reset| Hold[holdTimes]
        KA -->|4. Detect Transition| LastPress[lastPressTime & everPressed]
    end
    
    Query[Input Query Token / KeyCode] --> KA
    KA -->|Return Result| Caller[Caller / InputAnalyzer]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class InputAnalyzer
    class KeyboardAnalyzer
    
    class IInputState {
        <<interface>>
    }
    
    class ILogger {
        <<interface>>
    }
    
    class KeyCode {
        <<enumeration>>
    }
    
    class InputToken
    
    InputAnalyzer --> KeyboardAnalyzer : erzeugt & steuert
    
    KeyboardAnalyzer --> IInputState : liest Zustand
    KeyboardAnalyzer --> ILogger : protokolliert über
    KeyboardAnalyzer --> KeyCode : wertet aus
    KeyboardAnalyzer --> InputToken : akzeptiert
```

* **Enums**:
    
    * `KeyCode`
        
    * `InputDeviceType`
        
    * `LogCategory`
        
* **Klassen & Interfaces**:
    
    * `KeyboardAnalyzer`
        
    * `InputAnalyzer`
        
    * `IInputState`
        
    * `ILogger`
        
    * `InputToken`
        
    * `InputConstants`
        
* **Systeme**:
    
    * `TKingEngine.Modules.Input.Analyzer.Keyboard`
        
    * `TKingEngine.Modules.Input.State`
        
    * `TKingEngine.API.Infrastructure.Logger`
        

---

## 📄 Weitere relevante Dokumentation

* `InputAnalyzer` Dokumentation
    
* `IInputState` Dokumentation
    
* Engine Input Subsystem Architecture
    

---
