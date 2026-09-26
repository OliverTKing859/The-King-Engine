# TKINGENGINE – MULTI-THREAD RENDERING FAILURE ANALYSIS

## Untersuchungsumfang

Dieser Bericht analysiert den Stand von `HEAD` (`66427d71`, Branch `dev`) anhand des
vorhandenen Codes und der Historie. Es wurden keine Produktionsdateien geändert. Die
einzige Änderung ist diese Dokumentation.

Die wichtigsten untersuchten Stellen sind:

- `TKingEngine.Core/Loop/EngineLoop.cs`
- `TKingEngine.Core/Loop/GameThreadRuntime.cs`
- `TKingEngine.Core/Loop/RenderThreadRuntime.cs`
- `TKingEngine.Core/Threading/BoundedMessageQueue.cs`
- `TKingEngine.Modules/Renderer/Manager/RendererManager.cs`
- `TKingEngine.Modules/Renderer/Manager/GameRenderSubmissionQueue.cs`
- `TKingEngine.Modules/Renderer/Queue/RenderQueue.cs`
- `TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs`
- `TKingEngine.Modules/Mesh/Manager/MeshManager.cs`
- `TKingEngine.Modules/Texture/Manager/TextureManager.cs`
- `TKingEngine.Graphics/Binding/GraphicsResourceSet.cs`
- `TKingEngine.Graphics/API/SilkNet/Vulkan/VulkanContext.cs`
- `TKingEngine.Graphics/API/SilkNet/Vulkan/VulkanRenderer.cs`
- `TKingEngine.Graphics/API/SilkNet/Vulkan/VkResource/VkDescriptor/VulkanDescriptorManager.cs`

## 1. Executive Summary

Das primäre Problem ist keine einzelne Vulkan-Konfiguration. Die Engine hat nach der
Einführung getrennter Threads zwei unabhängige Producer/Consumer-Grenzen eingeführt,
aber keine gemeinsame Frame-Identität über diese Grenzen definiert.

Der aktuelle Ablauf ist:

1. Der Platform-Thread postet ein `FrameContextSnapshot` in die Platform-to-Render-
   Queue.
2. Der Render-Thread verarbeitet dieses Snapshot als einen Render-Aufruf.
3. Innerhalb dieses Aufrufs leert `RendererManager.Render` die Game-to-Render-
   `Channel<RenderSubmission>` vollständig.
4. Alle dabei gefundenen historischen Submissions werden in eine einzige lokale
   `RenderQueue` und anschließend in eine einzige `GraphicsSubmission` geschrieben.
5. Für jede Submission mit Texturen wird ein neues `GraphicsResourceSet` erzeugt.
6. Vulkan versucht für jedes dieser referenzverschiedenen Sets ein DescriptorSet zu
   allozieren.

Damit ist ein `Render Frame` nicht die Sammlung der Submissions eines eindeutig
identifizierten Game Frames. Es ist vielmehr ein Platform-Render-Takt, der einen
variablen Rückstand aus einer zweiten Queue drainiert. Die semantische Kopplung
zwischen Game Frame, Render Frame und Graphics Submission geht an dieser Stelle
verloren.

Der Descriptor-Fehler ist eine direkte Konsequenz dieses Designs:

```text
fehlende Frame-Zuordnung
        ↓
historische Submissions werden gemeinsam verarbeitet
        ↓
ResourceSet pro Submission statt stabiler Material-/Ressourcenidentität
        ↓
mehr als 64 AllocateDescriptorSets in einem Execute
        ↓
VK_ERROR_OUT_OF_POOL_MEMORY
        ↓
RenderThreadRuntime beendet sich
        ↓
Render-Frame-Queue wird gestoppt
        ↓
Platform-Callback wirft und beendet den Platform Loop
```

Die frühere Only-MainThread-Version hatte dieselbe logische Renderstrecke, aber der
Platform-Render-Callback und `Lifecycle.Render` liefen synchron in derselben
Ausführung. Dadurch entstand implizit eine Reihenfolge, in der die Game-/Render-
Produktion und die Verarbeitung praktisch am selben Takt lagen. Diese implizite
Synchronisation ist nach der Entkopplung nicht mehr vorhanden.

Sekundäre Architekturprobleme sind:

- `FrameContextSnapshot.FrameId` wird nicht auf `RenderSubmission` übertragen.
- `GameThreadRuntime.LatestFrame` ist ein überschreibbarer Latest-Value und keine
  FIFO-Framequelle. Derselbe Snapshot kann mehrfach gepostet werden.
- `GameRenderSubmissionQueue` ist als ungebundene zeitliche Submission-Queue
  modelliert, wird aber wie die Objektliste eines aktuellen Frames verwendet.
- `FullMode.Wait` wird mit `TryWrite` kombiniert. Das blockiert nicht, sondern führt
  bei voller Queue zu `false`; `RendererManager` verwirft dann bewusst Submissions.
- Der Platform-Frame-Queue-Fehler wird in `EngineLoop.OnRender` als Exception behandelt
  und kann deshalb den gesamten Platform Loop beenden.
- `RenderPassContext` transportiert Presenter, Command Encoder und Render Encoder in
  das Renderer-Modul. Das Renderer-Modul beschreibt damit nicht nur *was*, sondern
  führt bereits Graphics-Command-Recording aus.
- `GraphicsResourceSet` ist nicht besitzend, besitzt keine stabile logische Identity
  und wird im aktuellen Pfad pro entnommener Submission neu erzeugt.

Die Vulkan-Aufrufe selbst sind im normalen aktuellen Pfad überwiegend auf dem
Render-Thread serialisiert. Das beseitigt aber nicht die falsche Frame- und
Ressourcenmodellierung. Vulkan ist hier vor allem der Ort, an dem der vorgelagerte
Fehler sichtbar wird.

## 2. Working Architecture

Die Zielarchitektur sollte eine gerichtete, explizite Übergabe besitzen:

