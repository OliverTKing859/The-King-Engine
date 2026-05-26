# Root Subsystem Documentation

## Subsystem Class Overview

- `TKingEngine` — Public engine shell and entry point
- `EngineOrchestrator` — Bootstrap composition root and lifecycle pipeline

---

## Summary

The **Root subsystem** is the outermost engine layer.  
It owns the bootstrap pipeline, constructs and wires all engine modules, and exposes the minimal public API to host applications.

- **Primary purpose:** Composition root and runtime entry point.
- **Why it exists:** Centralises all module registration and wiring knowledge in one deterministic place, keeping host applications and modules decoupled from construction logic.
- **Problem solved:** Prevents scattered construction logic and enforces a strict, ordered startup lifecycle before the main loop begins.

---

## Responsibilities

- Constructing and owning the `EngineLoop`
- Registering engine modules in deterministic order
- Executing the four-phase bootstrap pipeline: **Build → Wire → Validate → Activate**
- Composing `EngineContext` and `GameContext` from resolved modules
- Exposing the single `Run()` surface to host applications
- Deferring GPU/runtime activation until after the Silk.NET window is fully loaded

### Non-Responsibilities

- Does not implement game logic
- Does not own or manage rendering resources
- Does not perform per-frame update or render work
- Does not manage module-internal state after activation
- Does not act as a service locator at runtime

---

## Inputs / Outputs

### Inputs

| Input | Source |
|---|---|
| `IGame` implementation | Host application via `TKingEngine.Start(game)` or `EngineOrchestrator.Build(game)` |
| `ILogger` instance | Provided by `EngineLogging.CreateDevelopmentLogger()` or injected directly |
| Module registrations | Hardcoded in `RegisterModules()` — only place with composition knowledge |
| Window `Loaded` event | Silk.NET window callback, triggers the Activate phase |

### Outputs

| Output | Consumer |
|---|---|
| Fully configured `TKingEngine` instance | Host application |
| `EngineContext` | `EngineLoop` |
| `GameContext` | `IGame.Initialize()` |
| Lifecycle events (Info/Debug) | `ILogger` |

---

## Pipeline

The bootstrap pipeline executes **once**, before the main loop starts.

1. **Register** — All `IEngineModule` instances are registered in explicit order inside `RegisterModules()`
2. **Build** — Each `IBuildableModule` allocates its internal resources
3. **Wire** — Each `IWireableModule` resolves cross-module dependencies via `EngineModuleContext`
4. **Validate** — Each `IValidatableModule` asserts runtime integrity (e.g. null checks, configuration guards)
5. **[Window Loaded callback]** — Silk.NET fires `IWindow.Loaded` after the native window is created
6. **Activate** — Each `IActivateableModule` registers its systems into the `EngineLoop` via `IEngineLoopBuilder`
7. **Game Initialize** — `GameContext` is built and passed to `IGame.Initialize()`

> ⚠️ The **Activate** phase is intentionally deferred to the `Loaded` callback.  
> Silk.NET requires a live GPU/window context before render or input systems can be activated.

---

## Dependencies

| Dependency | Role |
|---|---|
| `TKingEngine.Core` — `EngineLoop` | Drives the window, update, and render ticks |
| `TKingEngine.Core` — `EngineContext` | Aggregated engine-wide runtime context |
| `TKingEngine.Core` — `EngineModuleContext` | Typed module registry for dependency resolution |
| `TKingEngine.Core` — `EngineLoopBuilder` | Builder API for registering systems into the loop |
| `TKingEngine.Abstractions` — `IGame`, `IEngineModule`, `IBuildableModule`, `IWireableModule`, `IValidatableModule`, `IActivateableModule` | Contracts used throughout the pipeline |
| `TKingEngine.Root` — `CoreModule`, `WindowModule`, `InputModule`, `CursorModule` | Concrete modules registered in the bootstrap |
| `Silk.NET` | Native window and `Loaded` event callback |

---

## Notes

- `TKingEngine` constructor is `internal`-accessible only via `EngineOrchestrator.Build()`. Direct instantiation is intentionally blocked from host code.
- `RegisterModules()` is the **single location** with composition knowledge. Adding a module anywhere else violates the architectural invariant.
- `EngineModuleContext` acts as a scoped registry during bootstrap only — it is not a runtime service locator.
- Module execution order is deterministic via the `order: List<IEngineModule>` field; registration order equals execution order across all phases.
- If a module requires more than 3 dependencies during `Wire`, treat it as an architectural concern and consider splitting the module.