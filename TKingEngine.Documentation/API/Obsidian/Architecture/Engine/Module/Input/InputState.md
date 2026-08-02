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

# 📦 Input State System (`IInputSink` & `InputState`)

Die Dokumentation beschreibt die Schnittstelle `IInputSink` sowie deren konkrete Implementierung `InputState`. Sie bilden den zentralen Low-Level-Datenempfänger und den framebasierten Zustandsspeicher für Eingabeereignisse innerhalb der TKingEngine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` / `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.State`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State`
        

### ❓ Warum existiert diese Klasse?

Die Komponentengruppe existiert, um Hardware- und Plattformeingaben (Tastatur, Maus, Gamepad) von der internen Logik der Engine zu entkoppeln:
    
* `IInputSink` dient als Low-Level-Eingabesenke, über die plattformspezifische Geräte rohe Hardware-Signale synchron und ohne Heap-Allokationen einspeisen.
    
* `InputState` dient als zentraler, framebasierter Zustandsspeicher, der bereits normalisierte Eingabeereignisse übernimmt, diese in effiziente interne Speicherstrukturen überführt und deterministische Zustandsabfragen zwischen Frame-Ticks ermöglicht.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputSink` .-> Implizierte Verträge & Signaleingänge für Tastatur, Maus und Gamepad.
        
    * `InputState` .-> Implementiert `IInputSink`.
        
* **Abhängigkeiten (Typen & Enums)**:
    
    * `KeyCode` – *Enum für Tastaturtasten.*
        
    * `MouseButton` – *Enum für Maustasten.*
        
    * `GamepadButton` – *Enum für Gamepad-Knöpfe.*
        
    * `GamepadAxis` – *Enum für analoge Gamepad-Achsen.*
        
    * `Vec2D<float>` – *Mathematische Vektor-Struktur für Positions-, Delta- und Scrollwerte.*
        
* **Klasseneigenschaften**:
    
    * `InputState`: `sealed` (Kann nicht vererbt werden).
        
* **InputManager**
    
    - Steuert den Lebenszyklus von `InputState`.
        
    - Ruft `CommitFrame()` und `EndFrame()` innerhalb des Frame-Loops auf. 
        
    - Verbindet Plattform-Input mit der Engine-Abstraktion.
        

#### **Schnittstellen-Dokumentationen**

##### `IInputSink`
Definiert Methoden für das synchrone Empfangen von Low-Level-Eingabeereignissen:
    
* Tastatur: `OnKeyDown`, `OnKeyUp`
        
* Maus: `OnMouseMove`, `OnMouseButtonDown`, `OnMouseButtonUp`, `OnScroll`
        
* Gamepad: `OnGamepadAxis`, `OnGamepadButtonDown`, `OnGamepadButtonUp`
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um eine hochperformante, allokationsfreie und synchron verarbeitbare Eingabeschicht bereitzustellen.

* **Gründe für das Design**:
    
    * **Leistung & GC-Vermeidung**: Tastaturzustände werden in einem 128-Bit-Bitmasken-Layout (`ulong CurrentKeysLow`, `ulong CurrentKeysHigh`) gespeichert, was dynamische Allokationen vollständig vermeidet.
        
    * **Entkopplung**: Die Trennung über `IInputSink` stellt sicher, dass das zugrundeliegende Betriebssystem oder Fenster-Framework (z. B. GLFW, Win32) keine direkte Kenntnis über die internen Speicherstrukturen der Engine benötigt.
        
    * **Deterministische Frames**: Durch die Trennung von aktuellem Frame (`Current*`) und vorherigem Frame (`Previous*`) lassen sich Tastenänderungen (z. B. "Just Pressed") präzise auswerten.
        
    * **Minimierte Speicherallokationen**: Der Input-State verwendet wiederverwendbare Speicherstrukturen. Nach der Initialisierung entstehen im normalen Frame-Betrieb keine weiteren Heap-Allokationen.****

### ❓ Fehlerverhalten?

* Im `InputState` führt der Aufruf von `OnGamepadAxis` eine Bereichsprüfung für den Achsen-Index durch. Ist der Index ungültig (`(uint)index >= (uint)Axes.Length`), wird eine Warnung protokolliert und der Aufruf wird abgebrochen, ohne den Zustand zu verändern.
    
* Alle übrigen Methoden führen bitweise Operationen aus und behandeln keine expliziten Exceptions. Exceptions werden direkt an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputState` empfängt Signale über die `IInputSink`-Schnittstelle.
    
* **Tastatur**: Der Integer-Wert von `KeyCode` wird in einen 128-Bit-Bitmaskenbereich (aufgeteilt in Low- und High-`ulong`-Segment) übersetzt und per Bitwise-OR/AND gesetzt bzw. gelöscht.
    
* **Maus & Gamepad**: Maustasten und Gamepad-Knöpfe werden analog in 64-Bit-Bitmasken verwaltet. Relativbewegungen (`MouseDelta`, `ScrollDelta`) werden im aktuellen Frame akkumuliert.
    
* **Frame-Umschaltung**: `CommitFrame()` synchronisiert ausschließlich Zustände, die eine Frame-Historie benötigen. Persistente Werte wie `MousePosition` und aktuelle Gamepad-Achsen bleiben unverändert bestehen.
    

### ❓ Welche Prozesse führt sie aus?

1. **Signalerfassung**: Reagiert auf synchrone Aufrufe von `OnKeyDown`, `OnKeyUp`, `OnMouseMove`, etc., und aktualisiert die internen Datenfelder.
    
