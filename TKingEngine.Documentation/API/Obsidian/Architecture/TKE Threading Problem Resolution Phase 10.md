# TKingEngine Threading Problem Resolution - Phase 10

**Status:** Teilweise behoben, verbleibende Risiken bewusst für Phase 11 dokumentiert  
**Stand:** 2026-09-26  
**Scope:** Gezielte Runtime-Korrekturen auf Basis der Phase-9-Analyse. Kein globaler Lock, kein zusätzlicher Platform-/Game-/Render-Thread und kein Architektur-Rewrite.

## 1. Phase-9-Befunde

Phase 9 hat vier relevante Befunde für die Korrektur priorisiert:

1. Die Runtime beendet ihre Game-Arbeit nach dem Start, weil `RendererManager.Enqueue` eine volle Game-to-Render-Queue als fatalen Fehler behandelt. Der Game-Thread signalisiert Cancellation; Render disposed anschließend seine Ressourcen. Das sieht wie ein sofortiger Engine-Exit aus.
2. Render-Callbacks und Render-Thread existieren tatsächlich, aber Game produziert schneller, als der Render-/Vulkan-Pfad konsumiert. Die Übergabe besitzt keine belastbare Frame-Backpressure-Semantik.
3. Window-Configuration hält einen neuen Title nur im `WindowConfigState`; es existiert kein nativer Platform-Command, der den Title nach dem Start auf dem Silk.NET-Owner aktualisiert.
4. EventBus und Hot-Reload besitzen weiterhin bewusst begrenzte Verträge: EventBus ist synchron/publisher-affin und nicht allgemein thread-safe; `ResourceChangeStabilizer` nutzt framework-eigene `Task.Delay`-Fortsetzungen, die nicht vollständig joinbar sind.

Die Befunde wurden vor Änderungen anhand des tatsächlichen Laufes überprüft. Die Runtime-Ausgabe zeigte:

```text
TKingEngine is fully Complete.
First platform render callback observed.
First RenderManager frame observed.
Game thread failed.
  The bounded Game-to-Render submission queue is full or stopping.
```

Der Stacktrace führte über `CyAGame.Update` -> `RendererManager.Enqueue` -> `GameThreadRuntime.ProcessFrame`. Das ist der nachgewiesene Root Cause des beobachteten Stop-Symptoms.

## 2. Correction Order

Die Umsetzung folgte der Phase-9-Reihenfolge:

```text
Runtime-Evidenz
  -> Thread-/Startup-Korrelation
  -> Game/Render Queue-Backpressure
  -> Window Platform Boundary
  -> Build/Test/Runtime-Verifikation
  -> verbleibende EventBus-/Hot-Reload-Risiken dokumentieren
```

Nicht umgesetzt wurden Änderungen, für die im aktuellen aktiven Pfad kein konkreter Fehler nachgewiesen wurde: globaler EventBus-Dispatcher, EventBus-Locks, zusätzlicher Main-/Platform-Thread, vollständige Asset-Worker-Migration und vollständige Stabilizer-Task-Quiescence.

## 3. Problem 1 - Engine scheint sich direkt nach dem Start zu beenden

### Observed Symptom

```text
Window startet
-> Graphics initialisiert
-> TKingEngine is fully Complete
-> Renderer/Graphics werden disposed
```

Der Prozess blieb bei den ersten Läufen nach dem Ressourcen-Dispose noch aktiv, obwohl die Runtime keine weitere Game-Arbeit mehr ausführte. Das war kein nachgewiesener normaler Window-Close.

### Actual Control Flow

```text
Platform Window.Load
  -> RenderThread.StartRuntime
  -> GameThread.StartRuntime
  -> Game verarbeitet Frames
  -> CyAGame.Update
  -> RendererManager.Enqueue
  -> GameRenderSubmissionQueue.TryWrite == false
  -> InvalidOperationException
  -> GameThreadRuntime catch
  -> EngineThreadingContext.BeginShutdown
  -> Root cancellation
  -> Render runtime verlässt Loop
  -> Render-owned resources werden disposed
```

### Current Owner / Thread / Boundary / Lifetime