```text
Game Thread
    ↓ immutable frame-owned render description
Renderer API / Renderer Module
    ↓ RenderFrame mit FrameId und vollständiger Submission-Liste
Render Thread
    ↓ genau eine GraphicsSubmission je RenderFrame
Graphics Module
    ↓ backend-neutrale Command-/Resource-Operationen
Graphics Backend
    ↓ exklusiv serialisierte Backend-Ausführung
Vulkan
```

Der Game-Entwickler kennt nur die öffentliche Render-API. Eine API-Submission muss
eine unveränderliche Beschreibung übertragen. Sie darf keine mutable Domain-Objekte
als versteckte GPU-Lebensdauer verwenden.

Ein explizites Frame-Modell braucht mindestens:

- eine eindeutige Frame-Identität,
- eine definierte Ownership-Übergabe Game → Render,
- eine vollständige Submission-Sammlung dieses Frames,
- einen definierten Umgang mit Backpressure,
- eine definierte Fertigstellung oder Retirement-Grenze,
- stabile Referenzen auf Mesh-, Material- und Textur-Ressourcen.

Der Render-Thread ist der Owner des Graphics- und Vulkan-Zustands. Er erstellt und
verwendet Command Pools, Command Buffers, Descriptor Pools, Descriptor Sets, Pipelines
und GPU-Ressourcen beziehungsweise delegiert diese Arbeit an render-thread-owned
Manager. Der Game-Thread erzeugt nur logische Daten und immutable Snapshots.

Ein `GraphicsResourceSet` sollte eine stabile Bindungsidentität repräsentieren, zum
Beispiel eine Material-/Texture-Bindung, und nicht die zufällige Existenz einer
einzelnen Queue-Nachricht. Ein DescriptorSet muss mindestens so lange gültig bleiben,
wie aufgezeichnete und noch nicht abgeschlossene GPU-Arbeit darauf verweist.

## 3. Actual Architecture

### 3.1 Platform, Game und Render

`EngineLoop.OnUpdate` läuft auf dem Platform-Thread und ruft
`gameThread.PostFrame(...)` auf. Der Game-Thread erzeugt daraus seine `FrameContext`
und schreibt mit `FrameContextSnapshot.Capture` den letzten Snapshot in
`latestFrame` (`GameThreadRuntime.cs`, `LatestFrame` und die beiden
`Volatile.Write`-Stellen).

`EngineLoop.OnRender` liest anschließend nicht den nächsten Game-Frame aus einer
Frame-FIFO. Es liest `gameThread.LatestFrame` und postet diesen Wert mit
`renderThread.PostFrame(snapshot)` in die Platform-to-Render-Queue. Mehrere
Platform-Render-Callbacks können daher denselben `FrameId` posten, wenn der Game-
Thread zwischen diesen Callbacks keinen neuen Snapshot publiziert hat.

Der Render-Thread verarbeitet die Nachrichten in `RenderThreadRuntime.Dispatch` und
ruft für jede Frame-Nachricht `lifecycle.Render(message.Frame.CreateRenderContext())`
auf. Das ist eine echte Render-Thread-Ausführung, aber noch keine echte Ende-zu-Ende-
Frame-Ownership.

### 3.2 Renderer

`RendererManager.Enqueue` wird auf dem Game-Thread ausgeführt. Die Methode:

- prüft die Game-Rolle,
- kopiert Mesh-Daten nicht erneut, sondern übernimmt das von `MeshManager` gelieferte
  `MeshData`-Objekt,
- erstellt je Material-Textur-Slot `TextureRenderData`-Snapshots,
- kopiert die Slot-Map in eine `ReadOnlyDictionary`,
- erstellt eine `RenderSubmission` ohne `FrameId`,
- versucht die Submission in `GameRenderSubmissionQueue` zu schreiben.

`RendererManager.Render` wird auf dem Render-Thread ausgeführt. Die Schleife

```csharp
while (submissions.TryRead(out RenderSubmission? submission))
```

liest alle aktuell verfügbaren Submissions, nicht nur Submissions, die zum gerade
übergebenen `FrameContext` gehören. Danach werden alle gelesenen Objekte in eine
einzige `RenderQueue` geschrieben, in einen Encoder gezeichnet und als eine
`GraphicsSubmission` an `GraphicsManager.Submit` übergeben. Erst danach wird die
`RenderQueue` geleert.

### 3.3 Graphics

`GraphicsManager.Submit` ist nicht nur eine passive Abstraktionsgrenze. Es ruft direkt
`GraphicsPresenter.Present(submission)` auf. Der Vulkan-Presenter ruft wiederum den
Handler `VulkanContext.Execute` direkt auf. Damit führt `GraphicsManager.Submit` die
Backend-/GPU-Lebensdauer synchron im Render-Thread aus.

Das ist als Thread-Konfinierung brauchbar, aber die Schicht ist eine Ausführungsgrenze,
nicht nur ein Datenadapter. Der Manager orchestriert Backend-Present und damit den
gesamten Acquire/Record/Submit/Present-Pfad.

### 3.4 Vulkan

`VulkanContext` erstellt im Konstruktor den Vulkan-Gerätegraphen, den Presenter, den
Swapchain-Graphen, Shader, Descriptor Manager und `VulkanRenderer`. Im aktuellen
Lifecycle wird `GraphicsManager.Initialize` als Render-initializable Lifecycle-Schritt
vom Render-Thread ausgeführt. `RenderThreadRuntime.Run` setzt vor
`lifecycle.InitializeRenderAll()` die Render-Rolle.

Danach ruft jeder `GraphicsManager.Submit`-Aufruf synchron:

```text
VulkanPresenter.Present
    → VulkanContext.Execute
    → VulkanRenderer.Execute
```

auf. `VulkanRenderer.Execute` setzt am Anfang den DescriptorPool zurück, führt
`DeviceWaitIdle` aus, erwirbt ein Swapchain-Bild, zeichnet in den aktuellen
Command Buffer, submitted auf die Graphics Queue und presentiert.

## 4. Thread Ownership

