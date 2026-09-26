# TKE Threading - Phase 5: Worker Pool

**Status:** Implementiert

**Stand:** 2026-09-26

## 1. Worker Pool Purpose

TKE besitzt jetzt einen begrenzten, engine-owned Worker Pool fuer isolierte CPU-/I/O-Arbeit. Worker sind Ausfuehrungsressourcen und keine Owner von Game-, Render-, Graphics- oder Window-State.

```text
Owner
  -> Work Request
  -> Worker Pool
  -> immutable Result
  -> Owner Boundary
  -> Owner State Mutation
```

## 2. Worker Thread Role

Jeder Pool-Thread verwendet die bestehende `ThreadRole.Worker`-Foundation. Worker-Rollen sind nicht exklusiv an einen einzelnen Thread gebunden; die Phase-2-Foundation erlaubt mehrere Worker innerhalb derselben logischen Rolle.

Der Default-Pool verwendet:

```text
max(1, Environment.ProcessorCount - 2)
```

Damit bleiben Game- und Render-Kapazitaet grundsaetzlich reserviert. Die Pool-Groesse ist derzeit keine Runtime-Konfigurationsoption, weil noch kein produktiver hoher Workload ausser Hot Reload migriert ist.

## 3. Work Request

`WorkerPool.Submit` akzeptiert:

- immutable beziehungsweise owner-stabile Eingabedaten per Closure-Vertrag
- eine Worker-Funktion mit `CancellationToken`
- optionale Generation
- optionale Request-Cancellation

Jeder angenommene Request erhaelt eine monotone Job-ID und eine verknuepfte Cancellation-Quelle aus Engine- und Request-Lifetime.

## 4. Work Result

`WorkerResult` ist ein immutable Transferwert mit:

- `JobId`
- `Generation`
- `WorkerWorkStatus`
- Payload
- optionalem Fehler

Moegliche Statuswerte:

```text
Completed
Cancelled
Failed
Dropped
```

Der Worker schreibt kein Owner-State. Der Game-Consumer liest Resultate ueber den Worker-Result-Endpoint und entscheidet, ob und wie ein Ergebnis angewendet wird.

## 5. Ownership Rules

Worker duerfen nicht direkt mutieren:

- Game State
- World State
- Simulation State
- ConfigManager
- Renderer State
- Graphics Device
- Vulkan Surface oder Swapchain
- Window State

Worker duerfen eigene lokale Berechnungsdaten erstellen. GPU-Daten bleiben bis zu einer spaeteren expliziten Render-Upload-Grenze CPU-Payload.

## 6. Game to Worker Boundary

Der Request-Endpoint ist eine bounded `BoundedMessageQueue`:

- Producer: `ThreadRole.Game`
- Consumer: `ThreadRole.Worker`
- Work capacity: `256`
- non-blocking `TryWrite`
- Rejection bei voller Queue oder Shutdown

Der Game Thread wartet im normalen Runtime-Pfad nicht synchron auf einen Worker.

## 7. Worker to Game Boundary

Resultate werden ueber eine zweite bounded `BoundedMessageQueue` transferiert:

- Producer: `ThreadRole.Worker`
- Consumer: `ThreadRole.Game`
- Default capacity: `256`
- immutable `WorkerResult`

Der Game Thread pollt diesen Endpoint innerhalb eines Owner-Kontexts. Ein Resultat wird nicht durch einen Worker-Callback direkt aufgerufen.

## 8. Worker to Render Boundary

Ein produktiver Worker-to-Render-Use-Case ist in dieser Phase noch nicht migriert. Die Ownership-Regel ist vorbereitet:

```text
Worker CPU Result
  -> explizite Render Boundary
  -> Render Thread
  -> GPU Resource Creation
```

Worker duerfen niemals direkt `GraphicsDevice`, Vulkan Images, Buffers, Pipelines oder Presenter verwenden.

## 9. Cancellation

Cancellation wird auf drei Ebenen behandelt:

- Engine-Lifetime-Cancellation
- Request-Cancellation
- Pool-Shutdown-Cancellation

Beim Shutdown:

```text
Stop accepting requests
  -> cancel accepted jobs
  -> wake workers
  -> workers publish cancellation where possible
  -> join workers
```

Ein laufendes Work Item muss den uebergebenen Token selbst beobachten. Die Pool-Infrastruktur erzwingt keine Unterbrechung nicht-kooperativer Fremdarbeit.

## 10. Queue / Capacity

Die Work-Queue und die Result-Queue sind bounded. Unbegrenztes Wachstum und unkontrollierte `Task.Run`-Erzeugung wurden nicht eingefuehrt.

Wenn die Work-Queue voll ist, behaelt der Producer die Ownership des nicht angenommenen Requests und erhaelt `null` als Submission-Ergebnis.

Wenn die Result-Queue voll ist, wird das Ergebnis verworfen, nachdem die Work-Ausfuehrung beendet wurde. Dies ist eine bewusst sichtbare Backpressure-Grenze; produktive Resultate muessen deshalb entweder ausreichend dimensionierte Kapazitaet oder eine spaetere explizite Overflow-Strategie besitzen.

## 11. Backpressure

Aktuell gilt:

- FIFO-Scheduling
- keine Prioritaetsklassen
- bounded Request Queue
- bounded Result Queue
- Rejection bei voller Request Queue
- keine blockierende Rueckdelegation an Game oder Render

Priority Scheduling wird erst eingefuehrt, wenn ein konkreter Workload es begruendet.

## 12. Lifetime

Ein Request besitzt diese konzeptionellen Zustaende:

```text
Submitted
  -> Queued
  -> Running
  -> Completed / Failed / Cancelled
```

Bei voller Queue:

