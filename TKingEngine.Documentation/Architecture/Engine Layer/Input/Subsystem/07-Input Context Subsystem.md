# Input Context Subsystem Documentation

## Subsystem Class Overview

- `IInputContext` — Abstraction for a named input context
- `IInputContextService` — Abstraction for context registration and runtime switching
- `InputContext` — Concrete implementation of a named context grouping action maps
- `InputContextManager` — Manages context lifecycle and delegates map activation to the registry
- `InputContextHandle` — Value-type identifier used as dictionary key for context lookup

---

## Summary

The Input Context Subsystem provides a logical layer above action maps to group
and control them as a single named unit at runtime.

- **Primary purpose:** Group multiple action maps under a named context and switch them together.
- **Why it exists:** Gameplay state transitions (e.g. `Gameplay → UI → Menu`) require coordinated
  activation/deactivation of multiple input maps. Without contexts, every system would manage
  map state individually, leading to scattered coupling.
- **Problem solved:** Decouples gameplay state from raw input map management. A single
  `EnableContext` / `DisableContext` call replaces multiple manual map toggles.

---

## Responsibilities

- Register named input contexts with an associated set of action map names
- Enable a context → activate all associated maps via the `InputRegistry`
- Disable a context → deactivate all associated maps via the `InputRegistry`
- Guard against duplicate context registration
- Log diagnostics for all context state transitions

### Non-Responsibilities

- Does not own or create action maps
- Does not define input bindings or actions
- Does not enforce exclusive context activation (additive model)
- Does not manage input device state
- Does not process raw input events
- Does not handle serialization or persistence of context state

---

## Inputs / Outputs

### Inputs

| Input | Source |
|---|---|
| `InputContextHandle` | Caller (gameplay systems, UI systems) |
| `string[] mapNames` | Registration call at startup |
| `InputRegistry` | Constructor dependency |
| `ILogger` | Constructor dependency |

### Outputs

| Output | Description |
|---|---|
| Map activation state | `IInputActionMap.Enable()` / `Disable()` called on registry maps |
| Log messages | Debug and warning entries via `ILogger` |

---

## Pipeline

**Registration (startup):**
1. Caller invokes `RegisterContext(handle, mapNames)`
2. Guard: check for duplicate handle → warn and skip if already registered
3. Create `InputContext` with name and map names
4. Store in internal `Dictionary<InputContextHandle, InputContext>`

**Enable context (runtime):**
1. Caller invokes `EnableContext(handle)`
2. Resolve `InputContext` from dictionary → warn and return if not found
3. Iterate `MapNames`
4. Resolve each map from `InputRegistry.GetMap(name)` → warn and skip if not found
5. Call `map.Enable()` on each resolved map
6. Log debug confirmation

**Disable context (runtime):**
1. Identical to Enable pipeline — calls `map.Disable()` instead

---

## Dependencies

| Dependency | Role |
|---|---|
| `InputRegistry` | Resolves `IInputActionMap` instances by name |
| `ILogger` | Diagnostics and state tracking |
| `InputContextHandle` | Typed dictionary key for context lookup |
| `IInputContext` / `InputContext` | Data container for map name grouping |

---

## Notes

- **Additive model:** Enabling a context does not disable others.
  Exclusive context switching must be orchestrated by the caller.
- **Registration is startup-only:** Contexts are expected to be registered
  during engine/game initialization, not at arbitrary runtime points.
- **Handle vs. string lookup:** `InputContextHandle` is used as the dictionary key
  instead of raw strings to avoid runtime string comparison overhead in the
  enable/disable hot path.
- **Missing map tolerance:** If a map referenced by a context is not found in the
  registry, the manager logs a warning and continues — partial activation is allowed.