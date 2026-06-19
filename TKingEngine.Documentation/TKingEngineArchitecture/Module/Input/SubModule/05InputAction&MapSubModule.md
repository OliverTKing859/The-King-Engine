# Input Action & Map Subsystem Documentation

## Subsystem Class Overview

- `InputActionType` — Enum
- `IInputAction` — Interface
- `IInputActionMap` — Interface
- `InputAction` — Implementation
- `InputActionMap` — Implementation

---

## Summary

The Input Action Subsystem provides a semantic abstraction layer on top of raw device input.

It exists to decouple gameplay systems from direct device state polling by grouping raw bindings
into named, typed actions organized within prioritized maps.

**Solves:** The engine needs a structured, deterministic way to translate raw keyboard/mouse/gamepad
input into gameplay-level signals (e.g. "Jump", "Attack") without gameplay code ever touching device APIs.

---

## Responsibilities

- Register named input actions with a defined behavior type (`Pressed`, `Held`, `Released`, `LongPress`, `DoublePress`, `Axis`)
- Aggregate multiple device bindings (keyboard, mouse, gamepad) under a single action
- Evaluate per-frame active state, edge transitions (`JustPressed`, `JustReleased`), and axis changes
- Fire typed events (`Triggered`, `AxisChanged`, `AxisStarted`, `AxisStopped`)
- Group actions into named, priority-ordered maps (`InputActionMap`)
- Support enable/disable lifecycle control per map
- Support action consumption to prevent duplicate processing within one frame
- Guarantee allocation-free evaluation per frame

### Non-Responsibilities

- Does not poll raw device state — delegates to `InputAnalyzer`
- Does not manage input bindings definition beyond storage
- Does not route events to gameplay systems — uses direct C# events, not the engine EventBus
- Does not own input device handles or Silk.NET input contexts
- Does not handle rebinding persistence or serialization
- Does not manage the overall input pipeline execution order — that is `InputRegistry`'s responsibility

---

## Inputs / Outputs

### Inputs

| Source | Description |
|---|---|
| `InputAnalyzer` | Per-frame device state snapshot passed into `Evaluate()` |
| `InputActionType` | Configured at registration, defines evaluation behavior |
| `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` | Binding sources registered via fluent API |
| `Enable()` / `Disable()` | External lifecycle control signals |

### Outputs

| Output | Description |
|---|---|
| `IsActive`, `JustPressed`, `JustReleased`, `IsHeld` | Per-frame boolean state properties |
| `IsDoublePressed`, `IsLongPressed` | Per-frame timing-based state flags |
| `lastAxisValue` | Last evaluated analog value |
| `Triggered` event | Fired on `Pressed` / `Released` activation |
| `AxisStarted` event | Fired when axis transitions from inactive to active |
| `AxisStopped` event | Fired when axis transitions from active to inactive |
| `AxisChanged` event | Fired when axis value delta exceeds `AxisChangeEpsilon` (0.001f) |
| `Consumed` flag | Signals downstream systems that this action has been processed |

---

## Pipeline

Executed per frame by `InputRegistry`:

1. **Map sorting** — Maps evaluated in ascending `Priority` order; ties broken by `CreationIndex`
2. **Map guard** — Skip if `IsDestroyed` or `!Enabled`
3. **Action iteration** — Each `InputAction` in the map is evaluated sequentially
4. **Action evaluation** — `InputAction.Evaluate(analyzer)` dispatches to `EvaluateButton` or `EvaluateAxis`
5. **State update** — `wasActive` ← `IsActive`, `IsActive` ← new result
6. **Event dispatch** — Relevant events fired based on state transitions
7. **Consumption check** — If `action.Consumed == true`, map evaluation halts and returns `true` (blocks lower-priority maps)

#### Error Handling

- Duplicate action registration within a map logs a `Warn` and returns the existing action
- Destroyed maps return `false` immediately, skipping all evaluation

---

## Dependencies

| Dependency | Role |
|---|---|
| `InputAnalyzer` | Provides per-frame device state for binding evaluation |
| `InputRegistry` | Owns and drives the evaluation loop for all maps |
| `ILogger` | Diagnostics and lifecycle logging inside `InputActionMap` |
| `InputBinding` / `KeyCodeBinding` / `MouseButtonBinding` / `GamepadButtonBinding` / `GamepadAxisBinding` | Concrete binding implementations evaluated per action |
| `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` | Device-level enums from the Abstractions layer |

---

## Notes

- `InputAction.Evaluate()` is **allocation-free** — no LINQ, no closures, index-based list iteration only
- `AxisChangeEpsilon = 0.001f` filters floating-point noise from analog input; not configurable per-action by design
- `InputActionMap` uses a `Dictionary<string, InputAction>` for O(1) lookup alongside a `List<InputAction>` for deterministic iteration order
- `InputAction.Reset()` clears all event subscriptions — must be called before scene reload to prevent stale handler references
- `Consumed` is reset at the start of each `Evaluate()` call, not at the map level
- `InputActionMap.Destroy()` is irreversible — `IsDestroyed` is permanent