---
Datum: 28.08.2026
Siehe auch:
  - "[[InputState]]"
  - "[[MouseState]]"
  - "[[GamepadState]]"
  - "[[AxisState]]"
Tags:
  - Documentation
  - Module
  - Input
  - State
  - Keyboard
---

# 🧠 KeyboardState & IKeyboardState

Die Klasse `KeyboardState` und das zugehörige Interface `IKeyboardState` bilden die konkrete Tastatur-Zustandshaltung innerhalb des Input-Systems der Engine. Sie verarbeiten eingehende Tastaturevents und verwalten den Tastaturzustand über Bitmasken für den aktuellen sowie den vorherigen Frame, um zeitliche Abfragen (z. B. Tasten-Flanken) zu ermöglichen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.State.Keyboard`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State.Keyboard`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um den Tastaturzustand performant und speichereffizient zu verfolgen. Sie ermöglicht es dem System, Tastenindizes von 0 bis 127 in Bitmasken abzubilden und durch den Vergleich von aktuellem und vorherigem Frame Zustandänderungen (JustPressed, JustReleased, Held) festzustellen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IKeyboardState` – *Hauptvertrag zur Abfrage von Tastenzuständen und zur Steuerung des Frame-Lifecycles.*
        
    * `IKeyboardSink` – *Bietet die Event-Callbacks für Tastatureingaben (`OnKeyDown`, `OnKeyUp`). Wird von `IKeyboardState` geerbt und von `KeyboardState` implementiert.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IKeyboardState`
Erbt von `IKeyboardSink`. Definiert die Methoden `GetCurrentKey(int index)` und `GetPreviousKey(int index)` zur Abfrage des Tastenzustands sowie `CommitFrame()` und `EndFrame()` zur Frame-Steuerung.

##### `IKeyboardSink`
Schnittstelle für den Empfang von Tastatur-Events (`OnKeyDown(KeyCode key)`, `OnKeyUp(KeyCode key)`).

### ❓ Warum wurde diese Architektur entschieden?

Es wurde eine **Bitmasken-Architektur** basierend auf zwei `ulong`-Feldern (Low für Index 0–63, High für Index 64–127) gewählt.

* **Gründe für das Design:**
    
    * **Extreme Performance & Speicher-Effizienz:** Statt Dictionaries oder Arrays/Booleans zu allozieren, belegt der gesamte Zustand der Tastatur nur 32 Byte Speicher (4 × 8-Byte `ulong`).
        
    * **Schnelle Bitwise-Operationen:** Bit-Shifts (`1UL << (index & 63)`) und bitweise Logik (`|=`, `&= ~`) sind hochoptimiert und allokationsfrei.
        
    * **Inline-Optimierung:** Abfragemethoden sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` dekoriert, um Methodenaufruf-Overhead zur Laufzeit zu eliminieren.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebene `ILogger`-Instanz `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Out-of-Bounds Indexing:** Es gibt im bereitgestellten Code keine explizite Grenzwertprüfung für Indizes außerhalb von 0–127. Ein Index $\ge 128$ wird durch das bitweise UND (`index & 63`) in den Bereich 0–63 gemappt, was bei fehlerhaften Indizes zu Fehlinterpretationen in der Bitmaske führen kann.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei `OnKeyDown` oder `OnKeyUp` berechnet die Hilfsmethode `Bit(index, out bool high)` die Bit-Position sowie das Zielsegment (Low oder High). Das entsprechende Bit in `CurrentKeysLow` bzw. `CurrentKeysHigh` wird gesetzt (`|=`) oder gelöscht (`&= ~`). Durch Aufruf von `CommitFrame()` werden die aktuellen Bitmasken in die `PreviousKeys`-Masken kopiert.

### ❓ Welche Prozesse führt sie aus?

1. **Initialization:** Validiert das `ILogger`-Objekt und protokolliert die Initialisierung.
    
2. **OnKeyDown:** Wandelt `KeyCode` in einen `int`-Index um, ermittelt die Bitmaske und setzt das Bit im entsprechenden `CurrentKeys`-Segment.
    
3. **OnKeyUp:** Wandelt `KeyCode` in einen `int`-Index um, ermittelt die Bitmaske und löscht das Bit im entsprechenden `CurrentKeys`-Segment.
    
4. **GetCurrentKey / GetPreviousKey:** Vergleicht die generierte Bitmaske mit den aktiven oder vorherigen `ulong`-Feldern mittels Bitwise-AND.
    
5. **CommitFrame Process:** Copied `CurrentKeysLow` nach `PreviousKeysLow` und `CurrentKeysHigh` nach `PreviousKeysHigh`.
    
6. **EndFrame Process:** Aktuell reserviert für zukünftige Input-Post-Processing-Pipelines.
    