| Object | Current Owner | Expected Owner | Problem |
|---|---|---|---|
| Platform window and native callbacks | Platform thread | Platform thread | Korrekt konfinert; Platform-Exception beendet jedoch den Loop. |
| `FrameContext` creation | Game thread | Game thread | Game-side state is mutable until snapshot. |
| `FrameContextSnapshot` | Queue payload, logically produced by Game and consumed by Render | Transfer object owned by one RenderFrame | `LatestFrame` can be reused and has no handoff/consumption marker. |
| `RenderSubmission` | Created by Game, consumed by Render | Immutable payload owned by exactly one frame boundary | No `FrameId`; queue ownership is temporal, not frame-based. |
| `GameRenderSubmissionQueue` | Game producer, Render consumer | Same roles, but frame-batched | Correct endpoint roles; incorrect frame semantics. |
| `RenderQueue` | Render thread | Render thread | Correct serial owner, but it accumulates an unspecified historical set. |
| `GraphicsCommandEncoder` | Created and consumed by Render | Render thread | Correct in current path. |
| `GraphicsSubmission` | Created and submitted by Render | Render thread/backend handoff | Synchronous; no explicit completion/retirement contract. |
| `GraphicsManager` state | Initialized, used and disposed on Render | Render thread | Correct in current lifecycle; method contract is not safe for arbitrary callers. |
| `VulkanContext` | Constructed during Render initialization and used by Render | Render thread | Current lifecycle is consistent; no general thread guard exists in Vulkan layer. |
| `VkDevice` | Owned by `VulkanContext` | Render-owned backend device | No shared use should be permitted, but API wrappers do not enforce it. |
| `VkSwapchain` | `VulkanSwapchainManager`, called by Render | Render thread | Must not be resized/recreated concurrently; current resize is queued to Render. |
| `VkCommandPool` | Device/command subsystem | One render owner or explicitly synchronized workers | Single pool and single command-buffer set are not worker-safe by default. |
| `VkCommandBuffer` | `VulkanRenderer` | Render thread, per frame-in-flight slot | Current object has one shared `isRecording` flag and is not safe for concurrent use. |
| `VkDescriptorPool` | `VulkanDescriptorManager` | Render thread, frame-owned pool or retired pool | Reset is globally tied to `Execute`, not an explicit frame retirement object. |
| `VkDescriptorSet` | Descriptor manager dictionary | Valid until all referencing GPU work completes | Dictionary is cleared on pool reset; native sets are invalidated by reset. |
| `GraphicsResourceSet` | Created by Render, not owned by a durable manager | Stable render-owned material binding | New instance per submission; `Dispose` is a no-op and identity is accidental. |
| `GraphicsBuffer` / mesh GPU resource | `MeshManager.resources`, created on Render | Render-owned resource registry | Game may create logical meshes while Render reads GPU registry; no explicit resource command/retirement boundary. |
| `GraphicsImage`, view, sampler | `TextureManager.resources`, created on Render | Render-owned texture registry | Sampler replacement is render-serialized, but logical texture is mutable on Game. |
| `GraphicsPipeline` | `VulkanContext.vkGraphicsPipelines` | Render-thread pipeline cache | Current access is serial; cache is not synchronized for worker creation. |
| Worker jobs | Worker threads | CPU-only data unless explicit transfer | Current repository contains no worker-to-graphics call in the inspected render path; no general prohibition is encoded. |

Wichtig: Vulkan handle values selbst haben keine automatische C#-Thread-Ownership.
Der relevante Fehler ist deshalb nicht pauschal "Vulkan wurde auf dem falschen Thread
aufgerufen". Die aktuelle Renderausführung ist überwiegend auf dem Render-Thread.
Das Risiko entsteht aus fehlender API-Konfinierung und aus Lifetime-/Synchronisations-
annahmen, nicht aus einer nachgewiesenen gleichzeitigen `QueueSubmit`-Ausführung.

## 5. Frame Ownership

Das gewünschte Modell wäre:

```text
Game Frame N
    ↓ vollständiger immutable RenderFrame(N)
Render Frame N
    ↓ genau eine definierte GraphicsSubmission(N)
Vulkan Execution(N)
```

Das aktuelle Modell ist:

```text
Platform OnUpdate
    → GameThread.PostFrame
        → GameThread erzeugt/überschreibt LatestFrame

Platform OnRender
    → liest LatestFrame, möglicherweise mehrfach dasselbe FrameId
    → RenderThreadRuntime.PostFrame
        → Render message queue

RenderThreadRuntime.Dispatch(FrameSnapshot)
    → RendererManager.Render(FrameContext)
        → draint alle derzeit verfügbaren RenderSubmissions
        → baut eine RenderQueue aus Submission N-? ... N
        → baut eine GraphicsSubmission ohne FrameId
        → Vulkan Execute
```

Die Verbindung geht an zwei Stellen verloren:

1. `FrameContextSnapshot` enthält `FrameId`, aber `RenderSubmission` nicht.
2. `RendererManager.Render` besitzt keine Auswahlbedingung, mit der eine Submission
   einem konkreten Frame zugeordnet werden kann.

Folglich ist das folgende Verhalten möglich und durch den Code nicht ausgeschlossen:

```text
Game Frame 1: mehrere Submit-Aufrufe
Game Frame 2: mehrere Submit-Aufrufe
Game Frame 3: mehrere Submit-Aufrufe
                   ↓
Render-Thread verarbeitet einen Frame-Callback
                   ↓
TryRead liest Submissions aus mehreren Game-Takten
                   ↓
eine RenderQueue und eine GraphicsSubmission
```

Zusätzlich kann `Game Frame 1` mehrfach als Render-Message verarbeitet werden, wenn
`LatestFrame` zwischen zwei Platform-Render-Callbacks nicht aktualisiert wurde.
Dann ist der Frame-Kontext wiederholt, während die Submission-Queue bereits leer ist
oder neue, zeitlich nicht dazugehörige Submissions enthält.

Folgen:

- Transform, View und Projection können zu einem anderen zeitlichen Zustand gehören
  als Mesh-/Material-Submissions.
- Backpressure misst Nachrichten und nicht Frames.
- Ein einzelnes Vulkan Execute kann unvorhersehbar viele Draws und Descriptor-
  Allokationen enthalten.
