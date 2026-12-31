---
Datum: 28.08.2026
Siehe auch:
  - "[[InputState]]"
  - "[[KeyboardState]]"
  - "[[MouseState]]"
  - "[[GamepadState]]"
Tags:
  - Documentation
  - Module
  - Input
  - State
  - Axis
---

# 🧠 AxisState & IAxisState

Die Klasse `AxisState` und das zugehörige Interface `IAxisState` bilden die Zustandshaltung für analoge Gamepad-Achsen (z. B. Stick-Positionen, Trigger-Eingaben) innerhalb des Input-Systems der Engine. Sie verarbeiten eingehende Achsen-Events, speichern die aktuellen Werte in einem fest alloziierten Array und stellen diese über eine speichereffiziente `ReadOnlySpan<double>`-Schnittstelle bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Input.State.Axis`
        
    * **Implementierung**: `TKingEngine.Modules.Input.State.Axis`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um alle analogen Achsen-Eingaben von Gamepads zentral zu verarbeiten, abzusichern und abrufbar zu machen. Im Gegensatz zu diskreten Tasten (Bitmasken) ändern sich Achsenwerte kontinuierlich. `AxisState` garantiert den performanten Zugriff auf diese Fließkomma-Werte über `GamepadAxis`-Enums ohne Memory-Allokationen im laufenden Betrieb.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IAxisState` – *Hauptvertrag zur Bereitstellung der Achsensignale als Read-Only-Span sowie zur Steuerung des Frame-Lifecycles.*
        
    * `IAxisSink` – *Schnittstelle für analoge Achsen-Callbacks (`OnGamepadAxis`). Wird von `IAxisState` geerbt und von `AxisState` implementiert.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IAxisState`
Erbt von `IAxisSink`. Definiert das schreibgeschützte Property `Axes` (vom Typ `ReadOnlySpan<double>`) sowie die Frame-Lifecycle-Methoden `CommitFrame()` und `EndFrame()`.

##### `IAxisSink`
Definiert den Callback `OnGamepadAxis(GamepadAxis axis, double value)` zum Empfangen analoger Achsenänderungen.

### ❓ Warum wurde diese Architektur entschieden?

Es wurde ein **Fixed-Array mit Span-Exposure-Muster** gewählt.

* **Gründe für das Design:**
    
    * **`ReadOnlySpan<double>`:** Ermöglicht externen Systemen (wie der Action-Mapping-Engine) den Allokations- und Kopierfreien Lese-Zugriff auf alle Achsenwerte.
        
    * **Einmalige Allokation:** Das Array `axes` wird genau einmal im Konstruktor basierend auf `Enum.GetValues<GamepadAxis>().Length` alloziert.
        
    * **Index-Absicherung via Unsigned Boundary Check:** Der Index-Check `(uint)index >= (uint)axes.Length` prüft in einer einzelnen Anweisung sowohl Unterlauf (< 0) als auch Überlauf (>= Length), was fehlerhafte Enum-Gusswerte ohne Exception-Overhead sicher filtert und loggt.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebene `ILogger`-Instanz `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Ungültige Achsen-Indizes:** Wenn ein ungültiger `GamepadAxis`-Index an `OnGamepadAxis` übergeben wird, bricht die Methode ab, führt eine Warnung im `logger` aus und verhindert einen Out-of-Bounds-Crash.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Eingehende analoge Werte werden über `OnGamepadAxis` als `double` empfangen. Nach erfolgreicher Bereichsprüfung schreibt die Methode den Wert direkt in das interne Array `axes[(int)axis]`. Das Property `Axes` liefert eine schreibgeschützte Sicht (`ReadOnlySpan<double>`) auf dieses Array.

### ❓ Welche Prozesse führt sie aus?

1. **Initialization:** Ermittelt die Anzahl möglicher Achsen aus dem `GamepadAxis`-Enum, alloziert das interne Array, prüft das `ILogger`-Objekt und loggt die Initialisierung.
    
2. **OnGamepadAxis Event Handling:**
    * Konvertiert das Enum `GamepadAxis` in einen Ganzzahl-Index.
    * Prüft die Grenzen mittels `(uint)index >= (uint)axes.Length`.
    * Loggt eine Warnung bei ungültigem Index.
    * Aktualisiert den Wert in `axes[index]`.
    
