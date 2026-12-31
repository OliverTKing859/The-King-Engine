---
Datum: 28.07.2026
Siehe auch:
  - "[[EngineLoop]]"
  - "[[EngineLoopRegistry]]"
  - "[[EngineLifecycle]]"
Tags:
  - Documentation
  - Root
  - Runtime
  - Registry
  - TKE
---

# 🔁 Runtime-Registry

Die Klasse `RuntimeRegistry` und das Interface `IRuntimeRegistry` bilden das Registration Facade zwischen Modulen (`IRuntimeableModule`) und dem zentralen Engine-Loop (`IEngineLoopRegistry`). Sie erlauben es Modulen, ihre Laufzeit-Systeme für verschiedene Phase-Callbacks der Engine zu registrieren.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Composition`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Composition.Registry.Runtime`
        
    * **Implementierung**: `TKingEngine.Composition.Registry.Runtime`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Fassade, um Module von der direkten Konstruktionslogik des Engine-Loops zu entkoppeln. Sie bietet Modulen während der Runtime-Registrierungsphase eine explizite, reduzierte Schnittstelle, über die diese ihre Lifecycle-Systeme (wie Update-, FixedUpdate- oder Render-Mechanismen) beim Engine-Loop anmelden können.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IRuntimeRegistry` – _Vertrag für die Registrierung von Laufzeit-Lifecycle-Systemen._
        
    * `IEngineLoopRegistry` – _Unterliegender Empfänger aller Systemregistrierungen._
        
    * `IInitializable` – _Schnittstelle für Einmal-Initialisierungen._
        
    * `IPreTickable` – _Schnittstelle für Logik vor dem Haupt-Update._
        
    * `ITickable` – _Schnittstelle für die kontinuierliche Frame-Logik._
        
    * `IFixedTickable` – _Schnittstelle für deterministische Fixed-Timestep-Updates (z. B. Physik)._
        
    * `IPostTickable` – _Schnittstelle für Bereinigungen/Synchronisation nach dem Haupt-Update._
        
    * `IRenderable` – _Schnittstelle für Render- und Bildabgabe-Passes._
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `IRuntimeRegistry`

Stellt Registrierungsmethoden für alle unterstützten Loop-Phasen der Engine bereit (`RegisterInitializable`, `RegisterPreUpdate`, `RegisterUpdate`, `RegisterFixedUpdate`, `RegisterPostUpdate`, `RegisterRender`).

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur schirmt die internen Details des Engine-Loops ab und erzwingt das **Principle of Least Privilege**.

**Gründe für das Design:**

* **Entkopplung:** Module benötigen keine Kenntnis über den konkreten Aufbau oder die Verwaltung des `IEngineLoopRegistry`-Containers.
    
* **Fassaden-Muster:** `RuntimeRegistry` delegiert alle Aufrufe direkt an den injizierten Builder, ohne eigene Zustände der Systeme zu speichern.
    
* **Erweiterbarkeit:** Neue Phasen oder geänderte Loop-Implementierungen betreffen nur den Builder, nicht aber die Modul-Registrierungsschnittstelle.
    

### ❓ Fehlerverhalten?

* Im Quellcode ist keine eigene Fehlerbehandlung (z. B. `try-catch` oder Null-Checks) enthalten.
    
* Sämtliche Aufrufe werden direkt an die `builder`-Instanz weitergeleitet. Eventuelle Ausnahmen (z. B. bei Übergabe einer `null`-Referenz) werden vom unterliegenden `IEngineLoopRegistry` geworfen und an den Aufrufer weitergegeben.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`RuntimeRegistry` hält eine unveränderliche Referenz auf den `IEngineLoopRegistry` (übergeben via Konstruktor). Jede Registrierungsmethode leitet das übergebene System-Objekt direkt an die entsprechende Registrierungsmethode des `builder`-Objekts weiter.

### ❓ Welche Prozesse führt sie aus?

1. **RegisterInitializable:** Leitet ein `IInitializable`-System an `registry.RegisterInitializable()` weiter.
    
2. **RegisterPreUpdate:** Leitet ein `IPreTickable`-System an `registry.RegisterPreUpdate()` weiter.
    
3. **RegisterUpdate:** Leitet ein `ITickable`-System an `registry.RegisterUpdate()` weiter.
    
4. **RegisterFixedUpdate:** Leitet ein `IFixedTickable`-System an `registry.RegisterFixedUpdate()` weiter.
    
5. **RegisterPostUpdate:** Leitet ein `IPostTickable`-System an `registry.RegisterPostUpdate()` weiter.
    
6. **RegisterRender:** Leitet ein `IRenderable`-System an `registry.RegisterRender()` weiter.
    

* **Was darf sie nicht tätigen?**: Sie darf keine Systeme selbst ausführen, keine Systeme verwalten oder speichern und die Ausführungsreihenfolge der Phasen nicht verändern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Weiterleitungsaufgaben für Module aus, um deren Systeme im `IEngineLoopRegistry` anzumelden.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Sichere und direkte Weiterleitung von Modul-Systemen an das unterliegende `IEngineLoopRegistry`.
        
    * Bereitstellung einer sauberen, typisierten Registrierungsschnittstelle für Module während der Runtime-Phase.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Ausführung oder Orchestrierung der registrierten Systeme im Frame-Loop.
        
    * Speicherung oder Instanziierung der Lifecycle-Systeme.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Instanzen von `IInitializable`, `IPreTickable`, `ITickable`, `IFixedTickable`, `IPostTickable` oder `IRenderable`.
        
* **Output**:
    
    * Keine Rückgabewerte (`void`).
        
* **Datenfluss**: Modul-Systeme fließen als Methodenparameter über die `Register*`-Methoden hinein und werden unverändert an den `IEngineLoopRegistry` weitergereicht.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Bietet reine Weiterleitungsaufrufe ohne eigene Allokationen ($O(1)$ Aufwand).
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Ein gültiger `IEngineLoopRegistry` muss bei der Erzeugung von `RuntimeRegistry` per Konstruktor übergeben werden.
    
* Aufrufe dürfen nur während der dafür vorgesehenen Runtime-Registrierungsphase der Engine erfolgen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Jedes erfolgreich übergebene System wird ohne Modifikation direkt an das Ziel-`IEngineLoopRegistry` weitergeleitet.
    

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* **Nicht relevant.** Die Klasse selbst führt keine Lifecycle-Phasen aus. Sie dient ausschließlich in der `RunRuntimePhase` der Modul-Orchestrierung als Bindeglied, um Systeme für den späteren Engine-Loop zu registrieren.
    

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Durchfluss der System-Registrierungen von den Modulen hin zum Engine-Loop.

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    Module[IRuntimeableModule] -->|1 Register Systems| RuntimeReg[RuntimeRegistry]
    
    RuntimeReg .->|implements| IRuntimeReg[IRuntimeRegistry]
    
    subgraph Lifecycle Systems
        SysInit[IInitializable]
        SysPre[IPreTickable]
        SysTick[ITickable]
        SysFixed[IFixedTickable]
        SysPost[IPostTickable]
        SysRender[IRenderable]
    end
    
    RuntimeReg -->|2 Register via Interface| LoopReg[IEngineLoopRegistry]
```

* **Interfaces**:
    
    * `IRuntimeRegistry`
        
    * `IEngineLoopRegistry`
        
    * `IInitializable`
        
    * `IPreTickable`
        
    * `ITickable`
        
    * `IFixedTickable`
        
    * `IPostTickable`
        
    * `IRenderable`
        

---
