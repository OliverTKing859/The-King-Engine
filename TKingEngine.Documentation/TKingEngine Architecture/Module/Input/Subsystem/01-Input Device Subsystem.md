# Input Device Subsystem Documentation

## Subsystem Class Overview

- `IInputDevice` — Abstractions layer contract for all input devices
- `InputDevice` — Abstract base class providing shared lifecycle and sink binding logic
- `KeyboardDevice` — Silk.NET keyboard implementation
- `MouseDevice` — Silk.NET mouse implementation
- `GamepadDevice` — Silk.NET gamepad implementation
- `SilkNetInputFactory` — Static factory for device construction
- `InputDeviceConfig` — Configuration DTO for device creation flags

---

## Summary

The Input Device Subsystem bridges raw Silk.NET hardware input APIs and the engine's
abstraction layer (`IInputSink`). It exists to isolate all platform-specific input concerns
from engine systems that consume input state.

Each device translates raw hardware events into engine-level input calls on `IInputSink`.
The factory (`SilkNetInputFactory`) constructs only the devices enabled via `InputDeviceConfig`,
keeping startup composition explicit and controlled.

---

## Responsibilities

- Device lifecycle management: `Initialize`, `RegisterEvents`, `UnregisterEvents`, `Dispose`
- Event-driven key and button input forwarding to `IInputSink`
- Mouse delta calculation and cursor spike suppression after mode transitions
- Analog stick and trigger polling with dead-zone threshold filtering
- Analog-to-digital trigger mapping via configurable `TriggerThreshold`
- Safe sink binding via duplicate registration guard (`TryRegister` / `TryUnregister`)
- Conditional device instantiation based on `InputDeviceConfig` flags

### Non-Responsibilities

- Does not interpret or analyze input semantics (owned by `InputState` / `InputAnalyzer`)
- Does not manage input action mappings or rebinding
- Does not own or manage `IInputSink` lifetime
- Does not handle hot-plug or runtime device reconnection
- Does not perform input buffering or frame accumulation
- Does not create gameplay logic

---

## Inputs / Outputs

### Inputs

- `IInputContext` — Silk.NET context providing access to connected hardware devices
- `InputDeviceConfig` — Flags controlling which device types are instantiated
- `ILogger` — Engine logger for lifecycle and debug tracing
- Raw hardware events: key press/release, mouse move/click/scroll, gamepad button/axis/trigger
- `IInputSink` — Target sink passed into `RegisterEvents` and `Poll`

### Outputs

- `IInputSink.OnKeyDown` / `OnKeyUp` — Mapped key events
- `IInputSink.OnMouseMove` — Position + delta mouse movement
- `IInputSink.OnMouseButtonDown` / `OnMouseButtonUp` — Mapped mouse button events
- `IInputSink.OnScroll` — Scroll wheel axis value
- `IInputSink.OnGamepadButtonDown` / `OnGamepadButtonUp` — Digital button events
- `IInputSink.OnGamepadAxis` — Analog stick and trigger float values
- `IReadOnlyList<IInputDevice>` — Device list returned by `SilkNetInputFactory.Create`

---

## Pipeline

**Startup (per device):**
1. `SilkNetInputFactory.Create` reads `InputDeviceConfig` flags
2. Enabled devices are instantiated with `IInputContext` and `ILogger`
3. `Initialize` is called — hardware connection is validated and logged
4. `RegisterEvents` is called — sink is bound, Silk.NET callbacks are attached

**Per-frame (Update Loop):**
1. Silk.NET dispatches hardware events → event handlers forward to `IInputSink`
2. `Poll` is called for polling-based devices (gamepad analog + triggers only)
3. Analog stick values are compared against cached state — only changed axes are forwarded
4. Trigger values are forwarded as analog axis + evaluated against `TriggerThreshold` for digital mapping

**Shutdown:**
1. `UnregisterEvents` detaches all Silk.NET callbacks and clears sink reference
2. `Dispose` finalizes device cleanup and logs shutdown

##### Notes
- `KeyboardDevice` and `MouseDevice` are fully event-driven — `Poll` is a no-op
- `GamepadDevice` uses a hybrid: event-driven buttons + polling-based analog/triggers
- Mouse delta suppression (`skipNextDelta`) fires once after cursor mode transitions to prevent input spikes

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `Silk.NET.Input` | Hardware device access (`IKeyboard`, `IMouse`, `IGamepad`, `IInputContext`) |
| `IInputSink` | Engine-level target for all forwarded input events |
| `ILogger` | Lifecycle and debug logging |
| `KeyConverter` | Maps `Silk.NET.Input.Key` → engine `KeyCode` |
| `MouseConverter` | Maps `Silk.NET.Input.MouseButton` → engine `MouseButton` |
| `GamepadConverter` | Maps `Silk.NET.Input.ButtonName` → engine `GamepadButton` |
| `InputDeviceConfig` | Startup flag DTO controlling which devices are created |

---

## Notes

- **Registration guard:** `TryRegister` / `TryUnregister` in `InputDevice` prevent duplicate
  Silk.NET event subscriptions. Duplicate registration would cause doubled input events in the pipeline.
- **Analog dead-zone threshold:** Stick axes use a `0.001f` epsilon comparison to suppress
  noise from idle analog hardware. This is a fixed constant — no runtime configuration.
- **Trigger threshold:** `GamepadDevice.TriggerThreshold` defaults to `0.5f` and is publicly
  settable, allowing the bootstrapper to configure per-game sensitivity.
- **Mouse spike suppression:** `MouseDevice.ResetDelta` must be called explicitly after any
  cursor mode change to correctly suppress the next delta frame.
- **Hot-plug:** Not supported. Device availability is determined once at factory creation time.
  Future iterations may introduce runtime device connection handling.
- **Threading:** All Silk.NET input events are dispatched on the main window thread.
  No thread-safety measures are required within this subsystem.