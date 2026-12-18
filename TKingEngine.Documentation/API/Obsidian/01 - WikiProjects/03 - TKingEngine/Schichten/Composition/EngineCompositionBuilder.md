---
Datum: 18.12.2026
Aktualisiert: 18.12.2026
Siehe auch:
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Keeper]]"
Tags:
  - Documentation
  - Engine
  - TKE
  - Composition
Architektur: "7.0"
---

# 🧩 EngineCompositionBuilder

## 🧱 1.0 Architektur

`EngineCompositionBuilder` ist der interne Composition-Einstieg in `TKingEngine.Composition`. Er baut eine einzelne vollständige Runtime-Zusammensetzung und gibt Root einen `Action`-Einstieg, der den Plattformloop startet.

| Element | Standort | Verantwortung |
|---|---|---|
| `EngineCompositionBuilder` | `TKingEngine.Composition/EngineCompositionBuilder.cs` · `TKingEngine.Composition` | Config-Vorbereitung, Modul-/Service-Registrierung, Core-Runtime-Wiring und Callbackbindung |
| `ModuleRegistration` | `TKingEngine.Composition/Registration/ModuleRegistration.cs` · `TKingEngine.Composition.Registration` | konkrete Module erzeugen, Modulverträge registrieren, Dependency-Plan anwenden |
| `ServiceRegistration` | `TKingEngine.Composition/Registration/ServiceRegistration.cs` · `TKingEngine.Composition.Registration` | allgemeine Engine- und Infrastructure-Services registrieren |
| `ModuleDependencyPlanner` | `TKingEngine.Composition/Module/Dependency/ModuleDependencyPlanner.cs` · `TKingEngine.Composition.Module.Dependency` | lifecycle-ordering prerequisites planen und fehlerhafte Graphen ablehnen |
| `EngineRuntimeLifecycleBindings` | `TKingEngine.Composition/Runtime/EngineRuntimeLifecycleBindings.cs` · `TKingEngine.Composition.Runtime` | Loaded-, Shutdown-, Completion- und Disposal-Callbacks an Core binden |

Composition ist die Runtime-Assembly mit einer direkten Projektreferenz auf `TKingEngine.Modules`. Die Modul-Lifecycle-Verträge (`IModule`, Phaseninterfaces und `IRuntimeRegistry`) liegen im Core, den Modules bereits referenziert. Core und Modules referenzieren Composition nicht. Root kennt nur den Start-/Build-Einstieg und besitzt keine direkten Referenzen auf Modules, Graphics oder Core.

Die Klassen in Composition **bauen und verbinden** vorhandene Implementierungen. Sie implementieren keine Graphics-, Shader-, Mesh-, Texture-, Asset- oder GameContext-Fachlogik. `GameContext`, Runtime-Adapter und der Game-Thread-Service liegen in Core; Modul-Payloads und engine-interne Datenverträge liegen in Internal oder im zuständigen Modul.

### Architekturbeziehungen

```mermaid
flowchart LR
    Root["Root.EngineIgniter"] --> Builder["Composition.EngineCompositionBuilder"]
    Builder --> Config["Modules.Configuration"]
    Builder --> Registration["ModuleRegistration"]
    Builder --> Services["ServiceRegistration"]
    Registration --> Modules["Module implementations"]
    Registration --> Planner["ModuleDependencyPlanner"]
    Builder --> Core["Core runtime and orchestrator"]
    Modules --> Internal["Internal contracts"]
    Core --> Internal
```

## ⚙️ 2.0 Funktionsmechanismus

### Verantwortlichkeiten

| Zuständig | Nicht zuständig |
|---|---|
| Engine-/Game-Konfigurationsroots und Provider-Auswahl vor der Modulinstanziierung über das Configuration-Modul aufrufen | Konfigurationsdateien oder Provider-Policy selbst implementieren |
| Modulinstanzen über `ModuleRegistration` erzeugen und Lifecycle-Reihenfolge planen | Manager, Facades, Backends oder modulinterne Ressourcen besitzen |
| Engine-/Infrastructure-Services über `ServiceRegistration` in Core-Registry eintragen | einen zweiten allgemeinen Servicecontainer einführen |
| Core-Orchestrator, Core-Loop, GameContext und Thread-Callbacks zusammenführen | Frame-Ticks, Renderbefehle oder Modulressourcen implementieren |
| Window-Loaded, Shutdown und Disposal an `EngineRuntimeLifecycleBindings` binden | Module selbst freigeben |