- Ein Render-Queue-Drain ist nicht automatisch ein Frame-Ende.
- `queue.Clear()` löscht nur die CPU-Liste nach der synchronen Encoder-Erzeugung; es
  definiert keine GPU-Lifetime.

## 6. Submission Lifetime

Der Lebenszyklus ist aktuell:

```text
Game: RendererManager.Enqueue(mesh, material, model)
    ↓
MeshManager.CaptureRenderData → vorhandenes MeshData-Objekt
TextureManager.CaptureRenderData → TextureRenderData pro Slot
    ↓
ReadOnlyDictionary + RenderSubmission
    ↓
GameRenderSubmissionQueue.TryWrite
    ↓ ownership transfer only if TryWrite == true
RenderManager.Render: TryRead
    ↓
MeshManager.CreateBinding(MeshData)
TextureManager.CreateResourceSet(TextureRenderData map)
    ↓
RenderQueue.Enqueue(binding, model)
    ↓
GraphicsDrawCommand
    ↓
RecordingGraphicsSubmission
    ↓
GraphicsManager.Submit
    ↓
VulkanRenderer.Execute
    ↓
queue.Clear()
```

Es gibt keine explizite Submission-Fertigstellung. Die Referenzen werden zwar nach
dem `TryRead` nur noch im Render-Thread verwendet, aber das Modell sagt nicht, zu
welchem Frame sie gehören oder wie lange sie von GPU-Arbeit benötigt werden.

Die CPU-seitige `RenderSubmission` lebt mindestens bis zur Verarbeitung durch
`RendererManager.Render`. Ihre `GraphicsBufferBinding` und ihr
`GraphicsResourceSet` werden in `GraphicsDrawCommand` eingebettet. Die
`RecordingGraphicsSubmission` wird synchron an Vulkan übergeben. Nach
`VulkanRenderer.Execute` kehrt `Submit` erst zurück, wenn Record, QueueSubmit und
QueuePresent erfolgt sind; die GPU kann zu diesem Zeitpunkt noch arbeiten.

Das ist nur deshalb momentan nicht unmittelbar ein Use-after-free der CPU-Objekte,
weil `MeshManager` und `TextureManager` ihre GPU-Ressourcen nicht pro Submission
freigeben und `GraphicsResourceSet.Dispose` nichts freigibt. Es ist aber kein
belastbarer allgemeiner Lifetime-Vertrag. Die tatsächliche native GPU-Lifetime wird
durch Vulkan-Fence/`DeviceWaitIdle` bestimmt, nicht durch `queue.Clear()`.

## 7. GraphicsResourceSet Lifetime

### Erzeugung

`TextureManager.CreateResourceSet` wird aus `RendererManager.Render` für jede
Submission mit mindestens einer Textur aufgerufen. Die Methode baut eine neue
`Dictionary<string, GraphicsTextureResource>` und gibt immer ein neues
`GraphicsResourceSet` zurück. Im untersuchten Code gibt es keinen ResourceSet-Cache
im `TextureManager`.

`GraphicsResourceSet` kopiert die Slot-Dictionary und erzeugt ein neues
`GraphicsResourceLayout`. Es referenziert Device, Image, ImageView und Sampler, ist
aber laut Kommentar ausdrücklich nicht deren Owner. `Dispose()` ist leer.

### Identity

`GraphicsResourceSet` ist eine `sealed class`, kein `record`. Die Klasse implementiert
keine eigene Gleichheit. Der Schlüssel in
`Dictionary<GraphicsResourceSet, DescriptorSet>` ist damit Referenzidentität.

Zwei Submissions mit derselben Textur, demselben ImageView und demselben Sampler
erzeugen zwei verschiedene `GraphicsResourceSet`-Instanzen und werden im Vulkan-
Cache als zwei verschiedene Schlüssel behandelt. Das ist für die aktuelle
Erzeugungsweise entscheidend.

### Beziehung zu Material und Textur

```text
IMaterial (Game, mutable API/domain object)
    ↓ Enqueue liest Textures und Shader.Path
TextureRenderData (per Submission, record mit Texture-Referenz und Filter)
    ↓ Render-Thread lookup
TextureManager.resources[TextureData]
    ↓
TextureGpuResource
    ↓
GraphicsTextureResource (Image, ImageView, Sampler)
    ↓
neues GraphicsResourceSet pro Submission
```

Die Game-Seite übergibt nicht `IMaterial` selbst über die Queue. Die Textur-Slot-Map,
Shader-Pfad und Model-Matrix werden vorher in die Submission kopiert. Das reduziert
Race-Risiken für diese Felder. Die referenzierte interne `Texture` bleibt jedoch ein
mutable Domain-Objekt, insbesondere `Filter` ist veränderbar. Der Filter wird zwar
zusätzlich im `TextureRenderData` erfasst, die Texture-Referenz selbst ist nicht
immutable.

### Lifetime-Befund

Der Set-Lifetime ist aktuell implizit:

```text
CreateResourceSet
    → in GraphicsBinding / DrawCommand
    → in RecordingGraphicsSubmission
    → descriptorManager.GetOrCreate
    → nach Execute keine definierte Ownership
```

Der native DescriptorSet-Lifetime wird nicht vom `GraphicsResourceSet` kontrolliert.
Der DescriptorPool wird vor dem nächsten Execute zurückgesetzt. Damit wird der
DescriptorSet native ungültig, während das neutrale ResourceSet-Objekt noch als
gewöhnliche C#-Referenz existieren kann. Die aktuelle Cache-Löschung synchronisiert
nur die Dictionary-Sicht; sie ist kein allgemeiner ResourceSet-Lifetime-Mechanismus.

## 8. Descriptor Lifetime

### Pool und Cache

`VulkanDescriptorManager` erzeugt genau einen DescriptorPool mit:

```text
MaxSets = 64
CombinedImageSampler = 64
```