- Owner des Game-State und der Submission-Erzeugung: Game Thread.
- Owner der Submission-Queue-Leseoperation: Render Thread.
- Boundary: Game -> Render, bounded `GameRenderSubmissionQueue`.
- Lifetime: Queue läuft zwischen Render-Start und Render-/Renderer-Dispose.
- Falsches Verhalten: Ein vorübergehend voller Render-Kanal wurde als Game-Fatalfehler behandelt.

### Root Cause

Render submissions sind pro Frame erzeugte Renderdaten. Eine volle Queue bedeutet, dass der Consumer langsamer ist oder GPU-/Render-Arbeit blockiert. Sie bedeutet nicht, dass Game-State oder Engine-Lifecycle fehlerhaft sind. Das Throw aus `RendererManager.Enqueue` hat eine normale Kapazitäts-/Backpressure-Situation in einen fatalen Game-Thread-Fehler konvertiert.

### Fix

`RendererManager.Enqueue` verwirft bei voller oder stoppender Submission-Queue die aktuelle Render submission und protokolliert den Zustand einmalig als Warning. Es wird keine Warteoperation und kein Lock hinzugefügt.

```text
Game submission
  -> TryWrite
     -> accepted: Render owns immutable submission
     -> full/stopping: current frame submission dropped
```

Damit bleibt Game Owner des Game-State und Render Owner des Render-State. Die Korrektur verändert nicht die Queue-Ownership und lässt den Game-Thread nicht auf Render oder GPU warten.

### Verification

Nach dem Fix zeigte der Produktlauf weiterhin:

```text
TKEngine is fully Complete.
First platform render callback observed.
First RenderManager frame observed.
Render submission queue is full or stopping; dropping render submissions...
```

Der vorherige `GameThreadRuntime`-Exception-Stacktrace trat nicht mehr auf. Der Lauf wurde vom Test-Timeout beendet; das Timeout ist kein Nachweis für einen Engine-Close. Die Runtime blieb bis zum Abbruch des Testprozesses aktiv.

**Status:** BEHOBEN für den nachgewiesenen Sofort-Cancellation-Root-Cause. Render/GPU-Pacing bleibt ein separates Risiko.

## 4. Problem 2 - Render-Consumer ist langsamer als Game-Produzent

### Observed Symptom

Die Submission-Queue füllte sich trotz existierendem Platform-Render-Callback und physischem Render-Thread. Die Runtime-Logs bewiesen beide Endpunkte:

```text
First platform render callback observed.
First RenderManager frame observed.
```

### Actual Control Flow

Platform postet Frame snapshots an `RenderThreadRuntime`. Render verarbeitet die Snapshot-Nachricht und ruft `RendererManager.Render` auf. Der Game-Thread kann währenddessen weitere Updates und Render submissions erzeugen. Der Vulkan-Pfad enthält blockierende GPU-Aufrufe wie Fence-Wait, Acquire und Present; deshalb ist der Render-Consumer nicht notwendigerweise so schnell wie Game.

### Root Cause

Die aktuelle Submission-Queue hat eine feste Kapazität und `TryWrite`, aber keine fachliche Aussage, dass jede einzelne Render submission dauerhaft erhalten bleiben muss. Das alte Verhalten behandelte Queue-Druck als fatal, obwohl Renderdaten für die aktuelle Frame-Visualisierung ersetzbar/verwerfbar sind.

### Fix

Die Queue bleibt bounded und non-blocking. Bei Überlast wird die aktuelle submission verworfen. Es wird nicht:

- Game blockiert,
- Render synchron gewartet,
- GPU-State von Game verändert,
- ein globaler Lock eingeführt,
- die Queue unbounded gemacht.

Die Warnung wird atomar einmalig gemeldet, damit Backpressure sichtbar bleibt ohne die Runtime mit Log-Ausgaben zu überfluten.

### Remaining Risk

Wenn der Vulkan-Pfad dauerhaft in einem GPU-Wait hängt, verhindert das Dropping allein kein Render-Problem. Die GPU- und Swapchain-Sequenz benötigt einen separaten Phase-11-Live-Trace mit Vulkan-Validation und Call Stack.

**Status:** BEHOBEN als Ownership-/Backpressure-Fehler; GPU-Pacing **BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT**.

