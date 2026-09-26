# TKingEngine Render / Graphics Failure Analysis - Phase 10

**Status:** Analyse abgeschlossen; keine Codeänderung in dieser Analysephase  
**Scope:** Renderer-/Graphics-/Vulkan-Descriptor-Pfad. Es wurden keine Dateien aus `RendererModule` oder `TKingEngine.Graphics` verändert.

## 1. Executive Summary

Der primäre Fehler ist kein Platform-Thread- oder RenderThreadRuntime-Startfehler. Game und Render erreichen den eigentlichen Renderpfad.

Der konkrete Fehler entsteht in dieser Kette:

```text
RendererManager.Render
  -> liest alle verfügbaren GameRenderSubmissionQueue-Einträge
  -> erzeugt für jede Submission ein neues GraphicsResourceSet
  -> TextureManager.CreateResourceSet erzeugt ein neues Set-Objekt
  -> VulkanRenderer.Execute verarbeitet mehrere Draws in einem GraphicsSubmission
  -> VulkanDescriptorManager.GetOrCreate erhält je Set-Objekt einen neuen Cache-Key
  -> vkAllocateDescriptorSets
  -> DescriptorPool erschöpft sich nach maximal 64 Sets
  -> VK_ERROR_OUT_OF_POOL_MEMORY
```

Die zentrale Ursache ist die Kombination aus:

1. `VulkanDescriptorManager` besitzt pro VulkanContext einen DescriptorPool mit `MaxSets = 64` und 64 `CombinedImageSampler`-Descriptors.
2. `VulkanRenderer.Execute` setzt den Pool einmal am Beginn eines Render-Aufrufs zurück und leert den Descriptor-Cache.
3. `RendererManager.Render` leert die komplette ausstehende Submission-Queue in einem Render-Aufruf, statt sie auf eine einzelne aktuelle Frame-Semantik zu begrenzen.
4. `TextureManager.CreateResourceSet` erzeugt bei jedem Aufruf ein neues `GraphicsResourceSet`-Objekt, auch wenn die enthaltenen Vulkan-Texturressourcen identisch sind.
5. `VulkanDescriptorManager` cached nach `GraphicsResourceSet`-Objektidentität. Neue Set-Instanzen führen deshalb zu neuen Descriptor-Set-Allokationen.

`VK_ERROR_OUT_OF_POOL_MEMORY` ist in diesem Code daher am stärksten als **A - Pool capacity too small im Verhältnis zur Allokationsmenge pro Pool-Lifetime** und **G - ResourceSet identity/cache bug** zu klassifizieren. Es gibt zusätzlich einen **D - Missing descriptor reuse/cache**-Befund.

Es gibt keinen Nachweis für einen Descriptor-Leak über mehrere `VulkanRenderer.Execute`-Aufrufe, weil `descriptorManager.Reset()` den Pool vor jedem Execute zurücksetzt und `descriptorSets.Clear()` ausführt. Die Erschöpfung kann jedoch innerhalb eines einzigen Execute-Aufrufs eintreten, wenn mehr als 64 unterschiedliche `GraphicsResourceSet`-Instanzen verarbeitet werden.

Der spätere Fehler:

```text
Render frame queue write failed/full/stopped
PLATFORM LOOP FAILURE
```

ist ein Folgefehler. Render hat vorher bereits wegen Vulkan beendet und Root-Cancellation ausgelöst. Platform versucht danach weitere Render-Frames zu posten und erhält eine gestoppte/abgelehnte Render-Grenze.

## 2. Render Frame Pipeline

### 2.1 Vollständiger aktueller Call-/Ownership-Flow

```text
RenderThreadRuntime.Run
  -> Dispatch(RenderMessage.Frame)
  -> EngineLifecycle.Render(frameContext)
  -> RendererManager.Render(frameContext)
       -> submissions.TryRead(RenderSubmission) [Render consumes Game data]
       -> MeshManager.CreateBinding(submission.Mesh)
       -> TextureManager.CreateResourceSet(submission.Textures)
       -> Renderer RenderQueue.Enqueue(binding, model)
       -> GraphicsManager.TryGetPresenter()
       -> GraphicsManager.CreateCommandEncoder()
       -> commands.BeginRender(presenter)
       -> RenderQueue.Objects -> GraphicsDrawCommand
       -> GraphicsRenderEncoder.Draw(command)
       -> graphics.Submit(commands.Finish())
  -> GraphicsManager.Submit(GraphicsSubmission)
  -> VulkanPresenter.Present(GraphicsSubmission)
  -> VulkanContext.Execute(GraphicsSubmission)
  -> VulkanRenderer.Execute(GraphicsSubmission)
       -> descriptorManager.Reset()
       -> Acquire
       -> Record
       -> descriptorManager.GetOrCreate(GraphicsResourceSet)
       -> vkAllocateDescriptorSets
       -> QueueSubmit
       -> QueuePresent
```

