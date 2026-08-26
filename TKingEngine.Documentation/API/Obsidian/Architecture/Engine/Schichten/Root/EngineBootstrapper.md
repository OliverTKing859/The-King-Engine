---
Datum: 27.07.2026
Siehe auch:
  - "[[EngineOrchestrator]]"
  - "[[CursorModule]]"
  - "[[InputModule]]"
  - "[[RendererModule]]"
  - "[[WindowModule]]"
Tags:
  - Documentation
  - Root
  - Bootstrapper
  - Event
  - TKE
---

# 🚀 Engine-Root & Bootstrapping

Die Klassen `EngineBootstrap` und `TKingEngine` bilden gemeinsam die äußerste Schicht (**Root Layer**) der Engine. Sie fungieren als Kompositionspunkt und Startzündmechanismus, um die gesamte Modulgraphen-Architektur aufzubauen, Ereignisse zu verdrahten und die Anwendung in die Ausführungsschleife zu überführen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Root`
    
* **Namespace**: `TKingEngine.Root.Engine`
    
    * **Schnittstelle**: Nicht vorhanden (konkrete Einstiegsklassen)
        
    * **Implementierung**: `TKingEngine.Root.Engine.EngineBootstrap`, `TKingEngine.Root.Engine.TKingEngine`
        

### ❓ Warum existiert diese Klasse?

* **`EngineBootstrap`**: Existiert als initialisierende Koordinationsroutine beim Systemstart. Sie instantiiert und registriert alle Kernmodule, verdrahtet querscheidende Infrastrukturdienste und übergibt nach der Pre-Runtime-Phase die Ausführung an die Laufzeitschleife.
    
* **`TKingEngine`**: Existiert als äußerste Hülle und Laufzeit-Einstiegspunkt (Wrapper) der Engine. Sie besitzt die zentrale `EngineLoop` und stellt die primäre öffentliche Steuerungsschnittstelle bereit, um die Host-Anwendung zu starten und auszuführen.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IGameApplication` – *Schnittstelle für die benutzerdefinierte Spielanwendung zur Initialisierung und Ausführung.*
        
    * `IEventBus` – *Ereignisbus zur Entkopplung interner Systeme (über `EngineEventBus`).*
        
    * `IModuleContext` – *Kontext zur Bereitstellung und Abfrage von Modulinstanzen.*
        
    * `IWindowBackendServices` – *Backend-Schnittstelle für das Fenster-System.*
        
    * `IInputBackendServices` – *Backend-Schnittstelle für die Eingabeverarbeitung.*
        
    * `ICursorBackendServices` – *Backend-Schnittstelle für die Cursor-Steuerung.*
        
    * `IRendererBackendServices` – *Backend-Schnittstelle für das Rendering-System.*
        
* **Klasseneigenschaften**:
    
    * `EngineBootstrap`: `sealed` (Kann nicht vererbt werden).
        
    * `TKingEngine`: `sealed` (Kann nicht vererbt werden).
        
* **Direkte Abhängigkeiten**:
    
    * `EngineOrchestrator` – *Steuert die sequentiellen Phasen des Modul-Lebenszyklus.*
        
    * `EngineLoop` – *Führt die Hauptschleife (Ticking, Rendering, Window-Updates) aus.*
        
    * `EngineContext` & `GameServices` – *Kapseln Kontexte und Infrastrukturdienste für Engine und Spiel.*
        
    * `EngineEventBus` & `EngineTimeManager` – *Innere Infrastrukturinstanzen für Eventing und Zeitmessung.*
        
    * `EngineLoopRegistry` & `RuntimeRegistry` – *Verwalten Registrierungen für die Laufzeitschleife.*
        
    * Concreter Modules: `WindowModule`, `InputModule`, `CursorModule`, `RendererModule`.
        
    * Backend Implementations: `WindowBackendServices`, `InputBackendServices`, `CursorBackendServices`, `RendererBackendServices`.
        

### ❓ Warum wurde diese Architektur entschieden?

Ursprünglich hätte die gesamte Initialisierungs- und Bootstrapping-Logik direkt im Kernbereich unter `TKingEngine.Core` abgelegt werden können. Dies erwies sich jedoch als gefährlich für die langfristige Wartung und Erweiterbarkeit und führte zu hoher struktureller Kopplung („Kopfschmerzen“).

