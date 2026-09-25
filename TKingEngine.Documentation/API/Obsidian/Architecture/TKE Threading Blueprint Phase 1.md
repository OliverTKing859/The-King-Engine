# TKE Threading Blueprint - Phase 1

**Status:** Verbindliche Architektur-Bestandsaufnahme, keine Implementierung

**Stand:** 2026-09-24

**Geltungsbereich:** `TKingEngine.*`-Projekte und die vorhandenen Threading-/Hot-Reload-Tests. Die Analyse behandelt den vorgefundenen Arbeitsbaum als Quelle; bereits vorhandene lokale Änderungen wurden nicht verändert.

## 1. Ergebnis und Architekturentscheidung

TKE besitzt heute keinen eigenen Engine-Thread, keinen Engine-Threadpool und keinen dedizierten Render-Thread. Der Runtime-Pfad ist callback-getrieben: `SilkNetWindowDevice` delegiert `Update`, `Render`, `Resize` und `Closing` an den Window-Loop; `EngineLoop` führt Update-, Fixed-Update-, Post-Update- und Render-Phasen synchron aus.

Die verbindliche Zielentscheidung für Phase 2+ lautet:

1. Der **Game Thread** ist der einzige Owner von Simulation, Game State, Input-Snapshot und allen mutablen Game-/Gameplay-Daten.
2. Der **Render Thread** ist der einzige Owner von Renderer State, Graphics-Backend, Swapchain, Command Recording und GPU-nahen Ressourcen. Der aktuelle Window-Callback-Thread ist bis zur Umstellung nur eine historische Laufzeitrolle, nicht die Zielarchitektur.
3. Ein begrenzter **Worker-Pool** übernimmt CPU-/I/O-Arbeit. Worker liefern Ergebnisse als Besitzübergabe zurück und verändern keinen fremden mutablen Runtime-State.
4. Kommunikation erfolgt ausschließlich über explizite, gerichtete Übergabepunkte: Game -> Render Commands, Game -> Worker Requests, Worker -> Game Results und optional Worker -> Render Upload Commands.
5. Der bestehende synchrone EventBus bleibt kein impliziter Thread-Dispatcher. Events behalten den Thread des Aufrufers; threadübergreifende Zustellung benötigt später einen expliziten Übergabepunkt.
6. Diese Phase fügt weder Threads noch Queues, Locks oder neue Threading-Klassen hinzu.

Die Entscheidung ist bewusst kein globaler Shared-State-Ansatz. Immutable Snapshots und explizite Ownership-Übergaben sind der Default; synchronisierter Shared Mutable State ist eine begründungspflichtige Ausnahme.

## 2. Current Threading Inventory

### 2.1 Tatsächlich verwendete Mechanismen

| Mechanismus | Fundstelle | Befund |
|---|---|---|
| `FileSystemWatcher` | `TKingEngine.Core/HotReload/ResourceWatcher.cs` | Betriebssystem-/Threadpool-nahe Dateisystem-Callbacks; die Callback-Thread-Identität wird nicht kontrolliert. |
| `Interlocked` | `ResourceWatcher.cs`, `ResourceChangeStabilizer.cs` | Atomare Flags für `running` und `disposed`; kein allgemeiner Zustands-Schutz. |
| `Volatile` | `ResourceWatcher.cs`, `ResourceChangeStabilizer.cs` | Sichtbarkeit der Statusflags. |
| `lock` | `ResourceChangeStabilizer.cs`, `TKingEngine.Modules/Window/Transition/WindowTransition.cs` | Stabilisiert Pending-Change-Dictionary bzw. Window-Transition-State. |
| `CancellationTokenSource` | `ResourceChangeStabilizer.cs` | Pro Pending-Resource-Change; ältere Debounce-Vorgänge werden abgebrochen. |
| `async`/`await` | `ResourceChangeStabilizer.StabilizeAsync` | Asynchrone Verzögerung mit `Task.Delay`; `ConfigureAwait(false)` macht keinen Game-Thread-Kontext geltend. |
| `Task` | `ResourceChangeStabilizer.cs` | Fire-and-forget-Aufruf `_ = StabilizeAsync(...)`; es gibt keine zentrale Task-Verfolgung. |
| `ConcurrentDictionary` | `TKingEngine.Modules/Assets/Loader/AssetLoader.cs` | Thread-sicherer Pfad-Cache; Asset-Laden selbst bleibt synchron. |
| `ConcurrentQueue`, `ManualResetEventSlim`, `Thread.Sleep` | `TKingEngine.Test/Core/HotReload/ResourceHotReloadTests.cs` | Testkoordination und Timing, keine Engine-Abstraktion. |
| Vulkan `Semaphore`/`Fence` | `TKingEngine.Graphics/API/SilkNet/Vulkan/VkSynchronization/VulkanSynchronization.cs` | CPU-GPU-/GPU-GPU-Synchronisation; nicht als .NET-Thread-Synchronisation interpretieren. |
| Vulkan `Interlocked`-Flag | `VulkanSwapchainManager.cs` | `swapchainDirty` wird atomar gesetzt/ausgelesen. |

