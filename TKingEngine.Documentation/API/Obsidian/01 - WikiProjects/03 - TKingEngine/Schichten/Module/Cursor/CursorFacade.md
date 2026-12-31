---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[CursorDeviceManager]]"
  - "[[CursorManager]]"
  - "[[CursorState]]"
  - "[[CursorAPI]]"
Tags:
  - Documentation
  - Module
  - Cursor
  - Facade
---

# 🧠 CursorFacade & ICursorFacade

Die Klasse `CursorFacade` und das zugehörige Interface `ICursorFacade` bilden den primären Einstiegspunkt und die Fassade (Facade-Layer) für das Cursor-Subsystem der Engine. Sie stellen das öffentliche API-Interface `ICursor` für externe Verbraucher bereit und leiten alle Zustands- sowie Steuerungsinformationen an das interne Subsystem `ICursorState` weiter.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Cursor.Facade`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Cursor.Facade`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.Facade`
        
    * **Verwendete Abstraktionen**: `ICursorFacade`, `ICursor`, `ICursorState`, `CursorMode`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um die interne Implementierung und Komplexität des Cursor-Moduls schaffend zu kapseln. Durch das Bereitstellen der öffentlichen `ICursor`-Schnittstelle können externe Engine-Komponenten oder Spiel-Logiken den Cursor-Zustand abfragen und ändern, ohne direkte Abhängigkeiten zu Fenstersystemen, Input-Deltas oder gerätespezifischen Control-Klassen zu besitzen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Unterklassenabhängigkeiten: Nicht relevant (Klasse ist als `sealed` deklariert).
        
* **Verträge / Schnittstellen**:
    
    * `ICursorFacade` – *Interner Vertrag für die Fassaden-Schicht des Cursor-Moduls.*
        
    * `ICursor` – *Öffentlicher API-Vertrag zur Abfrage und Modifikation des Cursor-Modus (`SetCursorMode`, `GetCursorMode`).*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorFacade`
Stellt die interne Fassaden-Schnittstelle für die High-Level-Cursor-Schicht dar.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Facade-Muster**: Eine einfache Schnittstelle verbirgt das dahinterliegende Zusammenspiel von State-Management, Delta-Resets und Hardware-Device-Controlling.

* **Warum wurde diese Umgesetzt?**:
    
    * **Subsystem-Kapselung:** Externe Entwickler und andere Engine-Subsysteme greifen ausschließlich auf `ICursor` zu und bleiben von internen Umstellungen unberührt.
        
    * **Klare Verantwortungsabgrenzung:** Die Fassade verwaltet keine Zustände selbst, sondern delegiert transparent an den `ICursorState`.
        
* **Hätte es alternativen gegeben?**:
    
    * Direkte Exponierung von `ICursorState` als API. Dies hätte jedoch interne Steuerungsverfahren (`ApplyConfinement`) für den externen Aufrufer ungewollt offengelegt.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn der übergebene Parameter `state` `null` ist, wirft der Konstruktor eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(state)`).
    
* **Ausnahmebehandlung in Methoden:** Die Methoden `SetCursorMode` und `GetCursorMode` enthalten keine expliziten `try-catch`-Blöcke. Fehler innerhalb der nachgelagerten `ICursorState`-Instanz werden an den Aufrufer durchgereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Instanziierung nimmt `CursorFacade` ein konkretes `ICursorState`-Objekt entgegen. Methodenaufrufe über die `ICursor`-Schnittstelle (`SetCursorMode` oder `GetCursorMode`) werden über die Fassade direkt und ohne zusätzliche Transformationen an die zugrundeliegende `ICursorState`-Instanz weitergeleitet.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert den übergebenen `ICursorState` auf `null` und speichert diesen schreibgeschützt.
    
2. **SetCursorMode Process:** Leitet den `CursorMode` an `state.SetCursorMode(mode)` weiter.
    
3. **GetCursorMode Process:** Fragt den aktuellen `CursorMode` über `state.GetCursorMode()` ab und gibt diesen zurück.
    
* **Was darf sie nicht tätigen?**: Sie darf Logik bezüglich Windowing, Maus-Deltas, Confinement oder Hardware-Devices nicht selbst implementieren oder verarbeiten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt eine Zugriffsfläche (Fassade) für externe Systeme bereit und delegiert die Aufgaben an `ICursorState`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung des High-Level `ICursor`-Zugriffspunkts für das Modul.
        
    * Transparente Delegation von Betriebsmodi-Operationen an das interne Zustands-System (`ICursorState`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Berechnen und Überprüfen von Cursor-Grenzen (`ApplyConfinement`).
        
    * Das Zurücksetzen von Maus-Deltas.
        
    * Das Interagieren mit Hardware-Treibern oder Betriebssystem-Cursor-Modi.
        
* **Andere Klassen sind verantwortlich für**:
    
    * `CursorState`: Verwaltet die konkreten Modus-Zustände, Logik und Eingrenzungen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ICursorState state` (via Konstruktor)
        
    * `CursorMode mode` (via `SetCursorMode`)
        
