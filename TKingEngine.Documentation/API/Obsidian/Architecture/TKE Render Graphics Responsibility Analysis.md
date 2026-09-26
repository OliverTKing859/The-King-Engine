# TKE Render / Graphics Responsibility Analysis

**Status:** Phase 1 Analyse abgeschlossen; keine Codeänderung und kein Refactoring durchgeführt  
**Scope:** Renderer Module, Graphics Module/Layer, Graphics Backend, Vulkan Backend, Render lifecycle and direct data/queue dependencies. `RendererModule` and `TKE.Graphics` were inspected but not modified.

## 1. Executive Summary

The current public Game API is already appropriately small:

```text
CyAGame
  -> IRenderer.Submit(mesh, material, transform)
```

The active implementation separates the major layers partially:

```text
Game
  -> RendererFacade / IRendererManager
  -> GameRenderSubmissionQueue
  -> RendererManager
  -> GraphicsManager
  -> GraphicsPresenter / GraphicsCommandEncoder
  -> VulkanPresenter
  -> VulkanContext
  -> VulkanRenderer
```

The main architectural issue is not that Game directly knows Vulkan. It does not. The issue is that the boundaries between **Renderer-level frame intent** and **Graphics-level resource binding/execution** are currently crossed inside `RendererManager.Render`.

The current Renderer Manager performs all of the following in one method:

- consumes Game-facing `RenderSubmission` values,
- captures Mesh/Texture data through module-provided factories,
- creates Graphics `GraphicsBinding` values,
- creates `GraphicsResourceSet` values,
- owns a Renderer `RenderQueue`,
- creates a Graphics command encoder,
- creates a Graphics render encoder,
- creates `RenderPassContext`,
- builds `GraphicsDrawCommand` values,
- submits a `GraphicsSubmission` to GraphicsManager.

The current `RenderPassContext` is an especially clear layer leak: it lives in `TKingEngine.Modules.Renderer`, but contains `GraphicsPresenter`, `GraphicsCommandEncoder` and `GraphicsRenderEncoder` from `TKE.Graphics`.

The current descriptor failure is a downstream symptom of this mixed boundary:

```text
RendererManager drains all pending RenderSubmissions
  -> creates one new GraphicsResourceSet per submission
  -> GraphicsResourceSet reference identity differs for identical resources
  -> Vulkan descriptor cache misses
  -> one DescriptorPool is exhausted within one Execute interval
```

The first architectural correction should therefore clarify ownership and frame boundaries. It should not begin by increasing `MaxSets` or adding a cache without defining ResourceSet identity and lifetime.

## 2. Current Architecture

### 2.1 Game API

`TKingEngine.API.Module.Renderer.IRenderer` exposes only:

```csharp
void Submit(IMesh mesh, IMaterial material);
void Submit(IMesh mesh, IMaterial material, Mat4x4<float> model);
```

The API does not expose:

- `RenderSubmission`,
- `RenderQueue`,
- `GraphicsSubmission`,
- `GraphicsResourceSet`,
- command encoders,
- Vulkan or DescriptorPool types.

This is aligned with the target architecture.

### 2.2 Renderer Module

`RendererFacade` delegates the public API to `IRendererManager.Enqueue`.

`RendererManager` owns:

- `RenderQueue queue`;
- `GameRenderSubmissionQueue submissions`;
- Game-side `Enqueue` capture;
- Render-side `Render` processing;
- Renderer-to-Graphics factory delegates;
- Renderer disposal.

`RenderSubmission` contains:

```text
MeshData
ShaderPath
IReadOnlyDictionary<string, TextureRenderData>
Model transform
```

It is a Renderer-level intent object, not a Vulkan submission object.

`RenderQueue` stores:

```text
GraphicsBinding
Model transform
```

This is already a Graphics-facing binding queue rather than a pure `RenderSubmission` queue. That is a boundary mixing point.

### 2.3 Graphics Module

`GraphicsManager` owns the active `GraphicsBackend`, `GraphicsDevice`, `GraphicsPresenter`, current extent and Graphics lifecycle. It:

