Nach Threading

# Instanzhaltung

- Tests einbauen, wo es relevant ist
- Logger einbauen, wo es nötig ist
- Code Struktur Konsistent anpassen
- Code nach Performance schwächen prüfen
- XML Dokumentation
- Markdown Dokumentation

# Nebenbei

- TKE.API Core: Fragen was wirkich zur Public API dazu gehört.

- Config(Window Title in Engine, nicht vorhaben)

- Alle Module sollen eine neue explizite Lifecycle Funktion bekommen, zwischen Runtime() und Disposed(), Shutdown().

- RenderThread wird nicht mit Vulkan richtig disposed.


## N. Implementation Plan

Noch keine Implementierung.

### N.1 `TKingEngine.Root/Engine/TKingEngine.cs`

Erforderliche Änderungen:

- Öffentliche `Shutdown()`-Anforderung an einen zentralen Lifecycle weiterleiten.
- Mehrfachanforderungen atomar idempotent behandeln.
- Externen Shutdown nicht synchron an unbeschränkte Thread-Joins koppeln.
- Öffentlichen State nur als Lifecycle-Projektion verwenden.
- Einen späteren öffentlichen Dispose-Einstieg an dieselbe State Machine binden, falls vorgesehen.

### N.2 `TKingEngine.Root/Engine/EngineBootstrap.cs`

Erforderliche Änderungen:

- `closeRuntime` nicht mehr als vollständigen blockierenden Close-Callback verwenden.
- Runtime-Shutdown-Koordinator bzw. dessen Bindings zentral verdrahten.
- Fehlerakkumulation für Module-Shutdown und Thread-Stop vorsehen.
- Sicherstellen, dass Game-, Render- und Worker-Stop-Schritte auch nach Einzel-Exceptions ausgeführt werden.
- `RuntimeShutdownComplete` erst nach echter Completion setzen.

### N.3 `TKingEngine.Core/Loop/EngineLoop.cs`

Erforderliche Änderungen:

- `OnClose()` auf reine Shutdown-Anforderung reduzieren.
- `window.Run()`-Rückkehr als `WindowLoopExited` erfassen.
- Nach der Window-Loop-Rückkehr Runtime-Completion und Dispose in definierter Reihenfolge ausführen.
- Update-, Render-, Resize- und Command-Pfade nach `ShutdownRequested` zuverlässig beenden oder ablehnen.
- `finally` nicht mehr als unbedingte Dispose-Abkürzung verwenden, wenn die Completion-Grenze nicht erfüllt ist.

### N.4 `TKingEngine.Core/Threading/EngineThreadingContext.cs`

Erforderliche Änderungen:

- Cancellation-State von Runtime-Completion-State trennen.
- `CompleteShutdown()` darf nicht allein aufgrund eines logischen States `Stopped` melden.
- Der Context sollte nur dann `Stopped` melden, wenn der übergeordnete Runtime-Koordinator alle relevanten Completion-Signale bestätigt hat.
- Keine Thread-spezifische Completion vortäuschen, die der Context nicht selbst besitzt.

### N.5 `TKingEngine.Core/Loop/GameThreadRuntime.cs`

Erforderliche Änderungen:

- `StopRequested`, `GameLoopExited` und `GameThreadStopped` getrennt modellieren.
- Der Loop muss auf einen eigenen Stop-Zustand oder die zentrale Cancellation reagieren.
- Completion muss ausschließlich nach tatsächlichem Entry-Point-Exit signalisiert werden.
- `StopAndJoin()` darf nicht auf einen Loop warten, der seinen eigenen Runtime-State nicht prüft.
- Die Grenzen für nicht-kooperatives `IGame`-Verhalten müssen dokumentiert bleiben.

### N.6 `TKingEngine.Core/Loop/RenderThreadRuntime.cs`

Erforderliche Änderungen:

