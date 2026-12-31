---
Datum: 26.07.2026
Siehe auch:
  - "[[RuntimeRegistry]]"
tags:
  - Core
  - Documentation
  - Engine
  - Time
  - TKE
---

# ⏱️ Zeitverwaltung: Engine-Time-Manager & Schnittstellen

Die Klasse `EngineTimeManager` und ihre Schnittstellen (`ITime`, `IFixedTime`, `IFrameTime`, `ITimeUpdater`) bilden die zentrale Zeitsteuerung der Engine. Sie verknüpfen variable Frame-Zeiten für die visuelle Darstellung mit deterministischen Festschritt-Simulationen (Fixed Ticks) und bieten Mechanismen gegen Timing-Instabilitäten (wie Debugger-Pausen oder "Spiral-of-Death").

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions` / `Core`
    
* **Namespace**:
    
    * Schnittstellen: `TKingEngine.Abstractions.Core.Time`
        
    * Implementierung: `TKingEngine.Core.Time`
        

### ❓ Warum existiert diese Klasse?

Die Interfaces und die ausführende Klasse kapseln die Logik zur Zeitmessung und Akkumulation. Sie ermöglichen es der Engine, Render-Frames mit variablen Bildwiederholraten auszuführen, während physikalische und gameplay-relevante Schritte deterministisch in festen Intervallen (`FixedDeltaTime`) berechnet werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
      
    * `ITime` – *Öffentlicher Vertrag für variable Frame-Zeiten (`DeltaTime`, `UnscaledDeltaTime`).*
        
    * `IFixedTime` – *Öffentlicher Vertrag für deterministische Festschritte (`FixedDeltaTime`, `ConsumeFixedTicks()`, `GetInterpolationAlpha()`).*
        
    * `IFrameTime` – *Öffentlicher Vertrag für synchrone Frame-Indizes (`FrameID`).*
        
    * `ITimeUpdater` – *Interne Steuerungsschnittstelle für Treiber-Loops (`BeginFrame()`, `Reset()`).*
        
* **Klasseneigenschaften**:
      
    * `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Durch die Aufteilung in getrennte Schnittstellen (`ITime`, `IFixedTime`, `IFrameTime`, `ITimeUpdater`) erhalten konsumierende Module (z. B. Gameplay-Systeme oder Renderer) nur Lesezugriff auf die für sie relevanten Zeitwerte. Die schreibenden Methoden (`BeginFrame`, `Reset`) sind im Schnittstellendesign für den Steuerungsloop isoliert (`ITimeUpdater`).

* **Alternativen (Entscheidung)**: Ein monolithisches Zeitobjekt mit frei schreibbaren Properties wurde verworfen, um unerwünschte Manipulationen von Zeitwerten außerhalb des Haupt-Loops zu verhindern.
    

### ❓ Fehlerverhalten?

Die Klasse verwendet das **Fail-Fast-Prinzip** und validiert ungültige Eingaben bereits beim Eintritt:

* Der Konstruktor löst eine `ArgumentOutOfRangeException` aus, wenn `fixedDeltaTime` kleiner oder gleich `0` ist. Dadurch werden Divisionen durch `0` sowie ungültige Festschritt-Konfigurationen verhindert.
    
* `BeginFrame(double rawDeltaTime)` löst eine `ArgumentOutOfRangeException` aus, wenn eine negative Deltazeit übergeben wird. Negative Zeitwerte stellen einen Fehler des aufrufenden Systems dar und werden daher nicht stillschweigend akzeptiert.
    

Zusätzlich bereinigt die Klasse Timing-Extrema automatisch. Wenn durch Systemauslastung oder Debugger-Pausen extrem hohe Zeitwerte (`rawDeltaTime`) übergeben werden, deckelt `EngineTimeManager` diese auf maximal $0.25$ Sekunden (`MaxDeltaTime`), um die Begrenzung der maximalen Simulationsaufholung nach langen Pausen sicherzustellen.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `EngineTimeManager` sammelt die vom Fenstersystem gemessene Verstreich-Zeit (`rawDeltaTime`) in einem internen Akkumulator (`accumulator`). In jedem Frame gibt `ConsumeFixedTicks()` in Schritten von `FixedDeltaTime` an, wie viele Festschritte nachgeholt werden müssen. Der verbleibende Restwert im Akkumulator liefert über `GetInterpolationAlpha()` das genaue Verhältnis zur Glättung visueller Rendervorgänge.

### ❓ Welche Prozesse führt sie aus?

1. **`BeginFrame`(`double rawDeltaTime`)**:
    
    * Validiert, dass `rawDeltaTime` nicht negativ ist.
        
    * Begrenzt den Wert von `rawDeltaTime` auf maximal $0.25$ Sekunden (`MaxDeltaTime`).
        
    * Setzt `DeltaTime` und `UnscaledDeltaTime` auf diesen Wert.
        
    * Inkrementiert `FrameID` um $1$.
        
    * Addiert das gedrosselte Delta zum internen `accumulator`.
        
2. **`ConsumeFixedTicks()`**:
        
    * Prüft in einer Schleife, ob der `accumulator` mindestens `FixedDeltaTime` groß ist.
        
    * Zieht pro Schritt `FixedDeltaTime` ab, erhöht den globalen `TickCount` und gibt die Anzahl abgearbeiteter Ticks zurück.
        
    * Bricht ab, sobald `MaxTicksPerFrame` ($5$ Ticks) erreicht sind, um eine Überlastungsschleife ("Spiral of Death") zu verhindern.
        