* **Output**:
    
    * `CursorMode` (via `GetCursorMode()`)
        
* **Datenfluss**: Steuerbefehle (`CursorMode`) fließen über die Fassade in das System hinein und werden unverändert an `ICursorState` durchgereicht. Abfragen holen den `CursorMode` aus `ICursorState` ab und geben ihn an den externen Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. In der Fassade selbst existieren keine internen Synchronisationsmechanismen.
    
* **Warum ist dieses Verhalten so?**: Das Fassaden-Objekt reicht Aufrufe direkt durch. Das Threading-Verhalten entspricht somit exakt dem der zugrundeliegenden `ICursorState`-Implementierung (deterministisch auf dem Haupt- bzw. Update-Thread).
    

### ❓ Hat es besondere Performance Regeln?

* Keine performancerrelevanten Overheads, da es sich um eine reine Inlined-Delegation von Methodenaufrufen ohne Speicherallokationen handelt.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine funktionstüchtige `ICursorState`-Instanz muss beim Erzeugen der Fassade bereitgestellt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: Die zugrunde liegende `state`-Instanz ist nach der Konstruktion niemals `null`.
    
* **Invarianten**: Das Fassaden-Objekt behält seine `ICursorState`-Referenz über seine gesamte Lebensdauer unverändert bei.
    
* **Regeln**: Es werden keine Manipulationen an den übergebenen `CursorMode`-Werten vorgenommen; sie werden 1:1 weitergereicht.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Instanziierung:** Erzeugung im Rahmen der Initialisierung des Cursor-Moduls.
    
2. **Verwendungs-Phase:** Beliebige Aufrufe von `SetCursorMode` und `GetCursorMode` durch das Spiel oder andere Engine-Systeme während des normalen Engine-Betriebs.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie dient während des gesamten Anwendungszyklus als stabile, unveränderliche Zugriffsschnittstelle auf den Cursor-Zustand.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Fällt die Fassade aus oder wird sie umgangen, müssen externe Systeme direkt an interne Subsysteme gekoppelt werden, was die Architekturprinzipien der Kapselung verletzt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph LR
    API[External API / Game Logic] -->|SetCursorMode / GetCursorMode| CF[CursorFacade]
    CF -->|Delegate Operations| CS[ICursorState]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class ICursor {
        <<interface>>
        +SetCursorMode(CursorMode) void
        +GetCursorMode() CursorMode
    }
    
    class ICursorFacade {
        <<interface>>
    }
    
    class CursorFacade {
        -ICursorState state
        +CursorFacade(ICursorState)
        +SetCursorMode(CursorMode) void
        +GetCursorMode() CursorMode
    }
    
    class ICursorState {
        <<interface>>
        +SetCursorMode(CursorMode) void
        +GetCursorMode() CursorMode
        +ApplyConfinement() void
    }
    
    ICursorFacade <|.. CursorFacade
    ICursor <|.. CursorFacade
    CursorFacade o--> ICursorState : delegates calls
```

* **Interfaces**:
    
    * `ICursorFacade`
        
    * `ICursor`
        
    * `ICursorState`
        
* **Enums**:
    
    * `CursorMode`
        
* **Klassen**:
    
    * `CursorFacade`
        
* **Systeme**:
    
    * `TKingEngine.API.Module.Cursor`
        

## 📄 Weitere relevante Dokumentation

* `ICursor` Public API Specification
    
* `ICursorState` Internal Documentation
    

---
