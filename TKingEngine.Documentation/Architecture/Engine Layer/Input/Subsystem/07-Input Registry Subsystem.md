# Input Registry Subsystem Documentation

## Subsystem Class Overview

- `IInputRegistry` — Public registration interface exposed to game bootstrap
- `InputRegistry` — Concrete implementation managing all `InputActionMap` instances

---

## Summary

The `InputRegistry` subsystem is the central authority for registering and managing `InputActionMap` instances within the input pipeline.

- **Primary purpose:** Owns the full lifecycle of all input maps and orchestrates their priority-ordered evaluation per frame.
- **Why it exists:** Decouples input registration (game bootstrap) from input querying (gameplay systems) by providing a dedicated registry interface.
- **Problem solved:** Without a registry, input maps would be scattered across systems with no consistent priority model or unified evaluation point.

---

## Responsibilities

- Create and store `InputActionMap` instances by name
- Enforce unique map names at creation time
- Sort and cache maps by priority (descending) and creation order (ascending) for deterministic evaluation
- Invalidate the sorted cache (`dirty` flag) when maps are added
- Evaluate all enabled maps per frame in priority order, with early-exit on consumption
- Provide global action lookup across all maps via `GetAction`
- Full registry teardown via `Clear`

### Non-Responsibilities

- Does not own or manage raw device state
- Does not process or poll hardware input directly — delegates to `InputAnalyzer`
- Does not query input state at runtime — that is the responsibility of `IInput`
- Does not dispatch engine events
- Does not handle input context activation/deactivation logic (`RegisterContext` is a stub)
- Does not manage memory lifetime of actions beyond map destruction

---

## Inputs / Outputs

### Inputs

| Source | Description |
|---|---|
| `ILogger` | Engine logger injected via constructor |
| `string name` + `int priority` | Map creation parameters |
| `InputAnalyzer` | Device state provider passed into `Process` each frame |

### Outputs

| Target | Description |
|---|---|
| `IInputActionMap` | Returned to caller on `CreateMap` / `GetMap` |
| `InputAction?` | Returned on `GetAction` for global lookup |
| Map evaluation result | Each enabled map evaluates its actions; consumed maps break the evaluation chain |

---

## Pipeline

**Per-frame execution (`Process`):**

1. Check `dirty` flag → rebuild sorted map cache if needed (`RebuildSortedMaps`)
2. Iterate `sortedMaps` in descending priority order
3. Skip disabled maps
4. Call `map.Evaluate(analyzer)` — returns `true` if input was consumed
5. Break early on first consumed map

**Map creation:**

1. Validate name (non-null, non-whitespace)
2. Return existing map if name already registered
3. Instantiate `InputActionMap` with priority and monotonically incrementing `creationCounter`
4. Insert into `maps` dictionary
5. Set `dirty = true`

**Cache rebuild (`RebuildSortedMaps`):**

1. Clear `sortedMaps`
2. Copy all `maps.Values` into list
3. Sort by priority descending, then by `CreationIndex` ascending (deterministic tie-breaking)
4. Set `dirty = false`

---

## Dependencies

| Dependency | Role |
|---|---|
| `ILogger` | Runtime logging (errors, warnings, debug) |
| `InputActionMap` | Concrete map type managed by the registry |
| `InputAnalyzer` | Provides device state during frame evaluation |
| `InputContextHandle` | Handle type for context grouping (stub, not yet active) |
| `IInputActionMap` | Public interface returned to consumers |
| `InputAction` | Action type returned by global lookup |

---

## Notes

- **Evaluation order** is fully deterministic: priority descending, then insertion order ascending via `creationCounter`.
- **`dirty` flag** avoids re-sorting on every frame — only triggered when the map set changes.
- **`Process` is internal** — only the engine loop may invoke it directly; gameplay systems must not call this.
- **`IInputRegistry` is bootstrap-only** — must not be stored or injected into gameplay systems. Use `IInput` for runtime queries.
- **`RegisterContext` is currently a stub** — context activation/deactivation is not yet implemented.
- **`GetAction`** performs a full map+action lookup and is not suitable for hot-path use.