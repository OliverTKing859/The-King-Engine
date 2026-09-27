# TKingEngine Render Pipeline Forensic Analysis

**Status:** Diagnose abgeschlossen, kein Performance- oder Architektur-Fix implementiert.

Die vier geänderten Produktionsdateien enthalten ausschließlich temporäre Diagnosemarker für
Frame-, Queue- und Vulkan-Zeitmessungen. Es wurden keine Kapazitäten, Threads, Queue-Modi,
Synchronisationsregeln oder Ownership-Regeln verändert.

## 1. Ergebnis In Kurzform

### Primärer, codebasierter Bottleneck

```text
RenderThread
    -> VulkanRenderer.Execute
    -> vkDeviceWaitIdle
    -> DescriptorPool.Reset
    -> FenceWait
    -> Acquire
    -> Record
    -> QueueSubmit
    -> Present
```

`vkDeviceWaitIdle` wird in `VulkanRenderer.Execute` für jeden Graphics-Submit aufgerufen
(`TKingEngine.Graphics/API/SilkNet/Vulkan/VkRender/VkRenderer/VulkanRenderer.cs:242-250`).
Damit wird die gesamte logische Device-Ausführung vor jedem neuen Frame geleert. Das ist ein
globaler CPU/GPU-Synchronisationspunkt und verhindert, dass die vorhandenen drei Vulkan-
Frame-Slots ihre Arbeit tatsächlich überlappen.

Die Kausalität ist aus dem Code bewiesen:

```text
DeviceWaitIdle vor jedem Frame
    -> RenderThread kann erst nach vollständigem Device-Drain fortfahren
    -> Render-Execute-Durchsatz ist mindestens durch diese Wartezeit begrenzt
    -> RenderFrameQueue kann bei schnellerer Game-Produktion voll werden
    -> pendingFrame und Frame-Supersession werden aktiv
```

Die genaue Dauer in Millisekunden und damit der quantitative Anteil an der Bildrate ist ohne
einen Lauf mit aktivierten Diagnosemarkern nicht bewiesen. Die Marker schreiben diese Werte als
`DIAGNOSTIC FRAME TIMING` mit `FrameId`, Stage, Dauer, Thread und Thread-ID.

### Sekundäre Befunde

1. `FenceWait` ist im normalen Pfad nach `DeviceWaitIdle` wahrscheinlich bereits signalisiert.
   Seine tatsächliche Dauer muss trotzdem mit den neuen Markern geprüft werden. Der Code ruft
   ihn erst nach `DeviceWaitIdle` auf (`VulkanRenderer.cs:252-266`).
2. `RenderFrameQueue` hat Kapazität 3. Zusätzlich hält `RendererManager.pendingFrame` genau
   einen vollständigen Frame im Game-Thread. Effektiv können damit drei queued Frames plus ein
   retained Frame existieren.
3. Das Coalescing verwirft den bisher retained Frame, aber sobald wieder Platz entsteht, wird
   zuerst der retained ältere Frame übertragen und erst danach der gerade neu erzeugte Frame.
   Das ist nicht strikt "immer der neueste vollständige Frame".
4. `RenderThreadRuntime.messages` hat Kapazität 256 und transportiert nur Render-Trigger,
   nicht die vollständigen `RenderFrame`-Objekte. Die eigentlichen vollständigen Frames liegen
   in `RenderFrameQueue`.
5. `GameThreadRuntime.renderFrames` ist unbounded und wird im untersuchten Produktionspfad
   nicht gelesen. Jeder Game-Frame wird zusätzlich dort abgelegt. Das ist keine Backpressure-
   Grenze, sondern eine potenzielle Retention-/Speicherwachstumsquelle.
6. `RendererManager.RetireFrame` ist implementiert, wird aber im normalen Renderpfad nicht
   aufgerufen. `inFlightFrames` wächst deshalb pro erfolgreichem Submit und wird erst bei
   `Dispose` geleert. Die Vulkan-Fence kann fertig sein, ohne dass der Engine-Frame retired
   wird.
7. `EngineLoop.OnUpdate` postet zunächst die Game-Frame-Nachricht und pollt erst danach
   Platform-Input. Wenn die Game-Nachrichtenqueue voll ist, wird vor dem Input-Poll mit
   `return` verlassen. Das kann Input-Verlust/Latenz verursachen, ist aber nur dann der
   primäre Pfad, wenn diese 16.384er Queue tatsächlich voll wird.

## 2. Vollständige Aktuelle Pipeline

```text
Platform.OnUpdate
    -> GameThreadRuntime.PostFrame
    -> GameThreadRuntime.messages (bounded, capacity 16,384)
    -> Game Thread Dispatch(Frame)
    -> Tick / FixedTick / PostTick
    -> CameraManager.PrepareFrame
    -> RendererManager.PrepareFrame
    -> immutable RenderFrame(FrameId, camera matrices, submissions)
    -> RenderFrameQueue (bounded, capacity 3)
    -> optional RendererManager.pendingFrame (one retained frame)

Platform.OnRender
    -> RenderThreadRuntime.PostFrame
    -> RenderThreadRuntime.messages (bounded, capacity 256)
    -> Render Thread Dispatch(Frame trigger)
    -> EngineLifecycle.Render
    -> RendererManager.Render
    -> RenderFrameQueue.TryRead
    -> Graphics command recording
    -> GraphicsManager.Submit
    -> VulkanPresenter.Present
    -> VulkanRenderer.Execute
    -> DeviceWaitIdle
    -> FenceWait(slot)
    -> AcquireNextImage
    -> Command recording
    -> QueueSubmit(slot, fence[slot])
    -> QueuePresent
    -> fence signal by GPU

Normal frame retirement:
    -> not performed by the normal path
```