### 2.2 Ownership

| Stage | Owner | Thread |
|---|---|---|
| Game Render submission creation | RendererModule/Game facade | Game |
| Submission queue | Game producer / Render consumer boundary | Game -> Render |
| RenderQueue | RendererManager | Render |
| GraphicsManager | GraphicsModule | Render |
| VulkanContext | Vulkan Graphics backend | Render |
| DescriptorManager/Pool/Sets | VulkanContext/Vulkan backend | Render |
| Vulkan command recording/submission | VulkanRenderer | Render |

No resource ownership violation is shown in this path: GraphicsManager Role checks Render and RendererManager.Render requires Render. The failure is resource allocation/cache semantics inside the Render owner.

## 3. GraphicsSubmission Analysis

`GraphicsSubmission` is an abstract backend-neutral graphics command submission:

```csharp
internal abstract record class GraphicsSubmission;
```

The concrete active type is `RecordingGraphicsSubmission`, created by `RecordingGraphicsCommandEncoder.Finish()`:

```csharp
new RecordingGraphicsSubmission(draws.ToArray())
```

The `GraphicsSubmission` is created on Render by the Graphics command encoder after `RendererManager` has converted its `RenderQueue.Objects` into `GraphicsDrawCommand` values.

The original Game-side `RenderSubmission` is a different type:

```csharp
internal sealed record RenderSubmission(
    MeshData Mesh,
    string ShaderPath,
    IReadOnlyDictionary<string, TextureRenderData> Textures,
    Mat4x4<float> Model);
```

It is created by `RendererManager.Enqueue` on Game and transferred through `GameRenderSubmissionQueue`. It is not the same object as `GraphicsSubmission`.

## 4. GraphicsResourceSet Analysis

### 4.1 Creation

`RendererManager.Render` calls the attached `materialResourceSetFactory` for every queued `RenderSubmission` with textures:

```text
RendererManager.Render
  -> TextureManager.CreateResourceSet(submission.Textures)
```

`TextureManager.CreateResourceSet`:

1. Requires `ThreadRole.Render`.
2. Looks up the logical `TextureData` from each `TextureRenderData`.
3. Creates GPU resources if missing.
4. Builds a new `Dictionary<string, GraphicsTextureResource>`.
5. Returns `new GraphicsResourceSet(device, resourcesBySlot)`.

The method returns a new `GraphicsResourceSet` for each invocation. No module-level `GraphicsResourceSet` cache was found in the inspected path.

### 4.2 ResourceSet identity

`GraphicsResourceSet` is:

```csharp
internal sealed class GraphicsResourceSet : IDisposable
```

It does not override equality or hashing. Its dictionary identity is therefore reference identity. Two sets with identical:

```text
Device
Layout
Textures["Albedo"]
```

are still different cache keys if created as separate objects.

### 4.3 ResourceSet lifetime

`GraphicsResourceSet.Dispose()` does not destroy GPU resources. Its own comment states that `TextureManager` owns the referenced image, view and sampler. The ResourceSet is a non-owning binding description.

The current code does not retain a stable ResourceSet instance across Game Render submissions. This makes the ResourceSet a short-lived per-submission wrapper rather than a stable material/binding identity.

## 5. Descriptor Pool Analysis

### 5.1 Exact creation site

File:

```text
TKingEngine.Graphics/API/SilkNet/Vulkan/VkResource/VkDescriptor/VulkanDescriptorManager.cs
```

Constructor:

```csharp
private const uint MaxDescriptorSets = 64;
```

The pool size is:

```csharp
DescriptorPoolSize poolSize = new()
{
    Type = DescriptorType.CombinedImageSampler,
    DescriptorCount = MaxDescriptorSets
};
```

The pool create info is:

```csharp
DescriptorPoolCreateInfo poolInfo = new()
{
    SType = StructureType.DescriptorPoolCreateInfo,
    MaxSets = MaxDescriptorSets,
    PoolSizeCount = 1,
    PPoolSizes = &poolSize
};
```

