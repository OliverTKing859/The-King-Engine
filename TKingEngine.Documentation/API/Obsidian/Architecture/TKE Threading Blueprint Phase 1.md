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

---

## 15. Ausdrückliche Bestandsabschnitte

Die folgenden Abschnitte führen die zuvor zusammengefassten Befunde in der für Phase 1 verbindlichen Detailstruktur aus. Sie enthalten keine Implementierungsempfehlung als bereits vorhandene Eigenschaft.

### 15.1 Executive Summary

Der tatsächlich vorgefundene Runtime-Pfad ist seriell und Window-Callback-getrieben. `EngineLoop.Run` ruft `IEngineLoopWindow.Run` auf; `SilkNetWindowDevice` leitet Silk.NET `Update`, `Render`, `Resize` und `Closing` direkt weiter. Es gibt keinen TKE-erzeugten Game-Thread, Render-Thread oder Worker-Pool.

Die einzige produktive asynchrone Engine-Aktivität ist Hot Reload: `FileSystemWatcher` -> `ResourceWatcher` -> `ResourceChangeStabilizer` -> fire-and-forget `StabilizeAsync` -> `ConfigurationService.ReloadStartupConfiguration`. Diese Kette kann Window-Konfiguration außerhalb des Window-Loop-Threads anwenden und wartet beim Dispose nicht auf bereits laufende Tasks.

Die wichtigste Phase-2-Grenze ist deshalb nicht ein globaler Lock, sondern ein expliziter Apply-Punkt für Hot Reload. Erst danach sollten Render- und Worker-Kontexte eingeführt werden. `FrameContext` ist heute ein pro Render-Callback erzeugtes, veränderliches Referenzobjekt, aber sein Inhalt ist überwiegend Wertdaten und eignet sich konzeptionell als Snapshot, sobald seine Lebensdauer und Schreibregeln festgelegt sind.

### 15.2 Current Threading Inventory

Produktiv gefunden wurden `FileSystemWatcher`, `Task.Delay`, `async`/`await`, `CancellationTokenSource`, `lock`, `Interlocked`, `Volatile`, `ConcurrentDictionary` sowie Vulkan-Semaphoren/Fences. `Thread`, `Task.Run`, `Parallel`, `ValueTask`, `Monitor`, `Mutex`, `SemaphoreSlim`, `Channel`, `SynchronizationContext`, `ThreadLocal` und allgemeine Queues wurden nicht gefunden. Testcode verwendet zusätzlich `ConcurrentQueue`, `ManualResetEventSlim`, `Thread.Sleep` und `Interlocked`.

| Datei / Klasse / Methode | Mechanismus | Aktueller Zweck | Möglicher Thread | Auslöser | Verändert/geschützter State |
|---|---|---|---|---|---|
| `Core/HotReload/ResourceWatcher.cs`, `Report` | `FileSystemWatcher`, `Volatile` | Dateiereignis in `ResourceChange` übersetzen | Framework-Callback-Kontext, `UNKNOWN` | Dateisystem | `running`, `disposed`; ruft `changed` direkt auf |
| `Core/HotReload/ResourceChangeStabilizer.cs`, `Observe`/`StabilizeAsync` | `lock`, `CTS`, `Task.Delay`, `async` | Debounce, Coalescing, Readability-Retry | Callback plus ThreadPool-Fortsetzung, `UNKNOWN` | `ResourceWatcher` | `pending`, Token-Lebensdauer |
| `Modules/Window/Transition/WindowTransition.cs` | `lock` | Transition-Zustand serialisieren | Runtime- oder Hot-Reload-Aufrufer, je nach Eintritt | Window-Transition | Transition-State |
| `Modules/Assets/Loader/AssetLoader.cs` | `ConcurrentDictionary` | Pfad-Cache | synchroner Aufrufer; parallele Nutzung technisch möglich | Asset-Load | `pathCache` |
| `Graphics/.../VulkanSwapchainManager.cs` | `Interlocked` | `swapchainDirty` setzen/lesen | aktueller Graphics-Aufrufer; konkurrierender Ursprung nicht belegt | Resize/Swapchain | Dirty-Flag |
| `Graphics/.../VulkanSynchronization.cs` | Vulkan Semaphore/Fence | CPU/GPU- und GPU/GPU-Synchronisation | Graphics-Aufrufer/GPU | Frame submission | Vulkan-Synchronisationsobjekte |

`UNKNOWN` bedeutet hier ausdrücklich, dass die konkrete Callback-Thread-Identität im TKE-Code nicht kontrolliert oder abgefragt wird; sie wird nicht als Game-, Main- oder Platform-Thread behauptet.

### 15.3 Existing Task / Async Usage

Es gibt nur einen produktiven Task-Pfad. `ResourceChangeStabilizer.Observe` startet `_ = StabilizeAsync(...)` und verwirft den Task. `StabilizeAsync` wartet mit `Task.Delay(...).ConfigureAwait(false)`, prüft die Datei, entfernt den erwarteten Pending-Eintrag und ruft `stabilized` direkt auf. Es gibt keine Task-Registry, keinen Join und keinen zentralen Fehlerkanal. Die `File.ReadAllBytes`-Aufrufe des Asset-Loaders und TOML-Ladevorgänge sind synchron.

### 15.4 Hot Reload Analysis

```text
FileSystemWatcher (Framework-Callback, Thread UNKNOWN)
  -> ResourceWatcher.Report
  -> ResourceChangeStabilizer.Observe (lokaler lock auf pending)
  -> fire-and-forget StabilizeAsync / Task.Delay / ConfigureAwait(false)
  -> ConfigurationService.ReloadStartupConfiguration
  -> LoadStartupConfiguration: alle TOML lesen, mergen, effectiveDocument setzen
  -> Applying
  -> WindowConfigurationService.ApplyExternalConfiguration
  -> WindowInstance.Transition.Execute
```

`ConfigManager` und `ConfigurationService.effectiveDocument` werden dabei ohne gemeinsamen Owner-Schutz gelesen/geschrieben. `Applying` ist im Bootstrap mit `WindowConfiguration.ApplyExternalConfiguration` verbunden; dadurch kann ein Hintergrund-Fortsetzungsthread native Window-Operationen und Persistierung ausführen. Input- und Graphics-Configuration registrieren keinen entsprechenden Apply-Handler.

Während Shutdown deaktiviert `ResourceWatcher` Events und `ResourceChangeStabilizer` cancelt Pending-Tokens, aber keiner wartet auf laufende Callback-/Stabilizer-Tasks. Ein Task kann daher nach dem Dispose-Start, nach Window-Dispose oder nach Backend-Dispose anwenden. Zusätzlich können zwei bereits aus dem Lock entlassene stabile Callbacks parallel reloaden. Die äußere Reload-Methode unterdrückt Ausnahmen; dadurch sind Race- und Use-after-dispose-Symptome möglicherweise unsichtbar.

### 15.5 EngineLoop Analysis

Der konkrete Aufrufpfad lautet:

```text
TKingEngine.Start
  -> TKingEngine.Run
  -> GameInstance.Run
  -> EngineLoop.Run
  -> WindowLoopAdapter.Run
  -> SilkNetWindowDevice.Run
  -> Silk.NET IWindow.Run
```

Danach gilt pro Update-Callback: `OnWindowUpdate` -> `EngineLoop.OnUpdate` -> `TimeUpdater.BeginFrame` -> `EngineLifecycle.PreTickUpdate` -> `TickUpdate` -> `FixedTime.ConsumeFixedTicks` und null bis n-mal `FixedTickUpdate` -> `PostTickUpdate`.