- `RenderStopped` erst nach Render-Resource-Cleanup signalisieren.
- Render-Fehlerpfad darf nicht auf eine Platform-Aktion warten, die durch einen bereits blockierten Shutdown ausgelöst werden muss.
- Render-Resource-Ownership explizit festlegen.
- Doppelte physische Dispose-Aufrufe zwischen Render-Thread und Modulen beseitigen.

### N.7 `TKingEngine.Core/Threading/WorkerPool.cs`

Erforderliche Änderungen:

- `JobCancellationRequested`, `JobCompleted`, `WorkerStopped` und `WorkersStopped` unterscheiden.
- Worker-Completion erst nach tatsächlichem Worker-Entry-Point-Exit signalisieren.
- Queue-Schließung und Job-Cancellation vor dem Completion-Wait durchführen.
- Kooperative Grenzen für beliebige User-Jobs explizit dokumentieren.
- Keine falsche Garantie einer terminierbaren beliebigen Fremdoperation geben.

### N.8 `TKingEngine.Core/Orchestrator/EngineOrchestrator.cs`

Erforderliche Änderungen:

- Shutdown- und Dispose-Phase getrennt beibehalten.
- Shutdown-Fehler sammeln und nachfolgende zwingende Shutdown-Schritte ausführen.
- Dispose-Phase erst durch den Runtime-Completion-Gate freigeben.
- Dispose-Ownership der Render-/Graphics-Manager mit den Runtime-Ownern abstimmen.

### N.9 `TKingEngine.Root/Engine/Modules/*`

Erforderliche Änderungen:

- `Shutdown()` nur für Stop-/Unsubscribe-/No-new-work-Aktionen verwenden.
- `Dispose()` nur nach `RuntimeShutdownComplete` ausführen.
- Render-/Graphics-Ressourcen einem einzigen physischen Dispose-Owner zuordnen.
- Prüfen, ob Module nach Render-Thread-Cleanup noch Manager-Dispose aufrufen dürfen.

### N.10 Window-Backend-Komponenten

Betroffene Komponenten:

- `SilkNetWindowDevice`
- `SilkNetWindowBackend`
- `WindowInstance`
- `WindowRegistry`
- `WindowModule`
- `WindowLoopAdapter`

Erforderliche Klärungen:

- `CloseRequested`, `WindowLoopExited` und `WindowDisposed` getrennt abbilden.
- Native Close-Callback kurz halten.
- Native Thread-Affinität von Erstellung, Nutzung und Dispose explizit bestätigen.
- Kein separater `PlatformDisposed`-State eingeführt werden, solange `IWindowPlatform` keinen eigenen Dispose-Vertrag besitzt.
- Silk.NET-Verhalten zur Rückkehr aus `window.Run()` muss durch beobachtbaren Codepfad oder Backend-Vertrag abgesichert werden; es darf nicht angenommen werden.

### N.11 Zustände, die ersetzt oder ergänzt werden sollten

Bestehende Zustände mit unklarer Semantik:

```text
EngineState.ShuttingDown
ThreadingLifecycleState.Stopping
ThreadingLifecycleState.Stopped
```

Benötigte klar getrennte Konzepte:

```text
ShutdownRequested
Stopping
GameThreadStopped
RenderThreadStopped
WorkersStopped
WindowLoopExited
RuntimeShutdownComplete
Disposing
Disposed
```

Dabei müssen `GameThreadStopped`, `RenderThreadStopped` und `WorkersStopped` keine globalen Engine-States sein. Sie gehören zu den jeweiligen Runtime-Besitzern. Der globale Koordinator aggregiert sie zu:

```text
RuntimeShutdownComplete
```

Die Soll-Grenze lautet:

```text
Runtime Active
    ↓
ShutdownRequested
    ↓
Stopping
    ↓
GameThreadStopped
RenderThreadStopped
WorkersStopped
    ↓
RuntimeShutdownComplete
    ↓
Disposing
    ↓
Disposed
```

Diese Architektur beseitigt die aktuelle begriffliche Verwechslung nur dann, wenn jeder Zustand an eine tatsächliche Completion-Bedingung gebunden wird. Neue State-Namen allein würden das Problem nicht lösen.