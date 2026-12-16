---
Datum: 28.08.2026
Siehe auch:
  - "[[InputState]]"
  - "[[KeyboardState]]"
  - "[[MouseState]]"
  - "[[AxisState]]"
Tags:
  - Documentation
  - Module
  - Input
  - State
  - Gamepad
---

# 🧠 GamepadState & IGamepadState

Die Klasse `GamepadState` und das zugehörige Interface `IGamepadState` bilden die konkrete Zustandshaltung für Gamepad-Buttons innerhalb des Input-Systems der Engine. Sie verarbeiten eingehende Gamepad-Button-Events und verwalten den Tastenstatus über Bitmasken für den aktuellen sowie den vorherigen Frame, um zeitliche Abfragen (z. B. Button-Flanken) zu ermöglichen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.State.Gamepad`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State.Gamepad`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um den Zustand aller Gamepad-Buttons speichereffizient und performant zu verfolgen. Sie ermöglicht es dem System, einzelne Buttons über ihre Enumnumerierung (`GamepadButton`) als Bit-Indizes abzubilden und durch den Vergleich von aktuellem und vorherigem Frame Zustandsänderungen (JustPressed, JustReleased, Held) festzustellen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IGamepadState` – *Hauptvertrag zur Abfrage der Gamepad-Button-Bitmasken und zur Steuerung des Frame-Lifecycles.*
        
    * `IGamepadSink` – *Bietet die Event-Callbacks für Gamepad-Buttons (`OnGamepadButtonDown`, `OnGamepadButtonUp`). Wird von `IGamepadState` geerbt und von `GamepadState` implementiert.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IGamepadState`
Erbt von `IGamepadSink`. Definiert die schreibgeschützten Eigenschaften `CurrentGamepadButtons` und `PreviousGamepadButtons` zur Abfrage der Bitmasken sowie `CommitFrame()` und `EndFrame()` zur Steuerung des Frame-Lifecycles.

##### `IGamepadSink`
Definiert Callbacks zum Empfangen von Gamepad-Button-Ereignissen (`OnGamepadButtonDown(GamepadButton button)`, `OnGamepadButtonUp(GamepadButton button)`).

### ❓ Warum wurde diese Architektur entschieden?

Es wurde eine **Bitmasken-Architektur** basierend auf einem einzelnen 64-Bit-Ganzzahlwert (`ulong`) gewählt.

