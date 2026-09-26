# TKE Threading - Phase 4: Render Thread

**Status:** Implementiert

**Stand:** 2026-09-26

## 1. Render Thread Purpose

TKE besitzt jetzt einen physischen Render Thread. Der bisherige logische `ThreadRole.Render`-Scope im Window Render Callback wurde durch `RenderThreadRuntime` ersetzt.

Der Platform-Callback erzeugt keine Graphics-Aufrufe mehr. Er uebergibt stattdessen immutable Render-Nachrichten an den Render Endpoint.

```text
Platform Window callback
  -> Render endpoint
     -> physical Render thread
        -> Renderer
        -> Graphics backend
        -> Surface
        -> Swapchain
        -> Acquire / Record / Submit / Present
```

## 2. Thread Ownership

### Platform

- Silk.NET Window
- native Window callbacks
- native handle lifetime
- Window mode und Fullscreen
- native Resize-Erkennung
- Platform command queue

### Game

- Game State
- Input
- Simulation
- Frame Preparation
- immutable Frame Snapshot und Game-to-Render submissions

### Render

- Renderer State
- Graphics Backend
- Graphics Device
- Vulkan Context und Surface
- Swapchain und abhängige Ressourcen
- GPU Resource Lifetime
- Command Recording
- Acquire
- Queue Submit
- Present
- Render Shutdown

## 3. Game to Render Boundary

Der Game Thread schreibt weiterhin immutable `RenderSubmission`-Werte in die bestehende bounded `GameRenderSubmissionQueue`.

```text
Game Thread
  -> snapshot mesh/material/texture data
  -> immutable RenderSubmission
  -> bounded GameRenderSubmissionQueue
  -> RenderThreadRuntime
  -> RendererManager.Render
```

Der Game Thread ruft weder `RendererManager.Render` noch `GraphicsManager`-Mutations direkt auf.

`FrameContextSnapshot` wird vom Platform-Callback als immutable Payload an den Render Endpoint weitergegeben. Der Render Thread erzeugt daraus erst sein eigenes Render-`FrameContext`.

## 4. Platform to Render Boundary

Resize wird nicht mehr über den Graphics-Handler des synchronen EventBus ausgeführt.

```text
Silk.NET Resize callback
  -> Window state / WindowSnapshot
  -> RenderPresentationChange
  -> bounded Platform-to-Render endpoint
  -> RenderThreadRuntime
  -> GraphicsManager.Resize
  -> Vulkan swapchain invalidation
```

Der EventBus darf weiterhin Platform-lokale Window-Events publizieren, ist aber kein Render Dispatcher.

## 5. Render Endpoint

`RenderThreadRuntime` verwendet die Phase-2-`BoundedMessageQueue` mit:

- Producer: `ThreadRole.Platform`
- Consumer: `ThreadRole.Render`
- bounded capacity: `256`
- non-blocking `TryWrite`
- explizitem Completion-Zustand
- Engine-Cancellation zur Wakeup-/Shutdown-Behandlung

Endpoint-Zustände:

```text
Created -> Starting -> Running -> Stopping -> Stopped -> Disposed
```

Nach `stopping` werden keine neuen Nachrichten akzeptiert. Bereits akzeptierte Nachrichten werden nur verarbeitet, solange der Render Thread nicht beendet wird.

## 6. Render Lifecycle

Die bestehende Lifecycle-Registrierung wurde um eine Render-Initialisierungsgruppe erweitert.

### Platform initialization

`EngineLifecycle.InitializeAll()` initialisiert weiterhin Platform-owned Systeme, insbesondere Input.

### Render initialization

`EngineLifecycle.InitializeRenderAll()` läuft innerhalb des physischen Render Threads und initialisiert:

- `GraphicsManager`
- `MeshManager`
- `TextureManager`

Damit werden auch bestehende GPU-Ressourcen auf dem Render Thread erzeugt.

### Startup

```text
Build
-> Config
-> Wire
-> Validate
-> Window Loaded / Activate
-> Graphics backend object + PresentationDescription auf Platform
-> Runtime registration
-> RenderThreadRuntime.Start
-> GameThreadRuntime.Start
-> Platform OnLoad
-> Platform initialization
-> Render initialization
-> Game initialization
-> Runtime
```

