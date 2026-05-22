# Engine Context Subsystem — Maintenance & Analysis Report

**AI Instructions**

You are analyzing a C# 14 / .NET 10 engine subsystem.

### STRICT RULES

- Use ONLY the provided code
- Do NOT assume missing classes or systems
- Do NOT invent features or architecture
- Follow the described engine architecture exactly
- All suggestions must be compatible with C# 14 / .NET 10

---

## ENGINE ARCHITECTURE RULES

### Layer Constraints

- Abstractions:
  - Must NOT reference any other layer
- Core:
  - Only depends on Abstractions
- Modules:
  - May depend on Core + Abstractions only
- Infrastructure:
  - Only depends on Abstractions
  - Acts as wrapper over external APIs (Silk.NET, Vulkan, etc.)
- Root:
  - Orchestrates everything
  - Must NOT directly depend on Infrastructure internals

---

## ENGINE DESIGN RULES

### Math System
- Use engine math types ONLY:
  - Vec2D / Vec3D / Vec4D
  - Mat4x4
  - Quaternion
- NEVER use Silk.NET math types directly

### Dependency Injection

- NO Microsoft DI
- NO IServiceProvider
- NO ServiceCollection
- NO reflection-based DI

### Allowed DI Pattern

- Manual constructor injection only
- Wiring happens in GameStartup / Bootstrapper
- No hidden resolution
- No singleton service locator

---

### Performance Rules

- No unnecessary allocations in hot paths
- No boxing
- No ArrayList / non-generic collections
- No LINQ in frame-critical code
- Prefer index-based loops over foreach in hot loops

---

### Threading Rules

- Only use threading if explicitly required in code
- Assume MAIN THREAD execution unless stated otherwise
- No hidden async execution
- No background mutation of engine state

## INPUT ANALYSIS SCOPE

Analyze the subsystem for:

- correctness
- architecture violations
- performance issues
- memory risks
- threading issues
- lifecycle / disposal issues
- coupling / dependency leaks

---

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Core
- Criticality: Engine Core
- Update Frequency: Frame (EngineContext) / Event-driven (EngineModuleContext)

---

# OUTPUT FORMAT

## Subsystem Class Overview

- `EngineContext` — Central runtime context aggregating all engine-wide services (Events, Time, FixedTime, Window)
- `EngineModuleContext` — Runtime module registry providing type-based access to engine modules

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `EngineContext.cs` | 🟡 MEDIUM | `WindowManager` is a concrete class exposed directly on the context, not via an interface | Couples all consumers to the concrete `WindowManager` type; any internal change to `WindowManager` ripples to all context users | Extract an `IWindowManager` interface in Abstractions and expose that instead of the concrete type |
| [ ] | `EngineModuleContext.cs` | 🟡 MEDIUM | Registering the same module type twice silently overwrites the previous entry without any warning or exception | `engineModules[typeof(TModule)] = module` always succeeds, which can hide accidental double-registration bugs during bootstrap | Add a duplicate-registration guard: throw `InvalidOperationException` on re-registration, or expose an explicit `Unregister` / `Replace` API if hot-swapping is intentional |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `EngineModuleContext.cs` | 🟢 LOW | `Dictionary<Type, IEngineModule>` lookup boxes nothing but performs a managed-heap key comparison on every `Get<TModule>()` call per frame | `typeof(TModule)` is a runtime `Type` reference; the dictionary uses reference equality so cost is minimal, but in extremely hot paths (thousands of calls/frame) even this adds up | If `Get<TModule>()` is called repeatedly per frame for the same module, cache the result at the call site rather than re-querying the registry every tick |

---

## 3. ARCHITECTURAL ISSUES

- **`WindowManager` concrete dependency in Core (`EngineContext.cs`):**
  `EngineContext` lives in the `Core` layer but holds a direct reference to `WindowManager`, which is likely a concrete Core or Infrastructure type. If `WindowManager` wraps a platform window (Silk.NET etc.) it belongs in Infrastructure. Exposing a concrete type on the context couples Core to a heavier dependency than necessary. The fix is to introduce `IWindowManager` in Abstractions and depend on that instead.

- **`EngineContext` is not interface-backed:**
  `EngineContext` is a plain `sealed class` with no interface. Any subsystem that receives it as a parameter is coupled to the concrete type. For testability and future substitution, consider extracting `IEngineContext` in Abstractions or at minimum in Core.

- **`IEngineModuleContext` is correctly abstracted:**
  `EngineModuleContext` implements `IEngineModuleContext` — this is the correct pattern and has no violation here.

---

## 4. MEMORY / LIFECYCLE RISKS

- **No `IDisposable` on `EngineContext`:**
  `EngineContext` holds references to `IEventBus`, `ITime`, `IFixedTime`, and `WindowManager`. If any of these hold unmanaged resources (e.g. the window handle, native timer callbacks, native event subscriptions), `EngineContext` provides no disposal pathway. If the owning bootstrapper disposes them directly, this is acceptable — but it should be documented explicitly. Consider implementing `IDisposable` as a forwarding call to any disposable subsystems it owns, or document clearly that lifetime is managed externally.

- **No `IDisposable` on `EngineModuleContext`:**
  Registered modules may themselves hold unmanaged resources. `EngineModuleContext` provides no `Dispose` method and no way to iterate and dispose all registered modules at shutdown. Consider adding a `Dispose()` that iterates `engineModules.Values` and calls `Dispose()` on any `IDisposable` modules, or document that module disposal is the bootstrapper's responsibility.

- **No null-guard in `EngineContext` constructor:**
  All four constructor parameters (`events`, `time`, `fixedTime`, `window`) are assigned without null checks. If a caller passes `null` (possible during a broken bootstrap sequence), all four properties will be null at runtime and errors will surface only when a subsystem tries to use them — not at construction time. Add `ArgumentNullException.ThrowIfNull(...)` for each parameter.

- **No null-guard in `EngineModuleContext.Register<TModule>`:**
  Registering a `null` module instance is currently accepted silently. A subsequent `Get<TModule>()` would cast and return `null`, breaking callers unexpectedly. Add `ArgumentNullException.ThrowIfNull(module)` at the top of `Register`.

---

## 5. SUMMARY

### Key Issues

| # | Issue | Risk |
|---|-------|------|
| 1 | `WindowManager` concrete type leaked into `EngineContext` — architectural coupling | Medium |
| 2 | `EngineContext` has no interface — reduces testability and substitutability | Medium |
| 3 | Silent overwrite on duplicate module registration in `EngineModuleContext` | Medium |
| 4 | No null-guards in either constructor or `Register` — late-crash risk during broken bootstrap | Medium |
| 5 | No disposal pathway in either class — potential resource leak at shutdown | Low–Medium |

### Risk Level of Subsystem

**Medium.** The subsystem is structurally sound and follows the manual DI pattern correctly. No critical crashes or data corruption risks exist in normal operation. The identified issues become significant primarily during incorrect bootstrap sequences, shutdown, or future refactoring — not during stable runtime.

### Recommended Priority Order of Fixes

1. **Add null-guards** to `EngineContext` constructor and `EngineModuleContext.Register` — cheapest fix, highest safety return
2. **Guard duplicate registration** in `EngineModuleContext.Register` — prevents silent bootstrap bugs
3. **Extract `IWindowManager`** in Abstractions and replace the concrete `WindowManager` property — removes the architectural coupling
4. **Extract `IEngineContext`** interface in Core — improves testability
5. **Add disposal pathways** (`IDisposable`) to both classes or document that external disposal is enforced by the bootstrapper