- initializes the backend,
- returns device/presenter abstractions,
- creates command encoders,
- submits `GraphicsSubmission`,
- resizes the presenter,
- disposes the backend.

Its public internal manager contract is Render-affine.

### 2.4 TKE.Graphics

The Graphics layer provides neutral types:

- `GraphicsSubmission`;
- `RecordingGraphicsSubmission`;
- `GraphicsCommandEncoder`;
- `GraphicsRenderEncoder`;
- `GraphicsDrawCommand`;
- `GraphicsBinding`;
- `GraphicsBufferBinding`;
- `GraphicsResourceSet`;
- `GraphicsPresenter`;
- `GraphicsDevice`.

These types do not reference CyAGame or gameplay. They are intended to be backend-neutral, although some current contracts still carry a high amount of backend-facing detail.

### 2.5 Graphics Backend and Vulkan

`GraphicsBackendResolver` selects `VulkanBackend`. `VulkanBackend` creates/owns `VulkanContext`. `VulkanContext` creates:

- Vulkan device context,
- surface,
- physical/logical device,
- presenter,
- swapchain,
- synchronization,
- descriptor manager,
- Vulkan renderer.

`VulkanRenderer` consumes `RecordingGraphicsSubmission`, records Vulkan commands and calls descriptor allocation through `VulkanDescriptorManager`.

## 3. Current Render Frame Pipeline

```text
CyAGame.Update [Game]
  -> IRenderer.Submit
  -> RendererFacade.Submit
  -> RendererManager.Enqueue [Game]
  -> RenderSubmission
  -> GameRenderSubmissionQueue.TryWrite [Game -> Render]

RenderThreadRuntime
  -> EngineLifecycle.Render [Render]
  -> RendererManager.Render [Render]
  -> GameRenderSubmissionQueue.TryRead
  -> MeshManager.CreateBinding
  -> TextureManager.CreateResourceSet
  -> GraphicsBinding / GraphicsResourceSet
  -> Renderer RenderQueue.Enqueue
  -> GraphicsManager.TryGetPresenter
  -> GraphicsManager.CreateCommandEncoder
  -> RenderPassContext
  -> GraphicsDrawCommand
  -> GraphicsCommandEncoder.Finish
  -> RecordingGraphicsSubmission
  -> GraphicsManager.Submit
  -> VulkanPresenter.Present
  -> VulkanContext.Execute
  -> VulkanRenderer.Execute
  -> VulkanDescriptorManager.GetOrCreate
  -> Vulkan command recording / submit / present
```

## 4. Responsibility Matrix

| Type | Current location | Current responsibility | Target location | Target responsibility |
|---|---|---|---|---|
| `IRenderer` | API Renderer | public Game render intent | API Renderer | unchanged public intent contract |
| `RendererFacade` | Modules Renderer | forwards public intent | Renderer Module | API adapter |
| `RendererManager` | Modules Renderer | enqueue, capture, queue, Graphics command orchestration | Renderer Module | Renderer frame processing and Graphics handoff |
| `RenderSubmission` | Modules Renderer | Game-object render intent | Renderer Module | unchanged intent data |
| `GameRenderSubmissionQueue` | Modules Renderer Manager | Game-to-Render transport | Core/Renderer boundary or Renderer internal boundary | explicit transport, not Graphics ownership |
| `RenderQueue` | Modules Renderer | stores `GraphicsBinding` and transforms | Renderer Module | stores Renderer-level render items; avoid direct Graphics ownership where possible |
| `RenderObject` | Modules Renderer | binding + transform | Renderer Module | Renderer render item, target payload must be decided |
| `RenderPassContext` | Modules Renderer | Frame + Graphics presenter/encoders | likely Graphics or remove | Graphics recording context, not Renderer domain |
| `GraphicsSubmission` | TKE.Graphics | abstract command submission | TKE.Graphics | unchanged Graphics-level submission |
| `RecordingGraphicsSubmission` | TKE.Graphics | draw command collection | TKE.Graphics | backend-neutral Graphics recording result |
| `GraphicsDrawCommand` | TKE.Graphics | binding + matrices + draw counts | TKE.Graphics | Graphics draw command |
| `GraphicsBinding` | TKE.Graphics | backend-neutral resource binding | TKE.Graphics | Graphics binding abstraction |
| `GraphicsResourceSet` | TKE.Graphics | non-owning texture/resource references | TKE.Graphics | stable Graphics resource identity/binding contract |
| `GraphicsManager` | Modules Graphics | backend/device/presenter lifecycle | Graphics Module | Graphics domain coordinator |
| `IGraphicsManager` | Modules Graphics | Render-affine Graphics entry point | Graphics Module | module-facing Graphics contract |
| `GraphicsBackendBinding` | Modules Graphics | attaches backend and shader source | Graphics composition boundary | backend preparation adapter |
| `IGraphicsBackendResolver` | TKE.Graphics | resolves configured backend | Graphics Backend layer | backend selection |
| `VulkanBackend` | TKE.Graphics Vulkan | concrete backend lifetime | Vulkan backend | unchanged |
| `VulkanContext` | TKE.Graphics Vulkan | Vulkan subsystem composition | Vulkan backend | unchanged |
| `VulkanRenderer` | TKE.Graphics Vulkan | Vulkan frame execution | Vulkan backend | unchanged |
| `VulkanDescriptorManager` | TKE.Graphics Vulkan | DescriptorPool/DescriptorSet management | Vulkan backend | unchanged responsibility, lifetime contract needs correction later |

