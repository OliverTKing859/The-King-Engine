---
Datum: 31.07.2026
Siehe auch:
  - "[[CursorBackend]]"
  - "[[SNCursorBackend]]"
  - "[[SNCursorConverter]]"
Tags:
  - Documentation
  - Infrastructure
  - Cursor
---

# 🖱️ SilkNetCursorDevice & ICursorDevice

Die Schnittstelle `ICursorDevice` und die zugehörige Implementierung `SilkNetCursorDevice` bilden die Low-Level-Hardwareabstraktion für die Manipulation des Systemcursors innerhalb des Input- und Cursor-Systems der TKingEngine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Cursor.API.SilkNet.Device`
        

### ❓ Warum existiert diese Klasse?

`ICursorDevice` definiert den Abstraktionsvertrag zwischen der High-Level-Statusverwaltung des Cursors und den konkreten Grafik-/Input-Backends (z. B. Silk.NET, GLFW, SDL). `SilkNetCursorDevice` dient ausschließlich als Hardware-Backend zum Anwenden bereits aufbereiteter Cursoroperationen auf Silk.NET.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `ICursorDevice` – *Hardware-Ebene-Abstraktionsvertrag für die Cursor-Manipulation.*
        
    * `IInput` – *Input-System-Schnittstelle zur Unterdrückung von Delta-Sprüngen (`DeltaPositionReset`).*
        
    * `IMouse` – *Silk.NET-Hardware-Maus-Schnittstelle.*
        

* **Klasseneigenschaften**:
    
    * `internal sealed` (Die Klasse `SilkNetCursorDevice` kann nicht vererbt und außerhalb der Assembly nicht instanziiert werden).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorDevice`

* `SetMode(CursorMode cursorMode)` – *Wendet den angeforderten Cursormodus direkt auf den Hardware-Cursor an.*
    
* `ConstrainPosition(Vec2D<double> position)` – *Teleportiert den Hardware-Cursor an eine spezifische Bildschirmkoordinate.*
    

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um High-Level-Zustandslogik und Grenzenprüfungen strikt im Engine-Domain-Bereich zu belassen, während Backend-spezifische Schreibzugriffe auf die Hardware abgetrennt werden.

**Gründe für das Design:**
    
* **Entkopplung:** Die Engine bleibt unabhängig von konkreten Windowing-Bibliotheken wie Silk.NET.
    
* **Delta-Kontrolle:** Bei Cursormodus-Änderungen oder Teleportationen entstehen hardwarebedingt plötzliche Maussprünge. Durch das direkte Zurücksetzen des Delta-Werts über `IInput.DeltaPositionReset()` wird unerwünschtes Verhalten in der Spiellogik verhindert.
    

### ❓ Fehlerverhalten?

* Wenn das `IMouse`-Objekt `null` ist, brechen die Methoden `SetMode` und `ConstrainPosition` frühzeitig ohne Exception ab (`if (mouse is null) return;`).
    
* Hardware-Exceptions werden nicht abgefangen und an den Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`SilkNetCursorDevice` nimmt Befehle zur Änderung des Cursormodus oder der Cursorposition entgegen, übersetzt Engine-Typen in Silk.NET-Typen, wendet sie auf das `IMouse`-Objekt an und ruft anschließend `deltaControl.DeltaPositionReset()` auf.

### ❓ Welche Prozesse führt sie aus?

1. **SetMode:**
    
    * Überprüft, ob `mouse` vorhanden ist.
        
    * Übergibt den `EngineCursorMode` an `CursorConverter`.
        
    * Wendet anschließend den zurückgegebenen `SilkCursorMode` auf `IMouse` an.
        
    * Setzt `mouse.Cursor.CursorMode`.
        
    * Ruf `deltaControl.DeltaPositionReset()` auf, um Delta-Spikes zu verhindern.
        
