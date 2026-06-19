# Input Analyzer Subsystem Documentation

## Subsystem Class Overview

- `InputAnalyzer` — Central high-level input analysis system
- `InputConstants` — Shared constant values for timing, clamping, and analog input
- `InputToken` — Atomic abstraction of a single device input
- `InputChord` — Composed input binding (main token + optional modifiers)

---

## Summary

The **Input Analyzer** subsystem transforms raw device state snapshots from `InputState`
into unified, gameplay-oriented input queries.

It exists to decouple game logic from low-level device polling by providing a stable,
token-based API that is consistent across keyboard, mouse, and gamepad input.

Solves the engine problem of: fragmented per-device query logic, timing-sensitive
input detection (hold, double-press, long-press), and analog noise filtering.

---

## Responsibilities

- Evaluating **pressed / held / released** state transitions per token
- Accumulating and resetting **hold durations** per token
- Detecting **long press** events via configurable threshold
- Detecting **double press** events within a configurable time window
- Validating **combo / chord** input (rising edge + all modifiers held)
- Querying **gamepad axis** values with deadzone filtering
- Processing **left / right stick** input with radial deadzone and response curves
- Clamping delta time to guard timing logic against lag spikes

### Non-Responsibilities

- Does not own or manage the raw device state (`InputState` is injected)
- Does not handle input binding registration or action map management
- Does not dispatch input events to game systems (no EventBus coupling)
- Does not own any rendering or physics resources
- Does not create or destroy input devices

---

## Inputs / Outputs

### Inputs

| Source | Description |
|---|---|
| `InputState` | Shared raw device state snapshot (keyboard, mouse, gamepad) |
| `float delta` | Frame delta time in seconds (clamped to `MaxDeltaTime`) |
| `float time` | Accumulated engine time in seconds |
| `InputToken` | Atomic device input query unit |
| `InputChord` | Composed multi-token query unit |
| `GamepadAxis` | Axis index for analog stick / trigger queries |

### Outputs

| Output | Description |
|---|---|
| `bool IsDown` | Whether a token is currently held |
| `bool IsPressed` | Rising edge — token activated this frame |
| `bool IsReleased` | Falling edge — token released this frame |
| `bool IsLongPressed` | Token held beyond `LongPressThreshold` |
| `bool IsDoublePressed` | Token pressed twice within `DoublePressTime` window |
| `bool IsComboPressed / IsComboHeld` | Full chord state evaluation |
| `float GetAxis` | Filtered single-axis analog value `[-1, 1]` |
| `Vec2D<float> GetLeftStick / GetRightStick` | Processed 2D stick input with deadzone and curve |

---

## Pipeline

**Per-frame update flow (`Update → UpdateAll → UpdateToken`):**

1. Clamp incoming `delta` to `InputConstants.MaxDeltaTime`
2. Store `currentTime` for double-press window calculations
3. Iterate all keyboard tokens → `UpdateToken`
4. Iterate all mouse tokens → `UpdateToken`
5. Iterate all gamepad tokens → `UpdateToken`

**Per-token update (`UpdateToken`):**

1. Reset `doublePressed` flag (frame-scoped validity)
2. Accumulate `holdTimes` if token is down; reset to `0f` on release
3. If rising edge detected (`IsPressed`):
   - Check if `everPressed` and time delta ≤ `DoublePressTime` → set `doublePressed`
   - Otherwise record `lastPressTime` and set `everPressed`

---

## Dependencies

| Dependency | Role |
|---|---|
| `InputState` | Raw device state source (injected via constructor) |
| `ILogger` | Engine logger for lifecycle and trace diagnostics |
| `InputConstants` | Timing thresholds and analog configuration |
| `InputToken` | Unified input abstraction unit |
| `InputChord` | Composed multi-input abstraction |
| `InputDeviceType` | Device discrimination in token routing |
| `KeyCode` / `MouseButton` / `GamepadButton` | Enum sources for token index offsets |
| `GamepadAxis` | Axis index enum for analog queries |
| `Vec2D<float>` | Engine math type for 2D stick output |

---

## Notes

- **Token index layout** is derived at startup from actual enum sizes (keyboard → mouse → gamepad offset), ensuring no magic number index arithmetic.
- **Double-press state** is valid for exactly one frame (`doublePressed[]` is reset at the start of each `UpdateToken` call).
- **Lag spike protection** — `MaxDeltaTime = 0.05f` prevents a single frozen frame from falsely triggering long-press or skipping a double-press window.
- **No allocations in hot path** — all token arrays are statically cached; `ReadOnlySpan<InputToken>` is used in chord iteration to avoid enumerator boxing.
- All timing constants are centralized in `InputConstants` to ensure deterministic behavior across all devices.