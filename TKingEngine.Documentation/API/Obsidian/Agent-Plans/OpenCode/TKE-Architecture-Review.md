# TKE-Architekturprüfung

> Prüfgrundlage: aktueller `TKingEngine.*`-Code nach Phase 8. Ältere Phasendokumente sind Planungshistorie, sofern sie nicht ausdrücklich als aktuell gekennzeichnet sind.

## 1. Aktuelle Architektur

```mermaid
flowchart TD
    ENGINE[TKingEngine]
    BOOT[EngineBootstrap]
    COMP[GameCompositionBuilder]
    PLAN[ModuleCompositionPlan]
    RUNTIME[GameRuntimeBuilder]
    ORCH[EngineOrchestrator]
    INSTANCE[GameInstance]
    ENGINE --> BOOT
    BOOT --> COMP
    COMP --> PLAN
    COMP --> ORCH
    BOOT --> RUNTIME
    RUNTIME --> INSTANCE
    ORCH --> INSTANCE
```

Die aktuelle Architektur trennt Engine Root, GameInstance-Composition, modul-/servicebezogene Contexts und Runtime-Loops.

## 2. Composition

Game-Requirements werden über `GameConfig.Requirements` beschrieben. `ModuleCompositionResolver` löst Capabilities und Dependencies in eine `ModuleCompositionPlan` auf. `GameCompositionBuilder` ist die aktuelle Root-Komponente, die Capabilities auf konkrete Root-Module abbildet.

Der Bootstrapper enthält nicht mehr die vollständige konkrete Modul- und Serviceliste. `GameRuntimeBuilder` erzeugt die Runtime-Shell um die vorbereitete Composition.

## 3. Lifecycle

Die maßgebliche Dokumentation ist:

`TKingEngine.Documentation/Architecture/TKE-Lifecycle.md`

Kurzfassung:

```text
Composition
    -> Build
    -> Config
    -> Service Registration
    -> Wire
    -> Validate
    -> Window Loaded oder headless Readiness
    -> Activate
    -> Runtime Registration
    -> Runtime
    -> GameInstance Close
    -> Reverse Module Dispose
```

## 4. Ownership

- `TKingEngine` besitzt Engine-Zustand und GameInstance-Registry.
- `GameInstance` besitzt Game, Config und Runtime-Handle.
- `GameCompositionBuilder` besitzt die Composition nur während des Aufbaus.
- `EngineOrchestrator` koordiniert den Lifecycle des ausgewählten Modulgraphen.
- `WindowRegistry` besitzt die WindowInstance-Sammlung einer Composition.
- `WindowInstance` besitzt Backend-/Context-/Facade-Zusammenhang.
- `GraphicsManager` besitzt den aktuellen Graphics-Backend-/Device-/Presenter-Pfad.
- `RendererManager` besitzt Renderqueue und Render-Integration der Runtime.
- Runtime-Registries sind pro Loop/Instance, nicht global.

## 5. Scope

| Scope | Aktuelle Komponenten |
| --- | --- |
| Engine | `TKingEngine`, Engine-State, GameInstance-Registry, Logger-/Config-Referenzen |
| GameInstance | Composition-Graph, Modul-/Service-Context, `GameContext`, Loop/Lifecycle, Time/Camera/Renderer-State |
| Window | `WindowInstance`, WindowId, natives Backend/Context, Focus/Extent/Minimize |
| Shared | Kein mutable Game-Runtime-State wird aktuell automatisch geteilt; Logger/Config-Referenzen können wiederverwendet werden |

## 6. Dependencies

Die aktuelle Dependency-Tabelle steht in:

`TKingEngine.Documentation/Architecture/TKE-Dependency-System.md`

Zyklus-Erkennung existiert im Resolver. Interne Modul-Dependencies sind teilweise weiterhin konkrete `Wire`-Zugriffe; Metadaten und Implementierung bilden daher noch kein vollständiges Descriptor-System.

## 7. Threading

TKE ist aktuell nicht multithreaded. Die Phase-7-Dokumentation beschreibt Affinitäten und zukünftige Grenzen in:

`TKingEngine.Documentation/Architecture/Phase 7 - MultiThread Ready Runtime Foundation.md`

EventBus, Lifecycle-Listen, Runtime-Registries und die meisten mutable Manager sind nicht concurrent-safe. Window/native APIs sind platform-affin; Graphics-/Renderer-Operationen sind Render-/Device-affin.

## 8. Entfernte bzw. konsolidierte Legacy-Strukturen