## 3. Queue State And Backpressure

| Boundary | Capacity | Producer | Consumer | Full behaviour |
|---|---:|---|---|---|
| `GameThreadRuntime.messages` | 16,384 | Platform | Game | `TryWrite` returns `Backpressure`; Platform retains delta and returns before input polling |
| `GameThreadRuntime.renderFrames` | unbounded | Game | no production consumer found | No full event; snapshots accumulate until shutdown |
| `RenderFrameQueue` | 3 | Game / `RendererManager.PrepareFrame` | Render / `RendererManager.Render` | `TryWrite` returns `Full`; one `pendingFrame` is retained by Game ownership |
| `RenderThreadRuntime.messages` | 256 | Platform | Render | `TryWrite` returns `Full`; Render trigger is rejected/retained only by the platform-side presentation/frame logic |

The first render-specific backpressure boundary is `RenderFrameQueue`, not
`RenderThreadRuntime.messages`. The log from `RendererManager` proves that the complete-frame
queue was already full. The `RenderThreadRuntime` warning proves a separate trigger queue can
also fill, but does not identify it as the first cause.

## 4. Coalescing Semantics

For Game frames `A`, `B`, `C`, `D` while the bounded queue is full:

```text
A/B/C already queued
D -> pendingFrame = D
E -> D marked Superseded, pendingFrame = E
queue slot opens
F -> E is written first
    F is then attempted second
```

Therefore:

- `D` is discarded when `E` is produced.
- `E` is retained and eventually rendered before `F`.
- The latest frame is retained among frames that remain in `pendingFrame`.
- The latest frame is not necessarily rendered immediately after a slot opens.
- Frame IDs remain the original Game frame IDs; they are not renumbered or merged.
- A camera state can be visibly old by the time it is rendered.

This can produce a perceptual `MOVE -> STOP -> MOVE` pattern when camera state changes are
published on every Game frame but render consumption proceeds in bursts and occasionally uses
the retained older snapshot. The code does not show a camera update defect.

## 5. Vulkan Synchronisation

The current per-frame order is:

```text
DeviceWaitIdle [all queues / all device work]
DescriptorManager.Reset
EnsureSwapchain
WaitForFrameFence(currentFrame)
AcquireNextImage
ResetFrameFence(currentFrame)
Reset command buffer
Record
QueueSubmit(..., fence[currentFrame])
QueuePresent
currentFrame = (currentFrame + 1) % 3
```

The fence array contains three entries (`MaxFramesInFlight = 3`). However, the unconditional
device-wide idle wait occurs before the slot-specific fence wait. Consequently, the configured
three-slot model does not provide normal CPU/GPU pipelining at this boundary.

The current code does not expose a GPU timestamp or a callback at fence signal time. A CPU
measurement can show when `WaitForFrameFence` returns, but cannot independently separate GPU
execution time from driver scheduling without Vulkan timestamp queries or external GPU tooling.

## 6. Thread State

| Thread | Current responsibility | Relevant blocking/work |
|---|---|---|
| Platform | Window callbacks, frame/message production, input polling | Can observe full Render trigger queue; can skip input polling when Game message write fails |
| Game | Simulation, camera update, frame snapshot and complete RenderFrame production | Does not synchronously wait on `RenderFrameQueue`; retains one pending frame |
| Render | Lifecycle render dispatch, command recording, all Graphics/Vulkan calls | Synchronously executes the entire Vulkan path, including `DeviceWaitIdle`, fence wait, submit and present |
| Workers | No observed call path into this render submission chain | No evidence from this code that workers are the render bottleneck |

The repository contains no per-thread CPU-time or wait-time sampler. Therefore the reported
roughly 30% process CPU value cannot be classified as active CPU work versus blocked CPU from
source inspection alone. The code strongly predicts Render-thread blocking rather than a
GPU-saturated workload, but this prediction still needs profiler/marker data.

## 7. Input To Visible Render

The code path is:

```text
Platform input callback
    -> GameThreadRuntime.PostInputEvent
    -> Game messages FIFO
    -> applyInputEvent on Game
    -> CameraManager.PrepareFrame
    -> FrameContextSnapshot.View/Projection
    -> RenderFrameQueue
    -> RendererManager.Render
    -> Vulkan push constants
    -> QueueSubmit / Present
```

There is currently no shared input sequence number, input timestamp, camera-update timestamp,
or presentation/fence-to-visible timestamp. Exact input-to-photon latency therefore cannot be
claimed from the repository. The frame queue and coalescing semantics are sufficient to explain
additional state age, but not to assign a numeric value.

## 8. Measurement Instrumentation

The temporary diagnostic changes add:

- `RenderFrame` creation, queue, acquire, recording and submit timestamps.
- `RenderFrameQueue` depth tracking.
- Vulkan durations for `DeviceWaitIdle`, fence wait, `QueueSubmit`, `Present` and total Execute.
- Frame ID, slot, queue depth, stage, duration, thread name and managed thread ID in Trace logs.