Pro Render-Callback: `Silk.NET Render` -> `SilkNetWindowDevice.Rendered` -> Adapter -> `EngineLoop.OnRender` -> `window.ClientExtent` lesen -> `new FrameContext` mit Frame-ID, Delta, Alpha, Breite und Höhe -> `EngineLifecycle.Render` -> Camera-Manager und Renderer-Manager in Registrierungsreihenfolge. Der Renderer erstellt Encoder, zeichnet queued Objects, submitted und leert die Queue; Vulkan führt Acquire, Fence-Wait, Command Recording, Submit und Present aus.

Resize ist: native Resize -> Window-Größe setzen -> `EngineLoop.OnResize` -> `EventBus.Publish(WindowChangedEvent)` -> Graphics-Subscriber -> Presenter/Swapchain. Close ist: native Closing -> Bootstrap-Dispose der Module -> `EngineLoop.OnClose` -> Lifecycle-Systeme disposen. Exceptions werden im Loop nicht gefangen; `GameInstance` markiert den Zustand bei austretenden Fehlern als `Failed` und rethrowt.

### 15.6 EngineLifecycle Analysis

`EngineBootstrap.Build` führt Build, Config, Wire und Validate synchron durch. Window wird bereits in Wire erzeugt. Beim Window-Loaded-Callback folgen Activate, Runtime-Registrierung und `game.Initialize`; anschließend initialisiert `EngineLoop.OnLoad` die Lifecycle-Systeme. Runtime-Listen sind normale `List<T>` und werden sequentiell in PreTick, Tick, FixedTick, PostTick und Render traversiert. Registrierung nach Runtime-Beginn oder paralleles Dispatching ist nicht unterstützt.

Die aktuelle Modulregistrierung beginnt mit Config/Time/Window/Input/Cursor und endet mit Shader/Graphics/Assets/Mesh/Texture/Material/Camera/Renderer. Die Orchestrator-Dispose-Reihenfolge ist umgekehrt. Beim normalen Window-Close werden zuerst Module und danach Lifecycle-Systeme disposed. Ein explizites `TKingEngine.Shutdown` ruft den Modul-Dispose-Pfad auf, aber nicht automatisch `EngineLifecycle.DisposeAll`; der Orchestrator-Guard ist ein normales, nicht-atomar geschütztes Boolean.

### 15.7 FrameContext Analysis

`FrameContext` wird ausschließlich in `EngineLoop.OnRender` erzeugt und unmittelbar an `EngineLifecycle.Render` übergeben. Er enthält `FrameId`, `DeltaTime`, `Alpha`, `Width`, `Height`, `View`, `Projection` und `ViewProjection`. Die Matrixfelder werden im Loop nicht gesetzt und behalten dort Defaultwerte, sofern ein anderes System sie nicht befüllt. Die Properties sind setzbar; das Objekt ist daher mutable, obwohl es heute nur im seriellen Render-Dispatch lebt.

Aktueller Owner und Writer des frisch erzeugten Objekts sind `EngineLoop`; Leser sind die Render-Systeme. Eine längere Lebensdauer, Wiederverwendung oder parallele Nutzung ist nicht vorhanden. Konzeptionell kann es als immutable Render-Snapshot dienen, wenn alle Felder vor Übergabe vollständig gesetzt werden und danach keine Render-/Game-Systeme es mutieren. Es ist kein Beleg dafür, dass Game und Render heute bereits getrennte Threads besitzen.

### 15.8 Platform / Window Analysis

`SilkNetWindowDevice` besitzt native `IWindow`, InputContext, Größe, Open-/Focus-/Resizable-State und Callback-Events. Window-Erzeugung geschieht in `WindowModule.Wire`; InputContext entsteht in `OnWindowLoad`; Mode-Transition, Fullscreen/Windowed, MonitorBounds, Centering, Cursor und native Handles sind platform-nahe Operationen. Kein eigener Platform-Thread ist im Code vorhanden oder erforderlich, um den Ist-Zustand zu erklären.

Die aktuelle Plattform-Callback-Ausführung und Runtime-Ausführung sind derselbe nicht explizit verifizierte Window-Loop-Kontext. Ein späterer Render-Thread darf native Window-Operationen nicht automatisch übernehmen: der Backend-Vertrag für Window, Surface, Swapchain und Present muss zuerst geklärt werden. Resize und Close müssen an den Owner des nativen Window-Kontexts übergeben werden; sie sind heute direkte Callbacks und keine Nachrichten.

### 15.9 Game / Composition Analysis

`GameContext` hält die beim Build zusammengesetzten Game-facing Services/Module. `GameLifecycleAdapter` ruft `IGame.Initialize`, `IGame.Update` und `IGame.FixedUpdate` aus den EngineLifecycle-Callbacks auf. Ein allgemeines TKE-`GameState`-, ECS- oder `SimulationState`-Objekt ist im betrachteten Runtime-Pfad nicht vorhanden. World-/Chunk-Typen existieren, aber es gibt keine aktive parallelisierte World- oder Chunk-Generierung.

| Objekt/State | Owner | Leser | Schreiber | Aktueller Thread | Zukünftiger Owner/Thread |
|---|---|---|---|---|---|
| `GameContext` | Composition/Build, danach Game-Nutzung | Game und injizierte Systeme | Build/Wire | aktueller Loop-Kontext | Game Thread |
| Game/Simulation State | UNDEFINED, kein zentraler TKE-Typ | Game-Code, konkrete Systeme UNKNOWN | konkrete Game-Systeme UNKNOWN | Runtime-Callback | Game Thread |
| World/Chunk State | konkrete World-Manager, globale Owner-Grenze nicht vollständig sichtbar | World/Raycast/Game | World-Systeme | Runtime-Kontext, konkrete Nutzung UNKNOWN | Game Owner; Worker nur Snapshots |
| Input State | `InputManager`/Input-State | Pre/Post/Game-Systeme | Input-Devices und InputManager | Window-Update-Kontext | Game Thread nach Input Snapshot |
| Game Lifecycle State | `GameInstance` | `TKingEngine`, GameInstance | `Run`/`Close` | Aufrufer von Run/Close | Composition/Game Owner |

UNDEFINED ist hier der Befund: Der Code definiert keinen einzelnen globalen State-Owner für diese fachlichen Zustände.

### 15.10 Graphics Analysis

CPU-Arbeit umfasst Configuration/Binding, TOML/Asset-Lesen, Command-Datenaufbau, Descriptor-/Pipeline-Orchestrierung und Vulkan-Aufrufvorbereitung. GPU-/Graphics-API-Arbeit umfasst Device, Surface, Swapchain, command buffer recording, queue submit, present sowie GPU-Ressourcen und deren Freigabe. `GraphicsManager` besitzt Backend/Device/Presenter-Referenzen; `VulkanContext` besitzt den konkreten Vulkan-Runtime-Graph.

Heute werden Graphics-Aktivierung und Renderer-Aufrufe synchron aus dem Window-Loop ausgelöst. `VulkanRenderer.Execute` ist als Main-Thread-only dokumentiert, nutzt `DeviceWaitIdle`, Fence-Wait, Acquire, Submit und Present und hat ungeschützten mutable Frame-State. GPU-Ressourcen sind daher im Ist-Zustand an den Graphics-Aufrufer gebunden; CPU-Assetdaten und GPU-Ressourcen haben noch keine explizite Übergabestufe.