### Aufbaufolge

| Schritt | Ablauf |
|---:|---|
| 1 | Engine- und Game-Konfigurationsroots im Configuration-Modul auflösen |
| 2 | `boot/*.toml` laden und Engine-Defaults mit Game-Overrides mergen |
| 3 | Providerwerte in neutrale Settings umwandeln und Kombination validieren |
| 4 | Module instanziieren und provider-owned Serviceverträge registrieren |
| 5 | `ModuleDependencyPlanner` plant die `IModule.Dependencies`-Prerequisites |
| 6 | Core- und Backend-Services registrieren |
| 7 | `Build → Configure → Wire → Validate` über `EngineOrchestrator` ausführen |
| 8 | Core Context, Loop und GameContext verdrahten; Runtime-Callbacks binden |
| 9 | Root erhält `loop.Run` als Startdelegate und ruft ihn auf |

## 🧪 3.0 Verhalten

Der Build ist synchron und muss auf dem Platform-Eigentümerthread stattfinden. Die Composition bindet Core-Threadrollen und delegiert Rollenprüfung und Lifecycle-Ausführung an Core. Module-zu-Modul-Servicezugriffe sind über `ModuleServiceContractAttribute` mit Provider und Consumer deklariert.

Fehler während Modulregistrierung oder Pre-Runtime-Phasen führen zum Composition-Rollback. Worker-Pool und Threading-Kontext werden ebenfalls freigegeben; ursprüngliche und Cleanup-Fehler werden erhalten bzw. aggregiert. Im Laufzeit-Shutdown koordiniert Core die Threadstopps; danach veranlasst Composition den Modul- und Runtime-System-Abbau.

Der Builder ist pro Startvorgang vorgesehen. Ein dauerhafter Composition-Container oder die Verwaltung mehrerer Game-Instances wird nicht bereitgestellt.

## 🔄 4.0 Cycle

`EngineCompositionBuilder.Build(game, gameConfig)` erstellt einen vollständigen, noch nicht laufenden Aufbau und gibt einen Startdelegate zurück. Root ruft diesen Delegate synchron auf. Das native Loaded-Ereignis markiert den Übergang von den vorbereitenden Modulphasen zur Aktivierung von Hardware und Runtime-Systemen.

```text
Configuration bootstrap
  → Module registration and dependency plan
  → Build → Configure → Wire → Validate
  → native Window.Loaded
  → Activate → Runtime registration
  → Render/Game runtime
  → Shutdown → Runtime stopped → Disposed
```

## 🔁 5.0 Pipeline

```mermaid
sequenceDiagram
    participant Root as EngineIgniter
    participant Comp as EngineCompositionBuilder
    participant Config as Configuration module
    participant Reg as ModuleRegistration
    participant Plan as ModuleDependencyPlanner
    participant Core as Core orchestrator/loop
    participant Mods as Engine modules

    Root->>Comp: Build(game, gameConfig)
    Comp->>Config: Resolve roots, load boot merge, resolve providers
    Comp->>Reg: Register modules and services
    Reg->>Plan: Plan(module instances)
    Plan-->>Reg: Deterministic prerequisite order
    Reg->>Core: Register ordered IModule instances
    Core->>Mods: Build / Configure / Wire / Validate
    Comp->>Core: Bind runtime callbacks
    Comp-->>Root: Return loop.Run delegate
    Root->>Core: Run
    Core->>Mods: Activate / Runtime / Shutdown / Disposed
```

## 🔗 6.0 Verweise

| Bauteil | Rolle |
|---|---|
| `EngineIgniter` | öffentlicher Root-Einstieg und `IEngineStartup`-Implementierung |
| `EngineOrchestrator` | Core-seitige Phasenmaschine und Modul-Lifetime-Koordination |
| `EngineLoop` | Platform-, Game-, Render- und Worker-Runtime |
| `ModuleServiceContractAttribute` | interne Provider-/Consumer-Policy für Modul-Serviceverträge |
| `IModule.Dependencies` | von Modulen deklarierte Reihenfolge-Prerequisites |
| `ModuleDependencyPlanner` | Topologisierung, fehlende Dependency- und Cycle-Erkennung |
| `ConfigurationBootstrapLoader` / `ConfigurationProviderResolver` | Config-Modul-Logik vor Modulinstanziierung |