They do not change scheduling or synchronization behaviour. The required measurement run must
collect a contiguous sample containing at least 100 frames while the camera is moved, with Trace
logging enabled. The key comparison is:

```text
DeviceWaitIdle duration
vs.
FenceWait duration
vs.
RenderFrame queue residence
vs.
Renderer Execute total
```

## 9. Proven Root Cause / Not Yet Quantified

### PROVEN ROOT CAUSE

The normal Render Thread path performs a global `DeviceWaitIdle` before every frame. This is the
first unconditional blocking operation in the Vulkan execute path and serializes all device work
against the Render Thread.

### WHY IT HAPPENS

Descriptor resources are reset per Execute, and the implementation uses `DeviceWaitIdle` as the
safety boundary before that reset. This safety boundary is stronger than the slot fence boundary
and drains the whole device every frame.

### AFFECTED PIPELINE

```text
Render Thread -> DeviceWaitIdle -> reduced Render throughput
    -> RenderFrameQueue full
    -> pendingFrame retention/coalescing
    -> older camera snapshots can be rendered
    -> input/camera motion can appear intermittent
```

### SECONDARY BOTTLENECKS / RISKS

- Complete-frame queue capacity 3 plus one retained frame.
- Render trigger queue capacity 256 can fill independently.
- Unbounded unused `renderFrames` channel.
- Missing normal frame retirement and growing `inFlightFrames`.
- Input polling is after Game-frame enqueue and can be skipped if that queue fills.

### NOT PROVEN BY THIS ANALYSIS

- The exact percentage of Render time spent in `DeviceWaitIdle`.
- Whether `QueuePresent` adds an equal or larger wait on the target driver/VSync mode.
- Whether GPU execution, present mode, driver scheduling, or descriptor reset contributes a larger
  measured duration than `DeviceWaitIdle`.
- Exact input-to-photon latency.

No fix should be selected until the diagnostic trace or an external CPU/GPU profile supplies
these measurements.

## 10. Runtime Measurement

### Measurement Run

The application was started through the real `CyA` Vulkan executable with the existing one-cube
scene and unchanged queue/synchronization configuration. The run was time-limited by the
automation environment after enough frames had been collected. The second run produced 1,846
complete Vulkan `Execute` samples and more than 100 frame-pipeline observations.

The run was not a controlled mouse-input experiment. The environment did not provide a safe
interactive mouse-control channel, so no claim about reproducing the visual MOVE/STOP/MOVE input
pattern is made. Input/camera correlation remains **NOT PROVEN**.

The diagnostic build emitted per-stage console records so that the automated run could capture
the values. This introduces observer overhead, especially into `Execute Total`, Game production,
and queue residence. The direct native-call durations (`DeviceWaitIdle`, FenceWait, Acquire,
QueueSubmit, Present) remain useful for identifying the dominant stage, but the total and queue
latency values should be treated as instrumented-run values, not clean production baselines.

### Vulkan Timing Statistics

All values are milliseconds. Statistics include the complete second runtime sample, including
startup/warm-up frames.

| Stage | Samples | Min | Average | Median | P95 | P99 | Max | Total |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| DeviceWaitIdle | 1,846 | 0.016 | 3.340 | 3.642 | 3.785 | 3.928 | 10.975 | 6,165.991 |
| DescriptorReset | 1,846 | 0.004 | 0.009 | 0.009 | 0.014 | 0.017 | 0.244 | 16.856 |
| FenceWait | 1,846 | 0.002 | 0.005 | 0.004 | 0.007 | 0.010 | 0.372 | 9.443 |
| Acquire | 1,846 | 0.027 | 0.057 | 0.051 | 0.096 | 0.129 | 0.186 | 104.662 |
| Recording | 1,846 | 0.052 | 0.085 | 0.072 | 0.132 | 0.166 | 7.452 | 156.487 |
| QueueSubmit | 1,846 | 0.026 | 0.052 | 0.043 | 0.089 | 0.114 | 6.241 | 96.694 |
| Present | 1,846 | 0.050 | 0.090 | 0.082 | 0.142 | 0.189 | 1.606 | 166.278 |
| Execute Total | 1,846 | 0.270 | 4.091 | 4.086 | 7.636 | 9.967 | 17.144 | 7,551.428 |

`DeviceWaitIdle` accounts for approximately **81.65%** of the measured total Execute time.
The other individually measured stages are substantially smaller:

- FenceWait total: approximately 0.125% of Execute Total.
- Acquire total: approximately 1.386%.
- Recording total: approximately 2.072%.
- QueueSubmit total: approximately 1.280%.
- Present total: approximately 2.202%.
- DescriptorReset total: approximately 0.223%.

The sum of individually measured stages does not equal Execute Total because Execute also
contains swapchain resolution, renderer-side overhead, logging, and other uninstrumented work.

## 11. Post-Pipeline-Fix Runtime Result

The normal render path was changed to use the existing current-slot fence instead of a global
device wait. Descriptor resources were made slot-owned so that a descriptor pool is reset only
after the corresponding slot fence has completed. Runtime frame completion now retires the
previous `RenderFrame` associated with that slot.

### Before / After

