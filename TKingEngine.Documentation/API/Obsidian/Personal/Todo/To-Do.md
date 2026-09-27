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

## E. Offene Punkte

### BLOCKED BY N.4

`EngineThreadingContext` modelliert weiterhin `Stopped`, ohne selbst echte Thread-Completion zu aggregieren. Die Orchestrierung verwendet daher die Rückkehr der bestehenden `StopAndJoin()`-Methoden und nicht den Context-State als Beweis.

### BLOCKED BY N.5

`GameThreadRuntime` bleibt kooperativ. Ein laufender Game-Callback kann weiterhin eine Beendigung verzögern oder verhindern.

### BLOCKED BY N.6

`RenderThreadRuntime` besitzt weiterhin seine bestehende Stop-/Cleanup-Struktur. Die Änderung garantiert nicht zusätzlich, dass jede Render-interne Blockierung abbrechbar ist.

### BLOCKED BY N.7

`WorkerPool` kann Cancellation an Jobs weitergeben, aber keine beliebige Job-Implementierung terminieren.

### Weiterer offener Punkt

Die aktuelle `EngineLoop.Run()`-Struktur führt die Runtime-Completion auch bei einem Fehler vor oder während des Window-Loop-Aufbaus aus, um bereits gestartete Ressourcen sauber abzubauen. In diesem Sonderfall gibt es keinen normalen `WindowLoopExited`-Eventpfad, sondern eine Fehler-/Finalisierungsroute.

## Remaining Risks

- Die native Silk.NET-Semantik zwischen `Closing`, Rückkehr aus `window.Run()` und nativer Zerstörung ist nicht vollständig aus dem Repository beweisbar.
- Ein nicht-kooperativer Game-Callback kann weiterhin `GameThreadStopped` verhindern.
- Ein nicht-kooperativer Worker-Job kann weiterhin `WorkersStopped` verhindern.
- `Thread.Join()` besitzt weiterhin kein Timeout.
- `RunDisposePhase()` akkumuliert Dispose-Fehler weiterhin nicht; ein Dispose-Fehler kann nachfolgende Modul-Dispose-Aufrufe überspringen.
- Die physische Render-Resource-Ownership ist durch die bestehende Render-Cleanup-Struktur und idempotente Manager-Guards konsistent, aber die Modul-Manager bleiben zusätzlich als idempotente Dispose-Aufrufer beteiligt.
- Die tatsächliche native Thread-Affinität von Silk.NET wird durch die vorhandene TKE-Platform-Rolle nicht vollständig bewiesen.