`GetOrCreate` prüft zuerst den `Dictionary<GraphicsResourceSet, DescriptorSet>`-
Cache. Wegen Referenzidentität trifft dieser Cache nur bei derselben
`GraphicsResourceSet`-Instanz. Da der TextureManager pro Submission eine neue
Instanz erzeugt, ist ein Cache-Hit über wiederholte identische Materialien hinweg
nicht zu erwarten.

### Reset-Reihenfolge

`VulkanRenderer.Execute` beginnt mit:

```text
vkApi.DeviceWaitIdle(vkDevice)
descriptorManager.Reset()
```

Danach werden neue DescriptorSets für die Draws des aktuellen
`RecordingGraphicsSubmission` allozieert. Das `DeviceWaitIdle` verhindert im
aktuellen seriellen Pfad, dass alte GPU-Kommandos während des Pool-Resets noch laufen.
Es ist aber eine globale Synchronisation für jedes Execute und kein explizites
Frames-in-Flight-Lifetime-Modell.

Der Reset ist also nicht der unmittelbare Beweis für einen Descriptor-use-after-free.
Er ist dennoch architektonisch zu grob: Die Gültigkeit hängt an einem globalen
`Execute`-Anfang statt an der Fertigstellung eines konkreten Frame-Kontexts.

### Warum mehr als 64 Sets möglich sind

Für jeden Draw mit `binding.Resources` ruft `VulkanRenderer`:

```text
descriptorManager.GetOrCreate(binding.Resources)
```

auf. Sind die ResourceSets verschieden, erfolgt jeweils `AllocateDescriptorSets`.
Ein einzelner Render-Execute kann wegen des vollständigen Queue-Drains mehr als 64
Submissions enthalten, auch wenn die sichtbare Szene nur wenige unterschiedliche
Texturen besitzt. Zusätzlich zählt der aktuelle Cache keine semantischen Materialien,
sondern neu erzeugte ResourceSet-Objekte.

Die belastbare Ursache für `ErrorOutOfPoolMemory` ist daher:

```text
Anzahl Descriptor-Allokationen in einem Execute
    = Anzahl der Draws mit neu erzeugten ResourceSet-Referenzen
```

nicht:

```text
Anzahl der sichtbaren unterschiedlichen Texturen
```

Die Zahl 64 ist ein Limit, an dem die fehlerhafte Lifetime-/Batch-Semantik sichtbar
wird. Das Erhöhen des Limits würde nur die Menge historischer Arbeit verschieben,
nicht die Ursache korrigieren.

### GPU-Verwendung

Ein DescriptorSet wird während der Command-Buffer-Aufzeichnung gebunden. Die
zugehörigen ImageViews und Sampler stammen aus dem `TextureManager` und werden erst
beim Manager-Dispose zerstört. Das reduziert das aktuelle Risiko einer vorzeitigen
Texture-Zerstörung. Es gibt aber keine per-Frame-Retirement-Struktur, die garantieren
würde, wann ResourceSets und native DescriptorSets gefahrlos wiederverwendet werden
können.

## 9. Vulkan Ownership

### Nachgewiesener aktueller Pfad

| Vulkan object / operation | Creation or execution path | Current thread |
|---|---|---|
| `VkInstance` / debug context | `VulkanContext` during `GraphicsManager.Initialize` | Render |
| Surface | `VulkanContext` construction | Render |
| Physical/logical device | `VulkanContext` construction | Render |
| Swapchain, render pass, framebuffers | `VulkanPresenter` / `EnsureSwapchain` | Render |
| Command pool | Device construction path | Render |
| Command buffers | `VulkanCommandBuffer` construction | Render |
| Descriptor pool/layout | `VulkanDescriptorManager` construction | Render |
| Descriptor sets | `VulkanDescriptorManager.GetOrCreate` | Render |
| Pipelines | `VulkanContext.GetOrCreatePipeline` from Execute | Render |
| Buffer GPU resources | `MeshManager.Initialize` or `CreateBinding` | Render |
| Image/view/sampler GPU resources | `TextureManager.Initialize` or `CreateResourceSet` | Render |
| Command recording | `VulkanRenderer.Execute` | Render |
| `QueueSubmit` | `VulkanRenderer.Execute` | Render |
| `QueuePresent` | `VulkanRenderer.Execute` | Render |
| Swapchain resize/recreation request | Platform posts presentation message; handler executes on Render | Render for Vulkan call |

### Thread-affinity conclusion

Im aktuellen normalen Lifecycle werden die Vulkan-Aufrufe nicht vom Game-Thread
ausgeführt. Game erzeugt logische Meshes, Texturen und Submissions; die eigentlichen
GPU-Ressourcen werden durch render-initializable Manager und den Render-Pfad erzeugt.

Das bedeutet nicht, dass die Konstrukte generell thread-safe sind:

- `VulkanCommandBuffer` besitzt mutable `isRecording`-Zustand und einen einzelnen
  Command-Pool/Buffer-Satz.
- `VulkanDescriptorManager` besitzt ein nicht synchronisiertes Dictionary und einen
  einzelnen Pool.
- `VulkanContext.vkGraphicsPipelines` ist ein normales Dictionary.
- `MeshManager.resources` und `TextureManager.resources` sind normale Dictionaries.
- Worker-Code hat keine allgemeine Graphics-Sperre oder Resource-Creation-Queue.

Solange die Rollenprüfungen und der aktuelle Render-Pfad eingehalten werden, ist
keine konkrete gleichzeitige Worker-Vulkan-Nutzung nachgewiesen. Die Architektur
garantiert diese Eigenschaft aber nicht durch die Graphics/Vulkan-Typen selbst.

## 10. Queue Analysis

### `GameRenderSubmissionQueue`

Die Queue ist eine bounded `Channel<RenderSubmission>` mit `capacity = 8192`,
`SingleWriter = true`, `SingleReader = true` und `FullMode = Wait`.

`TryWrite` ist jedoch ausdrücklich nicht-blockierend:

```csharp
return channel.Writer.TryWrite(submission);
```

Bei einer vollen bounded Channel liefert `TryWrite` `false`; `FullMode.Wait` macht
daraus keinen blockierenden Aufruf. Das Verhalten ist technisch konsistent, aber die
Semantik ist eine Drop-on-full-Semantik, nicht Backpressure durch Warten.

