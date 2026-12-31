---
Datum: 27.07.2026
Siehe auch:
  - "[[InputModule]]"
  - "[[RendererModule]]"
  - "[[WindowModule]]"
  - "[[RuntimeRegistry]]"
Tags:
  - Documentation
  - Module
  - Module
  - Cursor
  - TKE
---

# 🖱️ CursorModule (`TKingEngine.Modules.Cursor`)

Das `CursorModule` fungiert als reine Orchestrierungsschicht für das **Cursor-Subsystem** der Engine. Es kapselt die Hardware- und Fenster-Betriebssystem-Zugriffe zur Steuerung des Mauscursors (Sichtbarkeit, Sperren/Locking, Cursor-Modus und Positionierung) und stellt eine saubere Fassade (`CursorFacade`) für das Gameplay bereit.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `TKingEngine.Modules`
    
* **Namespace**: `TKingEngine.Modules.Cursor`
    
    * **Klasse**: `CursorModule`
        
    * **Implementierung**: Implementiert alle Kern-Lifecycle-Interfaces (`IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`).
        

### ❓ Warum existiert diese Klasse?

Das `CursorModule` abstrahiert plattformspezifische Cursor-Operationen (z. B. Silk.NET oder OS-spezifische Cursor-Handhabung). Es entkoppelt das Gameplay direkt von nativen Fensterschnittstellen und ermöglicht eine datengetriebene Wahl des Cursor-Backends zur Laufzeit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Gebunden an die Lifecycle-Interfaces des `Composition`-Frameworks.
        
    * Öffentliche Fassade: `CursorFacade` (wird von externen Gameplay-Systemen konsumiert).
        
* **Klasseneigenschaften**:
    
    * `internal sealed class CursorModule`
        
* **Direkte Beziehungen**:
    
    * `ILogger` – _Protokollierung und Diagnose der Lifecycle-Phasen._
        
    * `WindowModule` – _Liefert den Host-Kontext (`WindowModule.Facade` und `WindowModule.InputContext`)._
        
    * `InputModule` – _Liefert das Interface `IInput` für Mauszustände und Delta-Resets._
        
    * `ICursorBackendServices` & `ICursorBackend` – _Dienste zur Erzeugung und Auflösung des konkreten Cursor-Backends._
        
    * `CursorState` – _Zentraler Container für Modi, Offsets und Hardware-Capabilities._
        
    * `CursorManager` – _Steuert die Synchronisation von Cursor-Zuständen vor jedem Frame._
        
    * `CursorFacade` – _Öffentliche API für sichere Cursormanipulationen (Sichtbarkeit, Sperren, Modi)._
        
    * `IRuntimeRegistry` – _Registrierungsstelle für die PreUpdate-Schleife._
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung von Low-Level-Hardware-Backend (`ICursorBackend`) und High-Level-Modellierung (`CursorState`, `CursorFacade`) sichert Modularität und Stabilität:

* **Framework-Unabhängigkeit:** Externe Systeme arbeiten nur mit `CursorFacade` und `CursorState`. Änderungen am Fenstersystem (z. B. Migration von Silk.NET auf GLFW/SDL) betreffen ausschließlich den Backend-Resolver.
    
* **Saubere Phasenbindung:** Hardwarenahe Ressourcen werden erst in `Activate()` gebunden, wenn `WindowModule` und `InputModule` voll einsatzbereit sind.
    
* **Zentralisierte Zustandssynchronisation:** Änderungen an Sichtbarkeit oder Cursor-Locking werden gesammelt und im `PreUpdate`-Schritt konsistent an das OS übergeben.
    

### ❓ Fehlerverhalten?

* `Validate()`: Wirft eine `ArgumentNullException`, falls `WindowModule` oder `ICursorBackendServices` in der `Wire()`-Phase nicht aufgelöst werden konnten.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das Modul durchläuft die Lifecycle-Phasen des `EngineOrchestrator`:

1. **Wire:** Injeziert die Abhängigkeiten `WindowModule`, `InputModule` sowie die Backend-Fabrik `ICursorBackendServices`.
    
2. **Validate:** Prüft die Vollständigkeit der benötigten Referenzen.
    
3. **Activate:** Erzeugt den Backend-Resolver, löst den konfigurierten `ICursorBackend` aus `EngineConfig.CursorBackend` auf und instanziiert `CursorState`, `CursorManager` sowie `CursorFacade`.
    
4. **Runtime:** Registriert den `CursorManager` in der `PreUpdate`-Schleife.
    
5. **Dispose:** Entkoppelt den `CursorManager` und leert interne Referenzen.
    

### ❓ Welche Prozesse führt sie aus?

1. **Wire:** Bezieht `IWindowInputContract`, `ICursorWindowContract` und `IInputPlatformContract` über `IModuleContext`; `ICursorBackendServices` kommt aus `IServiceContext`.
    
2. **Validate:** Validiert `window` und `cursorBackendServices` mittels `ArgumentNullException.ThrowIfNull`.
    
3. **Activate:**
    
    * Baut den Backend-Resolver mit `window.InputContext`, `input.Input` und `logger`.
        
    * Löst das Backend (`ICursorBackend`) über `EngineConfig.CursorBackend` auf.
        
    * `CursorState` erhält die abstrahierte `IInput`-Schnittstelle, welche Mauszustand und Delta-Steuerung kapselt.
        
    * Instanziiert `CursorManager` und `CursorFacade`.
        