## 5. Game Responsibility

Game owns:

- meshes/materials selected for the current gameplay frame,
- transform values,
- the call to `IRenderer.Submit`.

Game does not own:

- `RenderSubmission` construction details,
- GameRenderSubmissionQueue,
- `RenderQueue`,
- `GraphicsBinding`,
- `GraphicsResourceSet`,
- command encoders,
- GraphicsSubmission,
- Vulkan objects.

The public API already meets this requirement. No Game API change is required by the analysis.

## 6. Renderer Module Responsibility

### RendererManager currently owns correctly

- interpretation of Game render intent;
- creation of Renderer-level `RenderSubmission`;
- Game-to-Render queue admission;
- Renderer-level ordering and frame processing;
- invoking Graphics abstractions.

### RendererManager currently owns too much

`RendererManager.Render` directly creates Graphics bindings, GraphicsResourceSets, command encoders, RenderPassContext and GraphicsDrawCommands. This makes RendererManager both:

```text
Renderer frame processor
and
Graphics command encoder/orchestrator
```

The method is the primary responsibility-mixing point.

## 7. RenderSubmission Analysis

Current `RenderSubmission` is appropriately Renderer-level:

```text
MeshData
ShaderPath
TextureRenderData map
Model transform
```

It is not Vulkan-specific and does not hold DescriptorSets, CommandBuffers or Vulkan handles.

The main issue is that `TextureRenderData` is already a Texture-module domain snapshot and `MeshData` is a Mesh-module domain snapshot. This is acceptable as an immutable Renderer input, but the ownership/lifetime contract must be explicit:

```text
Game-owned logical resources
  -> Game-time immutable capture
  -> RenderSubmission
  -> Render-only Graphics conversion
```

## 8. RenderQueue Analysis

`RenderQueue` is located in the Renderer module, but its items are `GraphicsBinding` values. This means the queue is Renderer-owned in location and lifecycle, while its payload is Graphics-owned in type.

Current behavior:

```text
Game submission queue drain
  -> GraphicsBinding creation
  -> RenderQueue.Enqueue(GraphicsBinding, Model)
  -> Render current queue
  -> clear after Graphics submit
```

The queue is not a Vulkan queue and does not contain DescriptorSets or Vulkan calls. Its main issue is layer coupling through `GraphicsBinding`, not direct Vulkan leakage.

Target decision to validate in Phase 2:

```text
Option A:
RenderQueue stores Renderer-level RenderItems.
Graphics conversion happens after queue/frame construction.

Option B:
RenderQueue is explicitly a Renderer-to-Graphics staging queue.
Its ownership and payload contract are named/documented as such.
```

The current code does not clearly state which option it implements.

## 9. RenderFrame Analysis

No `RenderFrame` type was found in the active repository path. Frame semantics are currently distributed across:

- `FrameContextSnapshot` from Game;
- `RenderMessage.Frame` in `RenderThreadRuntime`;
- `RendererManager.Render(FrameContext)`;
- mutable Renderer `RenderQueue`;
- the batch of all pending `RenderSubmission` values drained in one Render call.

This is a significant architectural gap. The current code has a queue-drain boundary but no explicit Renderer-level completed frame object. Historical pending submissions can therefore be merged into one Render invocation without an explicit frame identity.

The descriptor failure is related to this absence of an explicit frame boundary, but this report does not fix it.

## 10. RenderPassContext Analysis

Current type:

```csharp
internal readonly record struct RenderPassContext(
    FrameContext Frame,
    GraphicsPresenter Presenter,
    GraphicsCommandEncoder Commands,
    GraphicsRenderEncoder Render);
```

Current owner/creator:

```text
RendererManager.Render [Renderer Module, Render thread]
```

Current readers:

```text
RendererManager itself
```

Current contents:

- Renderer/Game frame context;
- Graphics Presenter;
- Graphics Command Encoder;
- Graphics Render Encoder.

### Classification

`FrameContext` is Renderer/Game-facing data. `GraphicsPresenter`, `GraphicsCommandEncoder` and `GraphicsRenderEncoder` are Graphics-layer execution objects. Therefore the current type crosses the Renderer/Graphics boundary.

### Architecture decision

The type should not remain a generic Renderer-domain context if it continues to contain Graphics encoders. Possible Phase-2 target choices:

1. Move the type into Graphics as a Graphics recording context and pass only Renderer-produced draw data into it.
2. Split the Renderer frame context from the Graphics recording context.
3. Remove the type if it only groups local variables and has no stable ownership value.

The repository analysis does not justify choosing one option yet. The current placement is classified as **wrong layer / mixed responsibility**.

## 11. GraphicsSubmission Analysis

`GraphicsSubmission` is an abstract Graphics-layer command result. It is created by `GraphicsCommandEncoder.Finish()` and consumed by `GraphicsPresenter.Present()`/Vulkan.

```text
Renderer intent
  -> Graphics encoder operations
  -> GraphicsSubmission
  -> GraphicsPresenter
  -> backend
```

The type does not reference Game, RenderSubmission or Vulkan. This separation is correct.

`RecordingGraphicsSubmission` currently contains `IReadOnlyList<GraphicsDrawCommand>`. It is Graphics-neutral but already represents a recorded command batch, not a Game render intent.

## 12. GraphicsResourceSet Analysis

`GraphicsResourceSet` is correctly located in `TKE.Graphics.Binding` and is non-owning. It stores:

- `GraphicsDevice` reference;
- `GraphicsResourceLayout`;
- dictionary of `GraphicsTextureResource` values.

Its `Dispose()` intentionally does not destroy the underlying GPU resources; TextureManager owns those resources.

### Current identity problem

The type is a normal sealed class and does not define structural equality. `VulkanDescriptorManager` uses it as a dictionary key. `TextureManager.CreateResourceSet` creates a new instance for each call. Therefore identical resource contents do not imply identical ResourceSet identity.

### Current lifetime problem

```text
RenderSubmission lifetime
  -> new GraphicsResourceSet wrapper
  -> Vulkan descriptor cache key
  -> descriptor set until pool reset
```

This is not yet a stable Graphics resource identity model. It is a temporary binding wrapper whose identity is accidentally used as descriptor-cache identity.

No fix is applied in this phase.

## 13. GraphicsManager Analysis

`GraphicsManager` correctly owns:

- backend binding,
- Graphics backend initialization,
- device/presenter access,
- command encoder creation,
- Graphics submission handoff,
- resize,
- Graphics disposal.

It does not own `RenderQueue` or `GameRenderSubmissionQueue` in the current code. That is correct.

Its `Submit(GraphicsSubmission)` boundary is clean: it requires Render and forwards to the configured presenter.

## 14. Backend Resolver Analysis

```text
GraphicsModule.Activate
  -> GraphicsBackendServices.CreateResolver
  -> GraphicsBackendResolver.Resolve(GraphicsSettings)
  -> VulkanBackend
```

