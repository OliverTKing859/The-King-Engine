---
Datum: 30.07.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[CursorDeviceManager]]"
  - "[[CursorFacade]]"
  - "[[CursorState]]"
  - "[[CursorAPI]]"
  - "[[ModuleLifecycle]]"
  - "[[EngineLifecycle]]"
Tags:
  - Documentation
  - Module
  - Cursor
  - Manager
---

# 🧠 CursorManager & ICursorManager

Die Klasse `CursorManager` und das zugehörige Interface `ICursorManager` bilden den zentralen Integrationspunkt des Cursor-Moduls in den Lifecycle der Engine. Sie bündeln die framebasierte Vorverarbeitung (Cursor-Begrenzung/Confinement) innerhalb der PreTick-Phase sowie die geordnete Ressourcenfreigabe über den Device-Manager.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Cursor.Manager`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Cursor.Manager`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.Manager`
        
    * **Verwendete Abstraktionen**: `ICursorManager`, `IPreTickable`, `IDisposable`, `ICursorState`, `ICursorDeviceManager`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Bindeglied zwischen dem Engine-Lifecycle-System und den internen Cursor-Subsystemen (`ICursorState` und `ICursorDeviceManager`). Sie stellt sicher, dass notwendige Frame-Vorbereitungen (wie das Durchsetzen von Cursor-Eingrenzungen) automatisch vor dem Haupt-Tick ausgeführt werden und Ressourcen bei Beendigung sauber freigegeben werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Unterklassenabhängigkeiten: Nicht relevant (Klasse ist als `sealed` deklariert).
        
* **Verträge / Schnittstellen**:
    
    * `ICursorManager` – *Hauptvertrag des Cursor-Managers zur Kombination von Lifecycle-Phasen (`IPreTickable`, `IDisposable`).*
        
    * `IPreTickable` – *Engine-Lifecycle-Schnittstelle für Ausführungen vor dem eigentlichen Tick.*
        
    * `IDisposable` – *Standard-Schnittstelle zur Freigabe von Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorManager`
Erbt von `IPreTickable` und `IDisposable`. Definiert den zusammengefassten Vertrag für die PreTick-Ausführung und die Freigabe des Cursor-Subsystems.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Facade- und Orchestration-Muster**: Der Manager kapselt die Lifecycle-Verbindungen und delegiert die eigentliche Arbeit an spezialisierte Subsysteme (`ICursorState` und `ICursorDeviceManager`).

* **Warum wurde diese Umgesetzt?**:
    
    * **High-Level Abstraktion:** Die Engine-Lifecycle-Pipeline muss nur `ICursorManager` kennen und aufrufen, anstatt direkt mit einzelnen Zustands- oder Geräteinstanzen zu interagieren.
        
    * **Klare Phasentrennung:** Die Verankerung in `IPreTickable` stellt sicher, dass Cursor-Eingrenzungen strikt vor der Eingabe- und Logikverarbeitung des aktuellen Frames verarbeitet werden.
        
* **Hätte es alternativen gegeben?**:
    
    * Direkte Anbindung von `ICursorState` und `ICursorDeviceManager` an die Engine-Lifecycle-Pipeline. Dies hätte jedoch die Lifecycle-Pipeline unnötig aufgebläht und die Kapselung des Moduls aufgeweicht.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Wenn die an den Konstruktor übergebenen Parameter `state` oder `deviceManager` `null` sind, wirft die Klasse eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(...)`).
    
* **Ausnahmebehandlung in Methoden:** Die Methoden `PreTick` und `Dispose` enthalten keine eigenen `try-catch`-Blöcke. Eventuelle Fehler aus `state.ApplyConfinement()` oder `deviceManager.Dispose()` werden direkt an die Lifecycle-Pipeline weitergereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Instanziierung nimmt `CursorManager` die konkreten Abstraktionen von `ICursorState` und `ICursorDeviceManager` entgegen. Während des Engine-Zyklen ruft die Lifecycle-Pipeline die Methode `PreTick(delta)` auf, welche wiederum `state.ApplyConfinement()` anstösst. Wird der Manager entsorgt (`Dispose()`), leitet er den Aufruf direkt an `deviceManager.Dispose()` weiter.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Validiert die Parameter `state` und `deviceManager` auf `null` und speichert diese schreibgeschützt.
    
2. **PreTick Process:** Empfängt das `delta`-Zeit-Signal der Engine und ruft direkt `state.ApplyConfinement()` auf.
    
3. **Disposal Process:** Leitet die Freigabe der Ressourcen durch Aufruf von `deviceManager.Dispose()` ein.
    
* **Was darf sie nicht tätigen?**: Sie darf Positionsprüfungen, Modusänderungen oder Hardware-Zugriffe nicht selbst durchführen. Sie dient rein als Lifecycle-Verteiler.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Lifecycle-Orchestrierungsaufgaben für das gesamte Cursor-Modul gegenüber der Engine aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Anbindung des Cursor-Moduls an die `IPreTickable`-Lifecycle-Phase der Engine.
        
    * Fristgerechtes Anstoßen der Cursor-Eingrenzung (`ApplyConfinement`).
        
    * Auslösen des Disposal-Vorgangs am übergebenen `ICursorDeviceManager`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die mathematische Berechnung von Fenstergrenzen oder Clamping-Logiken (Aufgabe von `ICursorState`).
        
    * Das Verwalten und Freigeben von physischen Device-Instanzen (Aufgabe von `ICursorDeviceManager`).
        
* **Andere Klassen sind verantwortlich für**:
    
    * `CursorState`: Berechnung und Anwendung der Positionsbegrenzungen.
        
    * `CursorDeviceManager`: Konkrete Verwaltung und Freigabe des Cursor-Geräts.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ICursorState state` (via Konstruktor)
        
    * `ICursorDeviceManager deviceManager` (via Konstruktor)
        
    * `double delta` (via `PreTick(double delta)` - wird intern ignoriert)
        