### 5.2 Exact pool properties

| Property | Current value |
|---|---|
| `MaxSets` | `64` |
| Descriptor type | `CombinedImageSampler` |
| Descriptor count | `64` |
| Pool flags | `0` |
| Pool count | one pool per `VulkanDescriptorManager`/`VulkanContext` |
| Pool owner | `VulkanDescriptorManager`, owned by `VulkanContext` |
| Pool thread | Render, by Graphics/Vulkan lifecycle |
| Pool creation | VulkanContext constructor |
| Pool reset | `VulkanDescriptorManager.Reset()` |
| Pool destruction | `VulkanDescriptorManager.Dispose()` via VulkanContext disposal |

### 5.3 Pool lifetime

The pool is created once during VulkanContext construction and survives for the backend/context lifetime. It is not created per frame and not created per material.

At the start of every `VulkanRenderer.Execute`:

```csharp
vkApi.DeviceWaitIdle(vkDevice);
descriptorManager.Reset();
```

`Reset()` calls `vkResetDescriptorPool` and clears the managed `descriptorSets` dictionary.

Therefore the logical pool lifetime is:

```text
VulkanContext creation
  -> one DescriptorPool
  -> many VulkanRenderer.Execute calls
  -> Reset before every Execute
  -> Dispose at VulkanContext shutdown
```

## 6. Descriptor Allocation Analysis

### 6.1 Allocation site

File:

```text
VulkanDescriptorManager.cs
```

Method:

```csharp
GetOrCreate(GraphicsResourceSet resources)
```

The cache lookup is:

```csharp
if (descriptorSets.TryGetValue(resources, out DescriptorSet descriptorSet))
    return descriptorSet;
```

The allocation uses:

```csharp
DescriptorSetLayout layout = Layout;
DescriptorSetAllocateInfo allocationInfo = new()
{
    SType = StructureType.DescriptorSetAllocateInfo,
    DescriptorPool = Pool,
    DescriptorSetCount = 1,
    PSetLayouts = &layout
};

vkApi.AllocateDescriptorSets(vkDevice, &allocationInfo, out descriptorSet)
```

### 6.2 Per-allocation properties

| Property | Current behavior |
|---|---|
| Pool | one global pool for the VulkanContext |
| Layout | one `DescriptorSetLayout` with binding 0 |
| Set count per allocation | `1` |
| Descriptor type | one `CombinedImageSampler` |
| Binding | binding 0, Fragment shader stage |
| Resource source | `GraphicsResourceSet.Textures["Albedo"]` |
| Cache key | `GraphicsResourceSet` object reference/equality |
| Allocation thread | Render |
| Free call | no individual `vkFreeDescriptorSets` |
| Reclamation | pool reset before next `Execute` |

The Vulkan call itself is not requesting multiple sets at once. `ErrorOutOfPoolMemory` means the pool can no longer satisfy the one-set allocation because its set count or descriptor count has been consumed within the current pool interval.

## 7. Descriptor Cache Analysis

### 7.1 Intended cache behavior

`GetOrCreate()` is clearly intended to reuse a descriptor set when the same `GraphicsResourceSet` object is passed again during one `VulkanRenderer.Execute` call.

### 7.2 Actual cache behavior

The active path creates a new ResourceSet for every queued `RenderSubmission`:

```text
RenderSubmission A
  -> TextureManager.CreateResourceSet
  -> GraphicsResourceSet A
  -> GetOrCreate(A)
  -> allocate DescriptorSet A

RenderSubmission B
  -> TextureManager.CreateResourceSet
  -> GraphicsResourceSet B
  -> GetOrCreate(B)
  -> allocate DescriptorSet B
```

Even if A and B contain the same `VulkanImageView` and `VulkanSampler`, A and B are different reference objects. The dictionary key does not compare their contents.

### 7.3 Frame-by-frame consequence

The actual pattern can be:

```text
Render Execute N
  -> descriptorManager.Reset()
  -> queue contains many historical/current submissions
  -> one new GraphicsResourceSet per submission
  -> one descriptor set per distinct ResourceSet instance
  -> pool reaches MaxSets=64
  -> ErrorOutOfPoolMemory
```

