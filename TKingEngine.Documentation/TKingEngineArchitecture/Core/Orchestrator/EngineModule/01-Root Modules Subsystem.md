# Root Engine Modules Documentation

## Subsystem Class Overview

- `CoreModule`
- `WindowModule`
- `InputModule`
- `CursorModule`
- `IEngineModule`
- `IWireableModule`
- `IValidatableModule`
- `IActivateableModule`
- `IBuildableModule`

---

## Summary

The Root Engine Modules are the top-level bootstrap units of the engine.
Each module encapsulates a distinct runtime concern and participates in a
structured, multi-phase lifecycle managed by the engine's ROOT layer.

They exist to provide a clean, ordered initialization boundary between
raw engine infrastructure (Silk.NET, platform APIs) and the internal
engine systems (state, logic, abstraction layers).

The module system solves the problem of uncontrolled initialization order,
hidden dependencies, and premature system activation during engine startup.

---

## Responsibilities

- Declaring and owning the lifecycle of a specific engine concern
- Resolving inter-module dependencies during the `Wire` phase
- Constructing internal subsystems in the correct initialization order
- Registering runtime hooks (`IUpdatable`, `IDisposable`, etc.) into the engine loop during `Activate`
- Exposing their subsystems as public API for consumption by other modules or gameplay layers

### Non-Responsibilities

- Does not contain gameplay logic
- Does not own or manage memory beyond their own subsystems
- Does not communicate with other modules outside of `Wire` phase
- Does not start runtime execution independently — activation is always driven externally
- Does not perform hot-path work directly — delegates to owned managers

---

## Inputs / Outputs

### Inputs

- `IEngineModuleContext` — provides resolved module references during `Wire`
- `IEngineLoopBuilder` — receives runtime hook registrations during `Activate`
- `ILogger` — injected via constructor, shared across all module subsystems
- Platform callbacks and native device handles (resolved during `Activate`)

### Outputs

- Fully initialized subsystem instances exposed as public properties
- Registered lifecycle hooks (`PreUpdate`, `PostUpdate`, `Initializable`, `Disposable`) in the engine loop
- Activated native integrations (window handles, input devices, cursor controllers)

---

## Pipeline

1. **Construct** — Module is instantiated with constructor-injected dependencies (`ILogger`)
2. **Build** *(optional)* — Self-contained systems are created without external dependencies
3. **Wire** — Cross-module dependencies are resolved via `IEngineModuleContext`; internal subsystems are constructed
4. **Validate** — Null checks and state assertions ensure correct initialization before activation
5. **Activate** — Native platform resources are bound; runtime hooks are registered into `IEngineLoopBuilder`

##### Notes:
- Phases are executed sequentially and in strict order by the ROOT bootstrap layer
- A module may skip phases it does not require (e.g. no `Validate`, no `Build`)
- `Activate` must never be called before `Wire` and `Validate` have completed

---

## Dependencies

- `Silk.NET` — platform windowing, input context, native device access
- `IEngineModuleContext` — cross-module dependency resolution
- `IEngineLoopBuilder` — loop hook registration
- `ILogger` — shared engine logger
- Internal engine subsystems (e.g. `EventBus`, `TimeManager`, `InputManager`, `WindowManager`)

---

## Notes

- All modules are `sealed` — inheritance is not permitted
- Constructor dependencies are strictly limited to `ILogger`; all other dependencies are resolved via `Wire`
- Modules with more than 3 wired dependencies should be reviewed as a potential architecture concern
- `Activate` is the only phase that may interact with native/platform resources
- Module public properties are `null!` until `Wire` completes — access before that phase is undefined behavior
- Disposal of owned subsystems is delegated to the engine loop via `RegisterDisposable`, not to the module itself