### 15.11 Renderer Analysis

`RendererManager.Enqueue` schreibt in eine normale `List<RenderObject>`; `Render` liest sie seriell, erstellt `GraphicsDrawCommand`, submitted und leert sie. Die Queue ist nicht thread-safe und besitzt die referenzierten Meshes, Materials, Bindings oder ResourceSets nicht. `RendererManager.Dispose` leert nur seine Queue und gibt keine fremden Ressourcen frei. Renderer wird vor Graphics disposed, wodurch die aktuelle Modulreihenfolge die Referenzrichtung berücksichtigt.

Die zukünftige Render-Thread-Zuordnung ist daher ein Zielvertrag, kein Ist-Befund: Renderer-State, Queue, command recording, Presenter, Swapchain und GPU-Ressourcen sollen einen Render-Owner erhalten. Game darf dann nur explizite Command-Daten oder immutable Snapshots liefern; Worker dürfen CPU-Payloads liefern, aber keine Vulkan-Objekte erzeugen.

### 15.12 EventBus Analysis

`EventBus` verwendet eine type-keyed Subscriber-Registry und ruft Subscriber beim `Publish` synchron im Aufruferkontext auf. Registrierung, Deregistrierung und Dispatch besitzen laut eigenem Hinweis keine interne Synchronisation. Der Resize-Pfad publiziert direkt im Window-Callback; Graphics reagiert dadurch synchron auf diesem Kontext. Der EventBus ist aktuell nicht thread-safe, kein Dispatcher und kein Lifetime-Barrier. Sobald mehrere Rollen existieren, müssen Events owner-lokal bleiben oder als explizite Nachricht übergeben werden.

### 15.13 Config Analysis

Startup Config wird synchron in Config geladen und gemerged. Runtime Config gehört faktisch `ConfigurationService`/`ConfigManager`; die Ownership ist nicht gegen Hot-Reload parallel geschützt. Der FileWatcher wird in Config `Activate` gestartet und in Config `Dispose` zuletzt beendet. `effectiveDocument`, Configuration-Registry und Applying-Delegates können dennoch mit laufenden Stabilizer-Fortsetzungen konkurrieren. Window ist der einzige nachgewiesene Runtime-Reaktionspfad; Graphics/Input haben nur vorbereitende Konfigurationsdienste.

### 15.14 Asset Analysis

| Arbeit | Aktuelle Einordnung | Befund |
|---|---|---|
| Pfadauflösung/Cache | Game/Composition, potenziell Worker | synchroner Loader; nur Pfad-Cache ist `ConcurrentDictionary` |
| Byte-Lesen | Game/Composition aktuell, potenziell Worker | `File.ReadAllBytes`, kein Async-Vertrag |
| Parsing/Decoding | UNKNOWN | keine aktive allgemeine Pipeline sichtbar |
| Asset-Caching/Lifetime | UNDEFINED | `AssetManager` ist Platzhalter; kein Residency-Vertrag |
| GPU-Upload | Render/Graphics, aktuell nicht über Asset-System verbunden | kein Upload-Queue- oder Ownership-Vertrag |
| Mesh/Texture/Shader-Verwendung | Render-Aufrufer und injizierte Factories | tatsächliche GPU-Lifetime außerhalb des AssetLoader-Vertrags |

Worker-Pool, Streaming und Chunk-Async sind im Ist-Zustand nicht vorhanden. Der auskommentierte Chunk-Streaming-TODO ist eine Zukunftsnotiz, kein bestehender Mechanismus.

### 15.15 Existing Synchronization

Die vorhandene Synchronisation schützt jeweils lokale technische Zustände, nicht die Engine als Ganzes: Stabilizer-Pending-Dictionary via `lock`; Stabilizer-/Watcher-Lifecycleflags via `Interlocked`/`Volatile`; Asset-Pfad-Cache via `ConcurrentDictionary`; Window-Transition-State via `lock`; Vulkan-Swapchain-Dirtyflag via `Interlocked`; Vulkan-Semaphore/Fence für GPU-Ablauf. Kein Lock schützt EventBus, Lifecycle-Listen, RenderQueue, ConfigManager, Window-State oder GraphicsManager. Ob jede vorhandene Synchronisation minimal notwendig ist, wird in Phase 1 nicht bewertet oder verändert.

### 15.16 Current Ownership Matrix

| System | Aktueller Owner | Aktueller Thread | Leser | Schreiber | Bemerkung |
|---|---|---|---|---|---|
| Game State | UNDEFINED | Runtime-Kontext, konkrete Owner UNKNOWN | Game-Systeme UNKNOWN | Game-Systeme UNKNOWN | kein zentraler TKE-State-Typ |
| World State | World-Manager, Grenze teilweise UNDEFINED | Runtime-Kontext | World/Raycast/Game | World-Systeme | keine parallele Pipeline |
| Input State | InputManager/Input-State | Window-Update-Kontext | Game/Input-Systeme | Input Poll/Commit | nicht als thread-safe Snapshot definiert |
| Window State | WindowDevice/WindowInstance | Window-Loop-Kontext; externe Callback-Nutzung UNKNOWN | Loop, Window, Graphics via Event | native callbacks/Transitions | unsynchronisierte Felder |
| Config State | ConfigurationService/ConfigManager | Startup: Build; Reload: Stabilizer-Kontext | Module/Handler | Config load/reload | paralleler Reload nicht serialisiert |
| Renderer State | RendererManager | Render-Callback-Kontext | Renderer | Enqueue/Render/Dispose | normale Listen |
| GPU Resources | VulkanContext/Backend | Graphics-Aufrufer | Renderer/GPU | Vulkan-Device-Aufrufe | documented main-thread-only |
| Asset Data | AssetLoader/Consumer UNDEFINED | synchroner Aufrufer | Consumer UNKNOWN | Loader | keine allgemeine Lifetime |
| Mesh Data | Mesh-/Factory-Owner UNDEFINED | Render-Nutzung, Erstellung UNKNOWN | Renderer | Factory/Owner UNKNOWN | Queue besitzt nicht |
| Shader Data | Shader-/Vulkan-Owner | Activation/Graphics-Kontext | Pipeline/Renderer | Loader/Vulkan | CPU/GPU Grenze nicht als Transfer modelliert |
| Texture Data | Texture-/Graphics-Owner UNDEFINED | Nutzung UNKNOWN | Material/Renderer | Owner UNKNOWN | kein Asset-Upload-Pfad |
| RenderQueue | RendererManager | Render-Callback-Kontext | Renderer.Render | Renderer.Enqueue/Clear | nicht thread-safe |
| EventBus | EventBus, Aufrufer bestimmt Dispatch | jeweiliger Aufrufer | Subscriber | Register/Publish | nicht thread-safe |
| FrameContext | `EngineLoop.OnRender` bis Dispatch-Ende | Render-Callback-Kontext | IRenderable | EngineLoop/Systeme | mutable, kurze Lebensdauer |

### 15.17 Target Thread Roles

| Rolle | Logische Verantwortung | Eigener OS-Thread im Blueprint |
|---|---|---|
| Platform/Window Boundary | native Window/Input/Close/Resize und Handles | nicht automatisch; aktueller Window-Loop kann diese Rolle tragen |
| Game Thread | GameLifecycle, Input-Snapshot, Simulation, Config-Apply, Game State | Zielrolle; konkrete physische Zuordnung offen |
| Render Thread | Renderer, Graphics API, Swapchain, Present, GPU-Lifetime | Zielrolle; in Phase 1 nicht erzeugt |
| Worker Pool | begrenzte isolierte CPU-/I/O-Arbeit und Resultate | Zielrolle; in Phase 1 nicht erzeugt |

