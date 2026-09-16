# TKingEngine Phase 5 - Bootstrapper Overhaul

## 1. Ausgangszustand

Vor Phase 5 enthielt `EngineBootstrap` drei unterschiedliche Verantwortungsgruppen in einer Klasse:

1. Erzeugung und Registrierung jedes konkreten Root-Moduls.
2. Manuelle Registrierung aller Backend-Services.
3. Aufbau von `EngineContext`, `EngineLoop`, `GameContext`, `GameLifecycleAdapter` und Window-Loaded-Handling.

Dadurch musste der Bootstrapper alle bekannten Module und ihre konkreten Facades kennen. Die Phase-4-Composition existierte zwar als Resolver, wurde aber im Bootstrapper noch direkt mit konkreten `new ...Module(...)`-Blöcken umgesetzt.

## 2. Neue Verantwortung

`EngineBootstrap` koordiniert jetzt nur noch:

```text
GameConfig
    -> GameCompositionBuilder
    -> GameRuntimeBuilder
    -> TKingEngine/GameInstance
```

Konkret:

- erzeugt den engineweiten EventBus und erhält EngineConfig/Logger,
- fordert eine `GameCompositionBuilder`-Composition an,
- lässt die Composition Build/Config/Service Registration/Wire/Validate ausführen,
- übergibt die resultierende Composition an `GameRuntimeBuilder`,
- erzeugt den öffentlichen Engine-Wrapper.

Der Bootstrapper enthält keine vollständige Modulregistrierung und keine einzelne manuelle Facade-Zusammensetzung mehr.

## 3. Composition-Integration

`GameCompositionBuilder` ist die Composition-Root-Komponente für den konkreten Root-Modulgraphen. Er verwendet `ModuleCompositionResolver` und `ModuleCompositionPlan` aus Phase 4.

Verantwortung des Builders:

- Requirements über `GameConfig` entgegennehmen,
- Capability-Plan auflösen,
- konkrete Root-Modulprovider registrieren,
- Backend-Services für den Plan registrieren,
- Lifecycle-Vorbereitungsphasen in Planreihenfolge ausführen,
- `EngineOrchestrator`, Plan und Modulkontext an den Runtime Builder übergeben.

Damit gibt es weiterhin nur eine Quelle der Modulstruktur: den Composition-Plan. Der Bootstrapper baut keine zweite Liste auf.

## 4. Runtime-Aufbau

`GameRuntimeBuilder` erhält einen bereits vorbereiteten Modulkontext und Orchestrator. Er baut:

- `EngineContext`,
- optional einen Window-gebundenen oder headless-fähigen `EngineLoop`,
- `EngineLoopRegistry`,
- den Window-Loaded-Übergang,
- `GameContext`,
- `GameLifecycleAdapter`,
- Runtime-Registrierungen.

Die konkreten Modulzugriffe für die GameContext-Projektion liegen damit im Runtime Builder und nicht mehr im Bootstrapper. Das ist bewusst keine globale Service-Locator-Struktur: Der Zugriff bleibt auf den aktuellen, per GameInstance erzeugten `IModuleContext` begrenzt.

## 5. Lifecycle

Der Ablauf lautet jetzt:

```text
GameConfig.Requirements
    -> ModuleCompositionPlan
    -> GameCompositionBuilder
        -> Register selected modules/services
        -> Build
        -> Config
        -> Wire
        -> Validate
    -> GameRuntimeBuilder
        -> EngineLoop/Runtime shell
        -> Activate
        -> Game Initialize
        -> Runtime Registration
        -> Runtime
```

Nur Module im Composition-Plan erhalten Lifecycle-Aufrufe. Der Orchestrator bleibt der zentrale Lifecycle-Executor und disposed weiterhin in umgekehrter Registrierungsreihenfolge.

Eine vollständig getrennte `Deactivate`-Phase und ein transaktionaler Rollback bei Aktivierungsfehlern sind noch nicht implementiert. Das bleibt Teil des Lifecycle Overhauls.

## 6. GameInstances

Jede `GameInstance` erhält weiterhin einen eigenen Bootstrap-/Composition-/Runtime-Graphen. `TKingEngine.CreateGameInstance` übergibt eine eigene `GameConfig` an einen neuen Composition Builder.

```text
Engine
├── GameInstance A
│   └── Composition A -> Runtime A
└── GameInstance B
    └── Composition B -> Runtime B
```

EngineConfig, Logger und EventBus-Grundlage werden aus dem Engine-Build verwendet; Module, ModuleContext, Services, RuntimeRegistry und EngineLoop werden pro Composition aufgebaut.

Ein Fehler im Aufbau einer späteren Instance wird nicht automatisch durch den Engine-Registrypfad an andere bereits laufende Instances weitergegeben. Vollständige Fehlerisolation inklusive sauberem Rollback bereits aktivierter Ressourcen bleibt offen.

## 7. Windows und Loaded-Signal

`Window.Loaded` ist jetzt ausschließlich ein Readiness-Signal der konkreten Legacy-Window-Instanz. Es startet nicht global die Engine und aktiviert nicht andere GameInstances.

Der `GameRuntimeBuilder` verwendet:

- bei einer Window-Composition: `Window.Loaded` für Window-abhängige Aktivierung,
- ohne Window: direkte Runtime-Aktivierung ohne `Window.Loaded`.

Der aktuelle Legacy-GameContext bindet weiterhin das Window der Composition, falls eines vorhanden ist. Ein Window-Close beendet nicht automatisch andere GameInstances.

## 8. Headless

Ein `Time`-/`World`-Plan erzeugt kein Window-, Input-, Cursor-, Graphics- oder Renderer-Modul. Der Runtime Builder kann den Loop ohne Window aufbauen und die Runtime initialisieren.