```text
Submitted
  -> Rejected
```

Bei Shutdown werden noch nicht gestartete sowie laufende Jobs ueber den gemeinsamen Cancellation-Token abgebrochen, sofern der Work-Code kooperiert.

## 13. Shutdown

Die Engine integriert den Worker Pool in den bestehenden Runtime-Lifecycle:

```text
Window Loaded
  -> Start Worker Pool
  -> Activate / Runtime

Shutdown
  -> Engine cancellation
  -> Stop Game runtime
  -> Stop Worker Pool and join
  -> Stop Render runtime
  -> Dispose modules
```

Der Worker Pool wird vor der Module-Disposition gestoppt. Nach dem Join koennen keine Worker-Resultate mehr an bereits disposed Owner geliefert werden.

## 14. Error Handling

Fehler innerhalb eines Work Items werden als `WorkerResult` mit `Failed` an den Owner uebergeben. Sie zerstoeren nicht automatisch alle Worker.

Die Pool-Infrastruktur selbst behandelt unerwartete Worker-Thread-Fehler als Infrastrukturfehler und bewahrt sie fuer diagnostische Abfrage auf. Erwartete Work-Fehler und Cancellation bleiben job-lokal.

## 15. Existing Async Work

Die Phase-1-Bestandsaufnahme identifizierte `ResourceWatcher` und `ResourceChangeStabilizer` als einzige produktive asynchrone Runtime-Kette.

### Detection / Debounce

`FileSystemWatcher` und `ResourceChangeStabilizer` bleiben fuer Detection, Debounce und Readability-Retry zustaendig. Ihre Callback-Ausfuehrung ist weiterhin framework-/Task-basiert und nicht der Worker-Pool selbst.

### Work Request

Nach stabilisierter Aenderung schreibt der Callback nur noch einen bounded Reload-Request in die Config-Request-Grenze und weckt den Game Thread.

### Worker Work

Der Game Thread uebergibt den Reload-Request an den Worker Pool. Der Worker fuehrt das synchrone TOML-Lesen, Merging und die Erstellung des `ConfigurationReloadCandidate` aus.

### Apply

Der Game Thread liest das Worker-Resultat und mutiert erst dort `ConfigManager`, `effectiveDocument` und die gebundenen Config-Anwender.

```text
FileSystemWatcher
  -> Stabilizer
  -> bounded reload request
  -> Game Thread
  -> Worker Pool
  -> immutable configuration candidate
  -> Game Thread
  -> ConfigManager / Window config apply
```

Damit bleibt Config Application Game-owned. Ein Worker ruft weder `Applying` noch Window-/Game-State direkt auf.

Die bestehenden Stabilizer-Tasks sind noch keine vollstaendig poolverwalteten Tasks. Ihre vollstaendige Quiescence- und Join-Semantik bleibt eine Folgearbeit.

## 16. Asset Work

`AssetLoader.LoadBinaryAsset` bleibt synchron und besitzt noch keinen asynchronen Owner-/Result-Vertrag. Eine direkte Migration waere eine API-Verhaltensaenderung und wurde daher nicht erzwungen.

Geeignete naechste Trennung:

```text
Worker
  -> file bytes / decoded CPU data
  -> Game or Render boundary
  -> owner-specific application
```

GPU Upload bleibt Render-owned.

## 17. Mesh / Chunk Work

Mesh- und Chunk-Generation sind im aktuellen aktiven Runtime-Pfad nicht als Worker-Workload implementiert. Der World-Chunk-Code enthaelt weiterhin Zukunftsplanung.

Die zukuenftige Richtung bleibt:

```text
Game snapshot / generation input
  -> Worker
  -> immutable MeshData / ChunkData
  -> Game apply or Render upload boundary
```

Der Worker schreibt keine Mesh-, World- oder GPU-Manager direkt.

## 18. Stale Results

`WorkerResult.Generation` ist fuer Generation-/Reload-/Chunk-Anwendungsfaelle vorgesehen. Der aktuelle Config-Apply-Pfad verwirft keine Generation, weil Config-Reload momentan nur ueber bounded Detection und die sequenzielle Game-Anwendung geordnet wird.

Zukuenftige Chunk- und Asset-Consumer muessen Generation oder Job-ID vor Anwendung validieren.

## 19. Tests

`WorkerPoolTests` pruefen:

- Worker-Role waehrend der Ausfuehrung
- erfolgreiche Work Submission
- Result Delivery an den Game Owner
- Job Generation
- Request Cancellation
- Pool Stop und Join

Die bestehende Threading-Testklasse prueft weiterhin:

- Worker Role auf mehreren Threads
- bounded Queue Capacity
- Cancellation und Completion

## 20. Known Limitations

- Der Worker Pool besitzt noch kein Priority Scheduling.
- Worker Result Overflow verwirft Resultate bei voller Result-Queue.
- Nicht-kooperative Work-Funktionen koennen nur ueber den Pool-Shutdown signalisiert, nicht erzwungen beendet werden.
- `ResourceChangeStabilizer` verwendet weiterhin eigene `Task.Delay`-Fortsetzungen fuer Debounce und Retry.
- Asset-, Shader-, Texture-, Mesh- und Chunk-Pipelines sind nicht vollstaendig auf Worker-Resultate migriert.
- Es gibt noch keinen produktiven Worker-to-Render-Upload-Command.

## 21. Phase 6 Readiness

Die Worker-Ausfuehrungsgrenze ist etabliert:

```text
Game owns state
Render owns graphics
Platform owns window
Worker computes data
```

Weitere Migrationen koennen nun ueber explizite Requests, immutable Payloads, Resultate, Generationen und Owner-seitige Anwendung erfolgen.
