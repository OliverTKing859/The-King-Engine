# EventBus Subsystem Documentation

## Subsystem Class Overview

- `EventBus` — Concrete synchronous publish/subscribe dispatcher
- `IEventBus` — Public abstraction for the event bus contract

---

## Summary

The EventBus subsystem provides a lightweight, single-threaded publish/subscribe communication layer between independent engine systems.

- **Primary purpose:** Decouple engine systems from each other by routing typed events without direct references.
- **Why it exists:** Engine systems (e.g., Input, Rendering, Chunk) must communicate without forming hard dependencies on one another.
- **Problem solved:** Eliminates direct coupling between managers and subsystems, enabling high cohesion and low coupling across the engine architecture.

---

## Responsibilities

- Maintaining a type-keyed handler registry per event struct type
- Dispatching published events synchronously to all registered subscribers
- Preventing duplicate handler registration
- Pruning empty handler lists after unsubscription

### Non-Responsibilities

- Does not define or own event payload types
- Does not buffer or queue events across frames
- Does not support asynchronous or deferred dispatch
- Does not manage subscriber lifetime or ownership
- Does not perform thread synchronization

---

## Inputs / Outputs

### Inputs

- Generic struct-based event payloads (`T : struct`) published by any engine system
- `Action<T>` handler delegates registered by subscribing systems

### Outputs

- Synchronous invocation of all registered handlers for a given event type
- No return values — fire-and-forget dispatch model

---

## Pipeline

1. **Subscribe** — Handler registered into the type-keyed `Dictionary<Type, object>` registry
2. **Publish** — Handler list for `T` retrieved; snapshot taken via `ToArray()`
3. **Dispatch** — Snapshot iterated and each handler invoked synchronously
4. **Unsubscribe** — Handler removed; empty lists pruned from the registry

##### Notes:
- Snapshot-before-dispatch prevents mutation issues if a handler modifies subscriptions during dispatch
- No error handling on individual handler invocations — exceptions propagate to the caller

---

## Dependencies

| Dependency | Role |
|---|---|
| `IEventBus` | Abstraction contract implemented by `EventBus` |
| `System.Collections.Generic` | `Dictionary<Type, object>`, `List<Action<T>>` for handler storage |

No external libraries required.

---

## Notes

- **Single-threaded only** — No locking or thread-safe access. Must be called from the main engine thread exclusively.
- **Allocation concern:** `Publish<T>` calls `ToArray()` on every dispatch, creating a short-lived heap allocation per publish. Acceptable outside the hot-path; review if called every frame per chunk or per entity.
- **Ownership:** The `EventBus` instance is owned and wired via `GameStartup.cs`. Passed by constructor injection via `IEventBus`.
- **Disposal:** `Clear()` must be called on engine shutdown to release all handler references and avoid memory leaks.