Der headless Loop besitzt noch keinen echten externen Update-/Fixed-Tick-Scheduler. `Run()` initialisiert den Lifecycle, ersetzt aber noch keinen finalen Server-/Simulation-Loop. Diese Grenze wird nicht durch eine künstliche Window-Emulation verdeckt.

## 9. Config und Settings

Der Bootstrapper nimmt EngineConfig und GameConfig entgegen, interpretiert aber nicht jede Moduleinstellung selbst. `GameCompositionBuilder` gibt nur die für ausgewählte Module relevanten technischen Config-/Settings an die konkreten Root-Module weiter.

`CameraInputConfiguration` bleibt aus `IGameContext` entfernt und wird über `GameConfig`/`IGameConfigurable` an Game-Code gegeben.

Die vollständige Aufteilung in `EngineConfig`, `EngineSettings`, `GameConfig`, `GameSettings` und Module Config/Settings bleibt ein späterer Config-Schritt. In Phase 5 wurden keine generischen Config-Provider oder globalen Config-Container eingeführt.

## 10. Backend-Grenze

Backend-Auswahl bleibt in den vorhandenen Window-/Input-/Graphics-Service- und Resolver-Strukturen. `EngineBootstrap` kennt keine konkreten Vulkan-, OpenGL-, Silk.NET- oder nativen Handle-Typen.

Die konkreten Root-Module und Backend-Service-Factories sind weiterhin Teil der Composition Root. Das ist zulässig und notwendig, solange diese Kenntnis nicht in öffentliche API- oder GameInstance-Verträge ausläuft.

## 11. Fehlerbehandlung

Der Composition Resolver behandelt Dependency-Zyklen vor Modulinstanzierung und erzeugt einen Capability-Pfad. `ModuleContext.Get<T>` meldet fehlende, nicht registrierte Module weiterhin beim Wire mit dem konkreten Typ.

Fehlerkontext enthält derzeit je nach Quelle:

- Capability-/Dependency-Pfad aus dem Resolver,
- Modulname/Typ aus Context oder Orchestrator,
- Lifecycle-Phase aus dem aufrufenden Orchestrator.

Ein einheitlicher `GameInstanceId`-/Composition-/Phase-Fehlerwrapper und transaktionales Rollback sind noch nicht implementiert.

## 12. Behalten, Umbauen, Verschieben

| Konzept | Entscheidung | Begründung |
| --- | --- | --- |
| `EngineBootstrap` | Umbauen | bleibt Einstiegspunkt, orchestriert aber nur Composition/Runtime |
| `GameCompositionBuilder` | Neu/verschoben | kapselt konkrete Root-Modul- und Service-Composition |
| `GameRuntimeBuilder` | Neu/verschoben | kapselt Runtime-Shell, GameContext-Projektion und Loaded-Handling |
| `EngineOrchestrator` | Behalten | bleibt Lifecycle-Executor für tatsächlich registrierte Module |
| `ModuleCompositionResolver` | Behalten/erweitern | einzige Quelle für Capability-Dependencies |
| `ModuleContext` | Behalten | interner scoped Lookup innerhalb einer Composition |
| `ServiceRegistry` | Behalten | Composition-scoped Registration, kein globaler Locator |
| `EngineLoopRegistry` | Behalten | Runtime-Registration für den konkreten Loop |
| `GameContext` | Behalten/weiter umbauen | aktueller Legacy-Full-Contract, optionaler Capability-Vertrag offen |
| Window `Loaded` | Eingrenzen | konkretes Window-Ready-Signal, kein globaler Starttrigger |
| statische vollständige Modulliste | Entfernt aus Bootstrap | ersetzt durch Composition-Plan |

## 13. Tests und Verifikation

Im Repository ist weiterhin kein separates Testprojekt vorhanden. Verifiziert wurden:

- Root-Build nach Auslagerung der Composition- und Runtime-Aufgaben,
- vollständiger Solution-Build,
- selektive Modulregistrierung über den Composition-Plan,
- Services nur bei passender Capability,
- headless Runtime-Aufbau ohne Window-Pfad im Builder,
- `Window.Loaded` bleibt auf eine konkrete Runtime/Window-Composition begrenzt,
- Assets/Shader-Wire-Bindung bleibt ohne unmittelbaren Wire-Zyklus.

Native Multi-Window-Tests, echte Headless-Tick-Tests und transaktionale Failure-Tests benötigen weiterhin Testinfrastruktur.

## 14. Offene Punkte

1. `IGameContext` muss für optionale Services durch capability-spezifische Verträge oder explizite optionale Properties ersetzt werden.
2. `GameRuntimeBuilder` projiziert aktuell noch bekannte Legacy-Facades; der spätere Runtime-Contract muss diese Vollkenntnis reduzieren.
3. Lifecycle-Rollback/Deactivate fehlt.
4. Fehler benötigen einen einheitlichen GameInstance-/Composition-Kontext.
5. Provider-Auswahl, Scope-Metadaten und Thread-Affinitäten müssen in Descriptoren aufgenommen werden.
6. Headless benötigt einen echten Tick-/Scheduler-Contract.
7. Config-/Settings-Aufteilung ist noch nicht vollständig umgesetzt.

## Übergabe

Der Bootstrapper ist nicht mehr die Quelle der Modulstruktur. Die Zielkette lautet jetzt:

```text
GameConfig.Requirements
    -> ModuleCompositionResolver
    -> ModuleCompositionPlan
    -> GameCompositionBuilder
    -> GameRuntimeBuilder
    -> Lifecycle / Runtime
```

Damit kann der spätere Bootstrapper-/Lifecycle-Ausbau auf Composition, Runtime Builder und Orchestrator aufsetzen, ohne erneut eine vollständige Modulliste in `EngineBootstrap` einzubauen.
