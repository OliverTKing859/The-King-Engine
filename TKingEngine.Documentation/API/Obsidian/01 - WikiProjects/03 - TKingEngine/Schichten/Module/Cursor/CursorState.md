---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[CursorDeviceManager]]"
  - "[[CursorFacade]]"
  - "[[CursorManager]]"
  - "[[CursorAPI]]"
Tags:
  - Documentation
  - Module
  - Cursor
  - State
---

# 🧠 CursorState & ICursorState

Die Klasse `CursorState` und das zugehörige Interface `ICursorState` bilden den zentralen Logik- und Zustandscontainer für die Verwaltung des aktiven Cursor-Modus sowie für die Begrenzung der Cursor-Position innerhalb des Anwendungsfensters. Sie koordinieren das Zusammenspiel zwischen den Subsystemen für Input, Fensterverwaltung und Cursor-Gerätesteuerung.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Cursor.State`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Cursor.State`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.State`
        
    * **Verwendete Abstraktionen**: `ICursorState`, `ILogger`, `IInputMouseState`, `IWindowContext`, `IWindow`, `ICursorDeviceControl`, `IMouseDeltaControl`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um den aktuellen Betriebsmodus des Cursors (`CursorMode`) zu halten und die damit verbundenen Reaktionen (Zustandsänderung am physischen Gerät, Zurücksetzen von Maus-Deltas bei Moduswechsel und die Begrenzung der Mausposition bei eingegrenzten Modi) zentral zu steuern und auszuführen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Unterklassenabhängigkeiten: Nicht relevant (Klasse ist als `sealed` deklariert).
        
* **Verträge / Schnittstellen**:
    
    * `ICursorState` – *Hauptvertrag für den internen Zustand der Cursor-Modus-Steuerung und Begrenzung.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorState`
Definiert Methoden zum Setzen (`SetCursorMode`) und Abfragen (`GetCursorMode`) des aktiven `CursorMode` sowie die Methode `ApplyConfinement()` zur Ausführung der Cursor-Eingrenzung auf Fenstergrenzen.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **State- und Orchestration-Muster**: Der Zustand des Cursors wird von den Systemen entkoppelt, die die physischen Ausführungen vornehmen.

* **Warum wurde diese Umgesetzt?**:
    
    * **Entkopplung & Vermeidung von Bewegungssprüngen:** Beim Ändern des Cursor-Modus springt die Cursor-Position häufig auf Betriebssystemebene. Durch die Einbindung von `IMouseDeltaControl` wird das akkumulierte Maus-Delta direkt zurückgesetzt, um fehlerhafte Bewegungssignale (Delta-Spikes) zu verhindern.
        
    * **Bedarfsgesteuerte Korrektur:** Die Begrenzung der Position (`ApplyConfinement`) wird nur aktiv angewendet, wenn sich der Cursor außerhalb der Grenzen des Fensters befindet, was unnötige Positionssetzungs-Aufrufe vermeidet.
        
* **Hätte es alternativen gegeben?**:
    
    * Directe Ausführung im Window- oder Input-Subsystem: Hätte zu starker Kopplung zwischen Fensterevents und Input-Lifecycle geführt.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn eine der übergebenen Schnittstellen (`logger`, `mouseState`, `windowContext`, `window`, `deviceControl`, `deltaControl`) `null` ist, wirft die Klasse eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(...)`).
    
* **Fehlerbehandlung:** Methoden enthalten keine expliziten `try-catch`-Blöcke. Fehler bei der Interaktion mit Subsystemen (z.B. Ungültiges Window oder Device-Fehler) werden an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse speichert den aktuellen Modus im privaten Feld `currentMode` (Standard: `CursorMode.Visible`). Bei Aufruf von `SetCursorMode` wird das Feld aktualisiert, der Modus an `deviceControl` übermittelt und über `deltaControl` das Maus-Delta zurückgesetzt. Bei `ApplyConfinement` liest die Klasse die aktuelle Mausposition und die Fenstergröße aus. Liegt die Position außerhalb der Fenstergrenzen `[0, size.X]` bzw. `[0, size.Y]`, wird die geklemmte Position über `deviceControl.ConstrainPosition` neu gesetzt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert alle Abhängigkeiten auf `null` und speichert diese schreibgeschützt ab.
    
2. **SetCursorMode Process:** Speichert den Modus, leitet diesen an das Backend-Gerät (`deviceControl.SetMode`) weiter, setzt das Maus-Delta (`deltaControl.MouseDeltaControl()`) zurück und loggt die Zustandsänderung.
    
3. **ApplyConfinement Process:** Prüft den aktuellen Modus. Ist dieser `Confined` oder `ConfinedHidden`, werden `mouseState.Position` und `window.Size` abgerufen, mittels `Math.Clamp` korrigiert und bei Positionsunterschied an `deviceControl.ConstrainPosition` übergeben.
    
* **Was darf sie nicht tätigen?**: Sie darf den Cursor nicht begrenzen, wenn der Modus ungleich `Confined` oder `ConfinedHidden` ist. Sie darf Fenstergrenzen oder Input-States nicht selbst modifizieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie nimmt Orchestrierungsaufgaben für das übergeordnete Cursor-Subsystem wahr.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Halten des aktuellen `CursorMode`.
        
    * Weiterleiten von Modus-Änderungen an die Steuerungsebene des physischen Geräts.
        
    * Verhindern von Maus-Delta-Sprüngen bei Moduswechseln.
        
    * Fristgerechte Prüfungen und Ausführung der Cursor-Begrenzung am Fensterrand.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Auslesen der Hardware-Mausposition vom Betriebssystem.
        
    * Das Rendern oder Verstecken des visuellen Cursors auf Low-Level-Ebene.
        
    * Die direkte Verwaltung der Fenstergröße.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger`
        
    * `IInputMouseState mouseState` (liefert `Vec2F<double>` als `Position`)
        
    * `IWindowContext windowContext`
        
    * `IWindow window` (liefert Fensterdimensionen als `Size`)
        
    * `ICursorDeviceControl deviceControl`
        
    * `IMouseDeltaControl deltaControl`
        
    * `CursorMode cursorMode` (via `SetCursorMode`)
        
