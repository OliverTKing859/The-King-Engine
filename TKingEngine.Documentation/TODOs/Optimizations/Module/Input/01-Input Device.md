# Input Subsystem — Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

- **Layer:** Infrastructure
- **Criticality:** High
- **Update Frequency:** Event-driven + Frame (Gamepad Poll)

---

## Subsystem Class Overview

| Class / Interface | Layer | Type |
|---|---|---|
| `InputDevice.cs` | Infrastructure | Abstract base class |
| `MouseDevice.cs` | Infrastructure | Concrete device |
| `KeyboardDevice.cs` | Infrastructure | Concrete device |
| `GamepadDevice.cs` | Infrastructure | Concrete device |
| `SilkNetInputFactory.cs` | Infrastructure | Static factory |
| `InputDeviceConfig.cs` | Infrastructure | Configuration DTO |
| `IInputDevice.cs` | Abstractions | Interface |

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------|:--------:|:--------|:------|:--------------|
| [ ] | `GamepadDevice.cs` | 🔴 HIGH | Trigger analog values are sent every frame unconditionally, even when unchanged | `Poll()` calls `sink.OnGamepadAxis(LeftTrigger/RightTrigger, ...)` without delta-checking, unlike the thumbstick code which uses a `0.001f` threshold guard | Add `lastLeftTrigger` / `lastRightTrigger` fields and only forward when `|value - last| > 0.001f`, consistent with thumbstick logic |
| [ ] | `GamepadDevice.cs` | 🟡 MEDIUM | `Poll()` receives an `IInputSink` parameter but the class already stores `sink` from `RegisterEvents`; the two sinks can diverge | The `IInputDevice` interface passes a sink to both `RegisterEvents` and `Poll`. If the caller passes different sinks, gamepad button events go to one sink and analog events to another | Use only the stored `sink` field inside `Poll()` (ignore the parameter), or assert both are the same reference and log a warning if they differ |
| [ ] | `InputDevice.cs` | 🟡 MEDIUM | `Dispose()` has no double-dispose guard; subclasses overriding `Dispose` and calling `base.Dispose()` multiple times can leave dangling event subscriptions if they unsubscribe after `sink` is already null | No `isDisposed` guard in the base class | Add a `private bool isDisposed` flag in `InputDevice`; guard `Dispose()` with it and call `GC.SuppressFinalize(this)` |
| [ ] | `MouseDevice.cs` | 🟢 LOW | `skipNextDelta` is set in `ResetDelta()` but `lastPosition` is also updated at that moment — if the mouse moves between `ResetDelta()` and the next `OnMouseMove`, the stored position is already stale | `lastPosition = mouse.Position` is sampled once at reset time, not at the moment the skipped event fires | Remove `lastPosition = mouse.Position` from `ResetDelta()`; let `OnMouseMove` capture the actual position when the skip fires (it already does: `lastPosition = position` inside the `skipNextDelta` branch) |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------|:--------:|:--------|:------|:--------------|
| [ ] | `GamepadDevice.cs` | 🔴 HIGH | Trigger analog events fired every frame even when value is unchanged | No delta-guard on `OnGamepadAxis(LeftTrigger/RightTrigger, ...)` calls in `Poll()` | Delta-cache with `0.001f` threshold — same pattern as thumbsticks |
| [ ] | `MouseDevice.cs` | 🟢 LOW | `new Vec2D<float>(0, 0)` allocates a new struct instance on every skipped-delta and first-position event | Struct literal created inline in two separate branches instead of using a shared static field | Cache as `private static readonly Vec2D<float> Zero = new(0, 0)` and reuse |

### Focus Areas

- **GC pressure / allocations** — `Vec2D` zero-literal duplication (minor)
- **Redundant state updates** — trigger axes sent unconditionally every frame (significant)
- **Unmanaged resource leaks** — none detected; all handles are managed Silk.NET wrappers

---

## 3. ARCHITECTURAL ISSUES