Der native Handle wird vor dem Render-Start als `PresentationDescription` in den Backend-Pfad eingebunden. Der Render Thread verwendet keine mutable Window-Instanz.

## 7. Graphics Ownership

`GraphicsManager` ist an den Phase-2-Threading-Kontext gebunden und erzwingt `ThreadRole.Render` für:

- `Initialize`
- `TryGetDevice`
- `TryGetPresenter`
- `CreateCommandEncoder`
- `Submit`
- `Resize`
- `ReleaseResourceBindings`
- `Dispose`

Die Backend-, Device- und Presenter-Objekte werden nach der Initialisierung nur noch durch den Render-Pfad verwendet.

## 8. Surface Ownership

Die Surface wird weiterhin aus der immutable `PresentationDescription` erzeugt. Diese enthält nur native Handle-Werte und die Initial-Extent; die mutable Silk.NET Window-Instanz wird nicht an den Render Thread übergeben.

Der tatsächliche TKE-Aufrufpfad enthält keine Silk.NET-Window-Operation in `VulkanSurface`. Die Surface-Erzeugung erfolgt aus dem kopierten `GraphicsNativeWindowHandle` auf dem Render-Thread während `GraphicsManager.Initialize`.

Die externe Plattformgarantie, ob ein bestimmtes Window-System eine zusätzliche OS-Thread-Bindung für `vkCreate*SurfaceKHR` verlangt, ist nicht durch TKE-Code beweisbar. Sie bleibt eine backend-/plattformbezogene Validierung für den jeweiligen Host. TKE führt hierfür keine Engine-weite Thread-Sonderregel ein.

## 9. Swapchain Ownership

Die folgenden Objekte werden auf dem Render Thread erstellt, verändert und zerstört:

- `VkSwapchainKHR`
- Swapchain Images
- Image Views
- Render Pass
- Framebuffers
- Swapchain Extent
- Dirty / Minimized State
- Swapchain Recreation

`GraphicsManager.Resize` ist nicht mehr direkt aus `EngineLoop.OnResize` oder dem EventBus erreichbar. Der einzige Runtime-Aufruf erfolgt über die Render-Nachricht.

## 10. Present Ownership

Der komplette Vulkan-Pfad läuft auf dem Render Thread:

```text
VulkanRenderer.Execute
  -> EnsureSwapchain
  -> AcquireNextImage
  -> Command Recording
  -> QueueSubmit
  -> QueuePresent
```

Es gibt keine Aufteilung zwischen Game, Platform und Render für Acquire, Record, Submit oder Present.

## 11. Resize Protocol

`RenderPresentationChange` ist ein immutable Werttyp mit:

- `Extent`
- `IsMinimized`
- `Generation`

Die Generation wird im Platform-Callback monoton erhöht. Der Render Thread verwirft Nachrichten mit einer Generation, die nicht größer als die zuletzt angewendete Generation ist.

```text
Generation 10 -> apply
Generation 11 -> apply
Generation 10 -> discard
```

Zero Extent wird an den Render Thread übertragen. `VulkanSwapchainManager.OnSwapchainInvalidated` setzt in diesem Fall den bestehenden Minimized-State und verhindert eine ungültige Swapchain-Erzeugung.

## 12. Fullscreen Protocol

Fullscreen bleibt Platform-owned:

```text
Game Runtime Settings
  -> Game boundary
  -> WindowPlatformCommandQueue
  -> Platform WindowTransition
  -> SilkNetWindowDevice
  -> native Resize callback
  -> RenderPresentationChange
  -> Render-owned swapchain invalidation
```

Die native Window-Transition wird nicht auf den Render Thread verschoben. Die resultierende Presentation-Änderung wird über dieselbe Render-Boundary verarbeitet wie ein normaler Resize.

## 13. Frame Data

Es existiert kein Shared Mutable `FrameContext` zwischen Game und Render.

```text
Game Thread
  -> mutable FrameContext während PrepareFrame
  -> immutable FrameContextSnapshot
  -> Platform-to-Render frame message
  -> Render-local FrameContext
```

Die Frame-Daten besitzen Wert-/Snapshot-Semantik und können nach dem Queue-Transfer nicht vom Game Thread verändert werden.