Ein separater Platform Thread ist aus dem aktuellen Code nicht ableitbar. Der Window-Backend-Vertrag muss vor einer Abspaltung entscheiden, ob Game und Window-Loop zunächst dieselbe Ausführung bleiben.

### 15.18 Target Ownership Matrix

| System | Ziel-Owner | Zielthread/-kontext | Cross-Thread Access | Übergabemechanismus |
|---|---|---|---|---|
| Game State | Game | Game Thread | keine direkte Mutation | immutable Snapshot/Commands |
| World State | Game/World Owner | Game Thread | Worker read-only Snapshot | Work Result/Command |
| Input State | Game | Game Thread nach Boundary | Plattform liefert Events | Input Message/Snapshot |
| Window State | Platform/Window Boundary | Window-Kontext | Game liest Snapshot; Render liest neutrale Surface-Daten | Window Commands/Snapshot |
| Config State | Game | Game Apply-Punkt | Watcher liefert Rohänderung | Config Change Message/Snapshot |
| Renderer State | Render | Render Thread | Game erzeugt Commands | Render Command Queue |
| GPU Resources | Render | Render Thread | CPU-Payload nur vor Upload | Upload/Destroy Commands, Fence-Lifetime |
| Asset Data | jeweiliger Payload-Owner | Worker bis Übergabe, danach Consumer | read-only nach Übergabe | immutable Result/Ownership Transfer |
| Mesh Data | Asset/Render Vertrag | CPU Worker bzw. Render GPU-Stufe | immutable CPU Daten | Mesh Result/Upload Command |
| Shader Data | CPU Worker für Compile, Render für GPU | Worker/Render | immutable binary/payload | Shader Result/Render Upload |
| Texture Data | Worker CPU, Render GPU | Worker/Render | immutable decoded data | Texture Upload Command |
| RenderQueue | Render | Render Thread | Game schreibt nicht direkt | Game -> Render Commands |
| EventBus | owner-lokal | Owner-Kontext | keine implizite Cross-Thread-Nutzung | explizite Message-Queue |
| FrameContext | Game erstellt Snapshot oder Render erstellt vollständigen Frame | definierter Snapshot-/Render-Kontext | read-only | immutable Frame/Render Snapshot |

### 15.19 Thread Boundaries and Communication Model

| Verbindung | Übertragung | Form | Direkter Zugriff |
|---|---|---|---|
| Platform -> Game | Input, Resize, Close, Focus | neutrale Event-/Snapshot-Daten | kein fremder mutable State |
| Game -> Render | Kamera-/Frame-Daten, Draw Commands, Resize/Upload Commands | immutable Snapshot/Command | kein Renderer-/GPU-State |
| Game -> Worker | Asset-/Parse-/Generation-Auftrag | immutable Request + Job-ID + Cancellation | kein Game-State-Alias |
| Worker -> Game | CPU-Ergebnis, Fehler, Job-Generation | immutable Result | Game wendet an |
| Worker -> Render | decoded/compiled Payload | Upload Command/Resource Reference | keine Graphics API im Worker |
| Render -> Game | Completion, Fehler, Resource Handle | Result/Event am Game-Übergabepunkt | kein direkter Game-State-Write |

Bewusst nicht vorhanden sein sollen: Worker -> EventBus eines fremden Owners, Render -> mutable World-State, Game -> GPU-Objektmutation, Platform -> Config-/Window-State fremder Lifetime und globale Locks als Kommunikationsersatz.

### 15.20 Synchronization Model

| Kategorie | TKE-Anwendungsfall | Phase-1-Befund/Ziel |
|---|---|---|
| A Ownership | Game-/Render-/Worker-eigene mutable Daten | bevorzugter Default; kein Lock |
| B Immutable Snapshot | `FrameContext`, Input-, Asset- und Render-Payloads | heute teilweise Wertdaten; Vertrag fehlt noch |
| C Queue/Message Passing | Hot Reload, Game->Render, Game->Worker, Results | heute nicht vorhanden; expliziter Übergabepunkt erforderlich |
| D Atomic | Lifecycle-Zustände, kleine Flags, Job-/Generation-Status | nur lokale bestehende Flags nachweisen |
| E Lock | Stabilizer-Pending, Transition-State | nur konkreten lokalen shared state schützen; kein globaler Lock |

### 15.21 Risks

Zusätzlich zu R-01 bis R-12 sind die Risiken für die spätere Planung:

| Problem | Betroffene Komponenten | Ursache/Möglicher Ablauf | Auswirkung | Phase-2+ Relevanz |
|---|---|---|---|---|
| Frame-Lifetime | `FrameContext`, Renderer | mutable Objekt wird später über Queue/Thread gehalten | stale oder konkurrierende Daten | Snapshot-Vertrag vor Render-Trennung |
| Queue Ownership | `RenderQueue`, Renderer | Game enqueue und Render drainen dieselbe Liste | Race, verlorene/ungültige Commands | Render-Owner und bounded Übergabe |
| Resource Lifetime | Mesh/Material/Vulkan | Consumer hält Referenz nach Owner-Dispose | Use-after-dispose/GPU fault | deferred destruction/Fence-Vertrag |
| Blocking | Vulkan, File I/O, Shutdown | `DeviceWaitIdle`, Fence oder synchrones Lesen im falschen Kontext | Frame-Stall/Deadlock | Kontextgebundene Blocking-Regeln |
| Worker Lifetime | künftige Jobs, Hot Reload | Resultat trifft nach Stop/Owner-Dispose ein | Callback-after-dispose | Cancellation, drain, join |
| Deadlock | künftige Game/Render/Worker-Übergaben | gegenseitiges Completion-Warten | Shutdown-/Frame-Deadlock | keine zyklischen Waits |

### 15.22 RULE-T01 bis RULE-T15

Die verbindlichen Regeln stehen bereits in Abschnitt 11 und werden hier als ausdrücklich abgeleitete Regelmenge referenziert. Sie gelten als Architekturvertrag: T01 Game-Ownership, T02 Render-Ownership, T03 Vulkan-Affinität, T04 Worker-Input/Result, T05 kein fremder mutable State, T06 synchroner EventBus, T07 benannte Übergaben, T08 begründungspflichtiger shared state, T09 immutable/Ownership-Transfer, T10 native Callback-Grenze, T11 verfolgbare/cancelbare Async-Lifetime, T12 bounded statt unkontrollierter Tasks, T13 keine zyklische Normalbetriebsblockierung, T14 Thread-Lifetime in Orchestrierung, T15 Layer-Grenzen erhalten.

### 15.23 Target Architecture Diagram

```text
                 Silk.NET / FileSystem callbacks
                              |
               neutral events / reload change data
                              v
        +-----------------------------------------------+
        | Platform/Window Boundary                      |
        | native Window, Input, Resize, Close, Handles  |
        +----------------------+------------------------+
                               |
                               v
        +-----------------------------------------------+
        | GAME OWNER / GAME THREAD (logical role)        |
        | Input Snapshot | Config Apply | Game | World  |
        | Simulation     | Frame/Render Snapshot        |
        +-----------+------------------+-----------------+
                    |                  |
          Render Commands       Work Requests
                    v                  v
        +------------------+  +-------------------------+
        | RENDER OWNER     |  | WORKER POOL             |
        | Renderer/Queue   |  | I/O/Parse/Decode/CPU    |
        | Graphics/Device  |  | immutable Results       |
        | Swapchain/Present|  +------------+------------+
        +--------+---------+               |
                 |                         | Result -> Game
                 v                         v
                GPU             Render Upload Payloads
```