The resolver selects a backend from settings. It contains no Game or Renderer policy.

## 15. Vulkan Boundary Analysis

Vulkan-specific responsibilities are correctly concentrated in:

- `VulkanBackend`;
- `VulkanContext`;
- `VulkanPresenter`;
- `VulkanRenderer`;
- `VulkanDescriptorManager`;
- Vulkan command/swapchain/device/resource classes.

`VulkanRenderer` accepts `GraphicsSubmission`, not `RenderSubmission`. It does not know CyAGame or Game API types.

The current DescriptorPool issue is therefore not caused by Vulkan code being in the Renderer Module. It is caused by a data/lifetime contract crossing into Vulkan with unstable ResourceSet identity and unbounded per-render queue drain.

## 16. Thread Ownership Matrix

| Operation/state | Game | Renderer | Graphics | Backend | Vulkan |
|---|---|---|---|---|---|
| Game render intent | produces | consumes | X | X | X |
| `RenderSubmission` | indirect input | owns/creates | X | X | X |
| Game-to-Render queue | produces | consumes/owns boundary | X | X | X |
| `RenderQueue` | X | owns | payload currently Graphics-bound | X | X |
| RenderFrame semantics | produces Frame snapshot | should own explicit frame processing | consumes derived data | X | X |
| GraphicsBinding | X | currently creates/uses | owns abstraction | backend consumes | implementation uses concrete form |
| GraphicsResourceSet | X | currently requests/attaches | owns abstraction/identity contract | backend consumes | descriptor cache key currently uses it |
| GraphicsSubmission | X | causes creation through Graphics calls | owns abstraction | backend consumes | Vulkan consumes concrete recording form |
| DescriptorPool/Set | X | X | X | X | owns |
| CommandBuffer | X | X | abstraction only | X | owns |
| Swapchain | X | X | presenter abstraction | backend owns adapter | Vulkan owns implementation |

The problematic rows are Renderer creating/attaching GraphicsResourceSet and Renderer constructing Graphics command contexts. These are not direct Vulkan violations, but they blur the Renderer/Graphics boundary.

## 17. Queue Ownership Matrix

| Queue | Current producer | Current consumer | Current owner | Target responsibility |
|---|---|---|---|---|
| `GameRenderSubmissionQueue` | Game via RendererManager | Render via RendererManager | Renderer Manager | internal Renderer boundary; not Game-visible |
| `RenderQueue` | RendererManager.Render | RendererManager.Render | Renderer Module | collect Renderer render items for one explicit frame |
| Graphics command encoder | RendererManager | Graphics/Vulkan backend | mixed | Graphics layer should own recording context |
| Vulkan command queue | Vulkan backend | GPU | Vulkan | unchanged |

`GameRenderSubmissionQueue` is not exposed to Game code. The current architecture therefore does not violate the public API rule, but its location under `RendererManager` and its use from Game/Render are part of the internal Renderer boundary.

## 18. Data Lifetime Matrix

| Data | Created by | Lifetime | Current cache/identity | Problem |
|---|---|---|---|---|
| `RenderSubmission` | RendererManager on Game | queue until Render consumes | record value, no frame ID | historical submissions can batch together |
| `TextureRenderData` | TextureManager capture on Game | inside RenderSubmission | logical TextureData reference + filter | stable enough as snapshot, but wrapper recreated |
| `GraphicsResourceSet` | TextureManager on Render | one submission wrapper | reference identity | unstable descriptor cache key |
| `GraphicsBinding` | MeshManager/RendererManager on Render | RenderQueue lifetime | record/reference values | Graphics type stored in Renderer queue |
| `RenderObject` | RenderQueue | one current queue drain | binding + transform | no explicit RenderFrame boundary |
| `GraphicsDrawCommand` | RendererManager | one GraphicsSubmission | value | correctly Graphics-level |
| `GraphicsSubmission` | GraphicsCommandEncoder | one Present call | concrete recording list | correctly Graphics-level |
| `DescriptorSet` | VulkanDescriptorManager | until DescriptorPool reset | keyed by ResourceSet reference | can allocate many sets per Execute |
| `DescriptorPool` | VulkanContext | backend lifetime, reset per Execute | one global pool | capacity contract not tied to queue batch size |