If exactly one stable submission is processed per Execute, the pool reset would prevent accumulation across Execute calls. The observed failure therefore strongly indicates that more than 64 cache-miss ResourceSets are processed inside one Execute interval, or that another path allocates the same pool. The inspected code identifies the first mechanism concretely.

## 8. Renderer Queue Batching

`RendererManager.Render` drains the entire `GameRenderSubmissionQueue`:

```csharp
while (submissions.TryRead(out RenderSubmission? submission))
{
    ...
    queue.Enqueue(binding, submission.Model);
}
```

The queue is not limited to one Game frame. There is no frame ID in `RenderSubmission`, no explicit frame boundary marker and no per-frame submission limit in this path.

The Renderer then creates one Graphics command submission containing all accumulated `RenderQueue.Objects` for that Render invocation.

This creates a direct relationship:

```text
Game produces faster than Render consumes
  -> Render submission queue accumulates
  -> one Render invocation drains many submissions
  -> each textured submission creates a new ResourceSet
  -> descriptor allocation count is proportional to backlog size
```

This explains why the descriptor pool can exhaust even though it is reset before every Vulkan Execute.

## 9. Frames-in-Flight Analysis

`VulkanSynchronization` creates three frames in flight. `VulkanRenderer` uses `currentFrame` modulo `MaxFramesInFlight` for:

- in-flight fence,
- image-available semaphore,
- render-finished semaphore,
- command buffer index.

However, DescriptorPool lifetime is not split into three frame pools. Instead:

```text
VulkanRenderer.Execute
  -> vkDeviceWaitIdle
  -> reset one global DescriptorPool
  -> allocate descriptor sets during this Execute
```

This is conservative with respect to GPU usage because `DeviceWaitIdle` waits for all GPU work before reset. It is not a conventional three-frame descriptor-pool design. The `frames in flight = 3` value therefore does not increase the descriptor pool capacity directly, but it also does not provide per-frame descriptor reuse.

### Resource lifetime result

| Resource | Lifetime/ownership |
|---|---|
| DescriptorPool | VulkanContext lifetime, Render-owned |
| DescriptorSet | until pool reset, no individual free |
| GraphicsResourceSet | per RenderSubmission wrapper, non-owning |
| VulkanImage/View/Sampler | TextureManager/GPU resource lifetime |
| CommandBuffer | device/command pool lifetime, indexed by current frame |
| Fence/Semaphores | VulkanSynchronization lifetime, indexed by current frame |
| GraphicsSubmission | one command encoding operation, consumed by Presenter/VulkanContext |

There is no evidence that a DescriptorSet is used after `vkDeviceWaitIdle` returns and the pool resets. The failure is capacity/identity within one execution interval, not an obvious use-after-reset race.

## 10. Vulkan Error Classification

The Vulkan allocation result is:

```text
ErrorOutOfPoolMemory
```

It is distinct from:

```text
ErrorFragmentedPool
```

The code checks only `result != Result.Success` and wraps the result in `InvalidOperationException`; it does not inspect or log pool usage counters.

Based on the pool creation code:

- `MaxSets = 64` limits the number of descriptor sets.
- `DescriptorCount = 64` limits combined image sampler descriptors.
- Every layout contains one combined image sampler binding.
- Every allocation requests exactly one set.

The inspected code is sufficient to prove that the pool has a hard limit of 64 one-sampler sets. It is not sufficient to prove from the Vulkan result alone whether the exact exhausted sub-limit is `MaxSets` or the combined sampler descriptor count, because both are configured to the same value and no usage telemetry is emitted.

Classification:

```text
Pool capacity too small for current per-execute allocation volume: CONFIRMED
Descriptor count/set count miscalculation: CONFIRMED as a capacity contract gap
Descriptor leak across pool resets: NOT CONFIRMED
Missing descriptor reuse/cache: CONFIRMED
Incorrect frame lifetime: NOT CONFIRMED as a use-after-free/reset
Incorrect pool lifetime: PARTIAL; one global reset pool is safe only because DeviceWaitIdle is used
ResourceSet identity/cache bug: CONFIRMED
Thread ownership violation: NOT FOUND in inspected Render/Graphics calls
Unknown: exact Vulkan sub-limit exhausted is UNKNOWN without usage counters, but both limits are 64
```

## 11. RenderModule vs GraphicsModule Boundary

### RendererModule / RendererManager

Owns:

- logical render submissions,
- Game-to-Render submission boundary,
- conversion from Mesh/Texture domain data into Graphics bindings,
- RenderQueue and draw intent.