### 2.2 Explizit nicht vorhanden

Im Produktionscode wurden keine Verwendungen von `Thread`, `Task.Run`, `Parallel`, `ValueTask`, `Monitor`, `Mutex`, `SemaphoreSlim`, `ManualResetEvent`, `AutoResetEvent`, `Channel`, `SynchronizationContext`, `ThreadLocal` oder eigenen Worker-/Thread-Abstraktionen gefunden. Es gibt ebenfalls keine allgemeine Producer-/Consumer-Queue.

Die Verwendung von `ConcurrentDictionary` in `AssetLoader` ist ein Cache-Detail und begründet keinen bestehenden Worker-Pool. Die Vulkan-Semaphoren sind API-Ressourcen und keine Erlaubnis, Vulkan-Aufrufe beliebig von mehreren CPU-Threads auszuführen.

## 3. Bestehende Ausführung und implizite Thread-Annahmen

### 3.1 Composition und Lifecycle

`EngineBootstrap.Build` ist ausdrücklich als **Main-Thread ONLY** dokumentiert (`TKingEngine.Root/Engine/EngineBootstrap.cs:132-153`). Build, Config, Wire und Validate werden synchron und in Registrierungsreihenfolge ausgeführt. `RunActivatePhase`, `RunRuntimePhase` und `RunDisposePhase` werden über Window-Callbacks ausgelöst (`EngineBootstrap.cs:214-224`).

`EngineOrchestrator` speichert Module in einer normalen `List<IModule>` und verändert sie nur während des Composition-Laufs. `EngineLifecycle` verwendet normale Listen, dispatcht jede Phase sequenziell und in Registrierungsreihenfolge; Dispose läuft rückwärts (`TKingEngine.Core/Lifecycle/EngineLifecycle.cs`). Registrierung während Runtime oder paralleles Dispatching ist daher nicht unterstützt.

**Implizite Annahme:** Build-/Lifecycle-Methoden werden auf einem einzigen kontrollierten Thread ausgeführt und nicht parallel zu Runtime oder Dispose. Diese Annahme ist nicht durch Synchronisation geschützt.

### 3.2 Aktueller Runtime-Thread

`EngineLoop.Run` ist als Main-thread-only dokumentiert und ruft `window.Run()` auf (`TKingEngine.Core/Loop/EngineLoop.cs:132-171`). `SilkNetWindowDevice` leitet die nativen Silk.NET-Events direkt weiter (`.../SilkNetWindowDevice.cs:61-66`). Damit gilt aktuell:

```text
Window callback / historischer Main Thread
  -> OnUpdate -> Input PreTick -> Game Update/FixedUpdate -> PostTick
  -> OnRender -> alle IRenderable, einschließlich RendererManager
  -> OnResize -> synchroner EventBus.Publish
  -> OnClose -> Lifecycle.DisposeAll
```

Es existiert derzeit keine echte Game-/Render-Parallelität. Die Begriffe „Main Thread Only“ in `VulkanRenderer` bedeuten im Zielbild „Thread, der Graphics Device und Presentation Context besitzt“; im Ist-Zustand ist das derselbe Window-Callback-Thread.

### 3.3 Window und Input

`SilkNetWindowDevice` besitzt veränderlichen Zustand (`isOpen`, `isFocused`, `size`, `HasPendingResize`, `inputContext`) ohne Synchronisation. Seine Events werden direkt und synchron aufgerufen. `InputManager.PreTick` pollt Geräte, aktualisiert `InputState`, analysiert Action Maps und committed den Frame; `PostTick` beendet ihn (`TKingEngine.Modules/Input/Manager/InputManager.cs`).