Derzeit kollabieren Platform, Game und Render in den Window-Loop-Aufrufer; die unteren Rollen sind Zielkontexte und wurden nicht implementiert. FrameContext gehört konzeptionell an die Game->Render Snapshot-Grenze, nicht als gemeinsam mutiertes Objekt zwischen Threads.

### 15.24 Lifecycle / Startup / Shutdown Model

Startup bleibt zunächst `Build -> Config -> Wire -> Validate`; erst danach dürfen Kommunikationsendpunkte erzeugt und aktiviert werden. Eine spätere Render-/Worker-Erzeugung braucht Startbarriere und Ownership-Vertrag, bevor `Activate`/`Runtime` sie sichtbar machen. Das bestehende Window-Loaded-Erfordernis für native Bereitschaft bleibt eine offene Backend-Frage.

Runtime bedeutet: Game verarbeitet Input und Simulation, erzeugt Render-/Worker-Nachrichten, wendet Worker-Resultate an; Render verarbeitet ausschließlich angenommene Commands; Worker verändern keine fremden Owner-Daten.

Shutdown muss als Konzept in dieser Reihenfolge behandelt werden: neue Arbeit stoppen, Window/FileWatcher-Callbacks deaktivieren, Cancellation signalisieren, Hot-Reload/Worker-Resultate drainen oder verwerfen, Worker beenden/joinen, Render-Queue drainen/schließen, Render-Kontext joinen, Render-owned GPU-Ressourcen freigeben, danach bestehende Modulreihenfolge und Lifecycle-Systeme disposen. Die konkrete Integration in den aktuellen Close-Pfad ist offen, weil er derzeit Module vor Lifecycle-Systemen disposed und kein vollständiges Quiescence-Protokoll besitzt.

### 15.25 Open Architecture Decisions

Offen bleiben: physische Zuordnung des Game Threads zum Window-Loop; Notwendigkeit eines Platform Threads; Render-Startzeitpunkt relativ zu `Window.Loaded`; Snapshot-Buffering; Queue-Kapazitäten und Backpressure; erster Worker-Use-Case; Config-Apply-Tick; GPU deferred destruction; EventBus-Nachrichtentyp; und ob `FrameContext` immutable kopiert oder durch einen neuen Render-Snapshot ergänzt wird. Diese Entscheidungen dürfen erst nach Tests der konkreten Window-/Graphics-Backend-Affinität finalisiert werden.

### 15.26 Phase 2+ Recommendations

Phase 2 soll **nicht** sofort einen Render Thread oder Worker Pool implementieren. Die minimale Foundation ist:

1. Interne Affinity-/Lifecycle-Verträge für den aktuellen seriellen Kontext dokumentieren und testen, ohne neue Parallelität zu aktivieren.
2. Einen Engine-Lifetime-Cancellation- und Quiescence-Vertrag definieren, der vorhandene Hot-Reload-Tasks verfolgt, abbrechbar macht und vor Owner-Dispose abschließt oder verwirft.
3. Einen expliziten owner-lokalen Übergabepunkt für Hot-Reload-Daten definieren; `ConfigurationService` darf Window/Graphics nicht direkt aus der Stabilizer-Fortsetzung anwenden.
4. `FrameContext`-Inhalt und Lebensdauer als vollständigen read-only Snapshot-Vertrag spezifizieren, ohne ihn in Phase 2 zwingend umzubauen.
5. Bestehende Dispose- und Close-Pfade als Zustandsautomat `accepting -> stopping -> stopped` beschreiben und testen.
6. Erst danach den kleinsten isolierten Prototypen für eine Message-Übergabe einführen; Render- und Worker-Threads bleiben separate Folgephasen.

Diese Foundation liegt hinter den bestehenden Core/Composition/Root-Grenzen, lässt `TKE.Graphics` infrastructure-frei und respektiert die vorhandene Modul-Ownership. Sie schafft Cancellation, Affinity, Übergabe und Shutdown-Semantik, ohne bereits eine konkrete Threadzahl oder Scheduling-Architektur zu erfinden.

### 15.27 Abschlussbericht

```text
PHASE 1 STATUS

Changed Files:
- Keine Source-Datei; nur der bestehende Blueprint wurde ergänzt.

Created Documentation:
- TKingEngine.Documentation/API/Obsidian/Architecture/TKE Threading Blueprint Phase 1.md

Current Threading Model:
- Überwiegend serieller Silk.NET-Window-Loop; Hot Reload ist die einzige produktive Async-Kette.

Target Thread Roles:
- Platform/Window Boundary, Game Thread, Render Thread, begrenzter Worker Pool als logische Rollen.

Major Ownership Decisions:
- Game besitzt Simulation; Render besitzt Renderer/GPU; Worker liefern immutable Resultate; keine direkte Shared-Mutable-State-Übergabe.

Major Risks:
- Hot-Reload Callback-after-dispose und Thread-Affinity-Verletzung, unsichere RenderQueue/Graphics-Lifetime bei späterer Trennung, EventBus nicht thread-safe.

Open Decisions:
- Physische Thread-Zuordnung, Platform-Thread-Notwendigkeit, Render-Start, Queue-/Snapshot-/GPU-Lifetime-Verträge.

Phase 2 Recommendation:
- Zuerst minimale Foundation aus Affinity-Verträgen, verfolgbarem Cancellation/Quiescence, owner-lokaler Hot-Reload-Übergabe, Snapshot-Vertrag und Shutdown-Zuständen; noch kein Worker Pool und kein Render Thread.
```

---

## Phase 2 — Threading Foundation

**Status:** Implementiert als interne Foundation; keine Thread-Migration.

### Implementierte Foundation und Layer-Platzierung

`TKingEngine.Internal.Core.Threading` definiert die internen Rollen (`Platform`, `Game`, `Render`, `Worker`, `Unknown`), Lifecycle-Zustände und den engine-internen `IEngineThreadingContext`-Vertrag. Das neue `TKingEngine.Core.Threading.EngineThreadingContext` implementiert den Vertrag; die Runtime-Erzeugung liegt weiterhin im Composition Root (`EngineBootstrap`), die logischen Scopes werden im `EngineLoop` gesetzt. `TKE.API` bleibt unverändert und exponiert keine interne Threading-Infrastruktur.

Der Kontext erzeugt keine OS-Threads. `EngineLoop.Run` startet ihn; der aktuelle serielle Window-Loop wird für Updates als Game, für Render-Callbacks als Render und für Window-nahe Callbacks als Platform markiert. `EngineBootstrap` markiert Aktivierung und Runtime-Wiring während Loaded als Platform sowie `IGame.Initialize` als Game. Dies sind logische Rollen auf dem heutigen Window-Loop, keine parallelen Threads.

### Rollen, Identity und Affinity Diagnostics

