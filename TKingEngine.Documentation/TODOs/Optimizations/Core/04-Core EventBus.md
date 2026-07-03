# EventBus Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: **Core**
- Criticality: **High**
- Update Frequency: **Event-driven**

---

# OUTPUT FORMAT

## Subsystem Class Overview

- `EventBus` *(Core — `TKingEngine.Core.Events`)*
- `IEventBus` *(Abstractions — `TKingEngine.Abstractions.Engine.Core.Event`)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | EventBus.cs | 🟡 MEDIUM | `Subscribe` uses `List<Action<T>>.Contains()` for duplicate detection, which compares delegate instances. Lambdas passed on each call are never equal — duplicate check silently fails for lambda subscribers. | `Contains` on `Action<T>` compares reference equality; new lambda instances are never the same object. | Document that only named methods or stored delegate references are reliably deduplicated. Alternatively, remove the `Contains` check entirely and let callers manage their subscription lifecycle. |
| [ ] | EventBus.cs | 🟡 MEDIUM | Modifying the handler list (via `Subscribe` or `Unsubscribe`) during event dispatch does not affect the current dispatch cycle, but the snapshot is created via `list.ToArray()` on every `Publish` call, even when there is only one subscriber. | Defensive snapshot is always taken regardless of whether modification during dispatch is a real risk for this single-threaded bus. | See Performance section — the snapshot is the correct fix for reentrancy, but it carries an allocation cost. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | EventBus.cs | 🔴 HIGH | `Publish<T>` allocates a new `Action<T>[]` array on every invocation via `list.ToArray()`. For a bus dispatched frequently (input events, collision events, etc.), this creates continuous GC pressure. | Defensive snapshot is created unconditionally on every publish to guard against mid-dispatch mutation. | Since this is a single-threaded bus, reentrant publish is the only real risk. Replace `ToArray()` with an index-based loop over the list directly. If reentrancy must be guarded, use a `bool _dispatching` flag and defer `Subscribe`/`Unsubscribe` calls to a pending queue that is flushed after dispatch. |
| [ ] | EventBus.cs | 🟡 MEDIUM | `typeof(T)` is called in `Publish`, `Subscribe`, and `Unsubscribe` on every invocation. While JIT-cached in practice, the dictionary lookup occurs on every event — for very high-frequency events this is a repeated hash lookup. | The handler registry uses `Dictionary<Type, object>`, requiring a `Type` key lookup on each call. | For ultra-hot paths, consider a compile-time slot approach using a static generic class (`EventSlot<T>`) to avoid the dictionary lookup entirely. This is an optional future optimization. |
| [ ] | EventBus.cs | 🟡 MEDIUM | The handler list is stored as `object` and cast on every access (`(List<Action<T>>)obj`). Although safe, it relies on an untyped dictionary and a cast per call. | Generic type erasure: `Dictionary<Type, object>` is used because C# does not support covariant generic dictionaries natively. | Acceptable as-is given engine constraints. Document the intentional type erasure to avoid future misuse. |

---

## 3. ARCHITECTURAL ISSUES

**No architectural violations detected.**

- `EventBus` correctly resides in `TKingEngine.Core.Events` and depends only on `TKingEngine.Abstractions.Engine.Core.Event.IEventBus`.
- No references to Infrastructure, Modules, or Root layers.
- No Microsoft DI, no reflection, no service locator.
- No Silk.NET or external API dependencies.
- Constructor is empty and allows clean manual injection via the Bootstrapper/GameStartup.

---

## 4. MEMORY / LIFECYCLE RISKS

- **No `IDisposable` implementation.** `EventBus` holds `Action<T>` delegates in a `Dictionary`. If subscribers (e.g. game systems or entities) are destroyed without calling `Unsubscribe`, their delegate instances remain in the list, preventing GC collection of the subscriber objects. This is a **memory leak risk** for subsystems with a short or managed lifetime.
  - **Suggested Fix:** Enforce a strict unsubscribe discipline in the engine lifecycle contract. Optionally expose `Clear()` (already present) as an explicit shutdown step called by the Root/Bootstrapper during scene teardown or engine shutdown.

- **`Clear()` is public** and can be called by any holder of the `EventBus` reference, which could accidentally wipe all subscriptions mid-frame. Consider whether `Clear()` should be restricted to an internal lifecycle interface rather than being part of the public API.

- **No double-disposal risk** — `EventBus` does not implement `IDisposable`, so there is no double-dispose scenario. The `handlers` dictionary is fully managed and will be collected when the bus goes out of scope, provided no leaked delegates hold references to it.

---

## 5. SUMMARY

### Key Issues

1. **GC allocation in `Publish` (HIGH)** — `list.ToArray()` on every dispatch is the most impactful issue. For a hot event bus this causes avoidable GC pressure. Replace with an in-place indexed loop and a reentrancy guard flag.
2. **Memory leak risk via unreleased subscriptions (MEDIUM)** — subscribers that forget to call `Unsubscribe` will keep their objects alive indefinitely. The engine lifecycle must enforce teardown discipline.
3. **Delegate duplicate-check unreliability (MEDIUM)** — `Contains` on lambdas silently fails. Either document the limitation or remove the check and rely on caller discipline.
4. **`Clear()` access scope (LOW)** — publicly accessible `Clear()` could be misused. Consider restricting to an internal lifecycle interface.

### Risk Level

**Medium** — The bus is architecturally clean and correct for single-threaded use. The primary risks are runtime GC pressure in high-frequency scenarios and potential memory leaks from unmanaged subscriber lifetimes.

### Recommended Priority Order of Fixes

1. Replace `list.ToArray()` in `Publish` with index-based loop + reentrancy flag
2. Enforce/document subscriber unsubscribe discipline in engine lifecycle contract
3. Document or remove the lambda-incompatible duplicate-check in `Subscribe`
4. Review `Clear()` visibility — restrict if inappropriate for external callers