**Gründe für das Design:**
    
    * **Modularität & Layering:** Es entstand der dedizierte Layer `TKingEngine.Root` mit dem `EngineBootstrap`. `TKingEngine` dient dabei als eigentlicher „Zünder“ der Engine.
        
    * **Engine-Architektur nach Vorbild großer Systeme:** Durch dieses Design folgt die TKingEngine einer modularen Modul-Engine-Architektur (vergleichbar mit der Unreal Engine).
        
    * **Saubere Kompositionsgrenzen:** Der Root-Layer referenziert zwar Core- und Infrastruktur-Komponenten zur Komposition, entkoppelt aber das öffentliche API-Design von den internen Ausführungsdetails.
        

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Auftretende Exceptions während der Bootstrap-Phase oder beim Aufruf der Modul-Phasen werden direkt an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der Prozess wird typischerweise über die statische Methode `TKingEngine.Start(IGameApplication game)` gezündet:

1. `TKingEngine.Start` erzeugt über `ConfigEngineLogging.CreateDevelopmentLogger()` einen Logger und instantiiert `EngineBootstrap`.
    
2. `EngineBootstrap.Build(game)` erstellt den `EngineOrchestrator`, registriert die Kernmodule (`WindowModule`, `InputModule`, `CursorModule`, `RendererModule`) und durchläuft die Pre-Runtime-Phasen (`RunBuildPhase`, `RunConfigPhase`).
    
3. Die Backend-Services werden in der `ServiceRegistry` registriert, gefolgt von `RunWirePhase` und `RunValidatePhase`.
    
4. `EngineBootstrap` instanziiert den `EngineContext`, die `EngineLoop` sowie die `EngineLoopRegistry` und bindet Callbacks an die Fenster-Schnittstelle (`Loaded` und `OnClose`).
    
5. Sobald das Fenster geladen ist (`Loaded`), werden Runtime-Phasen der Module aktiviert.
   Anschließend wird die Game-Anwendung mit `GameServices` initialisiert.
   Falls die Game-Implementierung zusätzliche Lifecycle-Verträge besitzt,
   werden diese über `RuntimeRegistry` registriert.
    
6. `EngineBootstrap.Build` gibt die erzeugte `TKingEngine`-Instanz zurück.
    
7. `TKingEngine.Run()` startet schließlich die Ausführungsschleife über `loop.Run()`.
    

### ❓ Welche Prozesse führt sie aus?

1. **Start / Instanziierung:** Erhält einen Logger und erstellt interne Basissysteme wie `EventBus` und `TimeManager`.
    
2. **Modul-Registrierung:** Registriert alle Engine-Module im `EngineOrchestrator`.
    
3. **Pre-Runtime Orchestrierung:** Sequentielles Ausführen von Build-, Config-, Wire- und Validate-Phasen.
    
4. **Service-Registrierung:** Registriert Backend-Services für Fenster, Input, Cursor und Renderer.
    
5. **Context & Loop Setup:** Erzeugt `EngineContext`, `EngineLoop` und `EngineLoopRegistry`.
    
6. **Event-Kopplung:** Bindet `RunActivatePhase`, `RunRuntimePhase` und `game.LoadServices` an das `Loaded`-Event des Fensters sowie `RunDisposePhase` an das `OnClose`-Event.
    
7. **Execution Handoff:** Delegiert den Anwendungsstart via `TKingEngine.Run()` an die `EngineLoop`.
    