4. **Runtime:** Meldet den `CursorManager` bei der `IRuntimeRegistry` für `PreUpdate` an.
    
5. **Dispose:** Setzt Referenzen auf `Manager`, `window` und `cursorBackendServices` auf `null`.
    

* **Was darf sie nicht tätigen?**:
    
    * Darf in `Wire()` **keine** physischen OS- oder Fenster-Cursor-Operationen ausführen.
        
    * Darf **keine** direkte Rendering- oder UI-Cursor-Grafik zeichnen.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt die Cursor-Infrastruktur für die gesamte Engine bereit und orchestriert die Schnittstelle zwischen Hardware-Eingabe und Gameplay-Logik.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Lifecycle-Verwaltung des Cursor-Subsystems.
        
    * Auflösung und Initialisierung des konfigurierten Cursor-Backends.
        
    * Bereitstellung von `CursorState`, `CursorManager` und `CursorFacade`.
        
    * Registrierung der `PreUpdate`-Synchronisationsschleife.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Erzeugen des Fensters oder die direkte Verarbeitung nativer Fenster-Events.
        
    * Das Ausführen von Gameplay-Reaktionen auf Mauszeiger-Aktionen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger` über Konstruktor.
        
    * `IModuleContext` (liefert Window-/Input-Contracts) und `IServiceContext` (liefert `ICursorBackendServices`) in `Wire()`.
        
    * `EngineConfig.CursorBackend` zur Konfigurationsauswahl.
        
* **Output**:
    
    * `State` (`CursorState`)
        
    * `Manager` (`CursorManager`)
        
    * `Cursor` (`CursorFacade` — Öffentliche Schnittstelle)
        

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Das Modul erzeugt nach der Initialisierungsphase keine Speicherallokationen (GC Zero-Allocation im Frame-Loop). State-Prüfungen im `PreUpdate` sind hochgradig optimiert.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* `WindowModule` und `InputModule` müssen in der `Wire()`-Phase registriert sein und in der `Activate()`-Phase einen gültigen `InputContext` bzw. eine gültige `IInput`-Instanz bereitstellen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Die Fassade `Cursor` bietet eine typsichere und geschützte API zur Cursormanipulation ohne direkten Hardware-Zugriff.
    
* **Garantie**: Vor `Activate()` finden keine Änderungen am OS-Cursor statt.
    

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. **Build**: Übersprungen (_skipped_).
    
2. **Config**: Übersprungen (_skipped_).
    
3. **Wire**: Abholen der Modul- und Service-Abhängigkeiten.
    
4. **Validate**: Null-Prüfung aller kritischen Referenzen.
    
5. **Activate**: Backend-Erzeugung, State/Manager/Facade-Initialisierung.
    
6. **Runtime**: Registrierung im `PreUpdate` der Runtime-Registry.
    
7. **Dispose**: Trennen aller Manager- und Backend-Referenzen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Das kontrollierte Bereitstellen, Verknüpfen und Registrieren des Cursor-Subsystems.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne dieses Modul steht der Engine keine Steuerung des Mauszeigers (wie Lock-Modes für FPS-Kameras oder Verstecken des Cursors in Menüs) zur Verfügung.

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[WindowModule + InputModule] ➔ Activate() ➔ [ICursorBackendResolver] ➔ [ICursorBackend] ➔ [CursorState & CursorManager] ➔ Runtime() ➔ [IRuntimeRegistry] (PreUpdate)

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    subgraph CursorModule Lifecycle
        CM[CursorModule]
        CM -->|1 Wire| C_Wire[Fetch WindowModule, InputModule & ICursorBackendServices]
        CM -->|2 Validate| C_Val[Check Window & BackendServices Non-Null]
        CM -->|3 Activate| C_Act[Resolve Backend & Instantiate State/Manager/Facade]
        CM -->|4 Runtime| C_Run[Register Manager in PreUpdate]
        CM -->|5 Dispose| C_Disp[Clear References]
    end

    subgraph Dependencies & Subsystem Components
        WM[WindowModule] -->|Provides InputContext & Facade| Resolver[ICursorBackendResolver]
        IM[InputModule] -->|Provides IInput| Resolver
        CBS[ICursorBackendServices] -->|Creates| Resolver
        
        Resolver -->|Resolves EngineConfig.CursorBackend| Backend[ICursorBackend]
        
        Backend -->|Device| State[CursorState]
        WM -->|Facade| State
        IM -->|IInput| State
        
        State --> Manager[CursorManager]
        State --> Facade[CursorFacade]
        
        Manager -->|Registered to| Registry[IRuntimeRegistry]
    end

    C_Wire --> WM
    C_Wire --> IM
    C_Wire --> CBS
    C_Act --> Resolver
    C_Run --> Registry
```

* **Interfaces**:
    
    * `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`
        
    * `ICursorBackendServices`, `ICursorBackend`, `ICursorBackendResolver`
        
    * `IRuntimeRegistry`, `ILogger`
        
* **Klassen & Konfigurationen**:
    
    * `WindowModule`, `InputModule`, `CursorState`, `CursorManager`, `CursorFacade`, `EngineConfig`
        

---
