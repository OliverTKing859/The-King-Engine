# Input Subsystem Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Module (`InputState`) + Abstractions (`IInputSink`) + Infrastructure (`KeyConverter`, `MouseConverter`, `GamepadConverter`)
- Criticality: High
- Update Frequency: Frame (CommitFrame/EndFrame) + Event-driven (OnKey*, OnMouse*, OnGamepad*)

---

# OUTPUT FORMAT

## Subsystem Class Overview

- `InputState` — Central runtime state container for all input sources. Implements `IInputSink`. Belongs to `TKingEngine.Modules.Input.State`.
- `IInputSink` — Abstraction interface defining the low-level input event sink contract. Belongs to `TKingEngine.Abstractions.Input.State`.
- `KeyConverter` — Static Silk.NET → engine `KeyCode` lookup converter. Belongs to `TKingEngine.Infrastructure.Input.SilkNet.Converter.Keyboard`.
- `MouseConverter` — Static Silk.NET → engine `MouseButton` lookup converter. Belongs to `TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse`.
- `GamepadConverter` — Static Silk.NET → engine `GamepadButton` lookup converter. Belongs to `TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad`.

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputState.cs` | 🟡 MEDIUM | `MouseDelta` accumulation is reset in `CommitFrame` but never validated against frame boundary. If `CommitFrame` is called multiple times per frame by mistake, accumulated delta is lost mid-frame. | The XML comment on `CommitFrame` states "Must not be called multiple times per frame" but there is no guard or assertion enforcing this contract. | Add a debug-mode guard (e.g. an `#if DEBUG` bool flag `_frameCommitted`) that asserts `CommitFrame` is only called once per frame, and is cleared in `EndFrame`. |
| [ ] | `InputState.cs` | 🟡 MEDIUM | `GetCurrentKey` and `GetPreviousKey` do not validate that `index` is within the 128-bit range (0–127). Passing an out-of-range `KeyCode` index silently corrupts the bitmask — `1UL << (index & 63)` will produce a valid-looking but incorrect bit in the wrong segment if `index` is negative or exceeds 127. | The `& 63` mask in `Bit()` suppresses the shift overflow but does not prevent a wrong `high` classification for negative values, since `index >= 64` would be false for negative inputs, landing them incorrectly in the low segment. | Add an `(uint)index < 128` guard (analogous to the gamepad axis guard) at the start of `Bit()`, or in `OnKeyDown`/`OnKeyUp`. Log a warning and return early on violation. |
| [ ] | `InputState.cs` | 🟢 LOW | `EndFrame` is a no-op stub with only comments. If `InputManager` depends on it existing for future hooks, the empty method is fine — but if it is never called or its call is accidentally removed, no error surfaces. | No enforcement that `EndFrame` is always paired with `CommitFrame`. | Document explicitly that `EndFrame` is intentionally reserved. Consider adding a `#if DEBUG` assertion that `CommitFrame` was called before `EndFrame` this frame. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputState.cs` | 🟡 MEDIUM | `Enum.GetValues<GamepadAxis>().Length` is called at field initializer time (once, on class construction). This allocates a temporary array at startup via the `Enum.GetValues<T>()` call, which returns a new array each call in .NET. | `Enum.GetValues<T>()` always allocates a new array. This is only called once at startup, so GC impact is negligible — but it is unnecessary if `GamepadAxis` count is a known constant. | Cache the length as a `private const int GamepadAxisCount = ...` if the enum count is stable, or store the result: `private static readonly int AxisCount = Enum.GetValues<GamepadAxis>().Length;` to make intent explicit and avoid any future accidental repeated calls. |
| [ ] | `KeyConverter.cs` / `MouseConverter.cs` / `GamepadConverter.cs` | 🟢 LOW | All three converters use `FrozenDictionary` with `GetMappings()` using `IEnumerable<(K, V)>` and `yield return`. At startup this allocates an enumerator and a temporary `Dictionary<K, V>` before freezing. This is a one-time startup cost and is fully acceptable, but could be noted for future profiling. | Iterator state machine allocation + temporary dictionary. | No action required at this time. Already a good pattern. Noted only for completeness. |
| [ ] | `InputState.cs` | 🟢 LOW | `logger.Warn(...)` inside `OnGamepadAxis` uses string interpolation (`$"Invalid gamepad axis index: {index}"`), which allocates a new string on every invalid call. | String interpolation always allocates. In a hot-path guard this is acceptable since it only triggers on invalid input, but it is worth noting. | Use `string.Create` or a cached format if this path is ever expected to be hit frequently. For now acceptable as-is since it is an error path. |

---

## 3. ARCHITECTURAL ISSUES

No layer violations were found. All classes correctly respect the defined layer constraints:

- `IInputSink` is in `Abstractions` and references only engine-internal types (`Vec2D`, engine enums). ✅
- `InputState` is in `Modules` and depends only on `Abstractions` types. ✅
- `KeyConverter`, `MouseConverter`, and `GamepadConverter` are in `Infrastructure` and correctly depend only on `Abstractions` engine enums, wrapping Silk.NET types. ✅
- No Infrastructure types leak into `Modules` or `Abstractions`. ✅
- No Microsoft DI or reflection-based injection is used. ✅
- Engine math type `Vec2D<float>` is used correctly in `IInputSink` and `InputState`. No Silk.NET math types are used. ✅

**Minor observation:** `InputState` takes `ILogger` via constructor injection — this is the correct manual DI pattern. ✅

---

## 4. MEMORY / LIFECYCLE RISKS

- `InputState` holds no unmanaged resources and does not implement `IDisposable`. This is correct given no unmanaged handles are owned. ✅
- The `Axes` array is allocated once at construction with a fixed size and reused across all frames — no per-frame allocation. ✅
- `FrozenDictionary` instances in all three converters are `static readonly` and live for the application lifetime — no disposal risk. ✅
- `MouseDelta` and `ScrollDelta` are reset each frame in `CommitFrame`, preventing stale accumulation carry-over. ✅
- No `IDisposable` lifecycle is needed or missing based on the provided code. ✅

---

## 5. SUMMARY

### Key Issues

1. **No out-of-range guard on `KeyCode` index** (`InputState.cs`) — a corrupted or unknown `KeyCode` enum value could silently write to the wrong bitmask segment without any warning. The analogous guard already exists for `GamepadAxis` and should be mirrored for keyboard keys. *(Medium)*

2. **No debug-mode enforcement of `CommitFrame` single-call contract** (`InputState.cs`) — the contract is documented but not enforced. In a frame-driven engine, accidental double-invocation would silently drop accumulated mouse delta mid-frame. *(Medium)*

3. **`Enum.GetValues<GamepadAxis>().Length` at field init** (`InputState.cs`) — minor startup allocation, easily eliminated with a cached static or constant. *(Low)*

### Risk Level

**Low–Medium.** The subsystem is architecturally sound and correctly layered. The two medium-priority issues are defensive correctness gaps rather than active bugs under normal operation. No critical crashes, memory leaks, or architectural violations were identified.

### Recommended Priority Order of Fixes

1. Add `(uint)index < 128` guard in `Bit()` or `OnKeyDown`/`OnKeyUp` with a logger warning (mirrors existing gamepad axis guard).
2. Add `#if DEBUG` single-call assertion for `CommitFrame` / `EndFrame` pairing.
3. Cache `Enum.GetValues<GamepadAxis>().Length` as a static field or constant to eliminate the startup array allocation.