## 5. Problem 3 - Fehler des Game-/Render-Threads waren nicht sichtbar

### Root Cause

`GameThreadRuntime` und `RenderThreadRuntime` speicherten Fehler in `ExceptionDispatchInfo`, signalisierten Cancellation und ließen die Exception später erneut werfen. Der ursprüngliche Fehler wurde aber nicht unmittelbar im verursachenden Thread geloggt. Dadurch sah der nachfolgende Resource-Dispose wie die Ursache aus.

### Fix

Beide Runtime-Catch-Blöcke loggen jetzt die originale Exception mit Logger-Kontext:

```text
GameThreadRuntime: "Game thread failed."
RenderThreadRuntime: "Render thread failed."
```

Die bestehende Exception-Speicherung, Cancellation und spätere Re-Throw-Semantik bleiben erhalten.

### Verification

Der ursprüngliche Queue-Fehler wurde mit vollständigem Game-Thread-Stacktrace sichtbar. Build und Test-Suite liefen danach erfolgreich.

**Status:** BEHOBEN.

## 6. Problem 4 - Window Title erreicht native Window nicht

### Observed Symptom

Runtime-Config konnte den Title in `WindowConfigState` übernehmen, aber `SilkNetWindowDevice` besaß nach Konstruktion keine Title-Operation. Der native Window-State wurde deshalb nicht aktualisiert.

### Actual Control Flow Before Fix

```text
Config callback / Game
  -> WindowSettingsChange.Title
  -> WindowConfigurationService State.Set
  -> kein Device-Aufruf
  -> Silk.NET Window.Title bleibt unverändert
```

### Owner / Boundary

- Game/Config darf Desired State auf dem Game Owner aktualisieren.
- Silk.NET `IWindow` darf nur auf dem Platform-/Window-Owner verändert werden.
- Die bestehende `WindowPlatformCommandQueue` ist die korrekte Übergabestelle.

### Fix

Implementiert wurden nur die notwendigen Boundary-Bausteine:

1. `IWindowDevice.SetTitle(string)` als Platform-affine Operation.
2. `SilkNetWindowDevice.SetTitle` mit `RequireOwnerThread()` und `window.Title = title`.
3. `WindowPlatformCommandQueue.RequestWindowTitle` und ein `WindowTitle`-Command.
4. `WindowModule` bindet den Command an das konkrete Window Device.
5. `WindowConfigurationService.ApplyExternalConfigurationOnGameThread` postet Title-Änderungen an Platform und aktualisiert den Desired State erst nach erfolgreicher Annahme.

```text
Game / Config owner
  -> WindowPlatformCommandQueue.RequestWindowTitle
  -> Platform.ProcessPending
  -> WindowDevice.SetTitle
  -> Silk.NET Window.Title
```

### Verification

Der neue Test `WindowTitleRequestRunsOnlyWhenPlatformOwnerPumps` bestätigt:

- Game kann den Request annehmen.
- Der Title ändert sich nicht vor Platform-Pump.
- Platform-Pump wendet ihn an.

**Status:** BEHOBEN für den Platform-Boundary-Datenfluss. Ein live visuell verifizierter Title-Wechsel ist in der automatisierten Testumgebung nicht vorhanden.

## 7. Problem 5 - Input-Symptom Cursor funktioniert, Input unklar

### Actual Control Flow

```text
Silk.NET Input context [Platform]
  -> Input device Poll [Platform]
  -> PlatformInputEventSink [immutable event]
  -> GameThreadRuntime message channel
  -> InputManager.ApplyPlatformInputEvent [Game]
  -> InputState mutation [Game]
  -> PreTick analyzer/action maps [Game]
  -> CyAGame.Update [Game]
```

`PlatformInputEventSink` erzwingt Platform-Rolle. `ApplyPlatformInputEvent` erzwingt Game-Rolle. Cursor verwendet dagegen Window-Platform-Commands und kann deshalb unabhängig von Gameplay-Input funktionieren.

### Root Cause Assessment

Der statische Code zeigt keine direkte Platform-Mutation des Game-Input-State und keinen fehlenden Game-Thread-Start mehr. Das ursprüngliche Input-Symptom ist damit nicht durch einen nachgewiesenen Ownership-Verstoß erklärt. Ein konkreter verlorener Key-/Mouse-Event wurde in der Phase-10-Ausführung nicht live aufgezeichnet.