| Metric | Before | After |
|---|---:|---:|
| `DeviceWaitIdle` in normal Execute | 3.340 ms average | Not present |
| `FenceWait` | 0.005 ms average | 0.031 ms average |
| `Acquire` | 0.057 ms average | 3.410 ms average |
| `Execute Total` | 4.091 ms average | 4.086 ms average |
| Queue residence | 12.448 ms average | 12.457 ms average |
| Dequeue depth | 2.002 average, max 3 | 2.004 average, max 3 |
| Render queue full observations | 1,847 | 2,734 |
| Runtime errors | 0 | 0 |

The post-fix run contained 2,737 complete Vulkan Execute samples. `DeviceWaitIdle` was not
observed in the normal timing stream. Fence timing is now the actual slot reuse wait. The
previous global wait did not disappear from the total CPU wait budget on this presentation
configuration; most of its measured duration reappeared as `AcquireNextImage` waiting for an
available swapchain image. This is consistent with a present/swapchain pacing boundary and is
not the same as a global device drain.

The queue remains saturated in this run because the Game/Platform side produces work far faster
than the approximately 3.4 ms swapchain acquisition cadence. The synchronization fix therefore
correctly removes the global device synchronization and enables slot reuse, but it does not by
itself remove presentation pacing or introduce an artificial Game-thread limit.

Frame retirement is now invoked when the slot fence for the previous submission completes. The
diagnostic stream includes `Stage=Retired`; shutdown still retains the global idle waits required
before destruction. A direct automated `CloseMainWindow()` run did not produce the engine's
`Platform Close callback` log before the process was forcibly terminated, so graceful window-
shutdown completion is **NOT VERIFIED** by this environment. The bounded acquire timeout is
present specifically to prevent a Render-thread acquire wait from making cancellation
uninterruptible.

The post-fix run was automated and did not inject controlled mouse motion. Camera/input
continuity remains **NOT PROVEN**. GPU utilization and active-vs-blocked per-thread CPU time
remain **NOT MEASURABLE** from the current instrumentation.

## 12. Acquire, Presentation And Camera-Latency Forensics

### Observed Swapchain Configuration

The runtime diagnostic output reported:

```text
Extent:          1280×720
Format:          B8G8R8A8Unorm
Present mode:    VK_PRESENT_MODE_FIFO_KHR
VSync:           true
minImageCount:   2
maxImageCount:   16
requested count: 3
actual count:    3
```

The selection path is:

```text
VSync=true
    -> choose MAILBOX if supported
    -> otherwise choose FIFO
```

The actual runtime selected `PresentModeFifoKhr`, so Mailbox was not selected by the runtime
configuration. The swapchain has three images, matching the three TKE frame slots in this run.

### Acquire And Present Measurements

The additional runtime sample contained 1,790 successful Acquire/Present pairs:

| Stage | Average | Median | P95 | P99 | Max | Total |
|---|---:|---:|---:|---:|---:|---:|
| FenceWait | 0.030 ms | 0.028 ms | 0.039 ms | 0.082 ms | 0.464 ms | 53.026 ms |
| DescriptorReset | 0.010 ms | 0.010 ms | 0.012 ms | 0.018 ms | 0.267 ms | 18.414 ms |
| Acquire | 3.169 ms | 3.493 ms | 3.695 ms | 3.886 ms | 8.315 ms | 5,671.678 ms |
| Recording | 0.096 ms | 0.084 ms | 0.139 ms | 0.186 ms | 8.008 ms | 171.531 ms |
| QueueSubmit | 0.051 ms | 0.049 ms | 0.079 ms | 0.104 ms | 0.191 ms | 90.919 ms |
| Present CPU call | 0.109 ms | 0.100 ms | not separately listed | not separately listed | 1.721 ms | 194.972 ms |
| Execute Total | 4.077 ms | 4.065 ms | 7.878 ms | 10.616 ms | 18.654 ms | 7,298.383 ms |

All observed Acquire and Present results were `Success`. The Acquire marker recorded:

```text
Frame 0 -> Slot 0 -> Image 0 -> Success
Frame 1 -> Slot 1 -> Image 1 -> Success
Frame 2 -> Slot 2 -> Image 2 -> Success
Frame 3 -> Slot 0 -> Image 0 -> Success
Frame 4 -> Slot 1 -> Image 1 -> Success
```

This is the observed runtime sequence, not a hard architectural guarantee that frame-slot
index and swapchain-image index are the same concept. The slot owns its command buffer,
semaphores, fence and descriptor pool. The acquired image is selected independently by Vulkan
and is used for the render pass and present operation.

The Acquire call uses:

```text
timeout: 16 ms bounded diagnostic/shutdown timeout
semaphore: ImageAvailableSemaphores[currentSlot]
fence:    VK_NULL_HANDLE
swapchain: active Vulkan swapchain
```

The returned image index is then passed to the slot's command buffer render pass and to
`QueuePresent`. The presentation wait semaphore is the slot's `RenderFinishedSemaphore`.

### What Acquire Is Waiting For

The code proves this synchronization chain:

```text
AcquireNextImage
    waits for an available swapchain image
    signals ImageAvailableSemaphore[currentSlot]

QueueSubmit
    waits on ImageAvailableSemaphore[currentSlot]
    signals RenderFinishedSemaphore[currentSlot]
    signals InFlightFence[currentSlot]

QueuePresent
    waits on RenderFinishedSemaphore[currentSlot]

next Acquire
    cannot return an image until the presentation engine makes one available again
```

