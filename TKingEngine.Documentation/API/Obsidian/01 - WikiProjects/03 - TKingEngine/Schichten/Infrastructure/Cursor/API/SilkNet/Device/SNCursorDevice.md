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
  - Device
---

# 🧠 SilkNetCursorDevice & ICursorDevice

Die Schnittstelle `ICursorDevice` definiert den Hardware-Abstraktionsvertrag für Low-Level-Cursoroperationen. Die Klasse `SilkNetCursorDevice` ist die konkrete Infrastructure-Implementierung dieses Vertrags auf Basis der Silk.NET-Bibliothek (`IMouse`). Sie führt physische Schreiboperationen auf Betriebssystem- bzw. Fensterebene aus.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Cursor.API.SilkNet.Device` (Implementierung) / `Internal.Cursor.Device` (Interface)
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Internal.Cursor.Device`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Cursor.API.SilkNet.Device`
        
    * **Verwendete Abstraktionen**: `ICursorDevice`, `IMouse`, `CursorMode`, `CursorConverter`, `Vec2F<T>`
        

### ❓ Warum existiert diese Klasse?

Sie trennt die betriebssystem- und backend-spezifische Hardware-Ansteuerung strikt von der internen Engine-Zustandslogik (Dependency Inversion Principle). Während die Engine entscheidet, *wann* und *wohin* ein Cursor bewegt oder wie er konfiguriert wird, setzt `SilkNetCursorDevice` diese Anweisungen direkt auf dem Silk.NET-Mausgerät um.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Unterklassenabhängigkeiten: Nicht relevant (Klasse ist als `sealed` deklariert).
        
* **Verträge / Schnittstellen**:
    
    * `ICursorDevice` – *Low-Level-Vertrag für Teleportation (`ConstrainPosition`) und Modusänderungen (`SetMode`).*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Infrastructure-Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorDevice`
Schnittstelle zur Ausführung harter Hardware-Schreibzugriffe (Teleportation und Zustandsänderung des System-Cursors) ohne eigene Geschäftslogik.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Bridge- und Adapter-Muster**: Die Engine arbeitet nur gegen das Abstraktions-Interface `ICursorDevice`, während die konkrete Infrastruktur gegen externe Bibliotheken (Silk.NET, SDL, GLFW) austauschbar bleibt.

* **Warum wurde diese Umgesetzt?**:
    
    * **Plattform-Entkopplung:** Das Modul bleibt unabhängig von Silk.NET testbar und erweiterbar.
        
    * **Reine Hardware-Senke:** Keine Berechnungen oder Validierungen in der Infrastructure-Schicht – reine Befehlsausführung.
        
* **Hätte es alternativen gegeben?**:
    
    * Direkter Aufruf von Silk.NET `IMouse` in den Manager-/State-Klassen. Dies hätte jedoch die Entkopplung zerstört und das Testen erschwert.
        

### ❓ Fehlerverhalten?

* **Null-Prüfungen (Graceful Fallback):** Der Konstruktor akzeptiert `IMouse?` (nullable).
    
    * Ist `mouse` oder `mouse.Cursor` in `SetMode` `null`, bricht die Methode ohne Exception ab (`return`).
        
    * Ist `mouse` in `ConstrainPosition` `null`, bricht die Methode ebenfalls ohne Exception ab.
        
* **Typ-Konvertierung:** Fließkommawerte von `Vec2F<double>` werden per Cast explizit in Silk.NET-kompatible `System.Numerics.Vector2` (`float`) umgewandelt.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse hält eine private Referenz auf ein `IMouse`-Objekt. Bei Modusänderungen rechnet sie das Engine-eigene `CursorMode`-Enum über den `CursorConverter` in ein Silk.NET-Enum um und weist dieses zu. Bei Positionsänderungen konvertiert sie `Vec2F<double>` in einen `System.Numerics.Vector2` und weist diesen direkt der Eigenschaft `mouse.Position` zu.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Speichert die übergebene `IMouse?`-Referenz.
    
2. **SetMode Process:** Prüft `mouse` und `mouse.Cursor` auf Nullbarkeit. Konvertiert den Modus via `CursorConverter.ToSilkNetMode(...)` und wendet ihn an.
    
3. **ConstrainPosition Process:** Prüft `mouse` auf Nullbarkeit, castet die 2D-Gleitkommaposition (`double` zu `float`) und setzt die Mausposition auf dem Betriebssystem.
    