**Implizite Annahme:** Window-Events, Input-Polling und Input-State-Zugriffe finden auf demselben seriellen Runtime-Thread statt. Input-State ist kein thread-sicherer Snapshot. Native Input-Callbacks dürfen bei einer späteren Thread-Trennung nicht direkt in Game State schreiben.

### 3.4 Renderer und Graphics

`RendererManager` hat eine normale `RenderQueue` (`List<RenderObject>`). `Enqueue` mutiert sie, `Render` iteriert und leert sie. Es gibt keinen Schutz gegen paralleles Enqueue/Render/Dispose. `GraphicsManager` hält Backend, Device, Presenter, Extent und `isDisposed` in normalen Feldern; `Resize`, `Submit`, `CreateCommandEncoder` und `Dispose` sind nicht thread-safe.

`VulkanRenderer.Execute` dokumentiert ausdrücklich „Main Thread Only“ und führt unter anderem `DeviceWaitIdle`, Fence-Wait, Image-Acquire, Command Recording, Queue Submit und Present aus. Diese Operationen gehören zusammen in eine einzige Graphics-/Render-Thread-Grenze. Vulkan CPU-Wartezeiten sind aktuelle blockierende Calls, keine asynchronen Engine-Tasks.

**Implizite Annahmen:**

- Renderer-Queue wird nur zwischen Game-Aufruf von `Enqueue` und Render-Callback benutzt, ohne echte Konkurrenz.
- Graphics-Backend und native Handles werden von demselben Thread erstellt, verwendet und zerstört.
- Ein Resize-Event darf den Presenter synchron aktualisieren, solange der aktuelle serielle Loop dies gewährleistet.
- `IRenderable` wird nicht gleichzeitig zu `IDisposable` ausgeführt.

### 3.5 Assets, Shader, Textures und Meshes

`AssetLoader.LoadBinaryAsset` führt `File.ReadAllBytes` synchron aus. Nur `pathCache` ist ein `ConcurrentDictionary`; die Auflösung ist faktisch für parallele Lesezugriffe vorbereitet, aber Asset-Bytes, Loader-Lebensdauer und nachgelagerte Ressourcen sind nicht als immutable/thread-safe Vertrag modelliert.

AssetManager ist derzeit nur ein Platzhalter. Shader-, Texture- und Mesh-Loader/Manager besitzen keinen asynchronen Ladevertrag. GPU-Ressourcen dürfen daher nicht aus einem hypothetischen Worker direkt erstellt oder freigegeben werden; CPU-Decoding und GPU-Upload müssen später getrennte Ownership-Stufen erhalten.

### 3.6 World, Physics, Audio und Game Logic

World-/Chunk-Code enthält nur kommentierte Zukunftsplanung für async Chunk Loading/Streaming (`TKingEngine.Modules/World/Chunk/ChunkGridSystem.cs`); der gezeigte Code ist auskommentiert. Physics, Audio, ECS und allgemeine Background-Processing-Subsysteme sind im analysierten Runtime-Pfad nicht als aktive Threading-Systeme vorhanden.

Das Fehlen aktiver Threads ist kein Thread-Safety-Vertrag. Sobald diese Systeme hinzukommen, müssen sie sich an Game-State-Ownership und Snapshot-/Resultat-Übergaben halten.

## 4. Existing Task/Thread Usage

### ResourceWatcher

`FileSystemWatcher` ruft `OnCreated`, `OnChanged`, `OnDeleted`, `OnRenamed` und `OnError` aus einem vom Framework kontrollierten Callback-Kontext auf. `Report` prüft `running` und `disposed` mit `Volatile`, ruft dann aber `changed(change)` direkt auf. Es gibt keine Queue zum Game Thread und keine Garantie, dass der Callback vor `Dispose` beendet ist.

### ResourceChangeStabilizer

`Observe` schützt `pending` mit `lock (sync)`, cancelt eine vorherige CTS und startet anschließend `_ = StabilizeAsync(...)`. `StabilizeAsync` wartet debounced und retryt mit `Task.Delay(..., token)`. Nach erfolgreicher Stabilisierung ruft es `stabilized(...)` auf dem Fortsetzungsthread auf; wegen `ConfigureAwait(false)` ist kein UI-/Game-Kontext garantiert.

In `ConfigurationService.Activate` ist `stabilized` `ReloadStartupConfiguration(manager)`. Das bedeutet: Hot-Reload kann `ConfigManager`, `effectiveDocument` und `Applying` von einem anderen Thread aus verändern. `Applying` ist im Bootstrap an `WindowConfiguration.ApplyExternalConfiguration` gebunden. Das ist die wichtigste bestehende Cross-Thread-Risikoquelle.