Because the runtime selected FIFO and `Present` itself returns quickly on the CPU, the measured
3.169 ms wait is attributed to swapchain-image availability at Acquire under FIFO presentation
pacing, not to the CPU duration of `QueuePresent`, and not to a slot FenceWait. This is a
presentation/swapchain pacing boundary. It is not a proof that the GPU is saturated; no GPU
timestamp or hardware utilization counter was collected.

### Input And Game-Thread Latency

The new input markers measured 1,179 input applications:

| Metric | Result |
|---|---:|
| Input apply age minimum | 5.535 ms |
| Input apply age average | 574.592 ms |
| Input apply age median | 570.662 ms |
| Input apply age P95 | 611.986 ms |
| Input apply age P99 | 624.698 ms |
| Input apply age maximum | 633.316 ms |
| Game-frame backpressure observations | 179,203 |
| Render queue full observations | 1,790 |

Input sequence IDs contain gaps in the runtime log, for example sequence 31 followed by 33.
This proves that at least some input messages were rejected or not applied, rather than merely
being rendered late.

The relevant observed path is:

```text
Platform produces Game frame messages
    -> Game message queue fills/backpressures
    -> input polling is after PostFrame in EngineLoop.OnUpdate
    -> some input writes fail when the queue is full
    -> accepted input messages wait behind queued Game frame messages
    -> Game applies input hundreds of milliseconds later
    -> Camera update and FrameContext snapshot happen only then
    -> RenderFrame enters the RenderFrameQueue
```

This is the first measured point at which the large camera/input delay is visible. The average
input age of approximately 574.6 ms is far larger than the approximately 12.46 ms RenderFrame
queue residence. Therefore the current evidence does **not** support `AcquireNextImage` as the
primary cause of the user's extremely slow camera response.

### Concrete Frame Path

An early complete path from the runtime trace was:

```text
Input sequence 1
    -> Game applied age: 5.535 ms

Frame 0
    -> Created on Game Thread
    -> Queued, queue wait 0.163 ms
    -> Acquired on Render Thread, queue wait 2.894 ms
    -> Acquire slot 0, image 0, Success, 0.170 ms
    -> Recording 1.988 ms
    -> QueueSubmit 0.070 ms
    -> Present image 0, Success, 1.721 ms CPU call
    -> Submitted age 13.072 ms

Frame 1
    -> Created after the input was applied
    -> Input marker: LastInputSequence=1
```

The same run later showed input events with 600+ ms apply age while RenderFrame queue residence
remained around 12.46 ms. This separates the two latency components:

```text
Platform -> Game input/message latency: approximately 0.575 s average
Game -> RenderFrame queue latency:      approximately 0.012 s average
Render Acquire/presentation pacing:     approximately 0.0032 s average
```

### Root Cause Classification

```text
PRIMARY CAMERA-LATENCY CAUSE:
Platform -> Game message/input backpressure and FIFO delay.

SECONDARY RENDER-PACING CAUSE:
FIFO swapchain presentation with three images causes Acquire to wait
for swapchain-image availability at approximately 3.17 ms average.

NOT PRIMARY:
FenceWait, DescriptorReset, QueueSubmit, CPU Present call.
```

The diagnostic run did not contain a deliberately scripted mouse-motion interval, so it does
not prove the exact visual MOVE/STOP/MOVE pattern. It does, however, empirically prove a large
input dispatch delay and dropped input sequence IDs in the same runtime conditions.

### Remaining Uncertainty

- Exact input-to-photon time is not measurable without a display-side or GPU timestamp marker.
- The controlled relationship between a specific physical mouse delta and a specific camera
  matrix is not yet captured.
- The three-image/three-slot index alignment was observed but should not be treated as a Vulkan
  guarantee for all surface configurations.
- GPU utilization remains **NOT MEASURED**.
- No fix was implemented in this analysis.

### Frame And Queue Measurements

| Metric | Result |
|---|---:|
| RenderFrameQueue capacity | 3 |
| Acquired frames | 1,847 |
| Submitted frames | 1,846 |
| Dequeue depth minimum | 0 |
| Dequeue depth average | 2.002 |
| Dequeue depth maximum | 3 |
| Queue residence minimum | 0.004 ms |
| Queue residence average | 12.448 ms |
| Queue residence median | 12.472 ms |
| Queue residence P95 | 16.118 ms |
| Queue residence P99 | 18.617 ms |
| Queue residence maximum | 25.428 ms |
| Queue residence total | 22,990.657 ms |
| Render queue full observations | 1,847 |
| Retained-frame backpressure log observations | 1,843 |
| Game-thread backpressure log observations | 205,562 |

The full-queue count is based on emitted runtime warnings and therefore represents observed
warnings, not an independently sampled atomic event counter. The existing instrumentation does
not emit a dedicated `CoalescedCount`; exact coalesced-frame count is therefore **NOT AVAILABLE**.
`QueuedPending` was observed 1,842 times and proves sustained pending-frame retention.

### Concrete Frame Correlation

One complete measured frame was:

```text
Frame 319777
    Created:       Game Thread 21
    QueuedPending: queue depth 3, age 0.087 ms
    Acquired:      Render Thread 20, queue depth 2, queue wait 12.698 ms
    Vulkan slot:   0
    DeviceWaitIdle: 3.480 ms
    DescriptorReset: 0.010 ms
    FenceWait:     0.004 ms
    Acquire:       0.051 ms
    Recording:     0.149 ms
    QueueSubmit:   0.048 ms
    Present:       0.100 ms
    ExecuteTotal:  4.084 ms
    Submitted:     total frame age 16.898 ms, queue wait 16.811 ms
```

