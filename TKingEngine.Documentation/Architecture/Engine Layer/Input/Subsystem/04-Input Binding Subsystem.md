# Input Binding Subsystem Documentation

## Subsystem Class Overview

- `InputBinding` *(abstract base)*
- `KeyCodeBinding`
- `MouseButtonBinding`
- `GamepadButtonBinding`
- `GamepadAxisBinding`
- `BindingKind` *(enum)*

---

## Summary

The Input Binding Subsystem provides a device-independent abstraction layer between raw hardware input and gameplay actions.

- **Primary purpose:** Map hardware inputs (keys, mouse buttons, gamepad buttons/axes) to named, evaluatable action bindings.
- **Why it exists:** Decouples gameplay logic from device-specific input queries.
- **Problem it solves:** Eliminates direct hardware polling in gameplay code and enables rebinding, serialization, and multi-device support without changing action logic.

---

## Responsibilities

- Define a unified contract for all input bindings (`InputBinding`)
- Classify bindings as digital (`Button`) or analog (`Axis`) via `BindingKind`
- Evaluate digital state transitions: `IsPressed`, `IsHeld`, `IsReleased`
- Evaluate timing behaviors: `GetHoldTime`, `IsLongPressed`, `IsDoublePressed`
- Evaluate analog values: `GetAxis`
- Support serialization of bindings to persistent string representations
- Support optional modifier keys/buttons for combo bindings

### Non-Responsibilities

- Does not manage input device lifecycle or device discovery
- Does not poll or read raw hardware state directly — delegates to `InputAnalyzer`
- Does not own or manage action maps or binding registries
- Does not handle input event routing or dispatch
- Does not perform input remapping resolution — only represents a single binding

---

## Inputs / Outputs

### Inputs

| Source | Description |
|---|---|
| `InputAnalyzer` | Provides evaluated per-frame hardware state for all queries |
| `KeyCode` | Identifies the target keyboard key |
| `MouseButton` | Identifies the target mouse button |
| `GamepadButton` | Identifies the target gamepad button |
| `GamepadAxis` | Identifies the target gamepad analog axis |
| `float deadzone` | Filters analog noise below the threshold |
| `params modifiers` | Optional secondary inputs required alongside the primary binding |

### Outputs

| Output | Type | Description |
|---|---|---|
| Digital state | `bool` | `IsPressed` / `IsHeld` / `IsReleased` per frame |
| Timing state | `bool` / `float` | `IsLongPressed`, `IsDoublePressed`, `GetHoldTime` |
| Analog value | `float` | Axis value in range `[-1, 1]` |
| Serialized string | `string` | Persistent representation for save/config systems |

---

## Pipeline

> Applies to per-frame binding evaluation inside the input update loop.

1. **Classify binding** — `BindingKind` separates `Button` and `Axis` evaluation paths
2. **Resolve modifiers** *(Button bindings only)* — all modifier tokens are checked via `InputAnalyzer.IsDown`
3. **Evaluate primary state** — query `InputAnalyzer` with the cached `InputToken`
4. **Return result** — boolean state or float axis value returned to the caller

---

## Dependencies

| Dependency | Role |
|---|---|
| `InputAnalyzer` | Frame-accurate input state evaluation |
| `InputToken` | Allocation-free device + key identifier used in analyzer queries |
| `InputDeviceType` | Discriminates keyboard / mouse / gamepad tokens |
| `BindingKind` | Enum for execution path separation |
| `KeyCode` | Keyboard key identifier |
| `MouseButton` | Mouse button identifier |
| `GamepadButton` | Gamepad button identifier |
| `GamepadAxis` | Gamepad axis identifier |
| `InputConstants` | Provides `DefaultDeadzone` constant |

---

## Notes

- `InputToken` is cached at construction time in all button bindings to avoid per-frame allocations in the hot-path evaluation loop.
- `BindingKind` enables the input system to skip analog evaluation for `Button` bindings and vice versa — avoiding unnecessary polymorphic dispatch.
- `GamepadAxisBinding` intentionally returns `false` / `0f` for all digital and timing contracts. Axis-to-button conversion is not the responsibility of this subsystem.
- Modifier evaluation in `ModifiersDown` allocates a new `InputToken` per modifier per frame. If modifier combos become hot-path critical, pre-caching modifier tokens should be considered.
- All bindings are `sealed` where concrete — prevents uncontrolled inheritance and enables devirtualization by the JIT.