It does not directly call Vulkan. It calls neutral `IGraphicsManager` and neutral Graphics command interfaces.

### GraphicsModule / GraphicsManager

Owns:

- graphics backend binding,
- Render-affine GraphicsManager lifecycle,
- command encoder creation,
- presenter access,
- Graphics submission handoff,
- Render-affine resize/disposal.

It does not allocate descriptor sets directly in the inspected code.

### `TKingEngine.Graphics`

Owns neutral graphics contracts and command/submission abstractions:

- `GraphicsSubmission`,
- command encoders,
- render encoders,
- resource/binding values,
- device/presenter abstractions.

### Vulkan backend

Owns:

- VulkanContext,
- VulkanRenderer,
- DescriptorManager,
- DescriptorPool/DescriptorSet allocation,
- Vulkan device, swapchain, synchronization and native GPU resources.

The boundary is generally respected. Descriptor pool management is correctly located in the Vulkan backend, not RendererModule. The failure arises from the interaction between RendererManager's submission batching and VulkanDescriptorManager's ResourceSet-identity cache.

## 12. Thread Ownership

The inspected Render/Graphics path uses Render affinity consistently:

- `RendererManager.Render` requires Render.
- `GraphicsManager.Initialize`, `TryGetPresenter`, `CreateCommandEncoder`, `Submit` and `Dispose` require Render.
- `TextureManager.CreateResourceSet` requires Render.
- `VulkanContext` is initialized through Render lifecycle.
- `VulkanRenderer.Execute` is invoked by Render lifecycle.

No direct Platform/Game access to `VulkanDescriptorManager`, `VulkanContext`, DescriptorPool or DescriptorSets was found.

Classification:

```text
RESOURCE OWNERSHIP VIOLATION: NOT FOUND
```

The error is a Render-owned resource allocation failure, not evidence that the wrong CPU thread owns the descriptor pool.

## 13. Failure Chain

### Primary failure

```text
RenderThreadRuntime.Dispatch(Frame)
  -> EngineLifecycle.Render
  -> RendererManager.Render
  -> RendererManager drains accumulated submissions
  -> TextureManager.CreateResourceSet creates distinct wrapper objects
  -> VulkanDescriptorManager.GetOrCreate cache misses
  -> vkAllocateDescriptorSets
  -> ErrorOutOfPoolMemory
  -> RenderThreadRuntime catches and stores failure
  -> Render failure logs and BeginShutdown
```

### Secondary failure

```text
Root cancellation / Render stopped
  -> Platform continues/receives another Render callback
  -> RenderThreadRuntime.PostFrame returns false
  -> EngineLoop.OnRender throws "Render thread frame queue is full or stopping"
  -> Platform loop failure log
```

### Shutdown consequences

```text
Render failure
  -> Render resource disposal
  -> Platform failure/close handling
  -> Game/Worker stop and joins
  -> Renderer/Texture/Mesh/Graphics disposal
  -> VulkanContext disposal
```

The Platform queue failure is therefore a consequence of the prior Render failure, not the primary descriptor-pool cause.

## 14. Root Cause Classification

### A - Pool capacity too small

**Confirmed.** The pool permits at most 64 sets and 64 combined image sampler descriptors per reset interval. The Renderer can submit more than 64 cache-miss ResourceSets in one interval.

### B - Descriptor count miscalculation

**Confirmed as a contract gap.** Pool capacity is fixed at 64 without being derived from the maximum number of textured submissions that one `RendererManager.Render` call can drain.

### C - Descriptor leak

**Not confirmed across frames.** The pool is reset and the managed cache is cleared before each `VulkanRenderer.Execute`. Within one Execute interval, descriptor sets are intentionally retained until the next reset.

### D - Missing descriptor reuse/cache

**Confirmed.** New `GraphicsResourceSet` wrapper instances defeat the reference-keyed cache even when the underlying GPU resources are identical.

### E - Incorrect frame lifetime

**Partially implicated.** The descriptor pool reset uses `DeviceWaitIdle`, so use-after-reset is not shown. However, the Render boundary batches historical submissions into one Vulkan Execute, which makes the effective descriptor lifetime larger than one logical Game frame.

### F - Incorrect pool lifetime

**Not primarily.** One global pool per VulkanContext is technically valid with full device idle before reset, but it couples all submissions in an Execute interval to one hard capacity.