### Fix Decision

Keine spekulative Input-Änderung und kein Lock. Die vorhandene Boundary bleibt unverändert.

### Verification

Automatisierte Input-/Platform-Boundary-Tests bleiben bestanden. Eine echte Hardware-Eingabeprüfung mit gedrückter Taste und Game-Callback wurde in dieser Ausführung nicht durchgeführt.

**Status:** BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT; **NOT TESTED** für reale Hardware-Eingabe.

## 8. Problem 6 - Resize und Fullscreen

### Current Correct Path

```text
Platform native resize/fullscreen callback
  -> immutable RenderPresentationChange
  -> Platform-to-Render bounded queue
  -> generation check on Render
  -> GraphicsManager.Resize [Render]
  -> presenter/swapchain invalidation/recreation
```

`EngineLoop.OnResize` ruft nicht direkt `GraphicsManager.Resize` auf. `RenderThreadRuntime` verarbeitet die Presentation message auf Render. Stale generations werden verworfen. Minimized/zero extents werden als Daten weitergegeben; das genaue Vulkan-Verhalten bei zero extent bleibt Backend-/Live-Test-Thema.

Fullscreen requests folgen Game -> WindowPlatformCommandQueue -> Platform. Native Resize callbacks bleiben Platform und können danach eine neue Render-Presentation message erzeugen.

### Fix Decision

Keine Änderung notwendig. Phase-3.5-Regel ist im aktiven Code bereits eingehalten.

**Status:** BEWUSST BEIBEHALTEN; live Resize-/Fullscreen-Stressprüfung **FÜR PHASE 11 ZURÜCKGESTELLT**.

## 9. Problem 7 - EventBus

### Current Contract

`EventBus.Publish` ist synchron und führt Handler im aktuellen Publisher-Kontext aus. `EventBus` ist kein Queue- oder Thread-Dispatcher. Im aktiven nachgewiesenen Pfad wird `WindowChangedEvent` auf Platform publiziert; Game events werden aus Game-Code publiziert.

### Fix Decision

Kein globaler Lock und kein versteckter Dispatcher. Es gibt aktuell keinen konkreten Cross-Thread-Publish-Befund, der eine neue Event-Queue rechtfertigt. Worker-/Platform-/Render-Übergaben bleiben über die bereits vorhandenen fachlichen Queues:

```text
Worker -> WorkerResult -> Game
Platform -> GameThreadMessage -> Game
Platform -> RenderMessage -> Render
Game -> GameRenderSubmissionQueue -> Render
```

Wenn ein späteres Event einen anderen Owner benötigt, muss der jeweilige Owner-Boundary explizit verwendet werden; `Publish` bleibt synchron.

**Status:** BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT. Kein Nachweis für eine notwendige automatische EventBus-Dispatch-API im aktuellen Runtime-Code.

## 10. Problem 8 - Hot Reload

### Current Control Flow

```text
FileSystemWatcher callback
  -> ResourceChangeStabilizer debounce/retry
  -> pendingReloadRequests
  -> wake Game
  -> WorkerPool config load/merge
  -> WorkerResult
  -> pendingGameApplications
  -> ConfigManager mutation [Game]
```

Der Worker mutiert nicht direkt `ConfigManager`. `ConfigurationService.ApplyPendingGameChanges` erzwingt Game-Rolle. Window-Konfiguration wird anschließend ebenfalls über die Game-zu-Platform-Window-Command-Boundary weitergegeben.

### Remaining Root Risk

`ResourceChangeStabilizer` verwendet weiterhin `_ = StabilizeAsync(...)` und `Task.Delay(...).ConfigureAwait(false)`. Dispose cancelt die Tokens, wartet aber nicht auf jede bereits laufende Fortsetzung. Die callback-Funktion prüft Root-Cancellation und Channel-Zustand, weshalb in der aktuellen Config-Pipeline keine direkte Config-Mutation nach Dispose nachgewiesen wurde. Vollständige Quiescence ist aber nicht garantiert.

### Fix Decision

