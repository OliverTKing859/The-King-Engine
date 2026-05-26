# Engine Context Subsystem Documentation

## Subsystem Class Overview

- `EngineContext`
- `EngineModuleContext`
- `IEngineModuleContext`
- `IEngineModule`

---

## Summary

The **Engine Context** subsystem provides the central runtime surface for all engine-wide services and registered modules.

- `EngineContext` aggregates shared runtime services (time, events, windowing) into a single, lightweight access point for the `EngineLoop`.
- `EngineModuleContext` acts as a type-keyed runtime registry for `IEngineModule` instances registered during engine bootstrap.

Both classes exist to eliminate hidden dependencies and to make all runtime access explicit and constructor-injected.

---

## Responsibilities

- Aggregating shared engine services (`IEventBus`, `ITime`, `IFixedTime`, `WindowManager`) into `EngineContext`
- Providing type-based registration and resolution of `IEngineModule` instances via `EngineModuleContext`
- Exposing safe module lookup (`Get<T>`, `TryGet<T>`, `Has<T>`)

### Non-Responsibilities

- Does not manage the lifetime or disposal of any subsystem
- Does not drive the engine loop or update tick
- Does not own or create any resources (rendering, audio, physics)
- Does not enforce initialization order of modules
- Does not contain any gameplay logic

---

## Inputs / Outputs

### Inputs

- `IEventBus` — publish/subscribe bus injected at construction
- `ITime` — variable-step frame timing injected at construction
- `IFixedTime` — fixed-step simulation timing injected at construction
- `WindowManager` — platform window surface injected at construction
- `IEngineModule` instances — registered during engine bootstrap via `EngineModuleContext.Register<T>()`

### Outputs

- Read access to all shared engine services via `EngineContext` properties
- Resolved `IEngineModule` instances via `EngineModuleContext.Get<T>()` / `TryGet<T>()`
- Boolean presence checks via `EngineModuleContext.Has<T>()`

---

## Pipeline

Not applicable — both classes are passive data/service containers with no multi-stage execution flow.

---

## Dependencies

| Dependency | Source |
|---|---|
| `IEventBus` | `TKingEngine.Abstractions.Engine.Core.Event` |
| `ITime` | `TKingEngine.Abstractions.Engine.Core.Time` |
| `IFixedTime` | `TKingEngine.Abstractions.Engine.Core.Time` |
| `WindowManager` | `TKingEngine.Core.Window` |
| `IEngineModule` | `TKingEngine.Abstractions.Engine.Modules` |
| `IEngineModuleContext` | `TKingEngine.Abstractions.Engine.Modules.Context` |

---

## Notes

- The engine context system is designed for access from the main engine **thread only**.
- `EngineContext` is `sealed` — not designed for inheritance.
- `EngineModuleContext` uses a `Dictionary<Type, IEngineModule>` — O(1) lookup by type key.
- `EngineModuleContext.Get<T>()` throws `InvalidOperationException` on missing modules; prefer `TryGet<T>()` in non-critical paths.
- Neither class holds static state or uses global access patterns.