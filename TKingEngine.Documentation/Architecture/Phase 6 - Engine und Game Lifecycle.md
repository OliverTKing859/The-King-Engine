# TKingEngine Phase 6 - Engine und Game Lifecycle

## 1. Ausgangszustand

Vor Phase 6 waren Composition und Runtime bereits getrennt, aber der öffentliche Lifecycle war nur implizit sichtbar:

- `TKingEngine` besaß einen Loop und eine GameInstance-Registry.
- `GameInstance` hatte nur ein Close-Flag.
- `Window.Loaded` löste bei Window-Composition die Runtime-Aktivierung aus.
- `EngineLoop.OnClose` disposed Runtime-Registrierungen.
- Der Composition-Orchestrator disposed Module separat in umgekehrter Registrierungsreihenfolge.
- Es gab keine expliziten Engine-/GameInstance-Zustände.

Damit waren Window-Close, Runtime-Dispose und Module-Dispose noch nicht vollständig als getrennte Vorgänge sichtbar.

## 2. Zustandsmodelle

### Engine

`EngineState` wurde eingeführt:

```text
Ready
Running
ShuttingDown
Disposed
```

`TKingEngine.Run()` setzt die Engine auf `Running`. `Shutdown()` ist idempotent, setzt `ShuttingDown`, schließt/disposed die eigenen GameInstances und setzt danach `Disposed`.

### GameInstance

`GameInstanceState` wurde eingeführt:

```text
Created
Validated
Running
Closing
Disposed
Failed
```

Eine erzeugte Instance ist nach erfolgreicher Composition-/Runtime-Vorbereitung `Validated`. `Run()` führt sie in `Running`, Fehler führen in `Failed`. `Close()` führt über `Closing` nach erfolgreichem Cleanup in `Disposed`. Doppelte Close-/Dispose-Aufrufe sind sicher.

Die Zustände sind bewusst eine beobachtbare Minimalmenge. Build, Config, Register, Wire, Validate und Native-Readiness bleiben interne Composition-/Runtime-Phasen und werden nicht alle als öffentliche Enum-Werte dupliziert.

## 3. Lifecycle-Ebenen

```text
Engine
  Ready -> Running -> ShuttingDown -> Disposed

GameInstance
  Created -> Validated -> Running -> Closing -> Disposed
                         \-> Failed
```

Eine GameInstance besitzt weiterhin einen eigenen Composition-/Module-/Service-/Loop-Graphen. Die Engine besitzt die Registry, aber nicht den Game-State.

## 4. Composition und Lifecycle

Der Aufbau bleibt:

```text
GameConfig.Requirements
    -> ModuleCompositionPlan
    -> GameCompositionBuilder
        Build / Config / Register / Wire / Validate
    -> GameRuntimeBuilder
        Native Window readiness or headless path
        Activate / Runtime Registration
    -> GameInstance Runtime
```

Der `EngineOrchestrator` bleibt der Lifecycle-Executor des konkreten Composition-Graphs. Seine Dispose-Phase ist jetzt idempotent und läuft weiterhin rückwärts zur Modulregistrierung.

## 5. Window-Close versus Instance-Close versus Engine-Shutdown

Die Verantwortungen sind getrennt:

### `Window.Close()`

Schließt das konkrete Window. Es ruft nicht `Engine.Shutdown()` auf und beendet nicht automatisch andere Windows oder GameInstances.

### `GameInstance.Close()`

Schließt den eigenen Loop/Window-Pfad und führt den zugehörigen Composition-Orchestrator in die Reverse-Dispose-Phase. Nur diese Instance wird beendet.

### `TKingEngine.Shutdown()`

Schließt alle noch besitzenden GameInstances und beendet danach den Engine-Scope. Wiederholte Aufrufe sind idempotent.

Ein Window-Close ist weiterhin kein universeller GameInstance-Close. Die Entscheidung, ob eine GameInstance nach Verlust ihres letzten Windows headless weiterläuft, bleibt eine Composition-/Game-Policy und wird nicht durch einen globalen Callback erzwungen.

## 6. Reverse Lifecycle und Fehler

`EngineOrchestrator.RunDisposePhase()` verhindert doppelte Modul-Disposals. `GameInstance.Close()` behandelt Fehler beim Cleanup als `Failed`, statt eine halbwegs aktive `Disposed`-Instance zu behaupten.

Bei Fehlern vor der Runtime-Aktivierung bleibt die bestehende Composition-Fehlerbehandlung noch nicht vollständig transaktional. Ein vollständiger Rollback für teilweise aktivierte Module sowie eine eigene `Deactivate`-Phase sind Folgearbeiten des Lifecycle-Ausbaus.