2. **ConstrainPosition:**
    
    * Überprüft, ob `mouse` vorhanden ist.
        
    * Konvertiert die `Vec2D<double>`-Position in eine Silk.NET `System.Numerics.Vector2`.
        
    * Setzt `mouse.Position`.
        
    * Ruft `deltaControl.DeltaPositionReset()` auf.
        
3. **ToSilkCursorMode (Enum-Mapping):**
    
    * `EngineCursorMode.Visible` $\rightarrow$ `SilkCursorMode.Normal`
        
    * `EngineCursorMode.Hidden` $\rightarrow$ `SilkCursorMode.Hidden`
        
    * `EngineCursorMode.Locked` $\rightarrow$ `SilkCursorMode.Disabled`
        
    * `EngineCursorMode.Confined` $\rightarrow$ `SilkCursorMode.Normal`
        
    * `EngineCursorMode.ConfinedHidden` $\rightarrow$ `SilkCursorMode.Hidden`
        
    * Standardfall $\rightarrow$ `SilkCursorMode.Normal`
        

* **Was darf sie nicht tätigen?**: Sie darf keine Boundary-Checks, Zustandstracking oder High-Level-Spiellogik ausführen.
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Low-Level-Hardware-Schreibfunktionen für die Cursor-Verwaltung aus.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Anwenden plattformkompatibler Cursorzustände auf die Silk.NET-Hardware.
        
    * Ausführen von Mausteleporten auf der Silk.NET `IMouse`-Schnittstelle.
        
    * Auslösen des Delta-Resets im Input-System nach Positions- oder Modusänderungen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * High-Level-Cursor-State-Management und Logik.
        
    * Validierung von Bildschirmgrenzen oder Koordinaten-Constraints.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `EngineCursorMode cursorMode` über `SetMode()`.
        
    * `Vec2D<double> position` über `ConstrainPosition()`.
        
    * `IMouse? mouse` und `IInput deltaControl` über den Konstruktor.
        
* **Output**:
    
    * Keine direkten Rückgabewerte (`void`).
        
    * Zustandsänderungen auf der Silk.NET `IMouse`-Hardwareinstanz.
        
* **Datenfluss**: Parameter gelangen von High-Level-Cursor-Systemen in die Methoden, werden ggf. konvertiert, an die Silk.NET-Hardware übermittelt und lösen ein Signal an `IInput` aus.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit thread-sicher.
    
* Muss auf dem Thread ausgeführt werden, auf dem die Silk.NET-Input-Verarbeitung und der Windowing-Kontext laufen.
    

### ❓ Hat es besondere Performance Regeln?

* Die Methoden führen ausschließlich direkte Hardware-Schreibzugriffe und einen Delta-Reset aus. Es entstehen keine Heap-Allokationen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert eine gültige `IInput`-Instanz im Konstruktor.
    
* `IMouse` kann `null` sein, führt dann aber dazu, dass Befehle wirkungslos bleiben.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Nach jeder Cursoränderung (Modus oder Position) wird garantiert `deltaControl.DeltaPositionReset()` aufgerufen, sofern `mouse` nicht `null` ist.
    

---

## 🩷 Cycle

* Nicht relevant.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Ablauf der Befehlsweitergabe und der Unterdrückung von Delta-Spikes:

CursorManager -> CursorConverter -> ICursorDevice -> SilkNetCursorDevice -> IMouse

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph High-Level Engine
        EngineSystem[Cursor Management / State Logic]
    end

    subgraph Abstraction Layer
        ICursorDevice[ICursorDevice Interface] .-> SilkNetCursorDevice[SilkNetCursorDevice]
    end

    subgraph Hardware Backend
        SilkNetCursorDevice -->|1. Setzt Modus/Position| IMouse[Silk.NET IMouse]
        SilkNetCursorDevice -->|2. DeltaPositionReset| IInput[IInput Service]
    end

    EngineSystem --> ICursorDevice
```

* **Interfaces**:
    
    * `ICursorDevice`
        
    * `IInput`
        
    * `IMouse`
        
* **Enums & Typen**:
    
    * `CursorMode`
        
    * `Vec2D<T>`
          

---