This directly correlates `RenderFrame.FrameId=319777` with Render Thread 20, Vulkan slot 0,
QueueSubmit slot 0, and the complete Vulkan timing sequence. The current code does not expose a
fence-completion timestamp or a normal runtime retirement marker, so FenceComplete and Retired
are **NOT AVAILABLE** in this run.

### Runtime Bottleneck Classification

The measured classification is:

```text
PRIMARY: Render-thread / device-synchronization bound
         specifically DeviceWaitIdle

SECONDARY: RenderFrameQueue backpressure and frame residence
NOT PROVEN: GPU-bound
NOT MEASURABLE: exact process CPU active-vs-wait breakdown
NOT MEASURABLE: GPU utilization from current instrumentation
```

The measured result proves that `DeviceWaitIdle` is the dominant measured stage in the current
Render Execute path. It also proves that queue backpressure is occurring concurrently. It does
not prove that the GPU is saturated: `QueueSubmit` and `Present` CPU-call durations are small,
and no GPU timestamp or hardware utilization counter was collected.

## 13. Platform-To-Game Frame And Input Forensics

### Executive Finding

The continued production of Game/Render frames and the camera stall are caused by two separate
boundaries:

```text
Game frame production is only conditionally rejected at the Platform -> Game message boundary.
RenderFrame backpressure does not stop Game lifecycle processing for already accepted Game frames.

Input shares the same FIFO Game message queue as Frame messages and is polled only after
PostFrame succeeds. Full Game-message backpressure therefore both skips new input polling and
delays already accepted input behind frame messages.
```

This produces the measured path:

```text
Platform produces frame attempts continuously
    -> Game message queue fills
    -> some frame attempts return Backpressure
    -> pendingGameDelta remains accumulated
    -> input polling is skipped for those callbacks
    -> accepted Frame messages are later drained by Game
    -> each accepted Frame invokes ProcessFrame and creates a RenderFrame
    -> RenderFrameQueue can be full independently
    -> pendingFrame retains only one complete frame, while Game keeps processing accepted frames
```

### Retained Platform Frame Meaning

The warning `platform frame retained for the next Game transfer` refers to
`EngineLoop.pendingGameDelta` and `pendingGameExtent`. It does not refer to an InputEvent,
RenderFrame, Camera snapshot, or retained message. When `PostFrame` fails, `OnUpdate` returns
before `pendingGameDelta = 0` and before `PollPlatformInput()`. A later successful transfer sends
the accumulated delta as one Game Frame message.

### Queue Inventory

| Queue / storage | Producer | Consumer | Capacity | Full behavior | Retention |
|---|---|---|---:|---|---|
| `GameThreadRuntime.messages` | Platform | Game | 16,384 | `TryWrite=false`, caller receives Backpressure | Frame delta retained in `EngineLoop.pendingGameDelta`; input write is not retained |
| `GameThreadRuntime.renderFrames` | Game | no production consumer found | Unbounded | No full event | Published snapshots can accumulate until shutdown |
| `RenderFrameQueue` | Game / RendererManager | Render | 3 | `TryWrite=false` | One complete `pendingFrame` retained by RendererManager |
| `RendererManager.pendingFrame` | Game | later Game-to-Render transfer | 1 | Existing pending frame marked `Superseded` | Newest pending complete frame replaces previous pending frame |
| `RenderThreadRuntime.messages` | Platform | Render | 256 | Render trigger rejected as Full | No complete frame payload; only a trigger message |
| Vulkan slot submissions | Render | GPU/fence | 3 slots | Current slot waits for its fence | Completed frames retire at slot-fence completion |

### Why Game Frames Continue

`RendererManager.PrepareFrame` runs after a Game Frame message has already been accepted and
dispatched. It creates a `RenderFrame` before attempting the non-blocking
`RenderFrameQueue.TryWrite`:

```text
Game message accepted
    -> Tick / Camera update / PrepareFrame
    -> RenderFrame created
    -> RenderFrameQueue.TryWrite
    -> if full: pendingFrame is replaced, but Game processing is already complete
```

RenderFrame backpressure does not synchronously propagate to `GameThreadRuntime.messages`. It
cannot prevent Game processing for messages that Platform already accepted.

### Platform Update Order

```text
ProcessPlatformCommands
pendingGameDelta += delta
GameThreadRuntime.PostFrame
    if Backpressure:
        return
pendingGameDelta = 0
window.PollPlatformInput
```

The early return therefore has a proven consequence:

```text
Game message queue full
    -> PostFrame returns Backpressure
    -> OnUpdate returns
    -> PollPlatformInput is skipped for that callback
```

### Input Event Lifetime And Missing Sequences

`PostInputEvent` writes to the same bounded `messages` channel as `PostFrame`. On failure it
returns `false` and logs a warning; there is no retained InputEvent slot, retry queue, or
overwrite mailbox. The diagnostic sequence is incremented before `TryWrite`, so a gap such as
`Sequence 31` followed by `Sequence 33` is consistent with an input write rejected by a full
Game message queue.

The current code does not coalesce input messages at this boundary. Mouse delta accumulation
occurs only after events are applied in `MouseState.OnMouseMove`; `MouseState.EndFrame` then
resets the accumulated delta. Dropped messages therefore lose their mouse delta.

