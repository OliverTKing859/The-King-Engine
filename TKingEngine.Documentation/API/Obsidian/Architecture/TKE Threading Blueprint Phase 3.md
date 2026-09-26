# TKE Threading Blueprint - Phase 3: Game Thread

**Status:** Implementiert

**Stand:** 2026-09-26

## Ziel

Der Game Thread ist der eindeutige Owner des veränderbaren Game-/Simulation-Zustands. Die Runtime verwendet dafür die Threading Foundation aus Phase 2; es existiert keine zweite Affinity-, Cancellation- oder Queue-Infrastruktur.

## Tatsächlicher Runtime-Pfad

```text
Platform / Window callback
    -> platform command pump und Input-Polling
    -> GameThreadRuntime message boundary
    -> Game Thread
       -> Input event application
       -> Config application
       -> PreTick -> Tick -> FixedTick -> PostTick
       -> Frame preparation
       -> immutable FrameContextSnapshot
    -> bisheriger serieller Render callback
       -> Render snapshot
```

`EngineBootstrap.Build` bleibt Composition- und Main-/Platform-Thread-Arbeit. Nach `Activate` und Runtime-Registrierung startet `GameThreadRuntime` einen einzelnen OS-Thread mit der Rolle `ThreadRole.Game`. Der Window-Callback-Thread bleibt der Besitzer des nativen Window-Kontexts und der Plattform-Kommandos.

## Game-Thread-Ownership

Eindeutig Game-owned sind jetzt:

- Game-Initialisierung und Game-Lifecycle-Aufrufe
- `EngineLifecycle`-Dispatch für PreTick, Tick, FixedTick, PostTick und Frame Preparation
- `TimeState`-Fortschreibung und Fixed-Step-Akkumulator
- `InputState`, Input-Analyse, Action-Maps und Frame-Commit
- Runtime-Konfigurationsanwendung einschließlich `ConfigManager`-Update
- aktive Game-/Gameplay- und künftig World-/Simulation-Zustände, sobald diese Systeme registriert werden

Diese Komponenten dürfen nicht von Plattform-, Render- oder Worker-Code direkt mutiert werden. Der aktuelle Code besitzt noch keinen aktiven World-, Physics- oder ECS-State; die Ownership-Regel gilt für deren spätere Einführung bereits verbindlich.

## Übergabepunkte

### Input

Native Geräte werden im Plattformkontext gepollt. `PlatformInputEventSink` wandelt Callback-Daten in immutable `PlatformInputEvent`-Werte um und schreibt sie in die Game-Thread-Grenze. Erst `InputManager.ApplyPlatformInputEvent` auf `ThreadRole.Game` mutiert den `InputState`. `PreTick` konsumiert diesen Zustand anschließend in der bestehenden Reihenfolge.

### Plattform-Events

Window-, Cursor- und Close-Anforderungen verwenden die bestehende Window-Plattform-Command-Queue. Resize wird in Phase 3 weiterhin im seriellen Plattform-/Render-Kontext publiziert, weil der Renderer noch kein eigener Render Thread ist. Dadurch bleibt die bisherige Graphics-Serialisierung erhalten. Eine spätere Render-Migration muss daraus eine Game/Render- oder Platform/Render-Nachricht machen.

### Config

Dateiwatcher und Stabilizer lesen und stabilisieren Änderungen außerhalb des Game Threads. Sie legen einen `ConfigurationReloadCandidate` in der begrenzten Game-Application-Queue ab und wecken den Game Thread. Nur `ApplyPendingGameChanges` auf `ThreadRole.Game` publiziert die Anwendung und mutiert `ConfigManager` beziehungsweise den effektiven Konfigurationszustand.

### FrameContext

Der Game Thread erzeugt und verändert den mutablen `FrameContext` ausschließlich während `PrepareFrame`. Danach wird er mit `FrameContextSnapshot` in einen immutable Transferwert kopiert. Der Render-Kontext wird pro Callback aus diesem Snapshot erzeugt; der Render-Code erhält keinen direkten Alias auf den Game-seitigen `FrameContext`.

## Lifecycle und Shutdown

Die Reihenfolge bleibt:

```text
Build -> Config -> Wire -> Validate -> Activate -> Runtime -> Dispose
```

Plattformgebundene Modul-Initialisierung bleibt auf dem Plattform-Owner. `IGame.Initialize` läuft auf dem Game Thread. Beim Shutdown wird zuerst die Engine-Cancellation signalisiert, anschließend wird der Game Thread gestoppt und gejoint, bevor Lifecycle-Systeme und Game-owned Ressourcen disposed werden. Dadurch kann der Game Thread nach Beginn der Zerstörung keinen Runtime-State mehr erreichen.

## Affinity und Synchronisation

Game-affine Lifecycle- und Managerschnittstellen verwenden `IEngineThreadingContext.RequireRole(ThreadRole.Game)`. Falsche Aufrufer erhalten `ThreadAffinityException`. Es gibt keinen globalen Engine- oder Game-State-Lock. Die lokalen Locks der Phase-2-Foundation bleiben auf ihre jeweiligen Verwaltungsdaten begrenzt.

## Bewusst nicht migriert

- kein eigener Render Thread und keine vollständige RenderQueue-Migration
- keine Worker-Pool- oder Worker-Resultat-Migration
- keine GPU-Resource-Ownership-Migration
- keine vollständige EventBus-Thread-Migration
- keine vollständige Asset-/Hot-Reload-Pipeline-Migration
- kein aktiver World-/Physics-/ECS-Threading-Pfad im aktuellen Runtime-Code

## Phase-4-Grenze

Die stabile Übergabe `Game -> FrameContextSnapshot -> Render` ist vorbereitet. Die tatsächliche Render-Thread-Affinität, Graphics-Resize-Commands und die RenderQueue-Ownership gehören in Phase 4.