* **Was darf sie nicht tätigen?**:
    
    * Keine Definition konkreter Modul-Logiken oder direkter Komponenten-Schleifen.
        
    * Kein Verwalten aktiver Frame-Ticks oder Performance-Messungen während der Laufzeit (obliegt der `EngineLoop`).
        
    * `TKingEngine` darf nicht außerhalb des Bootstrappers instanziiert werden.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die Kompositions- und Initialisierungsaufgaben für das Gesamtsystem sowie den Host-Start für das übergebene `IGameApplication` aus.
    
    * IInitializable – Optionaler Startup-Lifecycle für Runtime-Systeme.
        
    * IPreTickable – Frühe Frame-Vorbereitungsphase.
        
    * ITickable – Variable Frame-Simulation.
        
    * IFixedTickable – Deterministische Fixed-Step-Simulation.
        
    * IPostTickable – Nachbearbeitung nach Updates.
        
    * IRenderable – Rendering Phase.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Aufspannen des vollständigen Modul-Kompositionsgraphen.
        
    * Verdrahten von Modul-Backends, Services und Kontexten.
        
    * Koordination der sequentiellen Pre-Runtime-Lifecycle-Phasen.
        
    * Bindung von Fenster-Lebenszyklus-Events an Laufzeitaktivierung und Teardown.
        
    * Bereitstellung der öffentlichen `Run()`- und `Start()`-Einstiegspunkte.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Konkrete interne Logik oder Ausführungsdetails der einzelnen Module.
        
    * Laufzeit-Ticking und Render-Loop-Execution.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IGameApplication game` über `EngineBootstrap.Build()` oder `TKingEngine.Start()`.
        
    * `EngineLoop loop` im Konstruktor von `TKingEngine`.
        
* **Output**:
    
    * `TKingEngine`-Instanz aus `EngineBootstrap.Build()`.
        
    * `GameServices`-Instanz an `game.Initialize()`.
        
* **Datenfluss**: Das `IGame`-Objekt wird hineingereicht, woraufhin die Infrastruktur- und Modulinstanzen erzeugt, in Registries hinterlegt und schrittweise in `EngineContext` und `GameServices` gebündelt werden, um der Anwendungs- und Schleifenlogik bereitgestellt zu werden.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Der Bootstrap-Prozess findet einmalig beim Anwendungsstart statt. Reduziert wiederholte Initialisierung und verschiebt Aufbaukosten aus der Runtime.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Für die Instanziierung von `EngineBootstrap` ist eine gültige `ILogger`-Instanz erforderlich.
    
* Aufrufe von `Build()` und `Start()` setzen eine gültige Implementierung der `IGame`-Schnittstelle voraus.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `loadedHandler` wird garantiert nur ein einziges Mal beim Initialisieren des Fensters ausgeführt (selbstentfernender Event-Handler via `Loaded -= loadedHandler`).
    
* **Garantie**: Das Entsorgen aller Ressourcen (`RunDisposePhase`) wird automatisch beim Schließen des Fensters (`OnClose`) getriggert.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`EngineBootstrap` durchläuft und koordiniert die Pre-Runtime- und Laufzeit-Übergangsphasen:

1. **Create / Register**: Instanziierung der Module und Registrierung im Orchestrator.
    
2. **Build**: `RunBuildPhase()`
    
3. **Config**: `RunConfigPhase()`
    
4. **Wired**: Service-Registrierung & `RunWirePhase()`
    
5. **Validate**: `RunValidatePhase()`
    
6. Activate Runtime: - `RunActivatePhase()` - `RunRuntimePhase()`
    
7. Game Initialization: - `BuildGameContext()` - `IGameApplication.InitializeGame()`
    
8. Runtime Registration: - `Register IInitializable` - `Register IPreTickable` - `Register ITickable` - `Register IFixedTickable` - `Register IPostTickable` - `Register IRenderable`
    
9. Execution: - `EngineLoop` übernimmt `Tick`, `FixedTick` und `Render-Zyklen`.
    
10. **Dispose**: Registrierung von `RunDisposePhase()` auf das `Window.OnClose`-Event.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`EngineBootstrap` fungiert als Zünd- und Verdrahtungs-Orchestrator, der die Phasen beim Anwendungsstart in der korrekten Reihenfolge anstößt und die Hooks für die Laufzeit- und Abbauphase setzt.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn der Lifecycle nicht durchlaufen wird, werden die Engine-Module nicht konfiguriert, Context- und Service-Verbindungen nicht aufgebaut und die Ausführungsschleife (`EngineLoop`) nicht gestartet, wodurch die Anwendung nicht lauffähig ist.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[TKingEngine.Start] ➔ [EngineBootstrap.Build] ➔ Register Modules ➔ Build/Config Phase ➔ Wire/Validate Phase ➔ Hook Window Events ➔ [TKingEngine.Run]

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    GameApp[IGame Application] -->|Start| TEngine[TKingEngine.Start]
    TEngine -->|instanziiert| Bootstrap[EngineBootstrap]
    Bootstrap -->|Build| Orchestrator[EngineOrchestrator]
    
    subgraph Module Registration
        Bootstrap -->|Register| WinMod[WindowModule]
        Bootstrap -->|Register| InMod[InputModule]
        Bootstrap -->|Register| CurMod[CursorModule]
        Bootstrap -->|Register| RenMod[RendererModule]
    end

    subgraph Service Wiring
        Bootstrap -->|Register Service| WinSvc[WindowBackendServices]
        Bootstrap -->|Register Service| InSvc[InputBackendServices]
        Bootstrap -->|Register Service| CurSvc[CursorBackendServices]
        Bootstrap -->|Register Service| RenSvc[RendererBackendServices]
    end

    Bootstrap -->|creates| Context[EngineContext]
    Bootstrap -->|creates| Loop[EngineLoop]
    Bootstrap -->|returns| EngineInst[TKingEngine Instance]
    EngineInst -->|Run| Loop

```

* **Interfaces**:
    
    * `IGameApplication`
        
    * `IEventBus`
        
    * `IModuleContext`
        
    * `IWindowBackendServices`
        
    * `IInputBackendServices`
        
    * `ICursorBackendServices`
        
    * `IRendererBackendServices`
        

* **Core & Infrastructure**:
    
    * `EngineOrchestrator`
        
    * `EngineContext`
        
    * `EngineLoop`
        
    * `EngineLoopRegistry`
        
    * `RuntimeRegistry`
        
    * `GameServices`
        
    * `EngineEventBus`
        
    * `EngineTimeManager`
        

---
