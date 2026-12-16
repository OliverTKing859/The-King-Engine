---
Datum: 29.08.2026
Siehe auch:
  - "[[SNInputDevice]]"
  - "[[SNKeyboardDevice]]"
  - "[[SNGamepadDevice]]"
  - "[[InputBackendSubsystem]]"
  - "[[SNInputBackend]]"
  - "[[SNInputConverter]]"
tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Device
  - Mouse
---

# 🖱️ SilkNetMouseDevice

Die Klasse `SilkNetMouseDevice` ist eine gerätespezifische Eingabekomponente der Engine-Infrastruktur. Sie übersetzt native Mausevents der Silk.NET-Bibliothek in einheitliche Engine-Signale für Mauszeiger-Bewegung, relativen Delta-Versatz, Maustasten und Scrollrad-Aktionen und leitet diese ereignisbasiert an ein registriertes `IInputSink` weiter.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Input.API.SilkNet`
    
* **Namespace**: 
    
    * `TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse`
        
* **Verwendete Abstraktionen**:
    
    * `SilkNetInputDevice` (Basisklasse)
        
    * `IMouseDeltaReset` (Schnittstelle)
        
    * `IInputSink` (Ziel-Schnittstelle für Events)
        
    * `IInputContext` & `IMouse` (Silk.NET Abstraktionen)
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Bindeglied zwischen den nativen Mauseingaben des Backend-Systems (Silk.NET) und dem abstrakten Eingabesystem der Engine. Sie kapselt den Zugriff auf das native `IMouse`-Handle, berechnet die relative Zeigerbewegung (Delta) unter Berücksichtigung von Moduswechseln oder Positions-Resets und wandelt Silk.NET-Maustasten über einen Konverter in Engine-Mauscodes um.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * `SilkNetInputDevice` – *Abstrakte Basisklasse, von der `SilkNetMouseDevice` erbt.*
        
    * `SilkNetMouseConverter` – *Statische Hilfsklasse zur Konvertierung von Silk.NET-Maustasten (`SilkMouseButton`) in Engine-Maustastencodes.*
        
    * `IInputContext` – *Silk.NET-Eingabekontext zum Abrufen der Mausinstanz.*
        
    * `IMouse` – *Silk.NET-Schnittstelle der physischen/virtuellen Maus.*
        
* **Verträge / Schnittstellen**:
    
    * `IMouseDeltaReset` – *Schnittstelle zur Unterdrückung künstlicher Bewegungs-Spikes nach Zeiger-Neupositionierungen.*
        
    * `IInputSink` – *Schnittstelle zur Weitergabe konvertierter Mausevents (`OnMouseMove`, `OnMouseButtonDown`, `OnMouseButtonUp`, `OnScroll`).*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht weitervererbt werden).
        
    * `internal` (Nur innerhalb des Assemblies/Infrastrukturmoduls sichtbar).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das Adapter-Muster in Kombination mit `SilkNetInputDevice` sowie die explizite Schnittstellen-Implementierung von `IMouseDeltaReset`.

* **Gründe für das Design:**
    
    * **Spike-Prävention durch `skipNextDelta`:** Beim Ändern des Cursor-Modus oder manuellen Repositionieren der Maus entstehen extreme Delta-Sprünge. Durch `MouseResetDelta()` wird das nächste Delta gezielt auf `(0,0)` zurückgesetzt, um Fehlingaben zu verhindern.
        
    * **Erst-Erfassungs-Schutz:** Beim ersten Mausevent (`hasInitialPosition = false`) wird die Startposition ohne Delta übernommen.
        
    * **Ereignisbasierte Verarbeitung:** Mausereignisse (`MouseMove`, `MouseDown`, `MouseUp`, `Scroll`) werden direkt bei Auslösung verarbeitet, anstatt manuell abgefragt zu werden (Polling).
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn `context` `null` ist, wird eine `ArgumentNullException` geworfen (`ArgumentNullException.ThrowIfNull(context)`).
    
* **Fehlende Maus:** Wenn keine Maus verfügbar ist (`context.Mice.Count == 0`), bleibt `mouse` auf `null`. Initialisierung (`Initialize()`), Event-Registrierung (`RegisterEvents()`) und `MouseResetDelta()` brechen mit einer Log-Warnung ab oder führen keine Operationen aus.
    
* **Konvertierungsfehler:** Wenn `SilkNetMouseConverter.TryConvert` für eine Maustaste fehlschlägt, wird das Tasten-Event verworfen.
    
* **Fehlender Sink:** Ist `sink` `null`, brechen die Event-Handler (`OnMouseMove`, `OnMouseButtonDown`, etc.) ohne Fehler ab.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Nach der Erzeugung über den `IInputContext` liest die Klasse bei `Initialize()` die primäre Mauszeigerposition aus. Wenn `RegisterEvents()` aufgerufen wird, abonniert die Klasse die nativer Silk.NET-Events. Bei Zeigerbewegungen errechnet sie die Differenz zwischen der aktuellen und der letzten Position (`position - lastPosition`), prüft, ob ein Reset vorliegt, und reicht die absolute Position sowie den Delta-Vektor als `Vec2F<double>` an `IInputSink.OnMouseMove` weiter.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Greift auf das erste Element in `context.Mice` zu.
    
2. **Initialisierung (`Initialize`):** Prüft die Verfügbarkeit der Maus und speichert die Startposition in `lastPosition`.
    
3. **Event-Registrierung (`RegisterEvents`):** Registriert `OnMouseMove`, `OnMouseButtonDown`, `OnMouseButtonUp` und `OnScroll` an `IMouse`.
    
4. **Event-Abmeldung (`UnregisterEvents`):** Meldet die Event-Handler von `IMouse` ab.
    
5. **Delta-Berechnung & Reset-Handling (`OnMouseMove` / `MouseResetDelta`):**
    
    * Erste Bewegung: Erfasst initiale Position ohne Delta.
        
    * Falls `skipNextDelta == true`: Übernimmt `lastPosition`, setzt `skipNextDelta = false` und sendet ein Null-Delta `(0,0)`.
        
    * Reguläre Bewegung: Berechnet `deltaVector = position - lastPosition`, aktualisiert `lastPosition` und leitet beide Vektoren an den Sink weiter.
        
6. **Scroll- & Tasten-Weiterleitung (`OnScroll`, `OnMouseButtonDown`, `OnMouseButtonUp`):** Wandelt Parameter um und leitet sie an das `IInputSink` weiter.
    
* **Was darf sie nicht tätigen?**: Sie darf keine Polling-Abfragen (`Poll()`) ausführen, Maustasten-Zustände frameübergreifend speichern oder System-Cursor-Zustände direkt manipulieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Übersetzungs- und Berechnungsaufgaben (Delta-Ermittlung) für das geräteunabhängige `IInputSink` aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Kapselung und Abfrage des nativer `IMouse`-Handles (`RawMouse`, `Name`, `IsConnected`).
        
    * Registrierung und Entkopplung nativer Mausevents.
        
    * Berechnung der relativen Mauszeiger-Bewegung (Delta).
        
    * Bereinigung künstlicher Delta-Spikes über `IMouseDeltaReset`.
        
    * Konvertierung nativer Maustasten über den `SilkNetMouseConverter`.
        
    * Weitergabe von Positions-, Delta-, Tasten- und Scroll-Daten an das `IInputSink`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die dauerhafte Speicherung von Tasten- oder Achsenzuständen über Frame-Grenzen hinweg.
        
    * Die Frame-Polling-Logik (`Poll()` ist leer).
        
    * Die Verwaltung mehrerer Mäuse gleichzeitig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IInputContext` und `ILogger` über den Konstruktor.
        
    * Native Silk.NET-Events: `MouseMove` (`Vector2 position`), `MouseDown`/`MouseUp` (`SilkMouseButton`), `Scroll` (`ScrollWheel`).
        
    * Funktionsaufruf `MouseResetDelta()`.
        