* **Output**:
    
    * `CursorMode` (via `GetCursorMode()`)
        
    * `Vec2F<double>` (Korrekturposition an `deviceControl.ConstrainPosition`)
        
* **Datenfluss**: Parameter zur Modussteuerung gelangen über `SetCursorMode` hinein und werden an das Gerätesystem propagiert. Bei der Eingrenzung fließen die Koordinaten aus `mouseState` und `window` zusammen, werden verarbeitet und bei Bedarf korrigiert an `deviceControl` übermittelt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Es existieren keine Synchronisationsmechanismen für den parallelen Zugriff.
    
* **Warum ist dieses Verhalten so?**: Cursor-Zustände und Fensterevents werden deterministisch im Haupt- bzw. Engine-Update-Thread verarbeitet.
    

### ❓ Hat es besondere Performance Regeln?

* `ApplyConfinement` führt Berechnungen durch und ruft `deviceControl.ConstrainPosition` nur dann auf, wenn der Cursor tatsächlich die Fenstergrenzen überschreitet (`clampedX != pos.X || clampedY != pos.Y`).
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Sämtliche im Konstruktor geforderten Abstraktionen müssen als valide Instanzen bereitgestellt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Der zurückgegebene Modus entspricht stets dem zuletzt über `SetCursorMode` gesetzten Wert.
    
* **Invarianten**: Alle Referenzen zu den Zielsystemen bleiben über die gesamte Lebensdauer des `CursorState`-Objekts unverändert bestehen.
    
* **Regeln**: `SetCursorMode` setzt bei jedem Moduswechsel das Maus-Delta zurück.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Setup Phase:** Instanziierung im Zuge der Subsystem-Initialisierung.
    
2. **Frame Update Phase:**
    
    * `SetCursorMode()` (Bei Eintreten von Moduswechsel-Events)
        
    * `ApplyConfinement()` (Regelmäßiger Aufruf innerhalb der Frame-/Update-Pipeline)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie sorgt in jedem Update-Zyklus dafür, dass der Cursor bei entsprechenden Betriebsmodi innerhalb des Anwendungsfensters gehalten wird und bereinigt Bewegungsdaten bei Systemzustandsänderungen.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `ApplyConfinement()` nicht im Cycle ausgeführt, kann der Cursor im eingegrenzten Modus das Fenster verlassen. Wird `SetCursorMode` übergangen, verbleibt das physische Gerät im alten Zustand.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph TD
    Input[App / Logic Pipeline] -->|SetCursorMode| CS[CursorState]
    CS -->|SetMode| Dev[ICursorDeviceControl]
    CS -->|MouseDeltaControl| Delta[IMouseDeltaControl]
    
    Loop[Frame Cycle] -->|ApplyConfinement| CS
    CS -->|Get Position| MS[IInputMouseState]
    CS -->|Get Size| Win[IWindow]
    
    CS -->|Clamp Position| Check{Out of Bounds?}
    Check -->|Yes| Dev
    Check -->|No| Skip[No Teleport]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    class ICursorState {
        <<interface>>
        +SetCursorMode(CursorMode) void
        +GetCursorMode() CursorMode
        +ApplyConfinement() void
    }
    
    class CursorState {
        -ILogger logger
        -IInputMouseState mouseState
        -IWindowContext windowContext
        -IWindow window
        -ICursorDeviceControl deviceControl
        -IMouseDeltaControl deltaControl
        -CursorMode currentMode
        +CursorState(...)
        +SetCursorMode(CursorMode) void
        +GetCursorMode() CursorMode
        +ApplyConfinement() void
    }
    
    class ICursorDeviceControl {
        <<interface>>
    }
    
    class IMouseDeltaControl {
        <<interface>>
    }
    
    class IInputMouseState {
        <<interface>>
    }
    
    class IWindow {
        <<interface>>
    }
    
    ICursorState <|.. CursorState
    CursorState --> ICursorDeviceControl
    CursorState --> IMouseDeltaControl
    CursorState --> IInputMouseState
    CursorState --> IWindow
```

* **Interfaces**:
    
    * `ICursorState`
        
    * `IInputMouseState`
        
    * `IWindowContext`
        
    * `IWindow`
        
    * `ICursorDeviceControl`
        
    * `IMouseDeltaControl`
        
* **Enums**:
    
    * `CursorMode`
        
* **Klassen**:
    
    * `CursorState`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        

## 📄 Weitere relevante Dokumentation

* `ICursorState` API-Dokumentation
    
* `ICursorDeviceControl` Spezifikation
    
* `IInputMouseState` Dokumentation
      

---