### 🟡 MEDIUM — Dual-sink contract in `IInputDevice`

Both `RegisterEvents(IInputSink)` and `Poll(IInputSink)` accept a sink, creating an implicit contract that both must be identical. The interface does not enforce this. `GamepadDevice` exposes the divergence risk most clearly because button events use the stored `sink` field while `Poll()` uses the parameter.

**Recommendation:** Remove the `sink` parameter from `Poll()` at the interface level and require devices to use the sink bound via `RegisterEvents`. This makes the lifecycle unambiguous.

---

### 🟢 LOW — `InputDeviceConfig` belongs in Abstractions, not Infrastructure

`InputDeviceConfig` is a pure data object with no infrastructure dependency and no Silk.NET types. Moving it to Abstractions would allow the Root/Bootstrapper layer to construct configuration without taking a dependency on the Infrastructure layer internals.

---

### 🟢 LOW — `SilkNetInputFactory` is static

A static factory cannot be mocked, replaced, or tested in isolation. Prefer an `ISilkNetInputFactory` interface with a concrete class wired at the Bootstrapper level, consistent with the engine's manual constructor injection pattern.

---

## 4. MEMORY / LIFECYCLE RISKS

### ⚠ No double-dispose guard in `InputDevice`

Without an `isDisposed` flag, calling `Dispose()` twice will attempt `UnregisterEvents()` twice. `TryUnregister()` catches the second call because `isRegistered` is already `false`, but a subclass with custom dispose logic could still double-detach Silk.NET event delegates.

**Fix:** Add `private bool isDisposed` to `InputDevice.Dispose()` and guard the body with it.

---

### ⚠ Silk.NET event handlers hold implicit object references

If `UnregisterEvents()` is never called (e.g. abnormal shutdown), the Silk.NET device retains a delegate reference to the `InputDevice` instance, preventing garbage collection. The `Dispose()` base call mitigates this in normal flow, but no finalizer fallback exists.

**Note:** This is acceptable given the engine's deterministic lifecycle, but worth documenting as a known risk.

---

### ✅ No unmanaged resources

All device objects are managed wrappers over Silk.NET handles. No `SafeHandle` or native allocations detected — lifecycle risk is limited to event subscription leaks.

---

## 5. SUMMARY

### Key Issues

1. **Trigger delta-cache missing** — trigger axes forwarded every frame without a change-check, unlike the consistent thumbstick pattern already in the same class.
2. **Dual-sink API design** — `IInputDevice` passes a sink to both `RegisterEvents` and `Poll`, creating a silent divergence risk in `GamepadDevice`.
3. **Missing `isDisposed` guard** — low risk today but becomes a correctness issue as more subclasses are added.
4. **`ResetDelta()` stale position** — minor logical inconsistency in `MouseDevice`, harmless in practice due to the skip branch already correcting it.

### Risk Level

> **MEDIUM** — The subsystem is structurally sound with no crashes or data corruption risks. The highest-priority fix is a straightforward delta-cache addition. Layer boundaries are respected with two minor caveats.

### Recommended Priority Order of Fixes

| # | Fix | Priority |
|:-:|:----|:--------:|
| 1 | Add delta-guard for trigger axes in `GamepadDevice.Poll()` | 🔴 HIGH |
| 2 | Unify sink usage in `GamepadDevice` — use stored `sink` in `Poll()` | 🟡 MEDIUM |
| 3 | Add `isDisposed` guard to `InputDevice.Dispose()` | 🟡 MEDIUM |
| 4 | Remove redundant `lastPosition` assignment from `MouseDevice.ResetDelta()` | 🟢 LOW |
| 5 | Refactor `IInputDevice.Poll(IInputSink)` to remove the sink parameter | 🟢 LOW |
| 6 | Move `InputDeviceConfig` to Abstractions layer | 🟢 LOW |
| 7 | Extract `ISilkNetInputFactory` interface | 🟢 LOW |