3. **CommitFrame & EndFrame:** Derzeit als Leermethoden implementiert (Schnittstellen-Konformität für zukünftige Interpolation oder Frame-Glättung).
    
* **Was darf sie nicht tätigen?**: Sie verarbeitet keine digitalen Gamepad-Buttons (siehe `GamepadState`), keine Mauseingaben und führt keine Deadzone-Berechnungen durch (diese gehören in die Mapping-/Input-Processor-Schicht).
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwaltet die Achsenwerte stellvertretend für das übergeordnete `InputState`-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Speicherung der aktuellen analogen Werte aller Gamepad-Achsen.
        
    * Validierung eingehender Achsen-Indizes zum Schutz vor Out-of-Bounds-Zugriffen.
        
    * Bereitstellung der Daten über eine allokationsfreie `ReadOnlySpan<double>`-Schnittstelle.
        
* **Ausdrücklich nicht verantwortlich for**:
    
    * Deadzone-Filtering oder Verrechnung von Achsen-Smoothing (Raw-State).
        
    * Digitale Button-Status-Nachverfolgung.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` via Konstruktor.
        
    * `GamepadAxis axis` und `double value` in `OnGamepadAxis`.
        
* **Output**:
    
    * `ReadOnlySpan<double>` über die `Axes`-Eigenschaft.
        
* **Datenfluss**: Analoge Eingaben fließen über `OnGamepadAxis` ein, werden indiziert im Array gespeichert und stehen sofort ohne Latenz über `Axes` allen verarbeitenden Systemen zur Verfügung.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Maximale Performance bei hochfrequenten Achsenänderungen. Das Schreiben und Lesen erfolgt sequentiell auf dem Input-/Main-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationsfreies Auslesen über `ReadOnlySpan<double>`.
    
* Null Allokationen im laufenden Betrieb nach der Konstruktion.
    
* Branch-optimierter Boundary Check via Unsigned-Cast in `OnGamepadAxis`.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz muss dem Konstruktor übergeben werden.
    
* Das `GamepadAxis`-Enum muss kontinuierliche Indizes ab 0 aufweisen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Die Länge von `Axes` entspricht stets genau der Anzahl der Werte im `GamepadAxis`-Enum.
    
* **Invarianten**: Das interne Array `axes` wird nach der Initialisierung niemals neu alloziert oder in seiner Größe verändert.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lifecycle gliedert sich wie folgt:
    
    1. Update: kontinuierliches Überschreiben der Werten im `axes`-Array durch incoming `OnGamepadAxis`-Events.
        
    2. Commit/EndFrame: Lifecycle-Hook-Punkte für potentielle spätere Pipeline-Schritte (z. B. Vorberechnung von Achsendeltas).
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie hält stets die aktuellsten analogen Rohdaten aller Gamepad-Achsen im Speicher vor.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Da Achsen kontinuierliche Werte liefern und derzeit keine Deltas über `CommitFrame` zurückgesetzt werden müssen, behält das System schlicht den zuletzt geschriebenen Achsenwert bei.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm zeigt den Datenfluss der Achsenverarbeitung:

```mermaid
graph LR
    AxisEvt[OnGamepadAxis Input] -->|axis / value| Check{Boundary Check: uint index}
    Check -->|ungültig| LogWarn[Logger Warnung]
    Check -->|gültig| Store[axes index = value]
    Store --> Read[Axes ReadOnlySpan]

```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IAxisSink {
        <<interface>>
    }
    
    class IAxisState {
        <<interface>>
    }
    
    class AxisState
    
    class ILogger {
        <<interface>>
    }
    
    class GamepadAxis {
        <<enumeration>>
    }
    
    IAxisSink <|.. AxisState
    IAxisState <|.. AxisState
    
    AxisState --> ILogger : nutzt für Logging
    AxisState --> GamepadAxis : indiziert durch
```

* **Interfaces**:
    
    * `IAxisState`
        
    * `IAxisSink`
        
* **Enums**:
    
    * `GamepadAxis`
        
* **Klassen**:
    
    * `AxisState`
    
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        

---

## 📄 Weitere relevante Dokumentation

* `InputState` Systemdokumentation
    
* `IGamepadState` Schnittstellen-Spezifikation (für digitale Gamepad-Buttons)
    

---