`Dispose` cancelt alle Pending-CTS und leert das Dictionary, wartet aber nicht auf bereits laufende `StabilizeAsync`-Tasks. Die Tasks fangen Cancelled Exceptions ab, aber ein bereits laufender Callback kann mit Dispose konkurrieren.

## 5. Thread Role Definition

| Rolle | Verantwortung im Zielbild | Darf nicht übernehmen |
|---|---|---|
| Game Thread | Engine Runtime, Input-Snapshot konsumieren, Game Lifecycle, Simulation, Game State, Gameplay, Commands erzeugen, Worker Results anwenden | GPU API, langes Datei-I/O, unbounded Worker-Warten, Render-State direkt mutieren |
| Render Thread | Renderer State, Graphics API, Device/Presenter/Swapchain, Command Recording, Submit/Present, GPU-Ressourcen-Lifetime | Game State simulieren, Window-/Input-Logik besitzen, Worker-Ressourcen direkt übernehmen ohne Upload-Command |
| Worker-Pool | begrenztes Datei-I/O, Dekodierung, Shader-CPU-Kompilierung, Mesh-/Chunk-Berechnung und andere isolierte CPU-Arbeit | fremden mutablen Game-/Render-State schreiben, GPU API nutzen, Callback nach Shutdown ausführen |
| Plattform-/Callback-Kontext | native Window- und FileSystemWatcher-Ereignisse empfangen und in neutrale Daten umwandeln | direkt Game State, Config State oder Graphics State mutieren |

Ein fester einzelner Worker ist aktuell nicht begründet. Die spätere Entscheidung soll anhand Lastprofil, Arbeitstypen und Backpressure getroffen werden; der Blueprint fordert nur einen begrenzten Pool statt unkontrollierter Task-Erzeugung.

## 6. Ownership Matrix

| System/Ressource | Owner | Lesen | Schreiben | Übergabe/Synchronisation |
|---|---|---|---|---|
| Module-/Service-Registries | Composition-/Game-Thread vor Runtime | Composition-Thread | Composition-Thread | Keine parallele Mutation; nach Validate read-only |
| EngineLifecycle-Listen | Game Thread / Lifecycle Owner | Dispatch-Thread | nur vor Runtime | Keine Registrierung während Dispatch |
| Game State / Game Logic | Game Thread | Game Thread; Worker nur über immutable Snapshot | Game Thread | Commands/Results, keine direkten Worker-Schreibzugriffe |
| Time State / Frame Context | Game Thread | Game-Phase; Render über Frame-Snapshot | Game Thread | Wertkopie/immutable Snapshot |
| Input Device State | Input-/Game Thread | Game Thread | Input-Boundary + Game-Commit | Native Input in Event-/Snapshot-Übergabe, nicht direkt in Simulation |
| Window State und native Window | zunächst Window-Callback, Ziel: Window/Render Boundary | definierte Runtime-Snapshots | Window-Boundary | Resize/Close als neutrale Nachricht; native Calls nur Window-Boundary |
| Renderer State / RenderQueue | Render Thread | Render Thread | Render Thread | Game -> Render Commands; Queue bounded/owned by Render |
| Graphics Backend, Device, Presenter | Render Thread | Render Thread | Render Thread | Upload-/Resize-/Present-Commands; Dispose nach Render-Drain |
| GPU-Ressourcen | Render Thread | Render Thread/GPU | Render Thread | CPU Asset Result -> Render Upload Command; Freigabe nach GPU-/Frame-Regel |
| CPU Asset Bytes/Decoded Data | Worker während Erstellung, danach immutable Result Owner | Worker, Game oder Render nach Übergabe | Worker bis Übergabe | Move/immutable payload; keine mutable Alias-Daten |
| Asset Path Cache | AssetLoader | mehrere Leser möglich | Loader; aktuell ConcurrentDictionary | Aktueller Cache ist intern synchronisiert; Lebensdauer vor Dispose sichern |
| Configuration State | Game Thread nach Übergabe | Game/Composition nach Snapshot | Game Thread | File callback -> Worker/Stabilizer -> Game-Thread Apply Command |
| Hot-Reload Pending Map | Stabilizer | Stabilizer-Callbacks | Stabilizer unter `sync` | Lock lokal; kein Lock über externe Callback-Aufrufe |
| EventBus Registry | derzeit Aufruferthread | Aufruferthread | Aufruferthread | Nicht thread-safe; explizite externe Serialisierung erforderlich |
| Worker Jobs/Results | Worker-System | Worker erstellt, Game/Render konsumiert | jeweiliger Owner bis Übergabe | Cancellation, bounded submission, Shutdown-Zustand |