2. **CommitFrame**: Sichert `CurrentKeys*`, `CurrentMouseButtons` und `CurrentGamepadButtons` in `PreviousKeys*`, `PreviousMouseButtons` sowie `PreviousGamepadButtons` und setzt `MouseDelta` sowie `ScrollDelta` auf `Vec2D<float>.Zero`.
    
3. **EndFrame**: Reserviert für spätere Nachverarbeitungs-Pipelines.
    
4. **GetCurrentKey / GetPreviousKey**: Wertet über Inlining-Hilfsmethoden aus, ob eine Taste im aktuellen oder vorherigen Frame gedrückt war.
    
* **Was darf sie nicht tätigen?**: Sie darf keine eigenen Thread-Synchronisierungen durchführen und keine Speicherallokationen im Hauptloop erzeugen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Datensenke und Speicherbehälter für das gesamte Input-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung und Bereitstellung des aktuellen sowie vergangenen Eingabezustands.
        
    * Akkumulation von relativen Maus- und Scrollbewegungen innerhalb eines Frames.
        
    * Safe-Guarding gegen ungültige Gamepad-Achsen-Indizes.
        
    * Bereitstellung von hochperformanten bitweisen Abfragen für Tastaturzustände.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Auslesen von Betriebssystem-Events (Aufgabe des OS/Windowing-Layers).
        
    * Die logische Zuordnung von Eingaben zu Aktionen (Action Mapping / Input Binding).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `KeyCode`, `MouseButton`, `GamepadButton`
        
    * `Vec2D<float>` (Position & Delta)
        
    * `GamepadAxis` & `float` (Achsenwerte)
        
* **Output**:
    
    * Interne Bitmasken und Puffer (`CurrentKeysLow/High`, `PreviousKeysLow/High`, `MousePosition`, `MouseDelta`, `Axes`, etc.)
        
    * Boolscher Status über `GetCurrentKey` / `GetPreviousKey`.
        
* **Datenfluss**: 
    
    * Hardware-Events ➔ `IInputSink` ➔ `InputState` Bitmasken/Akkumulatoren ➔ `CommitFrame()` (History Snapshot) ➔ Zustand-Abfragen für Engine/Logik.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**: Der aktuelle Zustand besitzt keine Synchronisierung. Gleichzeitige Schreib- und Lesezugriffe müssen vom Besitzer des Input-Lifecycles verhindert oder extern synchronisiert werden.
    

### ❓ Hat es besondere Performance Regeln?

* **Allocation-Minimization**: Alle temporären Zustandsänderungen erfolgen über vorhandene Speicherstrukturen. Nach der Initialisierung werden keine zusätzlichen Speicherbereiche für normale Input-Events erzeugt.
    
* **Aggressive Inlining**: Hilfsmethoden wie `GetCurrentKey`, `GetPreviousKey` nutzen `[MethodImpl(MethodImplOptions.AggressiveInlining)]` für direkte Bitauswertungen ohne Overhead.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Instanziierung erfordert eine gültige `ILogger`-Instanz.
    
* `CommitFrame()` muss exakt einmal pro Frame-Tick vor dem Verarbeiten neuer Ereignisse aufgerufen werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante**: Das Tastatur-Bitmasken-Layout deckt genau 128 Bits ab (Index 0–63 in `Low`, Index 64–127 in `High`).
    
* **Garantie**: Achsenwerte außerhalb des zulässigen Indexbereichs führen nicht zu einer `IndexOutOfRangeException`, sondern werden abgefangen.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse bedient den **Frame-Lifecycle**:

1. `CommitFrame()`
    
    * Überträgt historischen Zustand
        
    * Löscht Frame-Deltas
        
2. Input Events
    
    * Hardware-Backend meldet Eingaben
        
3. Game Logic Queries
    
    * Systeme lesen aktuellen Input State
        
4. `EndFrame()`
    
    * Optionaler Erweiterungspunkt für zukünftige Verarbeitung
        

---

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt sicher, dass der Zustand zwischen zwei Frame-Ticks stabil bleibt und die zeitliche Differenz zwischen dem vorherigen und dem aktuellen Zustand exakt ausgewertet werden kann.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `CommitFrame()` nicht aufgerufen, werden `MouseDelta` und `ScrollDelta` unendlich weiter akkumuliert, und der historische Zustand (`Previous*`) wird nicht aktualisiert, wodurch Delta- und "Just Pressed"-Logiken fehlschlagen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Low-Level Device Events ➔ IInputSink Callbacks ➔ Bitmask Accumulation ➔ CommitFrame Snapshot ➔ Frame Logic Query

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Device[Input Devices / OS Layer] -->|Calls| Sink[IInputSink]
    Sink .-> State[InputState]
    
    subgraph Data Storage
        State -->|Stores 128-Bit| KeyMasks[Current / Previous Keys]
        State -->|Stores 64-Bit| MouseMasks[Current / Previous Mouse Buttons]
        State -->|Stores 64-Bit| GamepadMasks[Current / Previous Gamepad Buttons]
        State -->|Stores Fixed Array| AxesArray[float Axes]
        State -->|Stores Accumulators| Deltas[MouseDelta / ScrollDelta]
    end

    InputManager[InputManager / Frame Loop] -->|Calls| Commit[CommitFrame]
    Commit --> State
```

* **Interfaces**:
    
    * `IInputSink`
        
* **Klassen / Strukturen / Enums**:
    
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `Vec2D<float>`
        
    * `InputState`
        

---
