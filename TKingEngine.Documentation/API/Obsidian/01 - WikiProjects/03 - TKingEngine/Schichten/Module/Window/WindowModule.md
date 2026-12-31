---
Datum: 27.07.2026
Siehe auch:
  - "[[CursorModule]]"
  - "[[InputModule]]"
  - "[[RendererModule]]"
  - "[[RuntimeRegistry]]"
Tags:
  - Documentation
  - Module
  - Module
  - TKE
  - Window
---

# 🧱 WindowModule

Das `WindowModule` fungiert als reine Orchestrierungsschicht innerhalb der Engine-Architektur. Es verwaltet den Lebenszyklus des **Fenster-Subsystems** und entkoppelt die Erstellung des konkreten Fenster-Backends von der hochstufigen Fensterverwaltung.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `TKingEngine.Modules`
    
* **Namespace**: `TKingEngine.Modules.Window`
    
    * **Klasse**: `WindowModule`
        
    * **Implementierung**: Implementiert alle Kern-Lifecycle-Interfaces (`IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`).
        

### ❓ Warum existiert diese Klasse?

Das `WindowModule` wurde geschaffen, um das Fenster-Subsystem dynamisch und datengetrieben über die Engine-Konfiguration (`EngineConfig.Window`) einzubinden, ohne direkte Abhängigkeiten zu konkreten Bibliotheken (wie Silk.NET, GLFW oder SDL) im Modul selbst zu verankern. Es stellt abstrahierte Zugriffe auf `InputContext` und `NativeHandle` bereit, welche bei erstmaligem Zugriff lazy erzeugt und gecached werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Implementiert `TKingEngine.Core.Module.IModule` und die Core-Lifecycle-Verträge.
        
* **Klasseneigenschaften**:
    
    * `internal sealed class WindowModule`
        
* **Direkte Beziehungen**:
    
    * `ILogger` – _Wird zur Diagnose und Protokollierung der Modul-Phasen verwendet._
        
    * `IWindowBackendResolver` & `IWindowBackendServices` – _Lösen das konkrete `IWindowBackend` anhand der Konfiguration auf._
        
    * `IWindowBackend` & `IWindow` – _Stellen das zugrundeliegende native Fenster-System dar._
        
    * `WindowManager` – _Verwaltet den Lebenszyklus und die Ausführung des Fensters._
        
    * `WindowFacade` – _Bietet eine vereinheitlichte API-Fassade für Modulzugriffe._
        
    * `IWindowInputContext` & `INativeWindowHandle` – _Liefern gecachte Zugriffe auf Eingabe-Subsysteme und native Betriebssystem-Handles._
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen Backend-Auflösung, Fassade und Manager garantiert vollständige Unabhängigkeit von konkreten Windowing-Bibliotheken.

**Gründe für das Design:**
    
    * **Datengetriebene Backend-Wahl:** Das Fenster-Backend kann über Einstellungen geändert werden, ohne Code-Änderungen an Modulen vorzunehmen.
    
    * **Lazy-Initialization für native Handles:** `InputContext` und `NativeHandle` werden erst bei Bedarf (und nach der Fenster-Initialisierung) erzeugt, um Abstürze durch ungültige System-Pointers zu vermeiden.
    
    * **Reine Orchestrierung:** Das Modul delegiert operative Aufgaben vollständig an `WindowManager` und `WindowFacade`.
    

### ❓ Fehlerverhalten?

* `Validate()`: Wirft eine `ArgumentNullException`, falls `Backend` oder `Manager` während der `Wire()`-Phase nicht erfolgreich instanziiert wurden.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das Modul wird vom `EngineOrchestrator` durch die standardisierten Lifecycle-Phasen geführt. Hauptaufgabe ist die Bereitstellung des Fenster-Subsystems in der `Wire()`-Phase.

### ❓ Welche Prozesse führt sie aus?

1. **Wire:** Holt `IWindowBackendServices` ab, erzeugt einen Backend-Resolver mit den Engine-Konfigurationen (`Window`, `Renderer`, `Graphics`), löst das `IWindowBackend` auf und instanziiert `WindowFacade` sowie `WindowManager`.
    
2. **Validate:** Stellt sicher, dass `Backend` und `Manager` nicht `null` sind.
    
3. **Lazy Accessors:** Reicht bei Aufruf von `InputContext` oder `NativeHandle` die gekapselten Instanzen über die Fassade weiter und speichert diese lokal ab.
    