## 7. Thread Boundary Map und Kommunikationsmodell

```text
                         Build / Config / Wire / Validate
                                      │
                                      ▼
                           Game Thread / Runtime Owner
                    ┌───────────────┼────────────────┐
                    │               │                │
             Input Snapshot   Render Commands    Work Requests
                    │               │                │
                    │               ▼                ▼
                    │        Render Thread       Worker Pool
                    │        Renderer/GPU        I/O/CPU work
                    │               │                │
                    │               │                │
                    └───────────────┴──── Results ───┘
                                      │
                                      ▼
                          Game-Thread Apply / Render Upload

Platform Window Callbacks ──> neutrale Window/Input Events ──> zuständiger Owner
FileSystemWatcher ──────────> Hot-Reload Work Request ──────> Game-Thread Apply
```

### Game -> Render

Der Game Thread erzeugt pro Frame oder pro Änderungsereignis Render Commands und besitzt deren Übergabedaten bis zur sicheren Annahme durch den Render Thread. Für Frame-Daten sind immutable Snapshots oder Werttypen vorzusehen. Der Render Thread konsumiert Commands, erstellt/ändert GPU-Ressourcen und leert seine eigene Queue. Game darf nicht auf Render Completion warten, außer bei ausdrücklich begründeten Synchronisationspunkten.

### Game -> Worker -> Game

Game erzeugt ein Work Request mit immutable Input, Job-ID und Cancellation-Lifetime. Worker erzeugen ein Resultat mit immutable CPU-Daten oder Fehlerstatus. Nur der Game Thread wendet Resultate auf Game State an. Veraltete Resultate werden anhand Job-/Generation-ID verworfen; fehlende Consumer nach Shutdown dürfen keine Callbacks ausführen.

### Worker -> Render

Worker dürfen CPU-Daten vorbereiten, aber keine Graphics API aufrufen. Die Daten werden als immutable Upload-Payload oder Ownership-Transfer an Render Commands übergeben. Freigabe der CPU-Daten erfolgt nach Konsum; GPU-Ressourcen erst nach Render-/GPU-Lifetime-Regeln.

### Window/Input und Events

Native Callbacks werden in neutrale Daten umgewandelt. Der synchrone EventBus darf nur innerhalb eines Owners direkt publizieren. Eine Cross-Thread-Nachricht darf nicht dadurch entstehen, dass ein beliebiger Worker `EventBus.Publish` aufruft.

### Shutdown-Semantik für Nachrichten

Jede Übergabestelle benötigt drei Zustände: accepting, stopping, stopped. Nach `stopping` werden neue Requests abgelehnt oder als cancelled markiert. Bereits angenommene Arbeit erhält eine definierte Behandlung: erforderliche Ergebnisse drainen, nicht erforderliche Arbeit abbrechen. Ein Resultat darf nur an einen noch lebenden Owner zugestellt werden.

## 8. Lifecycle / Startup / Shutdown Model

### Ist-Zustand

Build -> Config -> Wire -> Validate laufen synchron in `EngineBootstrap.Build`. Activate und Runtime werden erst beim Window-Loaded-Callback ausgeführt. Die EngineLoop-Callbacks starten danach. Dispose kann sowohl beim Window-Close als auch über `TKingEngine`-Delegation ausgelöst werden; `EngineOrchestrator` verhindert doppelte Modul-Dispose-Aufrufe über ein normales Bool-Flag, aber der gesamte Pfad ist nicht als parallel sicher dokumentiert.

### Zielreihenfolge Startup

```text
1. Engine Bootstrap auf Game/Composition Thread
2. Build -> Config -> Wire -> Validate vollständig abschließen
3. Kommunikationsendpunkte erzeugen, aber noch keine Runtime-Arbeit akzeptieren
4. Render Thread erzeugen und Graphics-/Window-bound Ressourcen dort aktivieren
5. Worker Pool erzeugen und cancellation-/result lifecycle bereitstellen
6. Window/Input Boundary aktivieren
7. Activate -> Runtime registrieren
8. Game.Initialize
9. Runtime: Game tick, Render commands und Worker requests
```