* **Was darf sie nicht tätigen?**: Sie darf **keine** Bounds-Checks, Clamping, Zustandsspeicherungen oder logische Entscheidungen treffen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Low-Level-Eingabe- und Hardwarebefehle stellvertretend für das Cursor-Subsystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Ansteuerung des physischen/virtuellen System-Cursors über Silk.NET `IMouse`.
        
    * Umwandlung von Engine-Datenstrukturen (`Vec2F<double>`, `CursorMode`) in Silk.NET-Strukturen (`Vector2`, Silk.NET `CursorMode`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Positions- und Modus-Zustandsverwaltung.
        
    * Logische Begrenzung des Cursors auf Fensterebenen.
        
* **Andere Klassen sind verantwortlich for**:
    
    * `CursorState`: Berechnet die einzuschränkende Ziel-Koordinate.
        
    * `CursorConverter`: Führt das reine Mapping der Enums durch.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IMouse? mouse` (via Konstruktor)
        
    * `EngineCursorMode cursorMode` (via `SetMode`)
        
    * `Vec2F<double> position` (via `ConstrainPosition`)
        
* **Output**:
    
    * Keiner (`void`).
        
* **Datenfluss**: Parameter fließen aus den höheren Engine-Schichten in das Device ein, werden für Silk.NET aufbereitet und direkt an den Hardware-Treiber/Windowing-Kontext weitergegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Aufrufe müssen auf dem Thread erfolgen, auf dem der Silk.NET-Eingabekontext/Window-Loop läuft (Main Thread / Render Thread).
    
* **Warum ist dieses Verhalten so?**: Windowing-Backends wie GLFW oder SDL erlauben Manipulationen des Cursors in der Regel nur auf dem Hauptthread.
    

### ❓ Hat es besondere Performance Regeln?

* Sehr leichtgewichtig. Keine dynamischen Speicherallokationen während der Ausführung, abgesehen von Struct-Werttypen-Konvertierungen (`Vector2`).
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein aktives Fenster und ein initialisiertes `IMouse`-Gerät von Silk.NET müssen vorhanden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Löst bei fehlendem `IMouse`-Gerät keine NullReferenceException aus (Silent Guard Clauses).
    
* **Invarianten**: Der zugrundeliegende `IMouse`-Zeiger bleibt unveränderlich.
    
* **Regeln**: Positionen werden bei der Umwandlung von `double` zu `float` präzisionsgemäß gekürzt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Instanziierung:** Erzeugung durch den `CursorDeviceManager` bei Initialisierung des Infrastruktur-Layers.
    
2. **Execute Phase:** Aufruf von `SetMode` oder `ConstrainPosition` innerhalb des Frame-Loops (z. B. während der `PreTick`-Phase).
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie ist der finale Ausführungspunkt (Sink) für alle physischen Cursoränderungen pro Frame.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Signale der Engine bleiben ohne Auswirkung auf die reale Maus auf dem Bildschirm (z. B. kein Festsetzen des Cursors im Fenster oder Aufheben der Sichtbarkeit).

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph TD
    CS[CursorState / Manager] -->|ConstrainPosition / SetMode| IC[ICursorDevice Interface]
    IC -->|Implementiert durch| SD[SilkNetCursorDevice]
    SD -->|Nutzt| CC[CursorConverter]
    SD -->|Hardware Write| SM[Silk.NET IMouse API]
````

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
classDiagram
    
    class ICursorDevice {
        <<interface>>
        +SetMode(CursorMode) void
        +ConstrainPosition(Vec2F~double~) void
    }
    
    class SilkNetCursorDevice {
        -IMouse? mouse
        +SilkNetCursorDevice(IMouse?)
        +SetMode(EngineCursorMode) void
        +ConstrainPosition(Vec2F~double~) void
    }
    
    class CursorConverter {
        +ToSilkNetMode(EngineCursorMode) SilkNetMode
    }
    
    class IMouse {
        <<interface>>
        +ICursor Cursor
        +Vector2 Position
    }
    
    ICursorDevice <|.. SilkNetCursorDevice
    SilkNetCursorDevice o--> IMouse : controls
    SilkNetCursorDevice ..> CursorConverter : uses
```

* **Interfaces**:
    
    * `ICursorDevice`
        
    * `Silk.NET.Input.IMouse`
        
* **Enums**:
    
    * `TKingEngine.API.Module.Cursor.Modes.CursorMode`
        
* **Klassen**:
    
    * `SilkNetCursorDevice`
        
    * `CursorConverter`
        
* **Systeme**:
    
    * `TKingEngine.Infrastructure.Cursor.API.SilkNet`
        

## 📄 Weitere relevante Dokumentation

* Silk.NET Input Documentation (`IMouse`)
    
* `ICursorState` Internal Design Specification
    

---