* **Gründe für das Design:**
    
    * **Extreme Performance & Speicher-Effizienz:** Statt Dictionaries oder Arrays/Booleans zu allozieren, belegt der gesamte Button-Zustand des Gamepads nur 16 Byte Speicher (2 × 8-Byte `ulong` für Current und Previous).
        
    * **Schnelle Bitwise-Operationen:** Das Setzen (`|= 1UL << (int)button`) und Löschen (`&= ~(1UL << (int)button)`) von Bits erfolgt allokationsfrei und mit minimalem CPU-Overhead.
        
    * **Kapselung:** `IGamepadState` gibt Eigenschaften nur mit Read-Only-Zugriff frei, sodass interne Zustände nicht von außen manipuliert werden können.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebene `ILogger`-Instanz `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Event-Verarbeitung:** Die Methoden `OnGamepadButtonDown` und `OnGamepadButtonUp` enthalten keine internen `try-catch`-Blöcke. Fehler bei der Umwandlung oder Bitverschiebung werden direkt an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei `OnGamepadButtonDown` oder `OnGamepadButtonUp` wird der Enum-Wert `GamepadButton` in einen Ganzzahl-Index gecastet. Durch Bitverschiebung (`1UL << (int)button`) wird das entsprechende Bit in `CurrentGamepadButtons` gesetzt (`|=`) oder gelöscht (`&= ~`). Aufrufe von `CommitFrame()` kopieren den Wert von `CurrentGamepadButtons` nach `PreviousGamepadButtons`.

### ❓ Welche Prozesse führt sie aus?

1. **Initialization:** Validiert das `ILogger`-Objekt und protokolliert die Initialisierung.
    
2. **OnGamepadButtonDown:** Wandelt `GamepadButton` in den Bit-Index um und setzt das Bit in `CurrentGamepadButtons`.
    
3. **OnGamepadButtonUp:** Wandelt `GamepadButton` in den Bit-Index um und löscht das Bit in `CurrentGamepadButtons`.
    
4. **CommitFrame Process:** Copied `CurrentGamepadButtons` nach `PreviousGamepadButtons`.
    
5. **EndFrame Process:** Reserviert für zukünftige Input-Post-Processing-Pipelines.
    
* **Was darf sie nicht tätigen?**: Sie verarbeitet keine analogen Achsen-Eingaben (Stick/Trigger-Positionen), keine Tastatur- oder Mausevents und führt keine eigene Ereignis-Entkopplung durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die Gamepad-Button-Zustandshaltung für das übergeordnete `InputState`-System aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung des aktuellen und vorherigen Zustands aller Gamepad-Buttons in Bitmasken.
        
    * Verarbeiten von `OnGamepadButtonDown`- und `OnGamepadButtonUp`-Signalen über die `IGamepadSink`-Schnittstelle.
        
    * Synchronisation des Vergangenheitszustands bei `CommitFrame()`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Verwalten von analogen Gamepad-Achsen (überlässt dies `AxisState` / `IAxisState`).
        
    * Ereignis-Auslösung (Events) an externe Consumer.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * `GamepadButton button` in `OnGamepadButtonDown` und `OnGamepadButtonUp`.
        
* **Output**:
    
    * `ulong` für `CurrentGamepadButtons` und `PreviousGamepadButtons`.
        
* **Datenfluss**: Button-Events setzen oder löschen Bits in `CurrentGamepadButtons`. Der Aufruf von `CommitFrame()` spiegelt diesen Wert in das `PreviousGamepadButtons`-Feld. Externe Consumer lesen die Bitmasken über die Schnittstelle aus.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Um maximale Ausführungsgeschwindigkeit zu garantieren. Gamepad-Events und Zustandsabfragen erfolgen innerhalb der Engine sequentiell auf dem Input-/Main-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationsfreie Ausführung im laufenden Betrieb.
    
* Directe Bitmasken-Operationen für $O(1)$-Zugriffszeiten ohne Schleifen oder Collections.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss beim Erzeugen der Klasse übergeben werden.
    
* Der Enum-Wert von `GamepadButton` muss innerhalb des 0–63 Bit-Bereichs liegen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `CurrentGamepadButtons` und `PreviousGamepadButtons` liefern deterministische Bitmasken bezogen auf den Zustand im aktuellen bzw. vorherigen Frame.
    
* **Invarianten**: Nach einem `CommitFrame()`-Aufruf gilt `PreviousGamepadButtons == CurrentGamepadButtons`.
    
* **Regeln**: `CommitFrame()` muss am Ende/Anfang eines Frames aufgerufen werden, damit zeitliche Vergleiche (z. B. Flankenerkennung) korrekt funktionieren.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lifecycle gliedert sich wie folgt:
    
    1. Update: Bit-Änderungen in `CurrentGamepadButtons` via `OnGamepadButtonDown` / `OnGamepadButtonUp` während des Frames.
        
    2. Synchronisation: `CommitFrame()` überträgt den aktiven Zustand in den historischen Zustand (`PreviousGamepadButtons`).
        
    3. Finalisierung: `EndFrame()` für spätere Nachbearbeitung.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie hält die Button-Bitmasken aktuell und überträgt bei `CommitFrame()` den Zustand des aktuellen Frames in die Historien-Maske des vorherigen Frames.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `CommitFrame()` nicht aufgerufen, bleibt der Zustand des vorherigen Frames unverändert. Dadurch schlagen Flankenabfragen (z. B. "Just Pressed") fehl, da `PreviousGamepadButtons` veraltete Werte enthält.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Datenfluss der Bitmasken-Verarbeitung:

```mermaid
graph LR
    BtnEvt[GamepadButton Input] -->|OnGamepadButtonDown / Up| BitCalc[Bit-Berechnung: 1UL << button]
    BitCalc -->|Bitwise OR / AND| Current[CurrentGamepadButtons]
    Current -->|CommitFrame| Previous[PreviousGamepadButtons]
````

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
classDiagram
    
    class IGamepadSink {
        <<interface>>
    }
    
    class IGamepadState {
        <<interface>>
    }
    
    class GamepadState
    
    class ILogger {
        <<interface>>
    }
    
    class GamepadButton {
        <<enumeration>>
    }
    
    IGamepadSink <|.. GamepadState
    IGamepadState <|.. GamepadState
    
    GamepadState --> ILogger : nutzt für Logging
    GamepadState --> GamepadButton : konvertiert
```

* **Interfaces**:
    
    * `IGamepadState`
        
    * `IGamepadSink`
        
* **Enums**:
    
    * `GamepadButton`
        
* **Klassen**:
    
    * `GamepadState`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        

---

## 📄 Weitere relevante Dokumentation

* `InputState` Systemdokumentation
    
* `IAxisState` Systemdokumentation (für analoge Gamepad-Achsen)
    

---