### Camera Path

```text
Platform mouse poll
    -> PlatformInputEvent
    -> EngineLoop.PostPlatformInputEvent
    -> GameThreadRuntime.messages
    -> Dispatch(PlatformInput)
    -> InputManager.ApplyPlatformInputEvent
    -> MouseState.OnMouseMove
    -> Game lifecycle Tick
    -> CyAGame.UpdateCamera
    -> Camera.RotateYaw / RotatePitch
    -> RendererManager.PrepareFrame
    -> FrameContextSnapshot matrices
    -> RenderFrame
```

Camera state is updated on the Game Thread and copied into the frame snapshot. No camera race was
found. The dominant measured delay is before `ApplyPlatformInputEvent`, not in matrix update or
snapshot copy.

### Retained And Historical RenderFrames

`RenderFrameQueue` has three entries plus one Game-owned `pendingFrame`. When full, the previous
pending frame is marked `Superseded` and replaced. When space opens, the retained frame is
written before the newly-created current frame. This permits an older complete Camera snapshot
to be rendered before a newer pending snapshot.

This contributes render-state age, but the measured average RenderFrame residence of about
12.46 ms is far smaller than the measured average Input Apply Age of about 574.6 ms.

### Causal Graph

```text
Platform Thread
    |
    +-- PostFrame -> GameThreadRuntime.messages
    |                  |
    |                  +-- full -> Backpressure
    |                  |          -> pendingGameDelta retained
    |                  |          -> PollPlatformInput skipped
    |                  |
    |                  +-- accepted -> FIFO Game dispatch
    |                                 |
    |                                 +-- Frame messages ahead of Input messages
    |                                 +-- Input TryWrite failures drop events
    |                                 +-- ProcessFrame creates RenderFrame
    |
    +-- PollPlatformInput only after successful PostFrame

Game Thread
    -> delayed Input Apply
    -> Camera Update
    -> RenderFrame Created
    -> RenderFrameQueue capacity 3
    -> pendingFrame retention/coalescing

Render Thread
    -> queue residence about 12.46 ms
    -> FIFO Acquire wait about 3.17 ms
    -> Submit / Present
```

### Root Cause Classification

```text
PRIMARY CAMERA INPUT BOTTLENECK:
Platform -> Game bounded FIFO message boundary and early-return input polling order.

SECONDARY FRAME-LATENCY SOURCE:
Game -> RenderFrameQueue residence and retained-frame ordering.

PRESENTATION PACING:
FIFO swapchain Acquire wait, about 3.17 ms average.

NOT PRIMARY:
Vulkan command recording, QueueSubmit, CPU Present, or slot FenceWait.
```

The primary cause is API-neutral and belongs to EngineLoop/GameThreadRuntime/Input transport.
The FIFO Acquire wait is backend/presentation-specific and remains a secondary pacing boundary.

No FPS cap, sleep, queue-capacity change, input fix, camera fix, or backend-specific pacing fix
was implemented.

## 15. Shutdown And Window-Mode Boundary Implementation

The lifecycle-boundary changes are API-neutral and do not alter Vulkan synchronization.

### Shutdown Before / After

Before, both `EngineBootstrap.closeRuntime` and `EngineLoop.OnClose` were connected to the same
native close event, while the direct native-close path did not update the public
`GameInstance`/`TKingEngine` terminal states.

After:

```text
SilkNetWindowDevice.CloseRequested
    -> EngineLoop.OnClose
    -> runtimeShutdown
    -> EngineBootstrap.closeRuntime (one-shot Interlocked guard)
    -> stop accepting platform commands
    -> BeginShutdown
    -> Stop Game Thread
    -> Stop Render Thread
    -> Stop Worker Pool
    -> Run module disposal
    -> Dispose lifecycle systems
    -> CompleteShutdown
    -> GameInstance.State = Disposed
    -> TKingEngine.State = Disposed
```

The direct second `EngineBootstrap.closeRuntime` event subscription was removed. Repeated
shutdown requests return without executing the shutdown sequence again. Existing Vulkan waits
were not changed by this lifecycle boundary.

### Window-Mode Boundary Before / After

Before, the Game tick could request a mode transition and then immediately consume the current
mouse delta in the same `CyAGame.Update()` call. The logical reset did not update the native
Silk.NET mouse baseline.

After:

```text
F11
    -> CyAGame.Update()
    -> WindowMode request
    -> pendingWindowMode recorded
    -> camera input gated while game.Window.Mode != pendingWindowMode
    -> platform command applies WindowMode
    -> WindowInstance publishes the new Window snapshot
    -> WindowModeDeltaControl detects the applied mode
    -> logical MouseState reset
    -> native IMouseDeltaReset reset
    -> one transition frame is skipped
    -> camera input resumes
```

`InputFacade.MouseDeltaControl()` now performs both the logical state reset and the bound native
mouse reset. The binding uses `IInputBackend.GetMouseResetDelta()` and does not reference Vulkan.

### Verification Status

```text
dotnet test The-King-Engine.sln --no-restore
75 successful, 0 failed, 0 skipped
```

The repository was not run with a controlled F11 interaction or a verified native close event in
this implementation step. Therefore:

```text
Graceful native Window close in the interactive Silk.NET host: NOT PROVEN
F11 camera behavior in a controlled runtime interaction: NOT PROVEN
```

