# Module: Input, Cursor, Window und Core — Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Root
- Criticality: Engine Core
- Update Frequency: Frame (Input), Event-driven (Window, Cursor), Startup (Core)

---

## Subsystem Class Overview

- `CoreModule` — Provides shared engine services: EventBus, TimeManager, Logger. No external dependencies.
- `WindowModule` — Creates and manages the native window via Silk.NET (`SilkNetWindow`) and the `WindowManager` abstraction.
- `InputModule` — Full input pipeline: state, registry, analyzer, context manager, device polling via Silk.NET.
- `CursorModule` — Bridges window and input to provide a unified cursor abstraction via `ICursor` / `CursorManager`.

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `CursorModule.cs` | 🔴 HIGH | `Manager` is typed as `ICursor?` (nullable) but is never guarded against `null` in `Activate`. Callers accessing `Manager` after a missing mouse device will silently receive `null` without any compile-time safety enforcement beyond the nullable annotation. | No `IValidatableModule` is implemented on `CursorModule`, so there is no lifecycle phase that verifies `Manager` was set before the module is used by other systems. | Either implement `IValidatableModule` and throw a descriptive exception when a mouse is required but missing, or document and enforce the nullable contract explicitly so all consumers perform a null-check before use. |
| [ ] | `InputModule.cs` | 🟡 MEDIUM | `Validate()` only checks `Manager` and `QueryService`, but `State`, `Registry`, `Analyzer`, and `ContextManager` are all constructed in `Wire()` and equally critical. A failed construction of any of these would go undetected until a runtime NullReferenceException in a frame update. | Incomplete validation coverage. | Add `ArgumentNullException.ThrowIfNull` for `State`, `Registry`, `Analyzer`, and `ContextManager` in the `Validate()` phase to ensure consistent and complete lifecycle safety. |
| [ ] | `WindowModule.cs` | 🟡 MEDIUM | `WindowModule` passes `new WindowSettings()` and `new OpenGLSettings()` hardcoded inside `Wire()`. If these settings need to be configurable (resolution, vsync, GL version), there is no injection point and the values are silently defaulted. | Settings are instantiated inline rather than injected or resolved from a configuration source. | Accept `WindowSettings` and `OpenGLSettings` as constructor parameters or resolve them from a configuration object passed through `IEngineModuleContext`. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `CursorModule.cs` | 🟡 MEDIUM | `.OfType<MouseDevice>()` followed by `.FirstOrDefault()` is LINQ used during the `Activate` phase. While `Activate` is not a per-frame hot path, it allocates an iterator object and relies on type-checked enumeration over the device list. | LINQ used on a device collection during activation. | Since this is a one-time activation call it is not a frame-critical issue, but for consistency with the engine's no-LINQ rule, replace with a manual loop: `foreach (var d in input.Manager.Devices) { if (d is MouseDevice m) { mouse = m; break; } }` |

---

## 3. ARCHITECTURAL ISSUES

**`WindowModule` directly references `CoreModule.Logger` for `SilkNetWindow` construction**

`WindowModule.Wire()` passes `core.Logger` into `SilkNetWindow`, which is an Infrastructure type. This means the Root layer is mediating a dependency between Infrastructure (`SilkNetWindow`) and a Core service (`Logger`), which is acceptable within Root as orchestrator. However, if `SilkNetWindow` accepts `ILogger` from Abstractions, this is architecturally clean. If it accepts a concrete `Logger` type from Core, this would be a layer violation. Based on the provided code the type is `ILogger` (Abstractions), so this is currently acceptable.

**`CursorModule` accesses `input.Manager.Devices` directly**

`CursorModule` reaches into `InputModule.Manager.Devices` to find a `MouseDevice`. This creates a coupling from `CursorModule` → `InputManager` → device list internals. A cleaner approach would be for `InputModule` to expose a dedicated `TryGetDevice<T>()` method or a `MouseDevice?` property, so `CursorModule` does not need to know about `InputManager`'s internal device collection structure.

**`WindowModule` does not implement `IValidatableModule` for `core`**

`core` is resolved in `Wire()` but only `Window` and `Manager` are validated. A broken `CoreModule` reference would not be caught during validation.

---

## 4. MEMORY / LIFECYCLE RISKS

> **Engine Design Note:** Classes in this engine manage their own lifecycle and disposal internally. Disposal concerns are therefore only raised when a class demonstrably cannot self-dispose based on the provided code.

**No lifecycle risks identified** for `CursorModule`, `CoreModule`, `WindowModule`, or `InputModule` based on the provided code. Each subsystem is responsible for its own teardown, consistent with the engine's self-managed lifecycle pattern.

---

## 5. SUMMARY

**Key Issues**

- `CursorModule.Manager` is silently nullable with no validation phase — callers must null-check, but this contract is not enforced by the module lifecycle.
- `InputModule.Validate()` has incomplete coverage — 4 out of 6 constructed subsystems are not validated.
- `WindowModule` uses hardcoded `WindowSettings` and `OpenGLSettings` — no configuration injection point exists.
- LINQ used in `CursorModule.Activate()` violates the engine's no-LINQ convention, even though it is not in a hot path.
- `CursorModule` is coupled to `InputManager.Devices` internals rather than a clean query API.

**Risk Level**

| Module | Risk Level |
|--------|-----------|
| `CoreModule` | 🟢 LOW — stable, minimal, no external dependencies |
| `WindowModule` | 🟡 MEDIUM — hardcoded settings, no configuration injection |
| `InputModule` | 🟡 MEDIUM — incomplete validation, otherwise well-structured |
| `CursorModule` | 🟡 MEDIUM — nullable manager, LINQ usage, internal coupling |

**Recommended Priority Order of Fixes**

1. 🟡 Add `IValidatableModule` to `CursorModule` or enforce the nullable `Manager` contract explicitly for all consumers.
2. 🟡 Extend `InputModule.Validate()` to cover all six constructed subsystems.
3. 🟡 Replace LINQ in `CursorModule.Activate()` with a manual loop.
4. 🟡 Inject `WindowSettings` / `OpenGLSettings` into `WindowModule` rather than hardcoding them.
5. 🟢 Expose a clean `TryGetDevice<T>()` API on `InputModule` to remove internal coupling from `CursorModule`.
6. 🟢 Add `ArgumentNullException.ThrowIfNull(core, ...)` to `WindowModule.Validate()`.