- Root-Bootstrapper-Modul-/Service-Liste nach `GameCompositionBuilder` verschoben.
- Runtime-Shell und GameContext-Projektion nach `GameRuntimeBuilder` verschoben.
- `WindowManager` semantisch durch `WindowRegistry` ersetzt.
- `WindowInstance` und `WindowRegistry` liegen unter `TKingEngine.Modules.Window`.
- `PrimaryWindow` durch explizite `LegacyWindowId` im verbleibenden Kompatibilitätspfad ersetzt.
- `CameraInputConfiguration` aus `IGameContext` und `EngineConfig` entfernt; sie ist GameConfig-Eingabe.
- Engine- und GameInstance-Zustände explizit gemacht.
- Window-Close ist kein globaler Engine-Shutdown-Trigger.
- Keine persistenten TKE-Modul-/Window-/Game-Singletons im aktuellen Buildpfad gefunden.

## 9. Verbleibende technische Schulden

- `IGameContext` stellt noch den historischen Vollsatz von Modul-Properties bereit, auch wenn Capabilities optional sind.
- `GameRuntimeBuilder` kennt noch konkrete Legacy-Facades über `TryGet`.
- GameInstance wird vor sichtbarer Window-Native-Readiness auf `Running` gesetzt.
- Headless besitzt noch keinen echten Tick-Scheduler.
- Activation-Rollback und partielle Composition-Bereinigung sind unvollständig.
- `EngineConfig` ist weiterhin ein gemischter technischer Composition-Input.
- `Window.Close()` kann Runtime-Registrierungen schließen, ohne die komplette Modul-Composition zu disposen, wenn nicht der GameInstance-Close-Pfad verwendet wird.
- Runtime Commands und Worker-Systeme existieren nicht.

## 10. Architekturrisiken

- Optionale Capabilities können über den nicht-optionalen Legacy-GameContext falsch verwendet werden.
- Konkrete Modulzuordnungen in `GameCompositionBuilder` müssen die einzige solche Root-Zuordnung bleiben.
- Ein zukünftiger engineweiter EventBus benötigt explizites Window-to-GameInstance-Routing.
- Aktuelle Lifecycle-Collections sind nicht für parallele Mutation geeignet.
- Shared GPU-/Resource-Ownership ist noch nicht formalisiert.

## 11. Dokumentation

Aktuelle Architekturdateien:

- `TKE-Lifecycle.md`
- `TKE-Dependency-System.md`
- `TKE-Architecture-Review.md`
- `Phase 1 - Architekturgrundlage.md`
- `Phase 2 - Window System Overhaul.md`
- `Phase 3 - GameInstance.md`
- `Phase 4 - Dynamische Module und Game Composition.md`
- `Phase 5 - Bootstrapper Overhaul.md`
- `Phase 6 - Engine und Game Lifecycle.md`
- `Phase 7 - MultiThread Ready Runtime Foundation.md`

## 12. Abschlussbewertung

### Aktuell funktionsfähig

- mehrere GameInstance-Identitäten und Registry-Einträge,
- capability-basierter Composition-Plan,
- selektiver Modul-Lifecycle,
- Window-Identität und WindowRegistry,
- getrennte Engine-/GameInstance-Zustände,
- rückwärts ausgeführter und idempotenter Modul-Dispose,
- dokumentierte Thread-Affinitäten.

### Konsistente Bereiche

- Engine- und GameInstance-Ownership sind getrennt.
- `WindowId` und `GameInstanceId` bleiben getrennte Identitäten.
- Öffentliche Verträge exponieren keine konkreten Graphics-/Window-Backends.
- Kein globaler mutable TKE-Window-/Game-/Modul-Singleton im aktuellen Buildpfad.
- Composition verwendet keine Assembly-Scanning-/Reflection-Automatik.

### Unvollständige Bereiche

- Optionale Runtime-Context-Verträge sind nicht vollständig modelliert.
- Native Readiness ist kein eigener öffentlicher GameInstance-Zustand.
- Rollback, Deactivate und Worker-Cancellation sind unvollständig.
- Echte Multithreading-Ausführung ist nicht implementiert.

### Sachliche Schlussfolgerung

Die nächste sinnvolle Arbeit ist kein weiterer breiter Architekturumbau, sondern die gezielte Vervollständigung von optionalen Capability-Contracts, Lifecycle-Rollback und Testinfrastruktur vor einer echten Scheduler-/Thread-Implementierung.