* **Output**:
    
    * Raw-Zugriff auf `IMouse? RawMouse`.
        
    * Engine-Mausevents an `IInputSink`:
        
        * `OnMouseMove(Vec2F<double> position, Vec2F<double> delta)`
            
        * `OnMouseButtonDown(MouseButton button)` / `OnMouseButtonUp(MouseButton button)`
            
        * `OnScroll(Vec2F<double> scrollDelta)`
            
* **Datenfluss**: Silk.NET Mausevents $\rightarrow$ `SilkNetMouseDevice` (Delta-Berechnung & Tasten-Konvertierung) $\rightarrow$ `Vec2F<double>` / Engine-Mauscode $\rightarrow$ `IInputSink`.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Mauseingaben und Event-Verarbeitungen erfolgen deterministisch auf dem Haupt- bzw. Windowing-Thread der Engine.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Allokationsrate bei Mausbewegungen: Umwandlungen nativer Vektoren (`System.Numerics.Vector2`) in Engine-Vektoren (`Vec2F<double>`) erfolgen direkt bei der Event-Verarbeitung ohne Zwischenspeicherungen. `Poll()` ist als leere Methode frei von Verarbeitungs-Overhead.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein gültiger `IInputContext` muss übergeben werden.
    
* Zur Weiterleitung von Events muss `RegisterEvents(sink)` mit einer gültigen `IInputSink`-Instanz aufgerufen worden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Wenn `IsConnected` `true` ist, ist `mouse` garantiert nicht `null`.
    
