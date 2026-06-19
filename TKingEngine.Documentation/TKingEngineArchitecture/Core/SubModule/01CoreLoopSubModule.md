# Engine Loop Subsystem Documentation

## Subsystem Class Overview

- `EngineLoop`
- `EngineLoopBuilder`
- `EngineLifecycle`
- `IEngineLoopBuilder`

---

## Summary

The Engine Loop subsystem drives the engine's main execution pipeline.  
It connects the native window platform events to the internal lifecycle phases and dispatches them in a deterministic order each frame.

- **Primary purpose:** Orchestrate the frame loop (Init → PreTick → Update → PostTick → Render → Dispose).
- **Why it exists:** Decouples platform event callbacks (Silk.NET window) from engine system execution order.
- **Problem solved:** Provides a single, ordered entry point for all systems to participate in the engine lifecycle without direct platform dependencies.

---

## Responsibilities

- Subscribe to native window platform events (`Loaded`, `Updated`, `Rendered`, `OnResize`, `OnClose`).
- Drive fixed-timestep accumulation and dispatch fixed ticks per variable frame.
- Orchestrate lifecycle phases in registration order (init/pre/update/post/render/dispose).
- Provide a registration API (`EngineLoopBuilder`) for attaching systems to individual lifecycle phases.
- Dispose all registered systems in reverse registration order on shutdown.

### Non-Responsibilities

- Does not own or manage rendering resources.
- Does not implement game logic or simulation.
- Does not own the `IGame` implementation — only calls `Update`.
- Does not manage window creation or GL context setup.
- Does not perform fixed-timestep calculation — delegates to `EngineContext.FixedTime`.
- Does not publish resize events (reserved for EventBus integration).

---

## Inputs / Outputs

### Inputs

| Source | Data |
|---|---|
| Platform window | `Loaded`, `Updated`, `Rendered`, `OnResize`, `OnClose` callbacks |
| `EngineContext.Time` | Raw delta time (seconds) per frame |
| `EngineContext.FixedTime` | Fixed tick count and interpolation alpha |
| `IGame` | External game update consumer |
| `IEngineLoopBuilder` | System registration calls during startup |

### Outputs

| Target | Data |
|---|---|
| `EngineLifecycle` | Phase dispatch calls (Init, PreTick, FixedTick, PostTick, Render, Dispose) |
| `IGame` | Variable `deltaTime` per frame via `Update(dt)` |
| Logger | Lifecycle diagnostics (startup, init, shutdown) |

---

## Pipeline

Execution order per frame:

1. **OnLoad** *(once)*
   - Center window
   - `EngineLifecycle.InitializeAll()` — all `IInitializable` systems in registration order

2. **OnUpdate** *(per variable frame)*
   - `EngineContext.Time.BeginFrame(delta)`
   - `EngineLifecycle.TickPre(dt)` — input polling, time sync
   - `IGame.Update(dt)` — variable game logic
   - `EngineContext.FixedTime.ConsumeFixedTicks()` → N fixed ticks
   - `EngineLifecycle.TickUpdate(fixedDt)` × N — deterministic simulation
   - `EngineLifecycle.TickPost(dt)` — dirty-flag flush, mesh rebuild

3. **OnRender** *(per render frame)*
   - `EngineContext.FixedTime.GetInterpolationAlpha()`
   - `EngineLifecycle.Render(alpha)` — all `IRenderable` systems

4. **OnClose** *(once)*
   - `EngineLifecycle.DisposeAll()` — all `IDisposable` systems in **reverse** registration order

---

## Dependencies

| Dependency | Source |
|---|---|
| `EngineContext` | `TKingEngine.Core` |
| `EngineLifecycle` | `TKingEngine.Core` |
| `IGame` | `TKingEngine.Abstractions` |
| `ILogger` | `TKingEngine.Abstractions` |
| `IInitializable`, `ITickable`, `IPreTickable`, `IPostTickable`, `IRenderable` | `TKingEngine.Abstractions` |
| Silk.NET Window | Platform layer (via `EngineContext.Window`) |

---

## Notes

- The core loop is designed to run exclusively on the engine **main thread**.
- Fixed ticks per variable frame can be **0 or more** — systems must tolerate skipped fixed frames.
- `DisposeAll` iterates in **reverse registration order** to mirror a stack-unwind pattern and respect system dependencies.
- `OnResize` is a no-op pending EventBus integration (`WindowResizedEvent`).
- `EngineLoopBuilder` is a thin forwarding layer — it holds no state beyond the `EngineLifecycle` reference.
- A system may register for **multiple phases** independently (e.g. `IPreTickable` + `IDisposable`).