# TKingEngine — Agent Context

## What is TKingEngine?

**TKingEngine (TKE)** is a modular game engine/runtime built around strict separation of **public API, internal contracts, composition, runtime orchestration, modules, infrastructure, graphics, and mathematics**.

The repository contains the engine itself. Preserve the existing architecture when modifying code.

For detailed architecture documentation, see `README.md` and `TKE.Documentation`.

---

## Architecture

The main layers are:

```text
TKE.Mathematics
    ↓
TKE.API
    ↓
TKE.Internal ──→ TKE.Core
    ↓                ↓
TKE.Graphics ──→ TKE.Infrastructure
    ↓                ↓
TKE.Modules ←────────┘
    ↓
TKE.Composition
    ↓
TKE.Root
```

`TKE.Composition` is the upper module-integration layer. It may reference Modules, Core,
Graphics, Infrastructure, Internal, and API to register and join the engine. Neither Core
nor Modules may reference Composition. Root references Composition as its only module-world
boundary; it must not reference Modules, Graphics, or Core directly.

`TKE.Core` owns the module lifecycle contracts (`IModule`, lifecycle phases, and
`IRuntimeRegistry`), the write-only `IModuleRegistry`, the read-only `IModuleContext`, and
the generic backend-service contracts/registry. Composition registers modules; modules get
only their consumer-bound read context. Modules already reference Core, so this introduces no
Composition dependency or project cycle.

Supporting relationships:

```text
TKE.Core
    → TKE.API, TKE.Internal; owns module lifecycle/context/registry and backend service contracts
TKE.Modules
    → TKE.API, TKE.Core, TKE.Graphics, TKE.Infrastructure, TKE.Internal
TKE.Root
    → TKE.API, TKE.Assets, TKE.Composition, TKE.Infrastructure, TKE.Internal
```

Supporting layers:

```text
TKE.Internal        → internal engine contracts
TKE.Infrastructure  → platform/external-library boundary
TKE.Graphics        → graphics abstraction + GPU backends
TKE.Documentation   → documentation only
```

`TKE.Mathematics` is independent and must not depend on higher layers.

`TKE.Root` is the public ignition and engine-control boundary. It delegates assembly through `TKE.Composition` and does not reference modules, graphics, or Core implementations directly.
`TKE.Composition` is the module composition root and owns module/service registration; it must not contain module-domain implementations or arbitrary shared data.

---

## Core Principles

### 1. Public vs Internal

* `TKE.API` = contracts exposed to external applications/games.
* `TKE.Internal` = neutral contracts and architecture metadata shared by trusted engine assemblies.
* Prefer `internal` over `public` for implementation details.
* Use `InternalsVisibleTo` deliberately.
* Never expose internal engine infrastructure merely for convenience.

### 2. Composition vs Runtime

Keep these responsibilities separate:

```text
Root:
EngineIgniter → Composition entry → Engine runtime

Composition:
Module registration → dependency planner → Core orchestrator → Modules / services

Runtime:
EngineLoop → EngineLifecycle → Runtime Managers
```

* `EngineCompositionBuilder` assembles the runtime and module composition.
* `EngineOrchestrator` controls module lifecycle.
* `EngineLoop` controls frame execution.
* `EngineLifecycle` manages runtime registrations.

Do not turn one of these into a god class.

### 3. Module Ownership

Modules own their own managers, backends, and resources.
Every module also has a `Contracts` source folder, even when it currently declares no peer contracts.

A module may consume another module only through a provider-owned service contract whose consumer policy names that module. A module must not own or dispose a peer's lifetime.

```text
Module A
 ├─ owns → own managers/resources
 └─ accesses → Module B

Module A ✕ disposes Module B
```

### 4. Lifecycle

The intended lifecycle is:

```text
Build
→ Config
→ Service Registration
→ Wire
→ Validate
→ Activate
→ Runtime
→ Dispose
```

Do not change lifecycle order without understanding the ownership and dependency consequences.

### 5. Runtime

`EngineLoop` operates through runtime contracts:

```text
IPreTickable
ITickable
IFixedTickable
IPostTickable
IRenderable
```

Do not add concrete module-specific logic to the loop when a runtime contract can express the behavior.

---

## Graphics Boundary

`TKE.Graphics` is backend-oriented and must remain independent from platform/window infrastructure.

```text
Platform / Window
    ↓
neutral surface data
    ↓
TKE.Graphics
    ↓
IGraphicsBackend
    ↓
Vulkan / other GPU backend
```

Rules:

* `TKE.Graphics` must not depend on `TKE.Infrastructure`.
* Graphics must not depend on `WindowModule`.
* Do not pass native window/platform types through the Graphics boundary.
* `RendererModule` adapts `FrameContext` → `GraphicsFrame`.
* `GraphicsModule` / `GraphicsManager` owns the graphics backend.
* Renderer does not own the graphics backend.
* Graphics resize handling uses frame/surface data, not Window events or `IEventBus`.

---

## Dependency Rules

Avoid dependency cycles and unnecessary project references.

In particular:

```text
TKE.Mathematics  → no TKE dependencies
TKE.API          → no concrete implementations
TKE.Core         → no direct platform-library usage
TKE.Graphics     → no Infrastructure dependency
```

If a dependency seems necessary, first consider whether it belongs behind an existing:

* API contract
* internal contract
* context
* service
* module boundary
* neutral data type

Do not bypass architectural boundaries for convenience.

---

## When Adding Code

Before implementing something, ask:

1. **Which layer owns this responsibility?**
2. **Does an existing abstraction already solve this?**
3. **Should this be public or internal?**
4. **Who owns its lifetime?**
5. **Which lifecycle phase should create/use/dispose it?**
6. **Does this introduce a new dependency or violate an existing boundary?**

Prefer the **smallest change that preserves the architecture**.

---

## Important Current Constraints

Current module registration order:

```text
ConfigModule
→ TimeModule
→ WindowModule
→ InputModule
→ CursorModule
→ ShaderModule
→ GraphicsModule
→ AssetsModule
→ MeshModule
→ TextureModule
→ MaterialModule
→ CameraModule
→ UIModule
→ RendererModule
```

Shutdown first disposes modules that own initialized Render-affine resources on the Render context, in reverse registration order:

```text
RendererModule
→ UIModule (when render resources were initialized)
→ TextureModule (when GPU resources were initialized)
→ MeshModule (when GPU resources were initialized)
→ GraphicsModule (when the backend was initialized)
```

The remaining modules are disposed on the Platform context in reverse registration order:

```text
RendererModule (when not already disposed on Render)
→ UIModule (when not already disposed on Render)
→ CameraModule
→ MaterialModule
→ TextureModule (when not already disposed on Render)
→ MeshModule (when not already disposed on Render)
→ AssetsModule
→ GraphicsModule (when not already disposed on Render)
→ ShaderModule
→ CursorModule
→ InputModule
→ WindowModule
→ TimeModule
→ ConfigModule
```

Do not change either order casually.

---

## Agent Rule

When in doubt:

> **Preserve boundaries, ownership, visibility, dependency direction, and lifecycle semantics before optimizing for implementation convenience.**

Do not introduce new architecture unless the existing architecture demonstrably cannot support the required behavior.