Keine halbe Task-Tracking-Implementierung in dieser Phase. Die fachliche Config-Ownership ist bereits korrekt aufgeteilt; die framework-eigene Detection-/Debounce-Lifetime wird als eigener Phase-11-Schritt behandelt.

**Status:** Boundary **BEIBEHALTEN**, Task-Quiescence **BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT**.

## 11. Problem 9 - Worker Pool und Result Ownership

Der Worker Pool erfüllt den Phase-9-Vertrag:

```text
Game Submit [Game]
  -> bounded work queue
  -> Worker executes [Worker]
  -> WorkerResult
  -> Game polls/applies [Game]
```

Cancellation ist mit Root- und Request-Token verknüpft. Worker schreiben keinen nachgewiesenen mutable Game-State. Bei voller Result-Queue kann ein Ergebnis verworfen werden; dieses Verhalten bleibt als explizites Backpressure-Risiko bestehen und wurde nicht durch Blockieren ersetzt.

**Status:** Grundmodell **BEHOBEN/VALIDIERT**; Result-Overflow **BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT**.

## 12. Problem 10 - Render Resources und Graphics Ownership

Graphics- und Render-Initialisierung laufen im aktuellen Code auf dem physischen Render-Thread:

```text
RenderThreadRuntime
  -> EngineLifecycle.InitializeRenderAll
  -> GraphicsManager.Initialize [Render]
  -> VulkanBackend.Initialize
```

`GraphicsManager` prüft `ThreadRole.Render` für Initialize, Resize, encoder creation, Submit, Presenter-Zugriff und Dispose. Platform sendet Presentation-Daten, verändert den Render-owned Graphics State nicht direkt.

CPU-Asset-Laden bleibt synchron im aufrufenden Owner; eine vollständige Worker -> CPU data -> Render GPU upload pipeline ist nicht aktiv.

**Status:** Render Ownership **BEIBEHALTEN/VALIDIERT**; vollständige Asset/GPU-Pipeline **BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT**.

## 13. Lifecycle / Shutdown

Die bestehende Shutdown-Reihenfolge bleibt:

```text
Stop accepting platform commands
  -> BeginShutdown
  -> Game Join
  -> Worker Join
  -> Render Join
  -> final platform command drain
  -> module Dispose
  -> lifecycle Dispose
  -> CompleteShutdown
```

Die neue Renderer-Queue-Semantik verhindert, dass ein normaler Queue-Druck den Shutdown vorzeitig auslöst. Render-owned GPU-Ressourcen werden im Render-Runtime-`finally` disposed, wenn Render-Ressourcen initialisiert waren. Platform Window State wird anschließend auf dem Platform Owner disposed.

Ein live ausgelöster Close-Button-, Fullscreen-Transition- und Resize-gleichzeitig-mit-Close-Test wurde nicht automatisiert ausgeführt.

**Status:** Normaler Lifetime-Graph **BEIBEHALTEN/VALIDIERT**; native Race-Tests **BEWUSST FÜR PHASE 11 ZURÜCKGESTELLT**.

## 14. Deadlock Review

Die Korrekturen führen keine neuen synchronen Waits ein. Insbesondere:

- Game wartet nicht auf Render.
- Render wartet nicht auf Game.
- Game wartet nicht auf Worker-Ergebnisse.
- Worker ruft keine Game-Completion synchron auf.
- Window Title wird über `TryWrite` gepostet, nicht synchron vom Game ausgeführt.
- Queue-full bei Render submissions wird verworfen, nicht blockierend gewartet.

`Thread.Join` bleibt ausschließlich im Platform-gesteuerten Shutdown. Die bereits vorhandenen GPU-Waits bleiben backend-spezifische Vulkan-Waits und wurden nicht in Engine-Locks umgewandelt.

**Status:** Keine neue zyklische Wait-Abhängigkeit nachgewiesen.

## 15. Synchronisation Review

Neue Synchronisationsmechanismen: keine.

Verwendete Mechanismen bleiben:

- `Interlocked.Exchange` für einmalige Fehler-/Warn-Diagnostik.
- `Volatile` für Runtime-State und Frame-Publikation.
- Channels für gerichtete Datenübergaben.
- bestehende Role checks für Affinität.

