# 'Input Analyzer' Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Module
- Criticality: High
- Update Frequency: Frame

---

## Subsystem Class Overview

- `InputAnalyzer` *(TKingEngine.Modules.Input.Analyzer)*
- `InputState` *(TKingEngine.Modules.Input.State — referenced, not provided)*
- `InputConstants` *(TKingEngine.Modules.Input.Constants)*
- `InputToken` *(TKingEngine.Abstractions.Input.Composition)*
- `InputChord` *(TKingEngine.Abstractions.Input.Composition)*
- `InputDeviceType` *(TKingEngine.Abstractions.Input.Devices.Type — referenced, not provided)*
- `GamepadAxis` *(TKingEngine.Abstractions.Input.Converter.Enum.Gamepad — referenced, not provided)*
- `ILogger` *(TKingEngine.Abstractions.Engine.Infrastructure.Logger — referenced, not provided)*
- `Vec2D<T>` *(TKingEngine.Abstractions.Engine.Math — referenced, not provided)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [X] | `InputAnalyzer.cs` | 🔴 HIGH | `Update(float delta, float time)` accepts `time` as `float`, but stores it in `currentTime` which is declared as `double`. At large engine runtimes, `float` precision (~7 decimal digits) loses sub-millisecond accuracy, making double-press timing windows silently unreliable. | The parameter type is `float` while the field is `double` — the value is implicitly widened but the precision is already lost at the call site. | Change the `time` parameter to `double`: `public void Update(float delta, double time)` to preserve the full precision of the accumulated engine time. |
| [ ] | `InputAnalyzer.cs` | 🟡 MEDIUM | After a confirmed double-press, `lastPressTime[index]` is reset to `0f` (a float literal assigned to a `double` field). This is semantically correct but inconsistent — using `0.0` or `0d` is the correct literal type for a `double` field. Additionally, resetting to `0` instead of a sentinel such as `double.MinValue` or `-1.0` technically means that at engine time ≈ 0 (startup), `timeSinceLast` could equal `currentTime`, which is an extremely small but real edge case. | Literal type mismatch (`0f` → `double`) and no explicit sentinel value for "never pressed". | Use `lastPressTime[index] = double.MinValue` as the reset sentinel, consistent with the `everPressed` guard that already exists but is cleared simultaneously. |
| [ ] | `InputAnalyzer.cs` | 🟡 MEDIUM | `GetIndex(InputToken token)` returns `0` as a fallback for unknown `InputDeviceType`. Index `0` is a valid keyboard key index (`KeyCode` entry at position 0), so an invalid device type silently reads and writes into the keyboard key slot, producing phantom state corruption. | The `_ => 0` default case in the switch expression maps unknown devices to a valid array index. | Return `-1` for unknown devices and add a bounds check before any array access, or `throw new ArgumentOutOfRangeException(nameof(token))` to make invalid usage explicit. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputAnalyzer.cs` | 🔴 HIGH | LINQ is used in static field initializers for `KeyboardTokens`, `MouseTokens`, and `GamepadTokens` via `.Select(...).ToArray()`. While these are only evaluated once (static init), LINQ is explicitly disallowed in frame-critical code per engine rules. More importantly, if the static type is first accessed during a frame, the allocation occurs on that frame. | `.Select().ToArray()` uses LINQ and an intermediate enumerator allocation. | Replace with a plain `for` loop and manual array fill in a static constructor or a helper method: `var arr = new InputToken[keys.Length]; for (int i = 0; i < keys.Length; i++) arr[i] = new InputToken(..., (int)keys[i]); return arr;` |
| [ ] | `InputAnalyzer.cs` | 🟡 MEDIUM | `UpdateAll()` uses `foreach` over `MouseTokens` in the mouse update loop (`for (int i = 0; i < MouseButtons.Length; i++)` is correct for keyboard and gamepad, but the loop variable comment reads `i < MouseButtons.Length` while the condition correctly uses `MouseButtons.Length` — no actual bug, but the spacing inconsistency `i  <` is a style artifact). More relevantly, `IsDown` and `IsPressed` are each called once per token inside `UpdateAll` and again potentially per-frame from game code — the state is re-read from `InputState` each time with no caching. | No frame-level caching of `IsDown` / `IsPressed` per token. | For the `UpdateAll` loop, pass the `isDown` result through once (already done correctly via the `isDown` parameter to `UpdateToken`) — this is fine. No further change needed here; flag is informational. |
| [ ] | `InputChord.cs` | 🟢 LOW | `InputChord` constructor calls `Array.Sort(copy, Compare)` using a static method group as a `Comparison<InputToken>` delegate. Each construction allocates a delegate object on the heap if the JIT does not cache it. Chords are likely constructed at binding setup time (not per-frame), so impact is low, but worth noting. | `Array.Sort(T[], Comparison<T>)` creates a delegate wrapper around the static method. | Use a static readonly `Comparison<InputToken>` field: `private static readonly Comparison<InputToken> TokenComparer = Compare;` and pass `TokenComparer` to `Array.Sort`. This eliminates repeated delegate allocation. |

### Focus Areas

- GC pressure / allocations — LINQ in static token cache initializers (see above).
- Cache inefficiency — `IsDown` re-reads bit-fields from `InputState` on every call; acceptable given current design.
- Redundant state updates — none detected beyond the above.
- Unmanaged resource leaks — not applicable; all fields are managed arrays.
- GPU / driver bottlenecks — not applicable to this subsystem.

---

## 3. ARCHITECTURAL ISSUES

**No layer violations detected.**

- `InputAnalyzer` resides in `TKingEngine.Modules.Input` and depends only on `TKingEngine.Abstractions.Input` and `TKingEngine.Modules.Input` — fully compliant with the Modules layer rules.
- `InputToken` and `InputChord` reside in `TKingEngine.Abstractions.Input.Composition` and have zero dependencies on other layers — fully compliant.
- `InputConstants` resides in `TKingEngine.Modules.Input.Constants` — appropriate; constants are module-internal and not abstraction-layer concerns.
- `ILogger` is consumed via interface from `TKingEngine.Abstractions` — correct injection pattern.
- `Vec2D<float>` is used from the engine math abstraction — compliant with the math system rules.
- No Microsoft DI, no `IServiceProvider`, no reflection-based resolution detected.
- Constructor injection is used exclusively — correct per engine DI rules.

---

## 4. MEMORY / LIFECYCLE RISKS

- `InputAnalyzer` allocates four `float[]` / `double[]` / `bool[]` arrays in the constructor, sized by `TotalTokens`. These are fixed-size and long-lived — no lifecycle risk.
- `InputAnalyzer` does **not** implement `IDisposable`. There are no unmanaged resources or subscriptions held, so this is acceptable as-is. If `InputState` later adds native handles or event hooks, `InputAnalyzer` should be revisited.
- Static cached arrays (`KeyboardKeys`, `MouseButtons`, `GamepadButtons`, `KeyboardTokens`, `MouseTokens`, `GamepadTokens`) are class-level statics and are never released. This is intentional and correct for a singleton-lifetime system, but would be a leak if `InputAnalyzer` were used in a scoped/reloadable context.
- No double-disposal risk detected — no `Dispose` path exists.
- No orphaned resources or unmanaged handles detected.

---

## 5. SUMMARY

### Key Issues

1. **`time` parameter precision loss (🔴 HIGH)** — `Update(float delta, float time)` silently degrades `double currentTime` to `float` precision. At longer runtimes this breaks double-press detection. Fix: change parameter to `double`.
2. **`GetIndex` silent fallback to index 0 (🟡 MEDIUM)** — Invalid `InputDeviceType` writes phantom state into keyboard slot 0. Fix: return `-1` or throw.
3. **Double-press reset sentinel (🟡 MEDIUM)** — Resetting `lastPressTime` to `0f` instead of a proper sentinel could cause a theoretical edge case at startup. Fix: use `double.MinValue`.
4. **LINQ in static initializers (🔴 HIGH per engine rules)** — `KeyboardTokens`, `MouseTokens`, `GamepadTokens` use `.Select().ToArray()`. Violates the no-LINQ rule. Fix: replace with explicit `for` loops.
5. **Delegate allocation in `InputChord` sort (🟢 LOW)** — Cache the `Comparison<InputToken>` delegate as a static field.

### Risk Level of Subsystem

**Medium-High.** The core input state logic is sound and architecturally clean. The primary risks are the `float`-to-`double` precision loss on engine time (a real correctness bug at runtime scale) and the LINQ usage violating engine coding rules. All other findings are minor.

### Recommended Priority Order of Fixes

1. Fix `Update` signature — `float time` → `double time` *(correctness, 🔴 HIGH)*
2. Replace LINQ in static token cache initializers with `for` loops *(rule compliance, 🔴 HIGH)*
3. Fix `GetIndex` fallback — `_ => 0` → throw or return `-1` with guard *(correctness, 🟡 MEDIUM)*
4. Replace `lastPressTime[index] = 0f` with a proper sentinel *(robustness, 🟡 MEDIUM)*
5. Cache `Comparison<InputToken>` delegate in `InputChord` *(micro-optimization, 🟢 LOW)*