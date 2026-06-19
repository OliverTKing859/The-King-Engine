# Input Manager Subsystem Documentation

## Subsystem Class Overview

- `InputActionHandle` — `TKingEngine.Abstractions.Input.Action.Handle`
- `IInput` — `TKingEngine.Abstractions.Input`
- `InputQueryService` — `TKingEngine.Modules.Input`
- `InputManager` — `TKingEngine.Modules.Input`

---

## Summary

The Input Action Subsystem bridges raw physical device input and high-level gameplay action queries.

- **Primary purpose:** Translate low-level device signals (keyboard, gamepad) into named, frame-aware action states accessible to gameplay systems.
- **Why it exists:** Gameplay code must not depend on physical input devices. Actions like `Jump` or `Attack` need a stable, typed query API regardless of which device triggered them.
- **Problem solved:** Eliminates raw key polling in gameplay code, replaces runtime string-based lookups with compile-time-safe handles, and centralizes frame lifecycle management of input state.

---

## Responsibilities

- Device polling per frame (`InputManager`)
- Input state buffering and frame commit/end lifecycle
- Input analysis and time-based detection (held, double-press, long-press)
- Action map registry evaluation per frame
- Compile-time-safe action reference via `InputActionHandle`
- High-level action query facade via `InputQueryService` (`IInput`)
- Context-based action map activation/deactivation
- `InputAction` result caching (handle-based and string-based)

### Non-Responsibilities

- Does not own or manage rendering resources
- Does not define gameplay logic or react to input internally
- Does not perform physics or simulation
- Does not manage window creation or OS event loops
- Does not own device lifecycle beyond attach/initialize/dispose
- Does not persist input bindings to disk

---

## Inputs / Outputs

### Inputs

- `IInputDevice.Poll()` — raw device state per frame
- `double delta` — frame delta time (from engine tick)
- `InputActionHandle` / `string` — action identifiers from gameplay systems
- `InputContextHandle` + map names — context registration from external systems

### Outputs

- `bool` action states: `JustPressed`, `IsHeld`, `JustReleased`, `IsDoublePressed`, `IsLongPressed`
- Committed `InputState` snapshot (current → previous frame)
- Context-filtered action map activation state

---

## Pipeline

Executed each frame via `InputManager.TickPre()`:

1. **Accumulate elapsed time** — required for time-based gesture detection
2. **Poll devices** — index-based loop over `IReadOnlyList<IInputDevice>` (no enumerator allocation)
3. **Analyze input** — `InputAnalyzer.Update(delta, elapsedTime)` evaluates gestures and transitions
4. **Process registry** — `InputRegistry.Process(analyzer)` evaluates all registered action maps
5. **Commit frame** — `InputState.CommitFrame()` snapshots current → previous state

Post-frame via `InputManager.TickPost()`:

6. **End frame** — `InputState.EndFrame()` finalizes one-shot flags (e.g. `JustPressed`)

**Query path** (gameplay → `InputQueryService`):

- Handle-based: `InputActionHandle` → `handleCache` → `InputRegistry.GetAction()` → state property
- String-based: `(map, action)` tuple → `stringCache` → `InputRegistry.GetAction()` → state property

---

## Dependencies

| Dependency | Role |
|---|---|
| `IInputDevice` | Raw device polling and event registration |
| `InputState` | Frame-state buffer, current/previous snapshots |
| `InputAnalyzer` | Time-based gesture detection (held, double, long-press) |
| `InputRegistry` | Action map storage, action lookup, per-frame evaluation |
| `InputContextManager` | Context-based map activation filtering |
| `ILogger` | Engine logging (`InputManager` only) |
| `IInitializable`, `IPreTickable`, `IPostTickable` | Engine lifecycle integration |

---

## Notes

- `InputActionHandle` is a `readonly record struct` — zero allocation, value-equality, safe as dictionary key.
- `InputQueryService` caches resolved `InputAction` references permanently. `InputAction` instances are stable after registration — cache invalidation is not required.
- Handle-based queries are preferred over string-based queries in all gameplay code. String-based API is reserved for tooling and dynamic bindings.
- `InputManager.TickPre()` is a **performance-critical path** — no logging is permitted inside this method.
- `AttachDevices()` must be called **before** `Initialize()`. Violating this order throws `InvalidOperationException`.
- `InputManager` and `InputQueryService` both implement `IDisposable`. Both must be disposed on engine shutdown.
- `InputManager` has 4 constructor dependencies — at the architectural boundary. Splitting `InputAnalyzer` or `InputState` further would increase coupling without benefit.