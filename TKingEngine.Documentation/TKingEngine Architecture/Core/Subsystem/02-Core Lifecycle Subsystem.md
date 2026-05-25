# EngineLifecycle Subsystem Documentation

## Subsystem Class Overview

- `EngineLifecycle`
- `IInitializable`
- `IPreTickable`
- `ITickable`
- `IPostTickable`
- `IRenderable`
- `IDisposable`

---

## Summary

`EngineLifecycle` is the central execution dispatcher for all engine runtime phases.  
It exists to provide a **deterministic, ordered execution model** for every registered engine system —
from initialization through rendering to disposal.  
It solves the problem of uncontrolled system execution order and scattered lifecycle management across the engine.

---

## Responsibilities

- Registration of systems into phase-specific execution lists
- Ordered dispatch of `Initialize`, `TickPre`, `Tick`, `TickPost`, `Render`, and `Dispose`
- Reverse-order disposal (stack-unwind semantics)
- Lifecycle diagnostics via logger

### Non-Responsibilities

- Does not own or manage the systems themselves
- Does not drive the game loop (no timer or frame accumulator)
- Does not perform fixed-step accumulation logic
- Does not manage memory lifetime of registered systems
- Does not handle inter-system communication

---

## Inputs / Outputs

### Inputs

| Source | Type | Description |
|---|---|---|
| Constructor | `ILogger` | Injected logger for diagnostics |
| Game loop | `double delta` | Variable or fixed frame delta time in seconds |
| Game loop | `double alpha` | Interpolation alpha `[0,1]` for render smoothing |
| Registration | `IInitializable` / `ITickable` / ... | Systems added before engine start |

### Outputs

| Target | Description |
|---|---|
| Registered systems | Ordered method invocations per phase |
| Logger | Init and dispose completion messages |

---

## Pipeline

| Step | Method | Phase | Description |
|---|---|---|---|
| 1 | `InitializeAll()` | Startup | Calls `Initialize()` on all `IInitializable` in registration order |
| 2 | `TickPre(delta)` | Pre-Update | Input polling, time update |
| 3 | `TickUpdate(delta)` | Update | Gameplay, physics — called 0..N times per frame (fixed-step) |
| 4 | `TickPost(delta)` | Post-Update | Dirty-flag flush, mesh rebuild |
| 5 | `Render(alpha)` | Render | Draw calls, UI overlay |
| 6 | `DisposeAll()` | Shutdown | Disposes all `IDisposable` in **reverse** registration order |

---

## Dependencies

| Dependency | Source |
|---|---|
| `IInitializable`, `IPreTickable`, `ITickable`, `IPostTickable`, `IRenderable` | `TKingEngine.Abstractions.Engine.Core.Lifecycle` |
| `ILogger` | `TKingEngine.Abstractions.Engine.Infrastructure.Logger` |

---

## Notes

- Lifecycle phase dispatching is intended to execute exclusively on the engine **main thread**.
- `DisposeAll` iterates in **reverse** to respect dependency ownership — last registered is first disposed.
- `InitializeAll` and `DisposeAll` must each be called **exactly once**.
- Systems added after `InitializeAll` has been called will **not** receive an `Initialize` call.