3. **`GetInterpolationAlpha()`**:
    
    * Rechnet $\text{alpha} = \frac{\text{accumulator}}{\text{FixedDeltaTime}}$ aus, um einen Wert im Bereich $[0, 1]$ für das Zwischenrahmen-Rendering zu liefern.
        
4. **`Reset()`**:
    
    *  Setzt `DeltaTime`, `UnscaledDeltaTime`, `FrameID`, `TickCount` und `accumulator` auf $0$ zurück.
        
* **Was darf sie nicht tätigen?**: Sie führt selbst keine Spiellogik, Physiksimulationen oder Renderaufrufe aus.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verarbeitet mathematisch reine Zeitwerte für den gesamten Engine-Loop.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Exakte Zeitmessung und Bereitstellung variabler Deltazeiten.
        
    * Akkumulation realer Zeit in diskrete `FixedDeltaTime`-Inkremente.
        
    * Schutz der Treiberschleife vor unendlichen Festschritt-Schleifen (`MaxTicksPerFrame`).
        
    * Berechnung des visuellen Interpolationsfaktors `alpha`.
        
    * Inkrementierung von `FrameID` und `TickCount`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das eigentliche Erfassen der Systemzeit über native Treiber (Verantwortung des `IWindowHost` / `EngineLoop`).
        
    * Das Aufrufen von `Update()` oder `FixedUpdate()` auf Komponenten (Verantwortung von `EngineLoop`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `rawDeltaTime` (`double`) via `BeginFrame`.  *(muss ≥ 0 sein).*
        
    * Konfigurationswert `fixedDeltaTime` (`double`) im Konstruktor (muss > 0 sein; Standard: $\frac{1}{60} \approx 0.01667 \text{ s}$).
        
* **Output**:
    
    * `DeltaTime` & `UnscaledDeltaTime` (`double`).
        
    * `FixedDeltaTime` (`double`).
        
    * `FrameID` & `TickCount` (`ulong`).
        
    * Anzahl konsumierter Ticks (`int`) via `ConsumeFixedTicks()`.
        
    * Interpolationsfaktor (`double`) via `GetInterpolationAlpha()`.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden führen reine Gleitkomma-Arithmetik durch. Es entstehen keinerlei Heap-Allokationen (GC-frei).
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `FixedDeltaTime` muss ein Wert $> 0$ sein (Standard ist $\frac{1}{60}$ Sekunden für $60 \text{ Hz}$).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Festschritt-Garantie**: Ein Konsum-Schritt reduziert den Akkumulator stets exakt um den Betrag `FixedDeltaTime`.
    
* **Spiral-of-Death Schutz**: Pro `ConsumeFixedTicks()`-Aufruf werden niemals mehr als `MaxTicksPerFrame` ($5$) Ticks verarbeitet.
    
* **Deltazeit-Abdeckelung**: `DeltaTime` überschreitet niemals den Schwellenwert von $0.25$ Sekunden.
    
* **Konfigurationsgarantie**: `FixedDeltaTime` ist stets größer als `0`.
    
* **Zeitgarantie**: `rawDeltaTime` kann niemals negativ verarbeitet werden.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Der `EngineTimeManager` arbeitet im Takt der Schleifen-Phasen des `EngineLoop`:

1. **Frame Start**: `ITimeUpdater.BeginFrame(rawDelta)` ➔ Zeit addieren, `FrameID` erhöhen.
    
2. **Fixed Simulation Loop**: `IFixedTime.ConsumeFixedTicks()` ➔ Ticks schrittweise verbrauchen.
    
3. **Render Step**: `IFixedTime.GetInterpolationAlpha()` ➔ Restzeit als Alpha für flüssige Interpolation abfragen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie ist das zeitliche Metronom der Engine, das Rohzeiten in verlässliche Frame- und Physiktakte übersetzt.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne `BeginFrame()` verbleiben die Deltazeiten bei $0$, der `accumulator` wird nicht gefüllt, es werden keine Festschritte konsumiert und Objekte in der Spielwelt bewegen sich nicht.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
[Window / EngineLoop (rawDeltaTime)] ➔ ITimeUpdater.BeginFrame ➔ [EngineTimeManager Accumulator] ➔ IFixedTime.ConsumeFixedTicks ➔ [Fixed Ticks Loop]
                                                                                               ➔ IFixedTime.GetInterpolationAlpha ➔ [Render Interpolation]

```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Driver[EngineLoop / Driver] -->|1 BeginFrame rawDeltaTime| TimeUpdater[ITimeUpdater Interface]
    TimeUpdater -->|implementiert| Manager[EngineTimeManager]

    Manager -->|2 ITime| GameplayVariable[Gameplay / Update Logik]
    Manager -->|3 IFixedTime.ConsumeFixedTicks| PhysicsLoop[Physics / FixedUpdate Logik]
    Manager -->|4 IFixedTime.GetInterpolationAlpha| RenderPipeline[Render Engine]
    Manager -->|5 IFrameTime| Subsystems[Subsystem Caches & Profiler]

    subgraph Schnittstellen
        ITime
        IFixedTime
        IFrameTime
        ITimeUpdater
    end

Manager -.->|implementiert| ITime
Manager -.->|implementiert| IFixedTime
Manager -.->|implementiert| IFrameTime
Manager -.->|implementiert| ITimeUpdater

```

* **Interfaces**:
    
    * `ITime`
        
    * `IFixedTime`
        
    * `IFrameTime`
        
    * `ITimeUpdater`
        

---