Die genaue Reihenfolge der Graphics-Aktivierung bleibt offen, weil der aktuelle Backend-Pfad Window-Loaded für native Bereitschaft benötigt. Fest ist: kein Worker und kein Render Thread darf vor seinen expliziten Ownership-/Shutdown-Verträgen sichtbar werden; Game State bleibt bis zur Runtime beim Game Thread.

### Zielreihenfolge Shutdown

```text
1. Stop accepting new Game, Render und Worker work
2. Window callbacks / FileSystemWatcher deaktivieren
3. globale Cancellation signalisieren
4. erforderliche Worker-Ergebnisse und Hot-Reload-Tasks drainen oder verwerfen
5. Worker Pool stoppen und joinen
6. Render Queue schließen, erforderliche Commands ausführen/drainen
7. Render Thread stoppen und joinen
8. Render-owned GPU/Graphics-Ressourcen im Render-Owner freigeben
9. Game-/Input-/Window-owned Ressourcen freigeben
10. Module in bestehender umgekehrter Registrierungsreihenfolge disposen
11. Engine-/EventBus-/Composition-Daten freigeben
```

Ein Thread darf beim Shutdown nicht auf einen Thread warten, der seinerseits auf den wartenden Thread zurückdelegiert. Insbesondere darf Render Dispose nicht vom Game Thread aus parallel zu aktivem Render-Code erfolgen.

## 9. Synchronization Requirements

### Erforderlich

- Atomare Lifecycle-Zustände (`accepting/stopping/stopped`) für Worker-/Render-Endpunkte.
- Cancellation pro Engine-Lifetime und pro Job/Request.
- Bounded Producer-/Consumer-Übergaben mit definierter Overflow-Strategie.
- Join/Completion-Signal für jeden gestarteten Thread bzw. Pool.
- Immutable Snapshot-/Payload-Verträge an jeder Thread-Grenze.
- Generation-/Job-ID gegen verspätete Asset-, Config- oder Chunk-Resultate.
- Lokaler Lock oder serialisierte Owner-Ausführung für den vorhandenen Stabilizer-State, bis er in ein Owner-Modell überführt wird.

### Nicht als Standard erforderlich

- Kein globaler Lock um Game, Render und Module.
- Keine Locks um die gesamte Render- oder Tick-Phase.
- Keine Synchronisation des aktuellen EventBus durch „vorsichtshalber locken“; zuerst Dispatch-Owner festlegen.
- Keine `Concurrent*`-Container als Ersatz für Ownership.

## 10. Risiken: Race, Deadlock, Blocking und Lifetime

| ID | Risiko | Beleg | Bewertung |
|---|---|---|---|
| R-01 | Hot-Reload ruft Config-Anwendung aus FileSystem-/Task-Kontext auf | `ConfigurationService.Activate`, `ResourceChangeStabilizer.StabilizeAsync` | Hoch; möglicher paralleler Zugriff auf `ConfigManager`, Configuration-Events und Window-Konfiguration |
| R-02 | Fire-and-forget-Stabilizer-Tasks werden nicht verfolgt | `_ = StabilizeAsync(...)` | Hoch für Shutdown; Callback kann nach Dispose oder nach Owner-Wechsel eintreffen |
| R-03 | `ResourceWatcher.Dispose` wartet nicht auf Callback-Ende | `ResourceWatcher.Dispose` | Mittel/Hoch; `Report` kann Dispose und `changed` überlappen |
| R-04 | EventBus ist nicht thread-safe | expliziter Hinweis in `EventBus.cs:31-32` | Hoch sobald mehr als ein Aufruferthread publiziert/subscribt |
| R-05 | RendererQueue konkurriert bei parallelem Enqueue/Render/Dispose | `RenderQueue.List`, `RendererManager.Render/Dispose` | Hoch nach Einführung eines Render Threads |
| R-06 | Graphics State und native Handles haben keine Thread-/Dispose-Synchronisation | `GraphicsManager`, Vulkan Backend | Hoch; Use-after-dispose und falsche Vulkan-Thread-Nutzung möglich |
| R-07 | Window-State-Felder und Events sind unsynchronisiert | `SilkNetWindowDevice` | Mittel; wird kritisch bei separatem Window-/Game-/Render-Kontext |
| R-08 | Konfiguration kann den Game Thread blockieren | synchrones TOML-Lesen/Schreiben, `File.ReadAllBytes`-artige I/O | Mittel; Startup tolerierbar, Runtime/Frame-Path nicht |
| R-09 | Vulkan blockiert CPU auf `DeviceWaitIdle` und Fence mit unendlichem Timeout | `VulkanRenderer.Execute` | Beabsichtigte GPU-Synchronisation, aber niemals auf Game Thread ausführen |
| R-10 | Unbounded Arbeit/Jobs sind nicht geregelt | keine Queue-/Pool-Abstraktion vorhanden | Designrisiko; Phase 2 muss Backpressure und maximale In-Flight-Arbeit definieren |
| R-11 | Doppelte/konkurrierende Dispose-Auslösung | Window Close plus Engine Dispose-Delegation | Teilweise durch Orchestrator-Bool abgefangen, aber nicht atomar/thread-safe |
| R-12 | Callback nach Modul-/Backend-Disposition | direkte Events in Window, EventBus und Hot Reload | Hoch; Subscription-Lifetime und Stop-before-dispose müssen explizit werden |