## 19. Architecture vs Implementation vs Target

| Area | Architecture | Current implementation | Target direction |
|---|---|---|---|
| Game API | Game submits intent | correct `IRenderer.Submit` | preserve |
| Renderer intent | Renderer owns RenderSubmission | correct but no explicit frame type | add explicit frame semantics only if required |
| Renderer queue | Renderer-only | Renderer queue stores GraphicsBinding | decide whether staging payload should remain Graphics-bound |
| Graphics translation | Graphics owns Graphics abstraction creation | RendererManager creates bindings/resource sets | move/encapsulate conversion behind Graphics-facing boundary |
| RenderPassContext | Renderer context | contains Graphics encoders/presenter | split/move/remove after responsibility decision |
| GraphicsSubmission | Graphics command batch | correctly created by GraphicsCommandEncoder | preserve |
| ResourceSet identity | stable Graphics resource/binding identity | new wrapper per submission | define stable identity/lifetime |
| Descriptor cache | cache stable binding identity | reference-keyed temporary wrapper | later correct after ownership refactor |
| Descriptor pool | Vulkan backend owns pool | Vulkan backend owns pool, fixed capacity | derive from explicit lifetime policy |
| Frame lifetime | explicit Renderer frame | queue drain acts as implicit batch | define frame boundary |

## 20. Current Architectural Violations / Smells

### Confirmed responsibility mixing

1. `RenderPassContext` is in Renderer Module but contains Graphics execution objects.
2. `RendererManager.Render` creates GraphicsResourceSets and Graphics command encoders directly.
3. `RenderQueue` stores `GraphicsBinding`, so Renderer queue payload is already a Graphics abstraction.
4. `TextureManager` creates GraphicsResourceSets, making Texture Module participate in Graphics binding identity without a stable lifetime contract.

### Confirmed lifetime/identity gap

5. `GraphicsResourceSet` reference identity is used as Vulkan descriptor-cache identity.
6. A new ResourceSet wrapper is created for every submission with textures.
7. There is no active `RenderFrame` type or frame ID on `RenderSubmission`.

### Not confirmed as violations

- Game API leaking Graphics/Vulkan concepts: not found.
- Renderer Module directly calling Vulkan: not found.
- GraphicsManager owning Renderer Queue: not found.
- Vulkan resources accessed from Game/Platform: not found in inspected path.
- Descriptor failure being caused by wrong CPU thread: not found.

## 21. Refactoring Plan - Phase 2

No implementation is performed in this document. The planned work is:

| File/type | Current responsibility | Planned change | New responsibility | Dependencies | Risk |
|---|---|---|---|---|---|
| `RendererManager` | Renderer + Graphics command orchestration | split conversion/recording boundary | Renderer frame processing and handoff | GraphicsManager contract | high |
| `RenderQueue` | Renderer queue of GraphicsBindings | define Renderer item payload | Renderer-level queue | RenderFrame decision | medium |
| `RenderPassContext` | Renderer type with Graphics encoders | move/split/remove after audit | single-layer context | Graphics command API | medium |
| `RenderSubmission` | Renderer intent | add only required stable frame/binding data | Renderer intent | Game API preservation | low/medium |
| `RenderFrame` | absent | introduce only if frame semantics require it | completed Renderer frame | queue/frame policy | medium |
| `GraphicsResourceSet` | non-owning wrapper, unstable identity | define stable identity and owner | Graphics resource binding identity | Texture/GPU resource contract | high |
| `TextureManager.CreateResourceSet` | creates new set per request | align creation/cache with Graphics ownership | stable Graphics resource view | Texture/Graphics boundary | high |
| `VulkanDescriptorManager` | reference-keyed DescriptorSet cache | update only after ResourceSet contract | Vulkan descriptor mapping | pool/frame policy | high |
| `GameRenderSubmissionQueue` | internal Game->Render queue | retain or move only after ownership decision | explicit Renderer boundary | Runtime queue contract | medium |
| `GraphicsManager` | Graphics backend orchestration | keep neutral; accept explicit Graphics submission | Graphics owner | no Renderer queue | low |