Ein Scope setzt die aktuelle Rolle threadlokal und stellt sie nach synchroner Ausführung wieder her. Platform/Game/Render binden beim ersten Betreten an die tatsächliche `Thread`-Identität dieses Engine-Kontexts; ein erneuter Eintritt aus einem anderen OS-Thread wirft `ThreadAffinityException`. Worker-Rollen erlauben mehrere Thread-Identitäten. `CurrentManagedThreadId`, `CurrentRole` und `RequireRole` stellen Identität und erwartete Rolle für interne Owner-Checks bereit. `ReleaseRoleOwner` erlaubt der bisherigen Owner-Thread-Instanz, eine exklusive Rolle nach Ende aller ihrer Scopes kontrolliert freizugeben; der nächste Eintritt bindet sie an den neuen Thread. Worker sind nicht exklusiv und können nicht freigegeben werden. Rollen-Scopes müssen synchron auf demselben OS-Thread und in umgekehrter Verschachtelungsreihenfolge beendet werden.

Die Bindung erfolgt erst beim ersten Rollen-Scope; unbekannte bzw. noch nicht aktivierte Rollen bleiben ungebunden. Eng begrenzte, rollenlokale Gates schützen ausschließlich die atomare Owner-Bindung, Scope-Zählung und Freigabe während eines späteren Ownership-Handoffs; sie schützen keine Engine-/Graphics-/Game-Daten und bilden keinen globalen Lock. Die Foundation ändert noch keine Graphics-, Window-, Input- oder Moduloperation auf einen verpflichtenden Affinity-Check um. Die Diagnostics sind verfügbar, aber werden nicht als Ersatz für Ownership verwendet.

### Lifecycle und Cancellation

`EngineThreadingContext` besitzt genau eine engine-lifetime `CancellationTokenSource`. Der Root-Owner kann über `BeginShutdown` Cancellation signalisieren; Rollen-/Work-Kontexte beobachten den Root-Token. Zustände sind `Created -> Starting -> Running -> Stopping -> Stopped -> Disposed`; `Start`, Shutdown und Dispose sind wiederholungs-/fehlerbewusst. Window-Close und expliziter Runtime-Dispose fordern Cancellation vor Modul-Dispose an und markieren den Threading-Kontext anschließend als `Stopped`; `EngineLoop.OnClose` disposed die Lifecycle-Systeme und das Ende des Window-Loops disposed die Foundation abschließend.

Dies ist kein Worker-Join-/Task-Quiescence-Protokoll: Phase 2 erzeugt weiterhin keine Threads oder Worker-Tasks und verfolgt die bereits vorhandenen Hot-Reload-Tasks nicht. Die bestehende Hot-Reload-Lifetime-Lücke bleibt als Folgearbeit dokumentiert; dieser Root-Token erzeugt keinen neuen direkten Config-Zugriff und wird in der aktuellen Hot-Reload-Kette noch nicht konsumiert.

Role-Scopes zählen oder joinen keine laufenden Callbacks. Der normale Window-Loop serialisiert seine Callbacks weiterhin; ein expliziter Dispose aus einem fremden Thread kann jedoch mit einem bereits laufenden Callback konkurrieren. Phase 3 muss für einen echten separaten Game Thread einen owner-lokalen Stop-/Drain-/Join-Vertrag ergänzen, statt `BeginShutdown` als Quiescence-Barriere zu behandeln.

### Communication Primitive / Ownership

`BoundedMessageQueue<T>` ist die einzige neue Kommunikationsprimitive. Jede Instanz benötigt eine positive feste Kapazität sowie unterschiedliche Producer- und Consumer-Rollen. `TryWrite`/`TryRead` prüfen die Rolle über den Threading-Kontext, blockieren nicht und liefern bei Queue-Full/Completion/Cancellation für neue Writes `false`. Erfolgreiches Schreiben überträgt die Nachrichten-Ownership vertraglich an die Boundary; bei fehlgeschlagenem Schreiben verbleibt sie beim Producer. Für Referenztypen kann die Queue keine Alias-Nutzung verhindern: der Producer muss nach erfolgreichem Transfer auf weitere Mutation/Zugriffe verzichten. `Complete` nimmt keine neuen Items mehr an und lässt akzeptierte Items zum Drainen verfügbar. Für Worker-Endpunkte erlaubt die Channel-Konfiguration mehrere Leser bzw. Schreiber, da die Worker-Rolle einen Pool statt einer einzelnen Thread-Identität repräsentiert.

Die Queue wird in Phase 2 nicht in RenderQueue, EventBus, Hot Reload oder Asset-Pipeline eingesetzt; es gibt noch keine konkreten Render-/Worker-Commands und keine produktiven Queue-Verbindungen. Ihre begrenzte Kapazität, Richtung und Rollenbindung verhindern den Einsatz als ungerichteter globaler Shared-State-Container. Es wird kein `FrameContext`-Snapshot eingeführt; dessen Mutabilität und bestehende Nutzung bleiben unverändert.

### Bewusst nicht migriert

EngineLoop bleibt window-callback-getrieben und seriell; Game und Render benutzen noch denselben aktuellen Window-Loop-Thread. Es gibt keinen separaten Platform Thread, Render Thread oder Worker Pool. Renderer, RenderQueue, Graphics/GPU-Lifetime, EventBus, Config/Hot Reload, Assets, Window und Input wurden nicht auf neue Threads verschoben. Der EventBus wurde nicht global synchronisiert; weder `lock (_engine)` noch ein globaler Graphics-/State-Lock wurde hinzugefügt.

### Tests und Phase-3-Voraussetzungen

`TKingEngine.Test/Core/Threading/EngineThreadingContextTests.cs` prüft Rollen-/Thread-Identity und Scope-Wiederherstellung, falsche Affinity, Ablehnung eines zweiten OS-Threads für eine exklusive Rolle, kontrollierte Owner-Übertragung nach Ende der Scopes, Worker-Rollen mit mehreren Threads, Lifecycle/Cancellation und gerichtete begrenzte Queue-Übergabe einschließlich Draining nach Complete.

Phase 3 kann auf Engine-Lifetime-Cancellation, logischen Rollen-Scopes, Identitätsbindung und der Möglichkeit rollenbeschränkter Nachrichtenübergaben aufbauen. Vor tatsächlicher Game-Thread-Abspaltung muss noch entschieden werden, welcher Owner Window-Callbacks serialisiert und wie Hot-Reload-Ergebnisse am Game-Owner angewendet und vor Dispose quiescent gemacht werden. Phase 4 kann die Render-Rolle und Queue-Primitiven verwenden, benötigt aber weiterhin Graphics-/Window-/GPU-Affinitäts- und Ressourcen-Lifetime-Verträge. Phase 5 kann Root-Cancellation und Worker-Rolle verwenden; Job-Tracking, Begrenzung der gleichzeitigen Worker-Ausführung und Resultat-Lifetime sind noch nicht implementiert.

---

## Phase 3 — Platform / Window Execution

**Status:** Platform-/Window-Boundary implementiert; kein eigener Platform-OS-Thread.

### Platform-Modell und Begründung

TKE verwendet Variante **C**: eine Platform Boundary mit Platform-affinen Callbacks und Operationen auf dem bereits vorhandenen Silk.NET-Window-Loop-Kontext. `SilkNetWindowDevice` erzeugt `Silk.NET.Windowing.Window.Create(options)` während `WindowModule.Wire`; `EngineLoop.Run` ruft anschließend `IWindow.Run()` auf. Alle im Repository angeschlossenen `Load`, `Update`, `Render`, `Closing`, `Resize` und `FocusChanged`-Callbacks werden direkt vom Silk.NET-Window an TKE weitergeleitet. TKE ruft weder `DoEvents` noch einen separaten nativen Event-Pump auf.