Es wurde kein globaler EventBus-, Engine-, Game-, Render- oder Graphics-Lock hinzugefügt.

## 16. Thread Naming / Runtime Diagnostics

Die physisch relevanten Namen bleiben:

```text
TKE Platform Thread
TKE Game Thread
TKE Render Thread
TKE Worker NN
```

Die neuen minimalen Runtime-Diagnosen melden:

- ersten Platform-Render-Callback,
- ersten `RendererManager`-Render-Aufruf,
- Game-Thread-Fehler,
- Render-Thread-Fehler,
- einmaligen Render-Submission-Drop.

Diese Hooks verändern keine Ownership oder Scheduling-Entscheidung.

## 17. Verification Matrix

| Prüfung | Ergebnis | Evidenz |
|---|---|---|
| Solution build | PASS | `dotnet build The-King-Engine.sln --no-restore`, 0 Fehler |
| Unit-/Integrationstests vor Title-Test | PASS | 74 Tests |
| Unit-/Integrationstests nach allen Änderungen | PASS | 75 Tests, 0 Fehler |
| Game Thread physical start | PASS | Runtime log + bestehende GameThreadRuntimeTests |
| Render Thread physical start | PASS | Runtime log + bestehende RenderThreadRuntimeTests |
| Platform render callback | PASS | `First platform render callback observed` |
| RenderManager execution | PASS | `First RenderManager frame observed` |
| Queue-full no longer cancels Game | PASS | kein Game-thread queue exception im korrigierten Lauf |
| Window Title command boundary | PASS | neuer Unit-Test |
| Native visible title update | NOT TESTED | kein automatisierter visueller Silk.NET-Test |
| Hardware input | NOT TESTED | kein reproduzierter Hardware-Event-Trace |
| Live resize/fullscreen | NOT TESTED | kein automatisierter native Window-Stresstest |
| Hot reload task quiescence | FAIL/PENDING | weiterhin nicht vollständig joinbar |
| Worker cancellation | PASS | bestehende WorkerPoolTests |
| Shutdown under GPU pressure | PARTIAL | statischer Join-Graph; kein kompletter Live-Stresstest |

## 18. Regression Check

Die vollständige Test-Suite mit 75 Tests blieb erfolgreich. Die Korrekturen berühren nur:

- Game-/Render-Fehlerdiagnostik,
- Render submission overflow policy,
- Window title Platform command path,
- einen Boundary-Test.

Es wurden keine Änderungen an Camera, Cursor, Time, Vulkan swapchain policy, Input event format, Worker cancellation, Renderer ownership oder Module registration order vorgenommen.

## 19. Final Runtime Model

```text
Platform / Window owner
  |
  +-- Silk.NET callbacks
  |     +-- input poll -> PlatformInputEvent -> Game
  |     +-- update -> Game frame message
  |     +-- render callback -> Render frame message
  |     +-- resize -> RenderPresentationChange
  |     +-- platform commands <- Game/config
  |
  +-- Game Thread
  |     +-- Game state / input state / time / simulation
  |     +-- FrameContextSnapshot
  |     +-- Worker requests
  |     +-- Render submissions, drop-on-full
  |
  +-- Render Thread
  |     +-- Render lifecycle
  |     +-- GraphicsManager / Vulkan device / presenter
  |     +-- Acquire / Record / Submit / Present
  |     +-- GPU resource lifetime
  |
  +-- Worker 01..N
        +-- isolated work
        +-- WorkerResult -> Game
```

## 20. Remaining Problems

- Vulkan execution kann den Render-Consumer durch GPU-Waits stark verlangsamen; die Ursache und korrekte Frame-Pacing-Policy benötigen Phase-11-Analyse.
- Worker result overflow kann Ergebnisse verwerfen.
- Config Stabilizer tasks sind nicht vollständig joinbar.
- EventBus ist weiterhin nicht allgemein thread-safe, aber aktuell publisher-affin.
- Hardware Input, native Resize und Fullscreen wurden nicht live vollständig verifiziert.
- CPU Asset APIs sind überwiegend synchron und nicht als Worker-/Render-Upload-Pipeline modelliert.

## 21. Remaining Risks