## 22. Refactoring Boundaries

### Boundary A: Renderer intent to Graphics binding

```text
Current
  RendererManager directly creates GraphicsBinding and GraphicsResourceSet.

Problem
  Renderer owns Graphics object construction and ResourceSet identity accidentally.

Target
  Renderer owns Render intent/frame items; Graphics boundary converts/owns Graphics binding identity.

Why
  Descriptor/resource lifetime belongs to Graphics, not Renderer semantics.

Affected components
  RendererManager, RenderQueue, TextureManager, GraphicsManager, GraphicsResourceSet.

Thread boundary
  Render only after Game immutable transfer.

Ownership change
  Graphics owns stable binding/resource identity; Renderer owns intent.

Lifetime consequence
  ResourceSet identity must outlive one transient submission if descriptor reuse requires it.
```

### Boundary B: RenderPassContext

```text
Current
  Renderer Module type contains GraphicsPresenter and Graphics encoders.

Problem
  Renderer and Graphics execution contexts are mixed.

Target
  Renderer context contains Renderer frame semantics; Graphics context contains Graphics encoders.

Why
  Prevents Renderer abstraction from becoming a command backend façade.

Affected components
  RenderPassContext, RendererManager, GraphicsCommandEncoder, GraphicsRenderEncoder.

Thread boundary
  Render thread only.

Ownership change
  Graphics owns command-recording context.

Lifetime consequence
  Context must not outlive command encoder/render encoder scopes.
```

### Boundary C: Frame boundary

```text
Current
  Renderer drains all pending submissions in one Render call.

Problem
  Historical Game submissions become one implicit Graphics batch.

Target
  Explicit Renderer frame ownership and defined stale/backlog policy.

Why
  Descriptor allocations must be bounded by a known frame/binding lifetime.

Affected components
  RenderSubmission, GameRenderSubmissionQueue, RenderQueue, RendererManager, RenderFrame.

Thread boundary
  Game -> Render.

Ownership change
  Renderer owns completed frame boundary; Game owns only requests.

Lifetime consequence
  stale submissions may be grouped, replaced or rejected only by explicit policy.
```

## 23. Minimal Fix vs Architecture Fix

### Minimal fix, not yet implemented

Do not immediately increase `MaxDescriptorSets`. First establish whether the intended policy is:

- stable ResourceSet reuse;
- one descriptor set per unique material binding per Render frame;
- persistent descriptor sets across frames;
- frame-local descriptor pools;
- explicit stale submission coalescing.

### Architecture fix

The architecture must define a stable mapping:

```text
Renderer material/texture intent
  -> stable Graphics binding identity
  -> GraphicsResourceSet lifetime
  -> Vulkan DescriptorSet cache key
  -> DescriptorPool lifetime/reset policy
```

Until this mapping is explicit, a Vulkan pool-size change would only hide the boundary error.

## 24. Non-Goals

This analysis does not:

- change `RendererModule`;
- change `GraphicsModule`;
- change `TKE.Graphics`;
- change Vulkan DescriptorPool code;
- add ResourceSet caching;
- add RenderFrame;
- change Game API;
- change Threading/WorkerPool/Game/Render lifecycle;
- fix the current descriptor allocation failure.

## 25. Final Decision

The public Game-to-Renderer boundary is already correct and should remain:

```csharp
game.Renderer.Submit(mesh, material, transform);
```

The required architectural correction is internal:

```text
Game
  -> Renderer intent
  -> Renderer-owned frame processing
  -> Graphics-owned binding/resource abstraction
  -> GraphicsSubmission
  -> backend resolver
  -> Vulkan execution
```

The current `VK_ERROR_OUT_OF_POOL_MEMORY` is not an isolated Vulkan capacity bug. It is caused by the interaction of:

```text
implicit frame batching
  + per-submission GraphicsResourceSet creation
  + reference-identity descriptor cache
  + fixed 64-set DescriptorPool
```

Phase 1 is complete. Phase 2 must implement the responsibility/boundary plan before any DescriptorPool or DescriptorSet fix is selected.