`RendererManager` loggt diesen Zustand und verwirft die Submission. Das ist im
aktuellen Code beabsichtigt, weil der Rückgabewert ignoriert wird außer für die
Warnung. Es ist aber nicht mit einer garantierten Render-Semantik vereinbar: Ein
Spiel-Submit kann ohne Fehler an den Game-Code verloren gehen.

Die Queue hat keine Frame-ID, kein Batch-Ende und keine Completion-Antwort. Sie ist
eine Nachrichtenschlange für einzelne Draw-Anforderungen, wird aber im Renderer als
Quelle des aktuellen Frames verwendet.

### Render-Frame-Queue

`RenderThreadRuntime.messages` hat `MessageCapacity = 256` und transportiert sowohl
Frame- als auch Presentation-Nachrichten. `PostFrame` verwendet ebenfalls
`TryWrite`, deshalb bedeutet `FullMode.Wait` auch hier nicht Warten. Wenn die Queue
voll oder geschlossen ist, gibt `PostFrame` `false` zurück.

`EngineLoop.OnRender` wirft bei `false`:

```text
The Render thread frame queue is full or stopping.
```

Das ist kein Vulkan-spezifischer Fehler. Es ist ein normal möglicher
Producer/Consumer-Rückstand. Sobald der Render-Thread wegen einer Descriptor-Exception aus
`Run` fällt, wird die Queue gestoppt und derselbe Pfad liefert danach zwangsläufig
`false`.

### `RenderQueue`

`RenderQueue` ist eine einfache `List<RenderObject>`. Sie ist korrekt als Render-
Thread-lokal, aber sie repräsentiert keinen Frame-Typ. `Clear()` entfernt die
CPU-Objekte nach dem Submit; sie begrenzt weder die Anzahl von Draws pro Frame noch
die native GPU-Lifetime.

### `GraphicsSubmission`

`GraphicsSubmission` ist nur ein abstrakter Record-Typ. Im aktuellen Pfad wird
`RecordingGraphicsSubmission(draws.ToArray())` synchron erstellt und sofort durch den
Presenter in Vulkan ausgeführt. Es gibt keine Submission-ID, keine GPU-completion-
Benachrichtigung und keine Retire-Liste für Ressourcen.

### Queue-Kaskade

```text
Platform OnUpdate
    → Game frame queue
Game thread
    → LatestFrame (overwrite, kein FIFO)
Platform OnRender
    → Render frame queue (max. 256)
Render thread
    → GameRenderSubmissionQueue (max. 8192, einzelne Draw messages)
    → RenderQueue (unbounded List bis zum Drain)
    → eine GraphicsSubmission
    → Vulkan descriptor pool / command buffer / queue
```

Die Kapazitäten begrenzen verschiedene Einheiten. Keine Queue begrenzt die Zahl der
Submissions, die ein einzelnes Vulkan Execute aus dem Render-Drain aufnehmen kann.

## 11. Responsibility Violations

| Type | Current Responsibility | Correct Responsibility | Violation |
|---|---|---|---|
| `RendererManager` | Drains temporal submission queue, creates graphics bindings, creates resource sets, records draw commands through Graphics encoders | Build frame-owned render description and submit it to Graphics | Renderer is coupled to command recording and Graphics object lifetime. |
| `RenderPassContext` | Carries `FrameContext`, `GraphicsPresenter`, `GraphicsCommandEncoder`, `GraphicsRenderEncoder` into Renderer | Renderer-level pass metadata, or an internal Graphics-owned recording context | Exposes and uses Graphics execution objects in Renderer. |
| `GraphicsManager.Submit` | Calls presenter and therefore backend Execute synchronously | Own Graphics device/backend execution boundary | It is more than a neutral submission data adapter; this should be explicit, not hidden. |
| `TextureManager.CreateResourceSet` | Converts every submission's texture map into a new set | Resolve stable material/resource binding identity | Per-submission creation makes cache identity unsuitable. |
| `VulkanDescriptorManager` | Caches descriptor sets by `GraphicsResourceSet` object reference and resets the global pool per Execute | Cache by stable resource identity and retire by GPU frame completion | Native lifetime is tied to incidental object allocation. |
| `GameRenderSubmissionQueue` | Transfers individual draws without frame identity | Transfer complete immutable frame batches | Queue unit and renderer unit differ. |
| `EngineLoop.OnRender` | Treats a failed nonblocking enqueue as fatal Platform failure | Apply defined frame backpressure/coalescing policy at boundary | Normal queue pressure becomes process-level failure. |
| `FrameContextSnapshot` | Represents latest Game frame only | Own or be part of a RenderFrame transfer | Latest-value overwrite is not a frame handoff. |
| `GraphicsResourceSet.Dispose` | Does nothing and does not express native-set retirement | Non-owning reference is valid only with an explicit owner/retirement policy | Neutral object lifecycle and native descriptor lifecycle are disconnected. |
| Worker boundary | Accepts arbitrary `Func` work with no Graphics prohibition | CPU work only, or explicit Render command submission | No general architectural guard prevents future worker GPU access. |

## 12. Root Causes

### PRIMARY

1. **Kein gemeinsames Frame-Modell über Game, Render und Graphics.**
   `FrameContextSnapshot` besitzt `FrameId`; `RenderSubmission` besitzt keine
   Frame-Zuordnung. Der Renderer drainiert daher zeitlich verfügbare Nachrichten
   statt die Submission-Liste eines bestimmten Frames.

2. **`LatestFrame` ersetzt eine echte Frame-Queue.**
   Der Platform-Render-Callback nimmt den letzten verfügbaren Snapshot und kann ihn
   mehrfach posten. Es gibt keine eindeutige 1:1-Beziehung zwischen Game Frame und
   Render Frame.

3. **ResourceSet-Erzeugung ist pro Submission statt pro stabiler Bindungsidentität.**
   `TextureManager.CreateResourceSet` erzeugt immer eine neue `GraphicsResourceSet`-
   Instanz. Der Vulkan-Cache verwendet Referenzidentität. Gleiche Texturen führen
   deshalb bei mehreren Draws zu mehrfachen Descriptor-Allokationen.