### G - ResourceSet identity/cache bug

**Confirmed.** `GraphicsResourceSet` is a normal sealed class with reference identity; `TextureManager.CreateResourceSet` returns a new instance each call; `VulkanDescriptorManager` uses the object as a dictionary key.

### H - Thread ownership violation

**Not found.** The allocation occurs on Render, and the Graphics/Vulkan calls are Render-affine.

### I - Unknown / insufficient evidence

The exact Vulkan internal sub-limit cannot be distinguished between `MaxSets` and descriptor-type count because both are configured to 64 and no allocation counters exist. The allocation-volume cause is nevertheless established by the code path.

## 15. Minimaler Fix - Description Only

No fix is implemented here.

The minimal correction must address the actual allocation volume and identity semantics, not merely enlarge the pool.

Required decision points:

1. Decide whether `RenderSubmission` entries are all required within one Render frame or whether stale submissions may be coalesced/dropped.
2. Define stable ResourceSet identity for identical texture/sampler bindings.
3. Make descriptor reuse key on stable binding/resource identity rather than the per-submission wrapper object, or cache ResourceSets at the owning module level.
4. Ensure the chosen cache lifetime matches DescriptorPool reset lifetime.
5. Derive pool capacity from the maximum descriptor allocations that can occur before reset, or use an explicit per-frame/persistent pool policy.

The affected primary locations would be:

- `RendererManager.Render` for submission batching semantics.
- `TextureManager.CreateResourceSet` for ResourceSet identity/cache policy.
- `VulkanDescriptorManager.GetOrCreate` for descriptor cache key/lifetime.
- `VulkanDescriptorManager` constructor for a capacity contract derived from the selected policy.

Simply changing `MaxDescriptorSets = 64` to a very large value would hide the unbounded allocation relationship and is not a sufficient architectural fix.

## 16. Architecture Fix - Description Only

The architectural correction is to make these contracts explicit:

```text
Game Render submission
    -> contains stable material/texture binding identity

Renderer
    -> defines logical frame/submission batching policy

Texture/Graphics resource owner
    -> owns stable GPU binding/resource identity

Vulkan DescriptorManager
    -> maps stable binding identity to descriptor sets
    -> owns descriptor pool lifetime
    -> resets/frees only according to the GPU lifetime contract
```

The current code mixes three lifetimes:

```text
Game submission lifetime
GraphicsResourceSet wrapper lifetime
Vulkan DescriptorSet lifetime
```

The fix must explicitly map them rather than assuming object reference identity is sufficient.

## 17. Not To Touch

The following areas are not primary causes in this analysis and should not be changed as part of the descriptor-pool fix:

- `WorkerPool`, unless a direct Worker failure is independently observed.
- `GameThreadRuntime`, unless a direct submission-production/lifetime contract requires it.
- `RenderThreadRuntime`, except for existing failure/queue consequence handling.
- `EngineLifecycle`, because it correctly dispatches Render on Render.
- Platform Window/Input boundaries.
- EventBus.
- Vulkan synchronization primitives solely to mask descriptor allocation.
- Global locks or arbitrary queue replacement.

## 18. Final Answer

### Why does the first Render frame reach Vulkan but fail at descriptor allocation?

Because the first Render execution drains a backlog of Game Render submissions. Each textured submission creates a new `GraphicsResourceSet`. The DescriptorManager cache uses those wrapper objects as reference keys, so identical underlying texture resources do not reuse descriptor sets. The one DescriptorPool has capacity for only 64 sets and 64 combined image sampler descriptors before reset. More than 64 cache misses in that single Execute interval cause `VK_ERROR_OUT_OF_POOL_MEMORY`.

### Where is the problem?

It is not primarily in thread startup or Thread Ownership.

It is an interaction between:

```text
RendererManager submission batching
    + TextureManager ResourceSet creation/identity
    + VulkanDescriptorManager reference-keyed cache
    + DescriptorPool capacity contract
```

The DescriptorManager is located in the correct Vulkan/Graphics layer, but its cache key and pool capacity do not match the actual Render submission batching semantics.

### Primary / secondary result

```text
PRIMARY:
Descriptor pool exhausted by multiple per-submission cache misses within one Execute interval.

SECONDARY:
Render thread fails and signals cancellation.

TERTIARY:
Platform attempts another Render queue write, receives stopped/full, and reports Platform loop failure.
```

No code was changed during this analysis phase.
