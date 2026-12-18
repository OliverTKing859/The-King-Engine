---
Datum: 24.07.2026
Aktualisiert: 25.07.2026
Siehe auch:
  - "[[EngineCompositionBuilder]]"
  - "[[ModuleLifecycle]]"
  - "[[ModuleContext & ModuleService]]"
  - "[[ModuleRegistry & ServiceRegistry]]"
tags:
  - Core
  - Documentation
  - Engine
  - Orchestrator
  - TKE
---

# 🧠 Engine-Orchestrator

> [!warning] Historischer Architekturstand
> Diese Detailseite enthält alte Typen (`IModuleServices`, `IModuleServiceRegistry`) und veraltete Lifecycle-Signaturen. Aktuell orchestriert Core Module über `IModuleRegistry`/`IModuleContext`; Engine- und Backend-Dienste laufen separat über `IServiceRegistry`/`IServiceContext`. Maßgeblicher Stand: [[Engine Module Lifecycle]] und [[Engine Lifecycle]].

Die Klasse `EngineOrchestrator` bildet die zentrale Orchestrierungs-Root der Engine und ist für die Verwaltung des gesamten **Module-Lifecycles** von der Registrierung über die phasenweise Initialisierung bis hin zur geordneten Entsorgung (Disposal) zuständig.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Core`
    

- **Namespace**: `TKingEngine.Core.Orchestrator`
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Kompositionspunkt (Single Composition Entry Point), um eine **deterministische Ausführungsreihenfolge** aller Engine-Module beim Starten und Herunterfahren des Systems zu garantieren. Sie verhindert undefinierte Zustände und Unvorhersehbarkeiten in der Modulabhängigkeit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IModuleContext` – *Gemeinsamer Kontext zur Abhängigkeitsauflösung.*
        
    - `IModuleRegistry` – *Register zur Verwaltung von Modulinstanzen und deren Lebensdauer.*
        
    
    - `IModuleServices` – *Service-Container für den typbasierten Laufzeit-Lookup.*
        
    - `IModuleServiceRegistry` – *Gateway zur Registrierung von Services während der Kompositionsphase.*
        
    
    - `IModule` – *Grundlegende Schnittstelle aller verwalteten Modulinstanzen.*
        
    
    - `IBuildableModule` – *Modul-Schnittstelle für die Build-Phase.*
        
    - `IConfigurableModule` – *Modul-Schnittstelle für die Konfigurations-Phase.*
        
    - `IWireableModule` – *Modul-Schnittstelle für die Verdrahtungs-Phase.*
        
    - `IValidatableModule` – *Modul-Schnittstelle für die Validierungs-Phase.*
        
    - `IRuntimeableModule` – *Modul-Schnittstelle für die Laufzeitregistrierungs-Phase.*
        
    - `IDisposableModule` – *Modul-Schnittstelle für die Teardown- / Entsorgungs-Phase.*
        