4. **DescriptorPool-Limit und Descriptor-Lifetime passen nicht zum tatsächlichen
   Batch.**
   Ein einzelnes Execute kann den Rückstand vieler Game-Takte enthalten. Die 64
   DescriptorSets werden im aktuellen Execute nicht nach sichtbaren eindeutigen
   Materialien, sondern nach neu erzeugten ResourceSet-Objekten verbraucht.

### SECONDARY

1. **`FullMode.Wait` und `TryWrite` beschreiben widersprüchliche Erwartungen.**
   Die Queue wartet nicht; sie meldet bei Vollstand `false`. Renderer-Submissions
   werden verworfen, Render-Frames führen zu einer fatalen Exception.

2. **Queue-Einheiten sind nicht einheitlich.**
   Die Platform-Queue transportiert Render-Frame-Nachrichten, die Game-Queue einzelne
   Draw-Submissions, die RenderQueue Draw-Objekte und Graphics eine gesamte
   Submission. Es gibt keine explizite Batch-Grenze.

3. **Graphics- und Renderer-Verantwortung sind vermischt.**
   Der Renderer erzeugt Graphics-Bindings und benutzt Command-/Render-Encoder direkt.
   Dadurch werden Backend- und Resource-Lifetime für den Renderer sichtbar.

4. **Vulkan-Lifetime ist global statt frame-/retirement-basiert.**
   `DeviceWaitIdle` vor jedem DescriptorPool-Reset macht den aktuellen Pfad zwar
   seriell und vermeidet diesen konkreten Pool-reset-während-GPU-use-Fall, ersetzt
   aber kein explizites Frames-in-Flight-Lifetime-Modell.

5. **Nicht alle Thread-Sicherheitsannahmen sind im Typmodell abgesichert.**
   Vulkan- und Resource-Caches sind normale mutable Dictionaries. Der aktuelle
   Renderpfad verwendet sie serialisiert, aber Worker- oder zukünftige asynchrone
   Resource-Erzeugung wäre damit nicht automatisch sicher.

### CONSEQUENCE

1. `ErrorOutOfPoolMemory` beim DescriptorSet-Allocate.
2. Exception im Render-Thread.
3. `RenderThreadRuntime` speichert den Fehler und beginnt Shutdown.
4. Die Render-Message-Queue wird completed/stopped.
5. `EngineLoop.OnRender` kann keine Frame-Nachricht mehr schreiben.
6. `EngineLoop.OnRender` wirft `The Render thread frame queue is full or stopping.`
7. Der Platform Loop meldet `PLATFORM LOOP FAILURE`.
8. Einzelne Game-Submissions können zusätzlich still verworfen werden, sobald die
   Game-to-Render-Queue voll ist.

## 13. Why It Worked on Only Main Thread

Vor der Multi-Threading-Änderung in Commit `5449c8a5` lief `EngineLoop.OnRender` im
Platform-Callback ungefähr so:

```text
Platform OnRender
    → EnterRole(Render)
    → Lifecycle.Render(snapshot.CreateRenderContext())
    → RendererManager.Render
    → GraphicsManager.Submit
    → Vulkan Execute
    → Rückkehr zum Platform Callback
```

Nach der Änderung ist der entsprechende Pfad:

```text
Platform OnRender
    → PostFrame
    → Rückkehr
Render Thread später
    → Dispatch
    → Lifecycle.Render
```

Im Only-MainThread-Modell wurden folgende Probleme implizit abgeschwächt:

- Producer und Consumer des Renderpfads liefen in derselben synchronen Ausführung.
- Es gab keine zusätzliche Platform-to-Render-Frame-Queue, die voll oder gestoppt sein
  konnte.
- Das `LatestFrame`-Lesen und die Verarbeitung lagen zeitlich unmittelbar zusammen.
- Der Renderer wurde nicht von einem langsameren unabhängigen Render-Thread überholt.
- Ein Game-Thread konnte nicht über viele Platform-Callbacks hinweg Submissions
  erzeugen, während der Renderer noch einen alten Rückstand verarbeitete.
- Queue-Drain und Graphics-Submit lagen praktisch in derselben Callback-Reihenfolge.
- Native Graphics-/Vulkan-Erzeugung, Command-Aufzeichnung und Submit hatten einen
  natürlichen seriellen Order-of-execution.
- Ein globaler Zustand wie Descriptor-Cache, Command-Buffer-Status oder aktuelle
  Swapchain wurde nicht gleichzeitig von getrennten Runtime-Akteuren beobachtet.

Das bedeutet nicht, dass die alte Architektur die richtige langfristige Architektur
war. Sie hat nur die fehlende explizite Synchronisation durch Ausführungsreihenfolge
ersetzt. Der Fehler wurde verborgen, weil der Rückstand nicht unabhängig anwachsen
konnte.

## 14. Why Multi-Threading Exposes Them

Die Ursache-Wirkungs-Kette ist:

1. Platform erzeugt Render-Takte unabhängig vom tatsächlichen Durchsatz des Render-
   Threads.
2. Game und Render besitzen getrennte Ausführung und damit getrennte Fortschritts-
   geschwindigkeiten.
3. Game erzeugt Submissions in einer Queue ohne Frame-Batch-Grenze.
4. Render verarbeitet bei einem Takt den gesamten aktuell sichtbaren Queue-Rückstand.
5. Je länger Render wartet oder je mehr Submit-Aufrufe ein Game Frame produziert,
   desto größer wird ein einzelnes Graphics-Batch.
6. Jede Textur-Submission erzeugt ein neues referenzidentifiziertes ResourceSet.
7. Vulkan sieht deshalb mehr Descriptor-Set-Anforderungen als die Szene logisch
   unterschiedliche Materialbindungen enthält.
8. Der Pool läuft aus. Der Render-Thread beendet sich.
9. Die Folgefehler an Frame Queue und Platform sind Shutdown-/Propagationsfehler,
   nicht die Primärursache.

