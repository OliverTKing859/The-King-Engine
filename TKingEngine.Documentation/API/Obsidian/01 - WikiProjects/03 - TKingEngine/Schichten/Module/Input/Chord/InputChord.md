---
Datum: 29.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDeviceManager]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputState]]"
  - "[[InputAPI]]"
Tags:
  - Documentation
  - Module
  - Input
  - Chord
---

# 🎵 InputToken & InputChord

Die Werttypen `InputToken` und `InputChord` bilden das Fundament der Eingabe-Komposition innerhalb der Input-Pipeline. Sie repräsentieren atomare Hardware-Signale sowie zusammengesetzte Eingabe-Kombinationen (z. B. Tastenkombinationen wie `Strg + Shift + A`).

---

## 🏗️ Architektur

### ❓ Wo befinden sich diese Typen?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * `InputToken`: `TKingEngine.Modules.Input.Composition.Token`
        
    * `InputChord`: `TKingEngine.Modules.Input.Composition.Chord`
        
* **Verwendete Abstraktionen**: `readonly record struct`
    

### ❓ Warum existieren diese Typen?

* **`InputToken`**: Kapselt ein physisches Eingabesignal (Geräte-Kategorie + gerätespezifischer Integer-Code) in einen unveränderlichen, einheitlichen Identifikator.
    
* **`InputChord`**: Verarbeitet ein oder mehrere `InputToken`-Instanzen zu einer logischen Eingabekombination. Es unterscheidet strikt zwischen **Modifier-Tokens** (vorangestellte Tasten/Buttons) und dem **Primary-Token** (auslösendes Hauptsignal) und sortiert Modifier deterministisch.
    

### ❓ Welche Beziehungen haben die Typen zu anderen Klassen?

* **Verwendete Typen**:
    
    * `InputDeviceType` – *Enum zur Kategorisierung der Gerätequelle (Keyboard, Mouse, Gamepad).*
        
    * `InputActionType` – *Enum zur Definition des Trigger-Verhaltens (z. B. Press, Release, Hold) des Primary Tokens.*
        
* **Abhängige Subsysteme**:
    
    * `IInputAnalyzer` – *Nutzt `InputChord` zur Abgleichung von aktiven Eingabezuständen mit registrierten Actions.*
        
* **Klasseneigenschaften**:
    
    * Beide Typen sind `internal readonly record struct`.
        
    * Garantiert Allokationsfreiheit (Value-Type-Semantik auf dem Stack bei direkter Nutzung) und immutables Verhalten.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktionieren die Typen?

```mermaid
graph LR
    Sub[Input Array: CTRL + SHIFT + A] --> ChordInit[InputChord Constructor]
    ChordInit --> Split[Split Array]
    Split --> Modifiers[Modifiers: CTRL, SHIFT]
    Split --> Primary[Primary Token: A]
    Modifiers --> Sort[Deterministic Sort: Compare]
    Sort --> Rebuild[Rebuilt Array: Modifiers + Primary]
```

#### 1. `InputToken`

Speichert zwei Werte:

* `Device`: Die Hardware-Kategorie (`InputDeviceType`).
    
* `Code`: Der gerätespezifische Tasten- oder Achsen-Code (`int`).
    

#### 2. `InputChord`

Beim Konstruieren eines Chords aus einem Array/Params von `InputToken`:

* Das **letzte Element** des übergebenen Arrays wird **immer** als `PrimaryToken` festgelegt.
    
* Alle **vorherigen Elemente** werden als `ModifierTokens` behandelt.
    
* Die Modifier-Tokens werden über die interne `Compare`-Methode **deterministisch sortiert** (erst nach `Device`, dann nach `Code`).
    
* Das interne Array speichert die sortierten Modifier gefolgt vom `PrimaryToken` an letzter Stelle.
    

### ❓ Fehlerverhalten & Randfälle?

* **Leeres Token-Array:** Wird `null` oder ein leeres Array an den `InputChord`-Konstruktor übergeben, initialisiert sich `tokens` als leeres Array (`Array.Empty<InputToken>()`). `PrimaryToken` liefert in diesem Fall `default`.
    
* **Single-Token-Chord:** Wird nur 1 Token übergeben, entfällt das Sortieren. Das Token ist direkt `PrimaryToken`, `ModifierTokens` ist leer (`ReadOnlySpan<InputToken>.Empty`), und `IsCombo` ist `false`.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhaltnis und welche Performance-Regeln gelten?

* **Thread-Sicherheit**: Da beide Typen als `readonly record struct` vollständig unveränderlich (immutable) sind, sind sie von Natur aus **thread-sicher**.
    
* **Zero-Allocation Spans**: `InputChord` stellt die Eigenschaften `Tokens` und `ModifierTokens` als `ReadOnlySpan<InputToken>` bereit. Dies ermöglicht den Zugriff auf die internen Daten in Hot-Loops ohne Heap-Allokationen oder Kopier-Overhead.
    
* **Deterministischer Vergleich**: Durch das automatische Sortieren der Modifier bei der Konstruktion sind zwei Chords mit identischen Modifiern (unabhängig von deren ursprünglicher Reihenfolge bei der Eingabe) strukturell identisch.
    

## 📂 Verweise & Verbindungen

```mermaid
classDiagram
    
    class InputToken {
        <<struct>>
    }
    
    class InputChord {
        <<struct>>
    }
    
    class InputDeviceType {
        <<enumeration>>
    }
    
    class InputActionType {
        <<enumeration>>
    }
    
    InputToken --> InputDeviceType : besitzt
    InputChord *-- "1..N" InputToken : enthält
    InputChord --> InputActionType : definiert
```

* **Enums**:
    
    * `InputDeviceType`
        
    * `InputActionType`
        
* **Structs**:
    
    * `InputToken`
        
    * `InputChord`
        

---