4. **Dispose:** Setzt alle internen Referenzen (`Manager`, `Backend`, `inputContext`, `nativeHandle`) auf `null`.
    

* **Was darf sie nicht tätigen?**:
    
    * Der Zugriff auf `InputContext` und `NativeHandle` ist erst vorgesehen, nachdem die Fensterinitialisierung durch den Orchestrator abgeschlossen wurde.
        
    * Darf **keine** direkten Typen konkreter Windowing-Bibliotheken referenzieren.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie bereitet die Fensterinfrastruktur für das Gesamtsystem und abhängige Grafik-/Input-Module vor.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die phasenkonforme Initialisierung des Fenster-Subsystems.
        
    * Die Bereitstellung von Fassade, Manager, Input-Kontext und nativem Handle für andere Subsysteme.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das direkte Rendering oder das Ausführen der Event-Schleife (obliegt dem Backend bzw. Manager).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger` über Konstruktor.
        
    * `IServiceContext` für Window-Backend- und Threading-Dienste in `Wire`; Configuration-Contracts werden dort über `IModuleContext` bezogen.
        
    * Konfigurationsdaten aus `EngineConfig`.
        
* **Output**:
    
    * `Manager` (`WindowManager`)
        
    * `Facade` (`WindowFacade`)
        
    * `Backend` (`IWindowBackend`)
        
    * `Window` (`IWindow`)
        
    * `InputContext` (`IWindowInputContext`)
        
    * `NativeHandle` (`INativeWindowHandle`)
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* `InputContext` und `NativeHandle` nutzen Backing-Fields (`??=`), um teure Erzeugungs- und Fassadenaufrufe nach dem ersten Aufruf zu vermeiden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Vor dem Zugriff auf `InputContext` oder `NativeHandle` muss die Phase `Activate()` erreicht bzw. das native Fenster geladen worden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `InputContext` und `NativeHandle` erzeugen über die Laufzeit hinweg jeweils genau eine eindeutige Instanz pro Modul-Lebenszyklus.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Das Modul durchläuft den vollständigen Lifecycle-Ablauf:

1. **Build**: Übersprungen (_skipped_).
    
2. **Config**: Übersprungen (_skipped_, auf `Wire` verschoben).
    
3. **Wire**: Erstellung von Resolver, Backend, Fassade und Manager.
    
4. **Validate**: Null-Prüfung aller kritischen Instanzen.
    
5. **Activate**: Übersprungen (_skipped_).
    
6. **Runtime**: Übersprungen (_skipped_).
    
7. **Dispose**: Gibt die lokalen Cache-Referenzen frei und entfernt die verwalteten Modulreferenzen (`Manager`, `Backend`, `InputContext`, `NativeHandle`). Die Fassade und Resolver-Referenzen bleiben aktuell bestehen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Das Laden, Verknüpfen und spätere Freigeben aller fensterspezifischen Komponenten.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne die `Wire()`-Phase stehen für nachfolgende Module (z. B. Renderer oder Input) keine Fenster-Handles und kein Grafik-Kontext zur Verfügung.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[EngineConfig] ➔ Wire() ➔ [IWindowBackendResolver] ➔ [IWindowBackend] ➔ [WindowFacade] ➔ [WindowManager]

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    subgraph WindowModule Lifecycle
        WM[WindowModule]
        WM -->|1 Wire| W_Wire[Resolve Backend & Create Facade/Manager]
        WM -->|2 Validate| W_Val[Check Non-Null]
        WM -->|3 Dispose| W_Disp[Nullify References]
    end

    subgraph Dependencies & Output
        Services[IWindowBackendServices] -->|Creates| Resolver[IWindowBackendResolver]
        Resolver -->|Resolves| Backend[IWindowBackend]
        Backend --> Facade[WindowFacade]
        Facade --> Manager[WindowManager]
        Facade -->|Lazy| Input[IWindowInputContext]
        Facade -->|Lazy| Handle[INativeWindowHandle]
    end

    W_Wire --> Services
```

* **Interfaces**:
    
    * `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`
        
    * `IWindowBackendServices`, `IWindowBackendResolver`, `IWindowBackend`, `IWindow`
        
    * `IWindowInputContext`, `INativeWindowHandle`
        
* **Klassen & Konfigurationen**:
    
    * `WindowManager`, `WindowFacade`, `EngineConfig`
        

---