Multi-Threading erzeugt den Descriptor-Bug nicht aus dem Nichts. Es entfernt die
frühere implizite Synchronisation, durch die Queue-Rückstand, Batch-Größe und
ResourceSet-Neuerzeugung klein genug blieben.

## 15. Required Architectural Corrections

Dies sind Zielkorrekturen, keine Implementierungen oder Workarounds.

1. **Frame Ownership explizit machen.**
   Eine Render-Anforderung muss eine vollständige immutable Frame-Einheit oder eine
   eindeutig zugeordnete Submission mit `FrameId` übertragen. Der Renderer darf nicht
   aus einer zeitlich offenen Einzel-Submission-Queue den aktuellen Frame erraten.

2. **Game Frame und Render Frame definieren.**
   Festlegen, ob ein Game Frame genau einen Render Frame erzeugt, ob Frames coalesced
   werden dürfen und welche Submissions bei Backpressure ersetzt oder blockiert
   werden. Diese Entscheidung muss im Engine-Vertrag stehen, nicht implizit in
   `TryRead`.

3. **Frame Queue und Submission Queue trennen oder bewusst vereinigen.**
   Wenn pro Frame gebatcht wird, sollte die Übergabe eine Frame-Batch-Queue sein.
   Eine zusätzliche Draw-Queue ist nur zulässig, wenn ihre Zuordnung zu einem
   Frame-Batch und ihre Completion explizit ist.

4. **Backpressure als normale Zustandsmaschine behandeln.**
   `TryWrite`-Fehlschlag, Shutdown und tatsächliches Queue-Full müssen unterscheidbar
   sein. Ein normaler Producer/Consumer-Rückstand darf nicht automatisch den Platform
   Loop durch eine Exception beenden. Das darf nicht durch blindes Verwerfen gelöst
   werden; die Render-Semantik muss festlegen, welche Arbeit erhalten bleibt.

5. **ResourceSet-Identity stabilisieren.**
   Material-/Textur-Bindungen müssen anhand stabiler Ressourcen identifiziert und
   wiederverwendet werden. Die Identität darf nicht von einer pro Submission erzeugten
   Wrapper-Instanz abhängen.

6. **Descriptor-Lifetime an GPU-Retirement koppeln.**
   Pool-Reset, DescriptorSet-Wiederverwendung und ResourceSet-Lebensdauer müssen an
   ein abgeschlossenes Frame-in-Flight gekoppelt werden. Ein C#-`queue.Clear()` ist
   dafür nicht ausreichend. `DeviceWaitIdle` ist keine dauerhafte Architektur für
   normale Frame-Verarbeitung.

7. **Renderer/Graphics-Grenze schärfen.**
   Renderer soll Renderabsichten und Renderdaten liefern. Graphics soll entscheiden,
   wie daraus Commands entstehen. `RenderPassContext` sollte keine Presenter- und
   Encoder-Objekte in die Renderer-Schicht bringen, sofern diese nicht ausdrücklich
   als interne Graphics-Ausführungsintegration definiert werden.

8. **GPU-Ressourcen über den Render-Owner verwalten.**
   Game erzeugt logische immutable Daten oder Resource-Requests. Der Render-Thread
   führt GPU-Erzeugung, Aktualisierung und Retirement aus. Mesh-, Texture-, Pipeline-
   und Descriptor-Caches brauchen jeweils eine explizite Owner- und Retirement-
   Policy.

9. **Thread-Konfinierung im Vertrag absichern.**
   Die aktuelle Role-Prüfung in den Modulen ist hilfreich. Sie muss für alle Backend-
   Eintrittspunkte, Resource Creation, Resize, Submit, Dispose und Worker-Ergebnisse
   gelten. Worker dürfen keine Graphics-Objekte direkt mutieren oder disposen.

10. **Shutdown als geordnete Ownership-Übergabe behandeln.**
    Erst dürfen keine neuen Game-/Platform-Aufträge mehr akzeptiert werden, dann muss
    der Render-Consumer seine angenommenen Frames abarbeiten oder definiert verwerfen,
    danach darf der Render-Owner Vulkan-Ressourcen freigeben. Fehlerpropagation muss
    den ursprünglichen Renderfehler bewahren, ohne den Platform-Callback durch einen
    erwartbaren Queue-Zustand irreführend zu ersetzen.

## 16. Non-Goals

Diese Analyse schlägt ausdrücklich nicht vor:

- `MaxSets` oder `CombinedImageSampler` blind zu erhöhen.
- Queue-Kapazitäten blind zu vergrößern.
- `Task.Delay`, `Thread.Sleep` oder zufälliges Timing einzubauen.
- Locks ohne Ownership-Modell überall einzuführen.
- Vulkan neu zu initialisieren.
- Den Descriptor-Cache ersatzlos zu entfernen.
- Multi-Threading zu deaktivieren oder Rendering auf den Main-/Platform-Thread
  zurückzuverlegen.
- Exceptions zu verschlucken.
- Submissions lediglich zu verwerfen, um die Symptome zu verstecken.
- Worker Threads in den Renderpfad einzubeziehen.

## Schlussfolgerung

Das Rendering funktioniert im Single-Thread-Modell, weil dort die Ausführungsreihenfolge
die fehlenden Verträge ersetzt: Ein Render-Takt verarbeitet unmittelbar den gerade
verfügbaren Zustand und kehrt erst nach Graphics-/Vulkan-Ausführung zurück. Nach der
Trennung von Platform, Game und Render bleiben diese Verträge jedoch implizit.

Die zentrale Korrektur ist daher nicht ein größerer Vulkan-Pool, sondern ein explizites
Modell für:

```text
Frame identity
Submission ownership
Render-thread ownership
Resource identity
GPU retirement
Queue backpressure
```

Erst wenn diese sechs Lebensdauern definiert und durch die Schichten eingehalten
werden, kann der Game-Entwickler zuverlässig von Threading-, Command-, Descriptor-,
Swapchain- und Vulkan-Details entkoppelt bleiben.