### Niemals auf Game Thread blockieren

Keine unbestimmte Worker-Completion, Dateilesung, Shader-Kompilierung, Chunk-Generation, GPU-Fence, `DeviceWaitIdle`, Swapchain-Rebuild-Warteoperation oder Queue-Drain-Operation darf im normalen Game-Tick blockieren. Zulässig sind nur begrenzte, diagnostizierbare Synchronisationspunkte in Startup/Shutdown, wenn der abhängige Owner garantiert aktiv ist.

### Niemals auf Render Thread blockieren

Der Render Thread darf für die notwendige GPU-Fence-/Present-Semantik blockieren, aber nicht auf Game-Thread-Completion, Worker-Ergebnisse ohne Fallback oder globale Locks warten. Render muss bei fehlenden optionalen Daten mit definiertem Fallback weiterlaufen.

## 11. TKE Threading Rules

**RULE-T01:** Der Game Thread besitzt mutablen Game State, Simulation, Input-Snapshot und Game-Lifecycle-Zustand.

**RULE-T02:** Der Render Thread besitzt Renderer State, Graphics Backend, Presenter, Swapchain, Command Recording und GPU-Ressourcen.

**RULE-T03:** Vulkan-/Graphics-API-Aufrufe finden ausschließlich innerhalb der Render-/Graphics-Thread-Grenze statt.

**RULE-T04:** Worker lesen nur immutable Snapshots und schreiben nur ihre eigenen Job-Ergebnisse.

**RULE-T05:** Worker dürfen keinen fremden mutablen Game-, Config-, Renderer- oder Window-State direkt verändern.

**RULE-T06:** Der EventBus ist synchron und thread-affin zum Aufrufer; er ist kein Thread-Dispatcher und nicht thread-safe.

**RULE-T07:** Jede Cross-Thread-Kommunikation hat einen benannten Producer, Consumer, Ownership-Transfer, Backpressure-Vertrag und Shutdown-Zustand.

**RULE-T08:** Shared Mutable State ist verboten, außer ein konkreter Vertrag benennt Owner, erlaubte Leser, Lock-/Atomikstrategie und Lifetime.

**RULE-T09:** Daten an Thread-Grenzen sind immutable, wertkopiert oder über einen dokumentierten exklusiven Ownership-Transfer übergeben.

**RULE-T10:** Native Window- und FileSystem-Callbacks dürfen nicht direkt Engine-State fremder Rollen mutieren.

**RULE-T11:** Jeder async Vorgang muss verfolgt, abbrechbar und vor dem Disposen seines Owners abgeschlossen oder sicher verworfen werden.

**RULE-T12:** Keine unbounded Queue und kein unkontrolliertes `Task.Run` im Engine-Code.

**RULE-T13:** Game-, Render- und Worker-Threads dürfen sich im Normalbetrieb nicht gegenseitig synchron blockieren.

**RULE-T14:** Thread-Erzeugung, Start, Stop und Join gehören in Composition/Runtime-Orchestrierung; Module besitzen ihre fachlichen Ressourcen, nicht fremde Thread-Lifetimes.

**RULE-T15:** Bestehende Layer-Grenzen bleiben erhalten: Threading-Verträge liegen hinter API/Internal/Composition-Grenzen; `TKE.Graphics` erhält keine Infrastructure- oder Window-Referenz.

## 12. Offene Architekturentscheidungen

