# InputRegistry Subsystem — Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

- **Layer:** Module (`TKingEngine.Modules.Input`)
- **Criticality:** High
- **Update Frequency:** Frame (via `Process(InputAnalyzer)`)

---

## Subsystem Class Overview

- `InputRegistry` *(Module — concrete implementation)*
- `IInputRegistry` *(Abstraction — registration interface)*
- `InputActionMap` *(referenced internally, concrete)*
- `IInputActionMap` *(Abstraction — map interface)*
- `InputAnalyzer` *(Module — provides device state)*
- `InputContextHandle` *(Abstraction — context grouping handle)*
- `InputAction` *(Abstraction — individual action)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputRegistry.cs` | 🟡 MEDIUM | `RegisterContext(InputContextHandle, params string[] mapnames)` is declared but has an **empty body** — calling it has no effect | Method stub was never implemented | Implement the context registration logic or add a `throw new NotImplementedException()` guard so silent misuse is caught immediately during development |
| [ ] | `IInputRegistry` | 🟢 LOW | `RegisterContext` is **not exposed** on `IInputRegistry` — callers who hold only the interface cannot register contexts | The method only exists on the concrete `InputRegistry` class | Either add `RegisterContext` to `IInputRegistry`, or document clearly that context registration requires the concrete type and expose it via a separate `IInputContextRegistry` interface |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `InputRegistry.cs` | 🟢 LOW | `RebuildSortedMaps()` calls `sortedMaps.AddRange(maps.Values)`, which enumerates a `Dictionary<>.ValueCollection` every rebuild | `maps.Values` produces a `ValueCollection` enumerator on every call — struct-based and allocation-free in modern .NET, but still iterates the full dictionary | Long-term: maintain a parallel `List<InputActionMap> mapsLinear` alongside the dictionary. Use the dictionary only for name lookups and the list for iteration and rebuild. This is cache-friendlier and a well-established engine pattern (Dictionary → lookup, List → iteration) |
| [ ] | `InputRegistry.cs` | 🟢 LOW | `Process(InputAnalyzer)` uses an index-based `for` loop over `sortedMaps` — correct — but `sortedMaps` is a `List<T>`, whose internal array may be re-allocated on capacity growth during `AddRange` | No pre-sized capacity on `sortedMaps` | Pre-size `sortedMaps` with `new List<InputActionMap>(expectedCapacity)` or use `EnsureCapacity()` before `AddRange` to avoid internal array reallocations during rebuild |

### Additional Note — Future Dual-Structure Pattern (Not Urgent)

As flagged during internal review:

> `sortedMaps.AddRange(maps.Values)` copies all references on every rebuild — acceptable today, but long-term a dual-structure approach is significantly faster and cache-friendlier:

```csharp
// Lookup only
private readonly Dictionary<string, InputActionMap> mapsLookup = new();

// Iteration + sorting
private readonly List<InputActionMap> mapsLinear = new();
```

This is a standard pattern used in many production engines. **Not a blocker, but recommended before the system scales.**

---

## 3. ARCHITECTURAL ISSUES

- **`RegisterContext` empty stub:** The method exists in the concrete class but is not wired to any logic and is invisible from the abstraction layer (`IInputRegistry`). This is a silent no-op that could mislead consumers. Until implemented it should either throw `NotImplementedException` or be removed from the public surface.
- **No `RemoveMap` / `DestroyMap`:** Currently the only way to remove maps is `Clear()`, which destroys everything globally. For scene unloading, hot reload, DLC, mods, or dynamically loaded systems, selective map removal will become necessary. This is not a bug today, but is a planned architectural gap.

  Recommended additions when needed:
  ```csharp
  public bool RemoveMap(string name);   // removes from registry, calls Destroy()
  public bool DestroyMap(string name);  // alias or stricter lifecycle variant
  ```

---

## 4. MEMORY / LIFECYCLE RISKS

- **`Clear()` correctly calls `map.Destroy()`** on all maps before clearing — no orphaned resources detected from the visible code.
- **`sortedMaps` is not cleared on `Destroy` path** — however `Clear()` does call `sortedMaps.Clear()`, so this is handled. No risk identified.
- **`creationCounter` is a `ulong`** — overflow is theoretically possible but completely irrelevant in practice (18 quintillion map creations required).
- No unmanaged resources are held directly by `InputRegistry` — no `IDisposable` is needed at this level based on visible code.

---

## 5. SUMMARY

### Key Issues

1. **`RegisterContext` is a silent no-op** — most impactful correctness issue. Must be implemented or guarded before the context system is used.
2. **`RegisterContext` not on `IInputRegistry`** — context registration is invisible from the abstraction layer, creating a design inconsistency.
3. **No selective map removal** — `Clear()` is all-or-nothing. Planned gap, not a current bug, but should be tracked.
4. **Dual-structure optimization** (Dictionary + List) — low urgency, high long-term payoff for cache performance during `RebuildSortedMaps`.

### Risk Level

**Medium** — The frame-critical `Process` path is clean, correctly structured, and allocation-free. The risks are concentrated in the registration/management API, not the hot path.

### Recommended Priority Order of Fixes

| Priority | Task |
|:--------:|:-----|
| 1 | Implement `RegisterContext` or add `NotImplementedException` guard |
| 2 | Expose `RegisterContext` on `IInputRegistry` or define a dedicated context registry interface |
| 3 | Plan and add `RemoveMap` / `DestroyMap` for scene/module lifecycle support |
| 4 | Pre-size `sortedMaps` list capacity |
| 5 | (Long-term) Migrate to dual Dictionary + List structure for map storage |