* **Invarianten**: Eine Neupositionierung der Maus mit anschließendem Aufruf von `MouseResetDelta()` garantiert, dass beim nächsten `OnMouseMove`-Event ein Delta von `(0,0)` an das `IInputSink` geliefert wird.
    
* **Regeln**: Das erste `MouseMove`-Event nach der Initialisierung generiert niemals ein negatives oder künstliches Delta, sondern immer ein Null-Delta `(0,0)`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Der Lebenszyklus der Klasse gliedert sich wie folgt:
    
    1. Instanziierung (`Constructor`)
        
    2. Initialisierung und Positionsspeicherung (`Initialize()`)
        
    3. Event-Registrierung (`RegisterEvents(sink)`)
        
    4. Ereignisgesteuerte Signalverarbeitung inkl. Spike-Prävention (`OnMouseMove`, `MouseResetDelta`)
        
    5. Event-Abmeldung (`UnregisterEvents()`)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als fortlaufender Transformator nativer Mausevents und stellt sicher, dass Zeigerbewegungen sowie Deltas korrekt und ohne Sprungartefakte im Engine-Zyklus verarbeitet werden.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Fehlt die Event-Registrierung, empfängt die Engine keine Mauszeiger-, Tasten- oder Scrollrad-Daten. Wird `MouseResetDelta()` bei Cursor-Modus-Wechseln nicht aufgerufen, kommt es zu extremen Ausschlägen in der relativen Mauszeiger-Bewegung (z. B. bei First-Person-Kamerasteuerungen).

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Datenfluss der Mauseingaben und der Delta-Reset-Logik:

```mermaid
graph LR
    Native[Silk.NET IMouse Event] -->|MouseMove / MouseDown / MouseUp / Scroll| Device[SilkNetMouseDevice]
    
    subgraph Transformation & Spike-Check
        Device -->|Check skipNextDelta / Initial| CalcDelta[Calculate Delta Vec2F]
        Device -->|Button| Converter[SilkNetMouseConverter]
    end
    
    CalcDelta -->|Position & Delta| Sink[IInputSink]
    Converter -->|MouseButton Code| Sink
    
    ResetSignal[External Cursor Reset / Mode Change] -->|MouseResetDelta| Device
````

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class SilkNetInputDevice {
        <<abstract>>
        #ILogger logger
        #IInputSink sink
        +TryRegister(sink) bool
        +TryUnregister() bool
    }
    
    class IMouseDeltaReset {
        <<interface>>
        +MouseResetDelta()
    }
    
    class SilkNetMouseDevice {
        -IMouse mouse
        -Vector2 lastPosition
        -bool skipNextDelta
        -bool hasInitialPosition
        +IMouse RawMouse
        +Name string
        +IsConnected bool
        +Initialize()
        +RegisterEvents(sink)
        +UnregisterEvents()
        +Poll()
        +MouseResetDelta()
        -OnMouseButtonDown(mouse, mouseButton)
        -OnMouseButtonUp(mouse, mouseButton)
        -OnMouseMove(mouse, position)
        -OnScroll(mouse, scroll)
    }
    
    class SilkNetMouseConverter {
        <<static>>
        +TryConvert(mouseButton, out buttonCode) bool
    }
    
    class IInputSink {
        <<interface>>
        +OnMouseMove(position, delta)
        +OnMouseButtonDown(button)
        +OnMouseButtonUp(button)
        +OnScroll(scrollDelta)
    }
    
    class IInputContext {
        <<interface>>
        +Mice IReadOnlyList~IMouse~
    }
    
    SilkNetInputDevice <|-- SilkNetMouseDevice
    IMouseDeltaReset <|.. SilkNetMouseDevice
    SilkNetMouseDevice ..> SilkNetMouseConverter : nutzt
    SilkNetMouseDevice ..> IInputSink : leitet Events an
    SilkNetMouseDevice ..> IInputContext : bezieht Maus von
```

* **Interfaces**:
    
    * `IMouseDeltaReset`
        
    * `IInputSink`
        
    * `IInputContext`
        
    * `IMouse`
        
* **Enums**:
    
    * `Silk.NET.Input.MouseButton`
        
    * `MouseButton` (Engine Internal / API)
        
* **Klassen**:
    
    * `SilkNetMouseDevice`
        
    * `SilkNetInputDevice`
        
    * `SilkNetMouseConverter`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        
    * `System.Numerics` (`Vector2`)
        
    * `Silk.NET.Input`
        

## 📄 Weitere relevante Dokumentation

* Silk.NET Input Documentation
    
* Engine Mouse Input Specification
    

---
