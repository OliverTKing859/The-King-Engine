# Input State Subsystem Documentation

## Subsystem Class Overview

- `InputState` *(TKingEngine.Modules.Input.State)*
- `IInputSink` *(TKingEngine.Abstractions.Input.State)*
- `KeyConverter` *(TKingEngine.Infrastructure.Input.SilkNet.Converter.Keyboard)*
- `MouseConverter` *(TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse)*
- `GamepadConverter` *(TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad)*

---

## Summary

The Input State Subsystem manages the runtime state of all input devices (Keyboard, Mouse, Gamepad) across engine frames.

- **Primary purpose:** Frame-accurate, allocation-free tracking of raw input state for polling-based input queries.
- **Why it exists:** Decouples platform-specific Silk.NET input events from engine-level input logic.
- **Problem it solves:** Provides a unified, backend-agnostic input state that the engine can poll each frame without depending on Silk.NET types directly.

---

## Responsibilities

- Receiving and storing raw input events via `IInputSink`
- Maintaining current and previous frame state for Keyboard, Mouse, and Gamepad
- Accumulating per-frame mouse deltas and scroll values
- Snapshotting previous frame state via `CommitFrame` / `EndFrame`
- Converting Silk.NET-specific types (`Key`, `MouseButton`, `ButtonName`) into engine-internal enums (`KeyCode`, `MouseButton`, `GamepadButton`)

### Non-Responsibilities

- Does not dispatch or route input events to game systems
- Does not implement action mapping or input binding
- Does not manage device lifecycle (connect/disconnect)
- Does not perform thread synchronization
- Does not own or reference rendering resources
- Does not create gameplay logic based on input state

---

## Inputs / Outputs

### Inputs

| Source | Data |
|---|---|
| `IInputDevice` (Silk.NET) | Raw key down/up, mouse move/button/scroll, gamepad button/axis events |
| `InputManager` (engine loop) | `CommitFrame()` / `EndFrame()` calls once per frame |
| `KeyConverter` | Mapped `KeyCode` from `Silk.NET.Input.Key` |
| `MouseConverter` | Mapped engine `MouseButton` from `Silk.NET.Input.MouseButton` |
| `GamepadConverter` | Mapped `GamepadButton` from `Silk.NET.Input.ButtonName` |

### Outputs

| Consumer | Data |
|---|---|
| `InputManager` / query layer | Current and previous bitmask state (keyboard, mouse, gamepad) |
| Query layer | `MousePosition`, `MouseDelta`, `ScrollDelta`, `Axes[]` |

---

## Pipeline

1. **Frame begin** — `InputManager` calls `CommitFrame()`
   - Snapshots `CurrentKeys*` → `PreviousKeys*`
   - Snapshots `CurrentMouseButtons` → `PreviousMouseButtons`
   - Snapshots `CurrentGamepadButtons` → `PreviousGamepadButtons`
   - Resets `MouseDelta` and `ScrollDelta` to zero
2. **Event dispatch** — Silk.NET fires raw input events during window polling
   - Converters (`KeyConverter`, `MouseConverter`, `GamepadConverter`) translate platform types to engine enums
   - `IInputSink` methods on `InputState` update current bitmasks and accumulators
3. **Frame end** — `InputManager` calls `EndFrame()`
   - Reserved for future post-processing (mouse smoothing, filtering, gesture cleanup)
4. **Query phase** — Systems poll `InputState` via `GetCurrentKey` / `GetPreviousKey` and direct field access

---

## Dependencies

| Dependency | Role |
|---|---|
| `ILogger` | Debug and warning output inside `InputState` |
| `Silk.NET.Input` | Source of raw platform input events (consumed by converters) |
| `System.Collections.Frozen` | Immutable, allocation-free lookup tables in converters |
| `Vec2D<float>` | Engine math type for mouse position and delta |
| `KeyCode` / `MouseButton` / `GamepadButton` / `GamepadAxis` | Engine-internal input enums (Abstractions layer) |

---

## Notes

- **Main thread usage:** `InputState` is intended to be accessed only from the engine main thread through the `InputManager`.
- **Performance:** Keyboard state uses a 128-bit bitmask split across two `ulong` fields (`Low` / `High`) — zero heap allocation per frame.
- **Gamepad axes:** Stored in a fixed-size `float[]` indexed by `GamepadAxis` enum value — avoids dictionary lookup in the hot path.
- **Mouse delta:** Accumulated across multiple `OnMouseMove` events within a single frame; reset on `CommitFrame`.
- **Converters:** All three converters use `FrozenDictionary` built once at startup. Lookup is O(1) and allocation-free at runtime.
- **`EndFrame`:** Currently a no-op, reserved for mouse smoothing and raw input post-processing.