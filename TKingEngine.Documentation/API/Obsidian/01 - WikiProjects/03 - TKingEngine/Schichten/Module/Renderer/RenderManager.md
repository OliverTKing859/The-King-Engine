---
Datum: 30.07.2026
Siehe auch:
  - "[[RenderSubsystem]]"
Tags:
  - Documentation
  - Module
  - Renderer
---

# 🧠 Render-Manager

Die Klasse `RenderManager` fungiert als High-Level-Manager, der für die Steuerung des **Engine-Render-Lifecycles** und die Delegierung der Grafikausführung zuständig ist.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: (nicht als Interface in dieser Datei definiert)
        
    * **Implementierung**: `TKingEngine.Modules.Graphics.Render`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als High-Level-Koordinator zwischen dem Engine Frame Loop und der Rendering-Infrastruktur. Sie steuert den Ablauf des Render-Lifecycles und delegiert die eigentliche Grafikausführung an das aktive `IRendererBackend`.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInitializable` – *Schnittstelle für die Initialisierungsphase.*
        
    * `IRenderable` – *Schnittstelle für die Frame-Render-Ausführung.*
        
    * `IDisposable` – *Schnittstelle für das Ressourcen-Teardown.*
        
* **Abhängigkeiten / Feldtypen**:
    
    * `IRendererBackend` – *Aktive Low-Level-Grafik-API-Backend-Instanz.*
        
    * `IEngineFrameCycle` – *Engine-Frame-Lifecycle-Dienst zur Steuerung von Timing und Kontexten.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Sie ermöglicht den Austausch verschiedener Grafik-Backends,
ohne dass der Engine-Core oder der Frame-Lifecycle angepasst werden müssen.

Der Manager kennt nur die Backend-Abstraktion und keine API-spezifischen Details wie OpenGL, Vulkan oder DirectX.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions bei der Backend-Initialisierung, Frame-Erstellung oder Entsorgung werden an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `RenderManager` empfängt Abhängigkeiten über den Konstruktor. Bei Aufruf von `Initialize()` initialisiert er das konfigurierte Backend. In der `Render(double alpha)`-Methode fordert er über `frameLifecycle.BeginFrame()` einen `FrameContext` an, übergibt diesen an `backend.RenderFrame(frameContext)` und beendet den Frame über `frameLifecycle.EndFrame()`. Bei `Dispose()` wird das Backend ordnungsgemäß entsorgt.

### ❓ Welche Prozesse führt sie aus?

1. **Initialize:** Leitet die Initialisierung an das `IRendererBackend` weiter.
    
2. **Render:**
    
    * Erstellt einen FrameContext über den FrameLifecycle-Service.
        
    * Protokolliert Frame-Informationen.
        
    * Übergibt den Kontext an das Renderer Backend.
        
    * Beendet anschließend den Frame-Zyklus.
        
3. **Dispose:** Leitet die Entsorgung von Ressourcen an `IRendererBackend.Dispose()` weiter.
    
* **Was darf sie nicht tätigen?**: Sie darf keine treiberspezifischen oder Low-Level-Draw-Calls direkt ausführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie koordiniert den Rendering-Prozess für die Engine durch Aufruf des Backends und des Frame-Lifecycles.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Koordination des Rendering-Lifecycle-Ablaufs.
        
    * Steuerung der Reihenfolge zwischen FrameLifecycle und Renderer Backend.
        
    * Weiterleitung von Frame-Kontexten.
        
    * Bereitstellung von Lifecycle-Logging.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Konkrete Low-Level-Rendering-Logik oder Grafikerzeugung (obliegt `IRendererBackend`).
        
    * Interne Frame-Timing-Berechnungen oder Frame-Kontexterstellung (obliegt `IEngineFrameCycle`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `double alpha` über die `Render`-Methode.
        
    * `FrameContext` als Ergebnis von `frameLifecycle.BeginFrame()`.
        
* **Output**:
    
    Die Methoden liefern keine direkten Rückgabewerte.
    
    Indirekte Ausgaben:
    
    * GPU Render Commands über das Backend.
        
    * Aktualisierung des Frame-Zustands.
        
    * Logging-Ausgaben.
        
* **Datenfluss**: Die Methode `Render` empfängt den Interpolationswert `alpha`, ruft `frameLifecycle.BeginFrame()` auf, woraus ein `FrameContext` resultiert. Dieser `FrameContext` wird an `backend.RenderFrame(frameContext)` durchgereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

`Render()` wird pro Frame ausgeführt und befindet sich im zeitkritischen Rendering-Pfad.

* Daher:
    
    * keine Speicherallokationen innerhalb des Frame-Loops erzeugen.
        
    * keine blockierenden Operationen durchführen. 
        
    * Backend-Aufrufe müssen GPU-synchronisationsbewusst sein.
        

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert beim Erzeugen der Instanz valide Implementierungen von `IRendererBackend` und `IEngineFrameCycle`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* Sequentieller Ablauf der Methoden innerhalb der `Render`-Phase: `BeginFrame` -> `RenderFrame` -> `EndFrame`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse unterstützt Phasen des **Lifecycle-Cycles**:
    
    1. `Initialization` (`Initialize`)
        
    2. `Render` (`Render`)
        
    3. `Dispose` (`Dispose`)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als Bindeglied und Delegator zwischen dem System-Lifecycle und dem eigentlichen Rendering-Backend.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Das Rendering-Backend wird nicht initialisiert, es werden keine Frames gerendert und native Ressourcen werden beim Herunterfahren nicht freigegeben.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Initialisierung: `Initialize()` ➔ `IRendererBackend.Initialize()`

Frame: `Render()` ➔ `BeginFrame() `➔ `RenderFrame(FrameContext)` ➔ `EndFrame()`

Shutdown: `Dispose()` ➔ `IRendererBackend.Dispose()`

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    RenderManager[RenderManager] .->|implementiert| IInitializable[IInitializable]
    RenderManager .->|implementiert| IRenderable[IRenderable]
    RenderManager .->|implementiert| IDisposable[IDisposable]

    RenderManager -->|verwendet| FrameCycle[IEngineFrameCycle]
    RenderManager -->|verwendet| Backend[IRendererBackend]

    FrameCycle -->|erzeugt| FrameContext[FrameContext]
    RenderManager -->|übergibt FrameContext| Backend
````

* **Klassen**:
    
    * `RenderManager`
        
    * `FrameContext`
        
* **Interfaces**:
    
    * `IInitializable`
        
    * `IRenderable`
        
    * `IDisposable`
        
    * `IRendererBackend`
        
    * `IEngineFrameCycle`
          

---