* **Was darf sie nicht tätigen?**: Sie verarbeitet keine Eingaben anderer Gerätetypen (Maus, Gamepad) und führt keine eigene Ereignis-Entkopplung durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die Tastaturzustandshaltung für das übergeordnete `InputState`-System aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung des aktuellen und vorherigen Zustands aller Tastaturtasten (Index 0–127).
        
    * Verarbeiten von `OnKeyDown`- und `OnKeyUp`-Signalen über die `IKeyboardSink`-Schnittstelle.
        
    * Synchronisation des Vergangenheitszustands bei `CommitFrame()`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Ereignis-Auslösung (Events) an externe Consumer.
        
    * Zustandshaltung von Maus- oder Gamepad-Eingaben.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * `KeyCode key` in `OnKeyDown` und `OnKeyUp`.
        
    * `int index` in `GetCurrentKey` und `GetPreviousKey`.
        
* **Output**:
    
    * `bool` (Tasten-Zustand gedrückt/nicht gedrückt) über `GetCurrentKey` und `GetPreviousKey`.
        
* **Datenfluss**: Tasten-Events setzen/löschen Bits in den aktiven Feldern (`CurrentKeysLow`/`CurrentKeysHigh`). Aufruf von `CommitFrame()` spiegelt diese Werte in die Historien-Felder (`PreviousKeysLow`/`PreviousKeysHigh`). Abfragen prüfen die Bits direkt aus diesen Feldern.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Um maximale Ausführungsgeschwindigkeit zu garantieren. Tastatur-Events und Zustandsabfragen erfolgen innerhalb der Engine sequentiell auf dem Input/Main-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationsfreie Ausführung im laufenden Betrieb.
    
* Inlining aller Abfragemethoden (`[MethodImpl(MethodImplOptions.AggressiveInlining)]`).
    
* Bitmasken-Operationen für $O(1)$-Zugriffszeiten.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss beim Erzeugen der Klasse übergeben werden.
    
* Tastenindizes müssen im unterstützten Bereich von 0 bis 127 liegen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `GetCurrentKey` und `GetPreviousKey` liefern deterministische Antworten bezogen auf den Zustand im aktuellen bzw. vorherigen Frame.
    
* **Invarianten**: Nach einem `CommitFrame()`-Aufruf gilt `PreviousKeysLow == CurrentKeysLow` und `PreviousKeysHigh == CurrentKeysHigh`.
    
* **Regeln**: `CommitFrame()` muss am Ende/Anfang eines Frames aufgerufen werden, damit zeitliche Vergleiche korrekt funktionieren.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Cycle der Klasse gliedert sich wie folgt:
    
    1. Update: Bit-Änderungen via `OnKeyDown` / `OnKeyUp` während des Frames.
        
    2. Synchronisation: `CommitFrame()` überträgt den aktiven Zustand in den historischen Zustand.
        
    3. Finalisierung: `EndFrame()` für optionale Nachbearbeitung.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie hält die Bitmasken aktuell und überträgt bei `CommitFrame()` den Zustand des aktuellen Frames in die Historien-Maske des vorherigen Frames.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `CommitFrame()` nicht aufgerufen, bleibt der Zustand des vorherigen Frames unverändert. Dadurch schlagen Flankenabfragen (z. B. "Just Pressed") fehl, da `PreviousKeys` veraltete Werte enthält.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Datenfluss der Bitmasken-Verarbeitung:

```mermaid
graph LR
    KeyEvt[KeyCode Input] -->|OnKeyDown / OnKeyUp| BitCalc[Bit-Berechnung & Segment-Wahl]
    BitCalc -->|Bitwise OR / AND| Current[CurrentKeysLow / High]
    Current -->|CommitFrame| Previous[PreviousKeysLow / High]
    
    Current -->|GetCurrentKey| RetCurrent[bool State]
    Previous -->|GetPreviousKey| RetPrev[bool State]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
classDiagram
    
    class IKeyboardSink {
        <<interface>>
    }
    
    class IKeyboardState {
        <<interface>>
    }
    
    class KeyboardState
    
    class ILogger {
        <<interface>>
    }
    
    class KeyCode {
        <<enumeration>>
    }
    
    IKeyboardSink <|.. KeyboardState
    IKeyboardState <|.. KeyboardState
    
    KeyboardState --> ILogger : nutzt für Logging
    KeyboardState --> KeyCode : konvertiert
```

* **Interfaces**:
    
    * `IKeyboardState`
        
    * `IKeyboardSink`
        
* **Enums**:
    
    * `KeyCode`
        
* **Klassen**:
    
    * `KeyboardState`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        

---

## 📄 Weitere relevante Dokumentation

* `InputState` Systemdokumentation
    
* Bitmask Input Architecture Specification
    

---