1. Ob der aktuelle Plattform-Window-Loop selbst der Game Thread bleibt oder ein separater Game Thread vor/nach `window.Run()` eingeführt wird.
2. Ob Window-Nachrichten auf dem Plattformthread gesammelt und zum Game Thread übertragen werden müssen; das hängt vom konkreten Backend-Vertrag ab.
3. Ob Render-Thread-Erzeugung vor `Window.Loaded` möglich ist oder Graphics Device/Surface zwingend im Loaded-Kontext initialisiert werden müssen.
4. Welche Arbeit genau Worker-fähig ist: Asset-Byte-Lesen, TOML-Parsing, Shader-CPU-Kompilierung, Texture-Decoding, Mesh-Building und Chunk-Generation müssen getrennt bewertet werden.
5. Poolgröße, Prioritäten, maximale In-Flight-Jobs und Backpressure-Strategie.
6. Frame-Synchronisationsmodell: Single Snapshot, double/triple buffering oder command-buffer pro Frame.
7. Ob Config-Hot-Reload nur zum nächsten Game-Tick angewendet werden darf und welche Konfigurationen Render-/Window-Commands erzeugen.
8. GPU-Ressourcenfreigabe: sofortiger Render-Thread-Dispose, deferred destruction nach Fence oder Frame-lagged retirement.
9. Fehlerpolitik für Worker: Resultatfehler an Game, Logger oder Event-Stream; insbesondere ohne Callback nach Dispose.
10. Ob der synchrone EventBus langfristig owner-lokale Events behält oder zusätzlich einen expliziten asynchronen Nachrichtentyp erhält. In Phase 2 darf er nicht implizit erweitert werden.

## 13. Empfohlene Implementierungsreihenfolge für Phase 2+

1. Thread-Affinitäten und Lifecycle-Zustände als dokumentierte interne Verträge testen, ohne Parallelität einzuschalten.
2. Hot-Reload isolieren: Callback nur als Datenquelle behandeln, Async-Vorgänge verfolgen/canceln und Apply ausschließlich am Game-Thread-Übergabepunkt ausführen.
3. Render-Input definieren: immutable `FrameContext`/Render-Snapshot und explizite Render-Command-Daten; bestehende `RenderQueue` nicht parallel öffnen, bevor ihr Owner feststeht.
4. Render-Thread-Lifecycle und Graphics-Ownership einführen, inklusive Startbarriere, Stop/Drain/Join und Vulkan-Aufruf-Affinität.
5. Window-/Input-Boundary definieren und native Events in Game-thread-kompatible Snapshots/Commands überführen.
6. Einen begrenzten Worker-Vertrag für einen ersten isolierten Use Case einführen, vorzugsweise Asset-I/O oder CPU-Decoding; Cancellation, Resultat-Lifetime und Backpressure zuerst testen.
7. Asset-/Shader-/Texture-/Mesh-Upload über Render Commands anbinden; GPU-Ressourcen niemals aus Worker-Callbacks erzeugen.
8. Chunk-/World-Generation erst danach parallelisieren, mit Generation-ID und stale-result rejection.
9. Physics/ECS nur mit explizitem Snapshot-/Command-Modell parallelisieren; niemals bestehende Game-State-Listen neben dem Game Thread mutieren.
10. Instrumentierung und Tests ergänzen: Thread-Affinität, Queue-Kapazität, Shutdown-Rennen, Callback-after-dispose, Render-/Worker-Stall und Fehlerweitergabe.

## 14. Abschlussbefund

Die heutige TKE ist überwiegend single-threaded, aber nicht als allgemein thread-safe spezifiziert. Die vorhandene Synchronisation schützt nur eng begrenzte Hot-Reload-Statusflags, Pending-Changes und einen Asset-Pfad-Cache. Sie schützt weder EventBus, Lifecycle-Listen, Window State, RendererQueue, GraphicsManager noch Module allgemein.

Der kritischste konkrete Befund ist die ungebundene Hot-Reload-Fortsetzung, die Konfiguration außerhalb des aktuellen Runtime-Owners anwenden kann. Der kritischste zukünftige Befund ist die fehlende Ownership-Grenze zwischen Game-Aufrufen und Renderer-/Graphics-State. Phase 2 muss diese beiden Grenzen vor jeder breiteren Worker- oder Render-Parallelisierung schließen.

Damit endet Phase 1 mit einem Architekturvertrag, nicht mit einer Threading-Implementierung.