The code-level ownership and ordering changes are implemented; those two interactive behaviors
still require runtime verification.

## 14. API-Neutral Game/Input Backpressure Fix

The Game/Input transport was changed without introducing any graphics-backend dependency.

### Before

```text
GameThreadRuntime.messages
    ├── Frame messages
    └── Input messages
```

`EngineLoop.OnUpdate()` also returned before `PollPlatformInput()` whenever `PostFrame()` hit
backpressure.

### After

```text
Platform Thread
    ├── inputMessages  -> Game Thread
    └── frame scheduler -> Game Thread
```

Input events now use a dedicated unbounded transport with one Game consumer. They no longer share
capacity or FIFO position with frame scheduling. The Game Thread drains input before dispatching
Game scheduling work and again between configuration messages.

`EngineLoop.OnUpdate()` polls Platform input before scheduling the Game frame. A frame scheduling
condition therefore cannot skip Platform input polling.

Frame scheduling no longer writes one FIFO message per Platform update. It accumulates delta and
the latest extent in a Game-owned scheduling accumulator and processes one Game frame for the
currently accumulated schedule. The diagnostic marker `DIAGNOSTIC GAME FRAME SCHEDULE` reports
how many Platform frame attempts were merged into each processed schedule.

This changes scheduling transport, not the Vulkan renderer, graphics API, camera API, or input
event semantics. Mouse events are still applied in order and `MouseState` still accumulates
mouse deltas after application. Keyboard/button/text events remain event messages in the
dedicated input transport.

### Runtime Comparison

The post-change runtime sample contained:

| Metric | Before | After |
|---|---:|---:|
| Input Apply Age average | 574.592 ms | 0.226 ms |
| Input Apply Age median | 570.662 ms | 0.013 ms |
| Input Apply Age P95 | 611.986 ms | 1.902 ms |
| Input Apply Age P99 | 624.698 ms | 4.753 ms |
| Input Apply Age max | 633.316 ms | 16.544 ms |
| Input write failures | not separately available | 0 |
| Input sequences observed | 1,179 with gaps | 4,248 unique sequences |
| Game frame backpressure | 179,203 observations | 0 observations |
| RenderFrame created | approximately 177,061 | approximately 152,644 |
| RenderFrame acquired | approximately 1,529 | approximately 1,554 |
| Render queue full | approximately 1,790 | approximately 1,549 |
| Acquire average | approximately 3.17 ms | approximately 3.17 ms |

The input-latency reduction is API-neutral and does not depend on Vulkan. The runtime sample
shows no input sequence gaps and no input transport write failures after the separation.

Render backpressure remains an independent render-side condition. The renderer still consumes
roughly the FIFO/Presentation-limited number of snapshots while the Game side can produce more
current state snapshots. This is no longer propagated back into input transport or Game frame
submission.

### Remaining Render-Snapshot Concern

The change removes historical Frame messages from the Platform-to-Game FIFO and merges scheduling
delta, but `RendererManager.PrepareFrame()` still runs for each processed Game schedule. The
runtime therefore still creates substantially more RenderFrames than the Render Thread acquires.
This is now an independent Render Snapshot production issue, not an Input backpressure issue.

It should be addressed separately by deciding whether render snapshot production is a latest-state
mailbox or a bounded frame-owned transfer. No Vulkan-specific mechanism is required, and no such
second change was implemented here.

## 16. Explicit Module Shutdown Phase

The module lifecycle now contains an explicit semantic phase:

```text
Runtime
    ↓
Global shutdown signal
    ↓
Module Shutdown
    ↓
Runtime thread Stop/Join
    ↓
Module Dispose
```

The new `IShutdownableModule` phase does not replace thread ownership:

```text
GameThreadRuntime / RenderThreadRuntime / WorkerPool
    → own thread termination and Join

Modules
    → quiesce module-owned runtime activity

Orchestrator
    → orders module Shutdown and Dispose

Dispose
    → destroys owned resources
```

`EngineOrchestrator.RunShutdownPhase()` is reverse-registration ordered and protected against
double execution. It is called after the global shutdown signal and before runtime thread joins;
the existing reverse-order `RunDisposePhase()` runs only after those joins.

### Real Shutdown Implementations

- `WindowModule.Shutdown()` stops accepting platform commands.
- `CursorModule.Shutdown()` unbinds cursor platform handlers.
- `RendererModule.Shutdown()` delegates to `RendererManager.Shutdown()`, which closes the
  RenderFrame boundary and releases pending Game-owned render work without destroying Graphics
  or Vulkan resources.

### Intentional No-Op Shutdowns

The following modules do not own an independent thread, external loop, or separate runtime
callback boundary in the current repository. Their Shutdown methods are intentional no-ops;
resource destruction remains in `Dispose()`:

```text
Input
Graphics
Texture
Mesh
Material
Shader
Camera
Assets
Time
Configuration
```

### Window Limitation

The Window module now has a distinct quiescence hook, but the native Silk.NET loop completion
boundary remains externally controlled:

```text
Window Shutdown request
    ≠ proven IView.Run() return
```

The repository does not expose a TKE-owned Platform Thread or a verifiable Silk.NET
`IView.Run()` completion signal. The Shutdown phase therefore improves ownership and ordering,
but does not by itself prove that the native loop has returned before Window disposal.