Ein eigener Platform-OS-Thread wurde nicht erzeugt: Der vorhandene Code baut und startet das Window auf dem als Main-Thread-only dokumentierten Host-Kontext; `IWindow.Run()` ist der bestehende blockierende Event-Pump und ruft die Engine-Callbacks synchron auf. Ein zusätzlicher Thread würde neue Window- und Graphics-Übergaben erzwingen, ohne dass der aktuelle Backend-Pfad dafür einen Dispatcher anbietet. Phase 3 setzt daher eine klare Thread-Identität/Affinity um, nicht eine neue Threadzahl.

### Platform Owner, Identity und Lifecycle

`EngineBootstrap` erzeugt den engine-eigenen `EngineThreadingContext` vor der Modulkomposition und registriert ihn als internen Service. `WindowModule.Wire` betritt `ThreadRole.Platform` bereits im Zustand `Created`, bevor es `WindowInstanceFactory.Create` aufruft. Damit wird der Platform-Owner auf dem Thread gebunden, der tatsächlich `Window.Create` und den technischen Backend-Aufbau ausführt. `EngineLoop.Run` startet danach den Kontext und ruft `window.Run()` innerhalb eines Platform-Scopes auf. Die Scope-Verschachtelung während des Loops lautet:

```text
Platform owner thread / Silk.NET IWindow.Run
  ├─ Load: Platform -> Module Activate/Runtime -> Game.Initialize (Game)
  ├─ Update: Platform -> Game tick -> Platform command pump
  ├─ Render: Platform -> Plattformwerte lesen -> Render callback (Render)
  ├─ Resize/Focus/Input callbacks: Platform -> jeweiliger synchroner Boundary-Handler
  └─ Closing: Platform -> Command drain -> Module Dispose -> Lifecycle Dispose
```

Platform, Game und Render haben im aktuellen Modell weiterhin dieselbe OS-Thread-Identität. Die Scopes beschreiben die logische Ausführungs-/Ownership-Rolle und verhindern nicht, dass spätere Phasen diese Rollen auf unterschiedliche Threads legen.

Zusätzlich bindet `SilkNetWindowDevice` die bei Konstruktion aktuelle `Thread`-Instanz und prüft Property-Zugriffe, Window-Methoden, native Callbacks und Dispose. Ein Zugriff auf Window/Platform-Handles von einem anderen OS-Thread wirft `InvalidOperationException` mit Owner- und aktueller Managed Thread-ID. `EngineThreadingContext.RequireRoleOwnerThread(Platform)` prüft dieselbe Owner-Grenze in Root-/Lifecycle-Pfaden. Window-Erzeugung, `IWindow.Run`, Close und Dispose müssen somit zum selben Platform-Owner gehören.

### Tatsächliche Window-Operationen und Requests

| Operation | Tatsächlicher Codepfad | Owner/Context nach Phase 3 | Request-/Ergebnisverhalten |
|---|---|---|---|
| Erzeugen | `WindowModule.Wire` -> `WindowInstanceFactory.Create` -> Backend Resolver -> `SilkNetWindowDevice` -> `Silk.NET.Windowing.Window.Create` | Platform; Build-Thread | synchron im Build, Platform-Owner wird gebunden |
| Event-Pump | `EngineLoop.Run` -> `WindowLoopAdapter.Run` -> `SilkNetWindowDevice.Run` -> `IWindow.Run` | Platform-Owner-Thread | gleicher Thread wie Erzeugung; fremder Thread abgewiesen |
| Position/Bounds/Center | `WindowInstance.TechnicalTransitionDriver`, `SilkNetWindowDevice`, `SilkNetWindowPlatform` | Platform | intern direkt im Platform-Owner |
| Decoration/Resizable | `IWindow.WindowBorder`; Windows zusätzlich Win32 Styles/`SetWindowPos` | Platform | Teil eines Window-Mode-Commands |
| Fullscreen/Windowed/Monitor Bounds | `WindowTransition` -> `IWindow.WindowState`, Bounds; Windows zusätzlich `MonitorFromWindow`, `GetMonitorInfoW`, `SetWindowPos` | Platform | Game-/Config-Request wird als typisierter Request gepostet und später verarbeitet |
| Close | `EngineLoop.Close` -> Platform Queue -> `IWindowDevice.Close` -> `IWindow.Close`; `IWindowRegistry.Close` bleibt ein internes synchrones Owner-API | Platform | Loop-Close wird als Command gepostet; Registry-Close muss bereits auf dem Owner ausgeführt werden |
| Native Handle/Input Context | `GetNativeHandle`, `OnWindowLoad` -> `IWindow.CreateInput` | Platform | keine direkte Window-/Handle-Nutzung von Fremdthreads |
| Cursor Mode/Position | `SilkNetCursorDevice` schreibt `IMouse.Cursor.CursorMode` bzw. `IMouse.Position` | Platform | Cursor-Mode/Position-Request über Window-Command-Queue |
| VSync | kein Windowing-Aufruf vorhanden; VSync ist Graphics-Konfiguration | kein Window-Command | Graphics bleibt in dieser Phase unmigriert |

In der tatsächlich vorhandenen öffentlichen Game-API ist `IWindow` read-only (`Size`, `Mode`, `IsFocused`, `IsMinimized`). Runtime-Windowänderungen erfolgen über `IGameContext.Settings.UpdateWindow(WindowSettingsChange)`. Es existieren keine Window-API-Operationen `SetTitle`, `Show`, `Hide` oder `Move`; solche Commands wurden nicht ergänzt. `WindowConfig` für Breite/Höhe/Resizable/Title wird beim Start zur Window-Erzeugung verwendet. Runtime Settings unterstützen derzeit nur `WindowMode`; Width/Height/Resizable/Title bleiben `Unhandled`.

### Window Commands und Shutdown

`WindowPlatformCommandQueue` ist eine spezifische, begrenzte (128 Items) Queue für bestehende Window-/Cursor-Fälle; sie ist kein generischer Engine-Message-Bus. Sie transportiert Value Commands für externe Window-Konfiguration, Runtime Window Settings, Cursor Mode und Cursor Position. Producers können Game-/Platform-/File-Watcher-Kontexte sein; nur der Platform-Scope konsumiert. `TryWrite` ist nicht-blockierend; eine volle oder geschlossene Queue lehnt Requests ab. Bereits akzeptierte Commands werden FIFO verarbeitet.

Die Queue wird im Platform-Context während `EngineLoop.OnLoad`, nach jedem Update und vor jedem Render-Aufruf gepumpt. Daher wird ein Window-Mode-Request aus `IGame.Update` noch nach dem Game-Tick desselben Update-Callbacks auf den Window Owner angewendet. `RuntimeSettingsChangeStatus.Pending` unterscheidet eine angenommene, aber noch nicht ausgeführte Änderung von `Applied`. Hot-Reload übergibt nur einen `WindowSettingsChange`-Wert an die Queue; `WindowConfigurationService.State` und `WindowTransition` werden erst beim Platform-Consumer geändert.

Beim Close stoppt Root zuerst die Annahme neuer Commands, signalisiert danach Engine Cancellation und drainiert akzeptierte Requests im Platform-Context, bevor Module das Window/Input/Cursor disposen. Der native `SilkNetWindowDevice.Dispose` prüft nochmals den Erzeugerthread. Ein expliziter `TKingEngine.Shutdown` von einem fremden OS-Thread wird vor der Engine-State-Änderung mit einer Affinity-Verletzung abgewiesen; Shutdown-/Window-Dispose sind in dieser Phase Platform-owner-affin.