### Lifetime Risk

Eine framework-eigene Stabilizer-Fortsetzung kann zeitlich noch in der Nähe von Config Dispose liegen. Die aktuelle Callback-Funktion mutiert nachgewiesenermaßen keinen fremden State außerhalb ihrer Queue-Annahme, aber es gibt keine globale Task-Completion-Barriere.

### Performance Risk

Drop-on-full schützt den Game-Lifetime, kann aber Render submissions auslassen. Das ist für flüchtige Frame-Daten akzeptabel, muss für persistente Render-Kommandos separat bewertet werden.

### Runtime Evidence Risk

Die Produkt-Runtime wurde bis zur beobachtbaren aktiven Renderphase ausgeführt. Ein kontrollierter Close und ein interaktiver Input-/Title-/Resize-Test wurden in dieser Umgebung nicht durchgeführt.

## 22. Open Questions

- Warum bleibt der konkrete Vulkan Frame-Pfad unter hoher Game-Produktionsrate hinter Game zurück: erwarteter GPU-Pacing-Effekt oder Backend-/Present-Blockierung?
- Soll Render submission künftig last-frame-wins oder explizite Submission-Coalescing-Semantik besitzen?
- Müssen Worker-Ergebnisse garantiert zugestellt werden oder darf Result-Drop für bestimmte Jobklassen gelten?
- Soll der Stabilizer in Phase 11 mit einem verfolgten Owner-Task-Lifetime-Vertrag versehen werden?
- Welche Events benötigen künftig tatsächlich Owner Routing statt synchrones Publish?
- Wie wird native Input mit realen Key-/Mouse-Event-Zählern über Platform und Game verifiziert?

## 23. Phase-11 Requirements

1. Vulkan-Trace mit Acquire, Fence-Wait, QueueSubmit, Present und Thread ID erstellen.
2. Render-Pacing und Submission-Drop fachlich spezifizieren.
3. Native Close/Resize/Fullscreen unter laufendem Render- und Game-Work testen.
4. Hardware Input mit Platform-Event-Zähler, Game-Queue-Zähler und Game-Action-Zähler instrumentiert testen.
5. ResourceChangeStabilizer-Task-Lifetime vollständig verfolgen oder bewusst als framework-owned boundary spezifizieren.
6. Worker result overflow für kritische und nicht-kritische Jobtypen unterscheiden.
7. EventBus-Nutzung im gesamten Produkt-/Game-Code auf Cross-Thread-Publishes auditieren.
8. CPU-Asset-Preparation und Render-GPU-Upload als getrennte Ownership-Stufen analysieren.

## 24. Abschlussbewertung

| Ziel | Ergebnis |
|---|---|
| Game besitzt Game State | **BEIBEHALTEN / VALID** für aktiven Runtime-Pfad |
| Render besitzt Render-/Graphics State | **BEIBEHALTEN / VALID** für geprüfte Render-Manager-Grenze |
| Platform besitzt Window-/Native State | **BEHOBEN / VALID** einschließlich Title-Command |
| Worker berechnen unabhängige Arbeit | **VALID** mit Result Boundary |
| Cross-Thread Communication über Boundaries | **VALID/PARTIAL**; aktive Grenzen explizit |
| EventBus respektiert Thread-Grenzen | **PARTIAL**; synchroner Publisher-Vertrag, kein automatisches Routing |
| Hot Reload in TKE-Modell integriert | **PARTIAL**; Config Apply auf Game, Stabilizer-Lifetime offen |
| Shutdown lifetime-sicher | **PARTIAL**; normaler Join-Graph, native Stressfälle offen |
| Synchronisation primär Ownership-basiert | **VALID**; keine neuen globalen Locks |
| Sofortiger Game-Cancellation-Exit | **BEHOBEN** |
| Runtime bleibt nach Render-Queue-Druck aktiv | **BEHOBEN** |

Phase 10 hat den nachgewiesenen Runtime-Root-Cause gezielt behoben, ohne einen zusätzlichen Thread oder globalen Lock einzuführen. Die verbleibenden Punkte sind als konkrete Phase-11-Anforderungen abgegrenzt und nicht als unbelegte Fixes in andere Subsysteme ausgedehnt.
