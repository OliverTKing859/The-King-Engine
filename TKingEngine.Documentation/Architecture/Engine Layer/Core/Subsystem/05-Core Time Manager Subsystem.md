# Time Subsystem Documentation

## Subsystem Class Overview

- `TimeManager` — Primary implementation of both variable and fixed timing
- `ITime` — Interface for variable-step frame timing
- `IFixedTime` — Interface for fixed-step simulation timing

---

## Summary

The Time subsystem provides a unified timing model for the engine runtime.

- **Primary purpose:** Deliver accurate per-frame delta time and drive fixed-step simulation ticks.
- **Why it exists:** Decouples rendering timing (variable frame rate) from simulation timing (deterministic fixed rate), preventing physics and gameplay logic from being frame-rate dependent.
- **Problem solved:** Without a dedicated time manager, systems would receive inconsistent update rates, leading to unstable simulation and non-deterministic behavior across hardware.

---

## Responsibilities

- Tracking per-frame delta time (scaled and unscaled)
- Clamping raw delta time to prevent instability after stalls or debugger pauses
- Accumulating unprocessed time between fixed-step ticks
- Computing the number of fixed simulation ticks to execute per frame
- Providing a render-side interpolation alpha for smooth visual output
- Counting total frames and fixed simulation ticks

### Non-Responsibilities

- Does not own or drive the main loop
- Does not apply time scale logic beyond identity (no time-scale multiplier)
- Does not dispatch timing events to other systems
- Does not manage scene-specific or subsystem-local timers
- Does not handle platform clock queries (raw delta time is provided externally)

---

## Inputs / Outputs

### Inputs

| Input | Type | Description |
|---|---|---|
| `rawDeltaTime` | `double` | Time elapsed since the last frame in seconds, provided by the platform layer via `BeginFrame()` |
| `fixedDeltaTime` | `double` | Optional constructor parameter defining the fixed tick rate (default: `1/60` s) |

### Outputs

| Output | Type | Description |
|---|---|---|
| `DeltaTime` | `double` | Clamped, scaled delta time for the current frame |
| `UnscaledDeltaTime` | `double` | Clamped raw delta time without any scaling |
| `FrameCount` | `ulong` | Total frames processed since construction or last reset |
| `FixedDeltaTime` | `double` | Configured duration of one fixed simulation step |
| `TickCount` | `ulong` | Total fixed ticks consumed since construction or last reset |
| `ConsumeFixedTicks()` | `int` | Number of fixed-step ticks to execute for the current frame |
| `GetInterpolationAlpha()` | `double` | Render interpolation factor in range `[0, 1]` |

---

## Pipeline

Executed once per frame by the engine main loop:

1. **`BeginFrame(rawDeltaTime)`**
   - Clamp raw delta to `MaxDeltaTime` (0.25 s) to absorb stalls
   - Write `DeltaTime` and `UnscaledDeltaTime`
   - Increment `FrameCount`
   - Add clamped delta to internal `accumulator`

2. **`ConsumeFixedTicks()`**
   - Drain `accumulator` in `FixedDeltaTime`-sized steps
   - Cap at `MaxTicksPerFrame` (5) ticks per frame to prevent spiral-of-death
   - Increment `TickCount` per consumed tick
   - Return tick count to caller for simulation loop iteration

3. **Fixed simulation loop** *(caller responsibility)*
   - Caller executes simulation systems N times, where N = returned tick count

4. **`GetInterpolationAlpha()`**
   - Called at render stage
   - Returns `accumulator / FixedDeltaTime` for sub-tick render interpolation

5. **`Reset()`** *(optional, scene transitions)*
   - Clears all runtime counters and accumulator
   - Fixed timestep configuration is preserved

---

## Dependencies

| Dependency | Kind | Role |
|---|---|---|
| `ITime` | Internal interface | Abstracts variable-step frame timing |
| `IFixedTime` | Internal interface | Abstracts fixed-step simulation timing |
| `System.Math` | BCL | Used for `Math.Min` delta time clamping |

No external libraries required. No EventBus coupling. No Silk.NET dependency.

---

## Notes

- **Spiral-of-death protection:** `MaxTicksPerFrame = 5` caps tick drain. Residual accumulator time is carried to the next frame, not discarded.
- **Delta time clamping:** `MaxDeltaTime = 0.25` s prevents large time jumps caused by debugger breaks or OS scheduling delays.
- **Interpolation ownership:** `GetInterpolationAlpha()` is purely read-only. The render system is responsible for applying the alpha to entity states.
- **Thread safety:** `TimeManager` is not thread-safe. It is designed for single-threaded execution on the main engine loop thread.
- **Reset behavior:** `Reset()` does not alter `FixedDeltaTime`. It is safe to call across scene transitions for deterministic replay scenarios.