## 14. GPU Resource Lifetime

`MeshManager.Initialize`, `TextureManager.Initialize` und `GraphicsManager.Initialize` laufen auf dem Render Thread.

GPU-Ressourcen werden damit innerhalb der Render-Ownership-Grenze erzeugt. CPU-seitige Mesh-/Texture-Daten bleiben Game-owned und werden als Render-Daten referenziert oder kopiert.

Der Render-Shutdown entsorgt in abhängiger Reihenfolge:

```text
Renderer
-> Texture resources
-> Mesh resources
-> Graphics backend / device / swapchain / surface
```

Die nachfolgende Module-Dispose-Phase ist idempotent und wiederholt keine bereits abgeschlossene GPU-Zerstörung.

## 15. RenderQueue

Es bestehen zwei klar getrennte Queues:

### Game-to-Render submissions

- Producer: Game
- Consumer: Render
- Payload: immutable `RenderSubmission`
- Capacity: `8192`
- Ownership: transfer on successful write

### Platform-to-Render messages

- Producer: Platform
- Consumer: Render
- Payload: immutable frame/presentation messages
- Capacity: `256`
- Ownership: transfer on successful write

Keine Queue ist ein globaler Shared Mutable State Container.

## 16. Synchronization

Verwendet werden:

- `ThreadRole.Render` Affinity
- bounded queues
- immutable snapshots
- monotonic presentation generations
- engine cancellation
- startup completion signal
- render completion durch `StopAndJoin`
- bestehende Vulkan-Fences und `DeviceWaitIdle` innerhalb des Render-Owners

Globale Graphics-, Renderer- oder Engine-Locks wurden nicht eingeführt.

## 17. Shutdown

```text
Platform close
-> stop accepting Window commands
-> engine cancellation
-> stop and join Game thread
-> stop and join Render thread
   -> Render resource disposal on Render role
-> module disposal becomes idempotent cleanup
-> Window/platform disposal
```

Der Render-Thread-Join erfolgt vor der Window-Disposition. Damit kann der Render Thread nach Window-/Surface-/Swapchain-Disposition keine Arbeit mehr ausführen.

## 18. Thread Affinity

Render-affine Operationen verwenden die bestehende `IEngineThreadingContext`-Foundation.

Falsche Aufrufe führen zu `ThreadAffinityException`, sobald der jeweilige Manager an den Threading Context gebunden ist.

Der physische Thread wird durch `RenderThreadRuntime` mit `ThreadRole.Render` registriert und besitzt die Rolle exklusiv.

## 19. Tests

Erweitert wurden die Tests um `RenderThreadRuntimeTests`:

- physische Render-Thread-Identität
- Render-Lifecycle-Initialisierung auf `ThreadRole.Render`
- Render-Callback auf dem Render Thread
- Presentation Boundary auf dem Render Thread
- Render-Resource-Disposition auf dem Render Thread
- Render Completion vor Runtime-Disposition

Bestehende Tests decken zusätzlich Game-to-Render-Submission, Thread Affinity und Queue-Verhalten ab.

## 20. Known Limitations

- Es existiert weiterhin kein aktiver OpenGL-Backendpfad.
- Die konkrete externe OS-Garantie für `vkCreate*SurfaceKHR` wurde nicht durch einen GPU-/Window-Prototyp validiert.
- Resize-Generationen werden monoton im Platform-Callback erzeugt; eine persistente Acknowledgement-Nachricht vom Render zum Platform ist noch nicht erforderlich.
- Die bestehende Vulkan-Implementierung verwendet weiterhin `DeviceWaitIdle` an mehreren Stellen.
- Worker-Pool und asynchrone CPU-Asset-Pipeline sind nicht Bestandteil dieser Phase.
- Die Game-to-Render-Submission-Queue bleibt eine separate bestehende Übergabe und wird nicht durch die Platform-to-Render-Queue ersetzt.

## 21. Phase 5 Readiness

Die Render-Ownership-Grenze ist etabliert. Eine spätere Worker-/Asset-Phase kann CPU-Daten vorbereiten und über explizite Upload-/Resultat-Commands an Game oder Render übergeben, ohne die GPU-Ownership zu verändern.