Die bereits vorhandenen Module werden weiterhin in umgekehrter Composition-Reihenfolge disposed. Der Bootstrapper enthält keine manuelle globale Dispose-Liste.

## 7. Runtime Registries und Loop

Die Runtime Registry bleibt pro GameInstance/Loop aufgebaut:

```text
GameInstance A -> EngineLoopRegistry A -> EngineLifecycle A
GameInstance B -> EngineLoopRegistry B -> EngineLifecycle B
```

Es gibt keine globale Runtime-Registry, in der alle GameInstances vermischt werden. Eine Instance wird erst nach ihrem Runtime-Aufbau in ihren eigenen Loop-Lifecycle registriert.

Der aktuelle `EngineLoop` ist weiterhin ein Loop pro aufgebauter Runtime und kein gemeinsamer Multi-Instance-Scheduler. Das schützt die Ownership-Grenzen und lässt eine spätere gemeinsame Loop-/Thread-Architektur offen.

## 8. Native Resources Ready

Window-Kompositionen verwenden weiterhin das konkrete `Window.Loaded` als Native-Readiness-Signal der Window-Instanz. Headless-Kompositionen gehen ohne dieses Signal direkt in den Runtime-Builder-Pfad.

`Validate` und native Readiness sind damit konzeptionell getrennt:

```text
Validate
    -> Window.Loaded, falls Window-Scope benötigt wird
    -> direkte Readiness bei headless Composition
    -> Activate
```

Graphics-/Swapchain-Recovery bei Minimize/Restore bleibt Aufgabe der Graphics-/Backend-Schicht. Der Lifecycle beendet dafür nicht die Engine.

## 9. GameLifecycleAdapter

`GameLifecycleAdapter` bleibt erhalten. Er ist einer konkreten GameInstance zugeordnet und übersetzt:

```text
IGame.Initialize / Update / FixedUpdate
    -> Instance EngineLifecycle
```

Er ist kein Engine-globaler Game-Adapter und besitzt keine andere GameInstance.

## 10. EngineOrchestrator

Der Orchestrator koordiniert weiterhin den Lifecycle eines konkreten Composition-Graphs. Er erzeugt keine Module, löst keine Capabilities auf und besitzt keine Window-/Game-Logik.

```text
Bootstrap
    -> Composition Builder
        -> Orchestrator + Module Graph
    -> Runtime Builder
    -> Engine/GameInstance
```

Ein separater `LifecycleExecutor` wurde nicht zusätzlich eingeführt, weil `EngineOrchestrator` diese bestehende Verantwortung bereits erfüllt.

## 11. Threading

Diese Phase implementiert keine parallelen Threads. Die getrennten Engine-/Instance-Lifetimes verhindern jedoch, dass späterer Scheduler- oder Thread-Code globalen Game-State voraussetzen muss.

- Window Native Calls bleiben Window-/Main-Thread-affin.
- Graphics Activation bleibt Device-/Render-affin.
- Game Update bleibt Instance-/Game-Thread-affin.
- Composition-/Lifecycle-Registries sind nicht als thread-safe deklariert.

## 12. Tests und Verifikation

Ein separates Testprojekt existiert weiterhin nicht. Verifiziert wurden:

- explizite Engine-/GameInstance-State-Typen kompilieren,
- `GameInstance.Close()` ist idempotent,
- Orchestrator Dispose ist idempotent und rückwärts registriert,
- `Engine.Shutdown()` beendet die eigene Registry kontrolliert,
- Window-Close bleibt vom globalen Engine-Shutdown getrennt,
- Root- und Solution-Build.

Native Tests für echte Window-/Graphics-Readiness, Activation-Rollback und parallele GameInstances benötigen noch Testinfrastruktur.

## 13. Offene Punkte

1. Vollständige öffentliche Zustandsübergänge für `Building`, `Configuring`, `Wired`, `NativeResourcesReady` und `Activating`.
2. Transaktionaler Rollback bei Fehlern mitten in Activate.
3. Separate Deactivate-Phase.
4. Typisierte optionale GameContext-Capabilities.
5. Echter headless Tick-/Scheduler-Betrieb.
6. Gemeinsamer Multi-Instance-Loop oder explizite Loop-Kontext-Registry.
7. Window-to-GameInstance Event-Routing für engineweite Events.
8. Thread-Affinitätsmetadaten in Composition und Lifecycle.

## Übergabe

Phase 6 etabliert die zentrale Trennung:

```text
Engine.Shutdown()
    != GameInstance.Close()
    != Window.Close()
```

Engine, GameInstance, Window und Runtime Registry besitzen getrennte Verantwortungen. Die nächste Multithreading-/Runtime-Phase kann darauf einen Scheduler aufbauen, ohne Window-Close oder eine einzelne GameInstance als globale Engine-Lifetime zu missbrauchen.