- **Klasseneigenschaften**:
    - `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?


Der Orchestrator wurde entwickelt,
um eine **deterministische Ausführungsreihenfolge** von Modulen garantiert einzuhalten und
explizite Bugs durch unvorhersehbare Ladezeitpunkte zu vermeiden.

**Gründe für das Design:**
    
- **Kapselung & Sicherheit:** Trennung von Modul-Registrierung, Service-Binding und Ausführung.
    
- **Erweiterbarkeit:** Neue Module können einfach über die `IModule`-Schnittstellen hinzugefügt werden, ohne den Kern-Loop zu verändern.
    
- **Alternative (Verworfen):** Ursprünglich wurde ein Singleton-Ansatz in Betracht gezogen. Mit wachsender Engine-Größe wurde dieser jedoch verworfen, da er zu hoher Kopplung führte. Der Orchestrator bietet stattdessen einen klaren, deterministischen Kompositionspunkt.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions in den einzelnen Phasenmethoden werden an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `EngineOrchestrator` sammelt Module über die Methode `Register<TModule>(TModule module)` in einer internen Liste (`List<IModule> order`). Anschließend schaltet er in separaten Methoden aufgerufen (`RunBuildPhase`, `RunConfigPhase`, etc.) alle registrierten Module sequentiell durch die jeweiligen Phasen. In der `Dispose`-Phase durchläuft er die Liste in umgekehrter Reihenfolge (`reverse order`).

### ❓ Welche Prozesse führt sie aus?

1. **Register:** Nimmt Modulinstanzen entgegen, trägt sie in das `moduleRegistry` ein und speichert die Ausführungsreihenfolge in der Liste `order`.
    
2. **RunBuildPhase:** Führt `Build()` für alle Module aus, die `IBuildableModule` implementieren.
    
3. **RunConfigPhase:** Führt `Config()` für alle Module aus, die `IConfigurableModule` implementieren.
    
4. **RunWirePhase:** Führt `Wire(moduleContext, moduleServices)` für alle Module aus, die `IWireableModule` implementieren.
    
5. **RunValidatePhase:** Führt `Validate()` für alle Module aus, die `IValidatableModule` implementieren.
    
6. **RunActivatePhase:** Führt `Activate()` für alle Module aus, die `IActivatableModule` implementieren.
    
7. **RunRuntimePhase:** Führt `Runtime(registry)` für alle Module aus, die `IRuntimeableModule` implementieren.
    
8. **RunDisposePhase:** Führt `Dispose()` für alle Module, die `IDisposableModule` implementieren, in umgekehrter Registrierungsreihenfolge aus.
    

- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Orchestrierungsaufgaben für das Gesamtsystem und die registrierten Module aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    - `IModuleRegistry` verwaltet Besitz und Zugriff.
        
    - `order` verwaltet ausschließlich deterministische Ausführungsreihenfolge.
        
    
    - Aufrechterhaltung der exakten Registrierungsreihenfolge der Module.
        
    - Sequentielle Ausführung aller Lifecycle-Phasen.
        
    - Entsorgung der Module in umgekehrter Reihenfolge.
        
    - Bereitstellung des `Context` und der `ServiceRegistry`.
        

- **Ausdrücklich nicht verantwortlich für**:
    - Die konkrete interne Logik oder Implementierung der einzelnen Module.
        
    - Direktes Loop-Execution Management (überlässt dies `IRuntimeRegistry`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    - `TModule module` über `Register<TModule>()`.
        
    -  `IRuntimeRegistry registry` in `RunRuntimePhase()`.
        

- **Output**:
    - `Context` (`IModuleContext`)
        
    - `ServiceRegistry` (`IModuleServiceRegistry`)
        
    - `ModuleCount` (`int`)
        

- **Datenfluss**: Modul-Instanzen fließen bei der Registrierung hinein, werden intern in `order` gehalten und während der Phasenaufrufe mit den jeweiligen Infrastruktur-Objekten (`Context`, `Services`, `Registry`, `Builder`) versorgt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

- Allokationen finden primär während der Registrierung statt (`order.Add(module)`). Die Phasen-Durchläufe iterieren ohne neue Allokationen direkt über die bestehende Liste.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Erfordert gültige Instanzen von `IModuleContext`, `IModuleRegistry`, `IModuleServices` und `IModuleServiceRegistry` bei der Instanziierung.
    
- Empfohlene Initialisierung erfolgt über die statische Factory-Methode `EngineOrchestrator.Create(ILogger logger)`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Deterministische Ausführungsreihenfolge aller Lifecycle-Phasen in exakt der Reihenfolge der Registrierung (bzw. exakt umgekehrt während der `DisposePhase`).
    
- **Invariante**: Lifecycle-Phasen dürfen nur in definierter Reihenfolge ausgeführt werden.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse steuert selbst den **Orchestrator-Cycle** aller Engine-Module:

1. `Register`
    
2. `Build` (`RunBuildPhase`)
    
3. `Config` (`RunConfigPhase`)
    
4. `Wire` (`RunWirePhase`)
    
5. `Validate` (`RunValidatePhase`)
    
6. `Activate` (`RunActivatePhase`)
    
7. `Runtime` (`RunRuntimePhase`)
    
8. `Dispose` (`RunDisposePhase` – in umgekehrter Reihenfolge)
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als die steuernde Root-Komponente, die den Durchlauf der einzelnen Phasen initiiert und steuert.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn der Cycle nicht abgearbeitet wird, werden die Module nicht initialisiert, Abhängigkeiten nicht verdrahtet und Laufzeitkomponenten nicht registriert, wodurch das Gesamtsystem betriebsunfähig bleibt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
[Register] ➔ Build ➔ Config ➔ Wire ➔ Validate ➔ Activate ➔ Runtime ➔ Dispose (Reverse)
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Factory[EngineOrchestrator.Create] -->|instanziiert| Context[ModuleContext]
    Factory -->|instanziiert| Registry[ModuleRegistry]
    Factory -->|instanziiert| Services[ModuleServices]
    Factory -->|instanziiert| ServiceRegistry[ModuleServiceRegistry]
    
    App[Engine Startup] -->|1 Register| Orchestrator[EngineOrchestrator]
    Orchestrator -->|speichert Reihenfolge| OrderList[List<IModule>]
    
    subgraph Lifecycle execution
        Orchestrator -->|2 RunBuildPhase| Build[IBuildableModule]
        Orchestrator -->|3 RunConfigPhase| Config[IConfigurableModule]
        Orchestrator -->|4 RunWirePhase| Wire[IWireableModule]
        Orchestrator -->|5 RunValidatePhase| Validate[IValidatableModule]
        Orchestrator -->|6 RunActivatePhase| Activate[IActivatableModule]
        Orchestrator -->|7 RunRuntimePhase| Runtime[IRuntimeableModule]
    end

    subgraph Teardown
        Orchestrator -->|8 RunDisposePhase Reverse| Dispose[IDisposableModule]
    end
```

- **Interfaces**:
    
    - `IModule`
        
    - `IBuildableModule`
        
    - `IConfigurableModule`
        
    - `IWireableModule`
        
    - `IValidatableModule`
        
    - `IActivatableModule`
        
    - `IRuntimeableModule`
        
    - `IDisposableModule`
        

- **Context & Registries**:
    
    - `IModuleContext`
        
    - `IModuleRegistry`
        
    - `IModuleServices`
        
    - `IModuleServiceRegistry`
        

- **Engine Loop**:
    
    - `IRuntimeRegistry`
        

---