* **Output**:
    
    * Keiner (`void` bei `PreTick` und `Dispose`).
        
* **Datenfluss**: Der Lifecycle-Impuls (`PreTick`) dringt in den `CursorManager` ein und wird als Steuerungsaufruf (`ApplyConfinement`) an den `ICursorState` weitergeleitet. Der Entsorgungs-Impuls (`Dispose`) wird an den `ICursorDeviceManager` durchgereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**. Es sind keine internen Synchronisationsmechanismen implementiert.
    
* **Warum ist dieses Verhalten so?**: Lifecycle-Methoden (`PreTick`, `Dispose`) werden deterministisch auf dem Haupt- bzw. Engine-Thread aufgerufen.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Overhead-Kosten durch reine Methoden-Delegation ohne Allokationen während der PreTick-Phase. Der übergebene `delta`-Wert wird verworfen, da die Confinement-Logik framerate-unabhängig arbeitet.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Instanzen von `ICursorState` und `ICursorDeviceManager` müssen vor dem Aufruf des Konstruktors gültig erzeugt worden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**: `state` und `deviceManager` sind nach erfolgreicher Konstruktion niemals `null`.
    
* **Invarianten**: Die Referenzen auf die Sub-Komponenten bleiben über die gesamte Lebensdauer der Instanz unverändert.
    
* **Regeln**: `PreTick` muss in jedem Engine-Frame in der Vorbereitungsphase aufgerufen werden, um ein Abdriftendes Cursors aus dem Fenster zu verhindern.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Der Cycle umfasst die Einbindung in die Engine-Lifecycle-Pipeline:
1. **Instanziierung** (Lifecycle Startup)
2. **PreTick Phase** (Wiederholt pro Frame vor der Hauptlogik)
3. **Disposal Phase** (Lifecycle Shutdown)

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

In der `PreTick`-Phase stößt sie die Überprüfung und Korrektur der Cursor-Position an. In der Shutdown-Phase leitet sie die Ressourcenbereinigung ein.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `PreTick` nicht ausgeführt, findet keine regelmäßige Begrenzung des Cursors bei eingegrenzten Modi statt. Wird `Dispose` beim Beenden der Engine ausgelassen, verbleibt der `ICursorDeviceManager` im unentsorgten Zustand.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

```mermaid
graph TD
    Engine[Engine Lifecycle Pipeline] -->|PreTick delta| CM[CursorManager]
    Engine -->|Dispose| CM
    
    subgraph Lifecycle Execution
        CM -->|ApplyConfinement| State[ICursorState]
        CM -->|Dispose| DevMgr[ICursorDeviceManager]
    end
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IPreTickable {
        <<interface>>
        +PreTick(double delta) void
    }
    
    class IDisposable {
        <<interface>>
        +Dispose() void
    }
    
    class ICursorManager {
        <<interface>>
    }
    
    class CursorManager {
        -ICursorState state
        -ICursorDeviceManager deviceManager
        +CursorManager(ICursorState, ICursorDeviceManager)
        +PreTick(double delta) void
        +Dispose() void
    }
    
    class ICursorState {
        <<interface>>
        +ApplyConfinement() void
    }
    
    class ICursorDeviceManager {
        <<interface>>
        +Dispose() void
    }
    
    IPreTickable <|-- ICursorManager
    IDisposable <|-- ICursorManager
    ICursorManager <|.. CursorManager
    
    CursorManager o--> ICursorState : delegates PreTick
    CursorManager o--> ICursorDeviceManager : delegates Dispose
```

* **Interfaces**:
    
    * `ICursorManager`
        
    * `IPreTickable`
        
    * `IDisposable`
        
    * `ICursorState`
        
    * `ICursorDeviceManager`
        
* **Enums**:
    
    * Nicht relevant
        
* **Klassen**:
    
    * `CursorManager`
        
* **Systeme**:
    
    * `TKingEngine.Internal.Core.Lifecycle.Cycles`
        

---

## 📄 Weitere relevante Dokumentation

* Engine Lifecycle & Pipeline Specification (`IPreTickable`)
    
* `ICursorState` API-Dokumentation
    
* `ICursorDeviceManager` API-Dokumentation
    

---