### Platform Events und Input Boundary

`SilkNetWindowDevice.OnWindowLoad` aktualisiert Client-Größe, erstellt den Silk Input Context und leitet `Loaded` weiter. `OnWindowResize` schreibt die lokale Größe und löst synchron `Resized` aus; `EngineLoop.OnResize` publiziert daraufhin synchron `WindowChangedEvent`. `FocusChanged` aktualisiert ausschließlich `isFocused`; ein Move-Event wird vom TKE-Adapter nicht abonniert. Closing setzt `isOpen = false` und leitet Close synchron weiter.

Keyboard-, Mouse- und Gamepad-Geräte registrieren Silk.NET-Callbacks am Window-InputContext. `GameOwnedInputSink` umgibt jeden normalisierten Keyboard-/Mouse-/Gamepad-Event mit einem `ThreadRole.Game`-Scope, während der native Callback selbst im äußeren Platform-Scope stattfindet. Die Input-State-Mutation ist dadurch im bestehenden seriellen Modell explizit Game-owned. Gamepad-Polling wird in einem Platform-Scope ausgeführt; die resultierenden Sink-Aufrufe wechseln synchron zurück in Game. Es wurde kein Input-OS-Thread und keine parallele Input-Pipeline eingeführt.

Der aktuelle Silk Cursor-Backend meldet `SupportsNativeConfinement = false`; dadurch führt `CursorState.ApplyConfinement` derzeit keine native Positionsänderung durch. Für unterstützte Cursor-Backends werden Mode-/Position-Änderungen bereits als Platform-Commands repräsentiert. `CursorState` besitzt den gewünschten Cursor-Modus; der native Cursor bleibt Platform-owned.

### Fullscreen, Config und Graphics-Folgen

Der F11-Pfad in `CyAGame.Update` berechnet aus `game.Window.Mode` den nächsten Modus und ruft `game.Settings.UpdateWindow` auf. Im aktuellen Game-Scope wird die Anforderung als Command gepostet; `WindowPlatformCommandQueue` führt `WindowTransition.Execute` danach auf Platform aus. Der native Transition-Treiber ändert Border/Resizable/Fullscreen/Bounds; Resize-Callbacks können daraufhin synchron eintreffen.

Startup Window Mode wird aus Config während `WindowModule.Config/Prepare` gelesen und beim Loaded-Callback durch `WindowConfigurationService.Activate` im Platform-Context angewendet. Ein Hot-Reload-Callback kommt weiterhin aus dem `FileSystemWatcher`-/Stabilizer-Fortsetzungskontext (`UNKNOWN`), liest dort die neue Konfiguration in neutrale Value-Daten und postet einen Request; er ruft die native Window API nicht direkt auf. Der Konfigurations-Handler meldet synchron „angenommen“, wenn die Queue den Request aufnehmen konnte; ein späterer Ausführungsfehler wird am Platform-Consumer geloggt und kann den bereits veröffentlichten `ConfigManager`-Wert nicht mehr synchron zurückrollen.

Resize publiziert nach wie vor `WindowChangedEvent`; `GraphicsModule` reagiert synchron und ruft `GraphicsManager.Resize`/Presenter/Swapchain auf demselben Platform-Owner-OS-Thread auf. Graphics, GraphicsDevice, Renderer, RenderQueue, Command Submission, Present und GPU-Ressourcen wurden nicht migriert. Graphics-Aktivierung läuft aktuell ebenfalls innerhalb der Loaded-/Platform-Callback-Kette. Diese Kopplung ist ein dokumentierter Übergangszustand bis zur Render-Phase; Phase 3 führt keine Graphics-Thread-Affinity-Regel ein.

### Ownership nach Phase 3

| State/Operation | Owner | Aktuelle Leser/Schreiber | Ausführung/Boundary |
|---|---|---|---|
| Native Silk Window/Handle | `SilkNetWindowDevice` / Platform | Window Module, EngineLoop, Graphics during setup | nur Erzeuger-OS-Thread; geprüfte Zugriffe |
| Native size/position/focus/close | Platform Window Device | Window facade/loop same serialized owner | native Callback oder synchrone Owner-Abfrage |
| Window mode transition/baseline | `WindowInstance` / `WindowTransition`, ausgeführt als Platform | Window config, Game API via Settings | typisierter Command -> Platform pump |
| Window desired config | `WindowConfigurationService` | Startup/Platform config owner; Game requests by value | Platform applies runtime/external config request |
| Cursor desired mode | `CursorState` | Game/cursor systems | Game request -> Platform queue -> Silk mouse |
| Native cursor device | Cursor backend / Platform | `CursorState` request and Platform consumer | Platform only |
| Raw native input callbacks | Silk input backend / Platform | keyboard, mouse, gamepad | synchronous outer Platform callback |
| Normalized `InputState` | `InputManager` / Game role | native sink bridge writes; Game reads | synchronous callback enters Game scope; no parallel queue yet |
| Graphics resize response | `GraphicsManager` (future Render owner) | WindowChangedEvent subscriber | currently synchronous on Platform callback thread |

### Layer-Grenzen, Tests und offene Risiken

Die Window request queue und ihr fachlicher Command-Typ liegen in `TKingEngine.Modules.Window`; sie transportiert External-Config, Runtime-Settings, Cursor-Mode/Position und Close-Requests. Root komponiert sie in den bestehenden Adapter/Loop. `TKE.Infrastructure` bleibt die Silk.NET-/Win32-Implementierung. `TKE.API` erhält lediglich den konkreten Status `RuntimeSettingsChangeStatus.Pending`; `TKE.Graphics` erhält keine Infrastructure- oder Window-Referenz.

Tests prüfen Platform-Bindung schon während `Created`, Ablehnung eines fremden OS-Threads, Window-config/runtime-settings Requests bis zum Owner-Pump, bounded queue/full/shutdown-drain und Input Callback -> Game-Scope. Die native Silk.NET-Oberfläche wird nicht im Unit-Test erzeugt.

Offen bleibt, dass der EventBus WindowChanged-Resize noch synchron Graphics-State ändert; ConfigManager selbst wird weiterhin vom Hot-Reload-Fortsetzungskontext aktualisiert; Window-State-Facade Reads setzen für jetzt denselben OS-Thread von Game und Platform voraus; der Platform-Command Consumer protokolliert spätere Ausführungsfehler, kann sie einem bereits zurückgekehrten Producer nicht synchron melden. Beim Wechsel zu einem eigenen Game-/Render-Thread müssen Game-seitige Window-Facade Reads durch Snapshots ersetzt und Shutdown/Close-Requests mit einem Quiescence-Vertrag verbunden werden. Ein eigener Platform Thread bleibt unbegründet, solange Silk.NET `IWindow.Run` und alle nativen Operationen auf demselben gebundenen Host-Thread verbleiben.

Phase 4 kann die vorhandene Platform-Owner-/Command-Grenze beibehalten. Sie muss allerdings ausdrücklich bestimmen, ob Present und Swapchain-Operationen weiter mit `IWindow.Run` auf dem Platform-Thread verbleiben oder ob die konkrete Silk.NET-/Vulkan-Backend-Kombination einen separaten Render-Thread mit neutralen Surface-Daten unterstützt. Phase 3 entscheidet diese Render-Affinität nicht vorweg.
