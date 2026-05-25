# 'TKingEngine Root' Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

This subsystem belongs to:
- Layer: Root
- Criticality: Engine Core
- Update Frequency: Event-driven (bootstrap / startup only)

---

# OUTPUT FORMAT

## Subsystem Class Overview

- `TKingEngine` — Entry point and runtime shell; owns the `EngineLoop` and exposes `Run()` / `Start()`
- `EngineOrchestrator` — Composition root; registers, builds, wires, validates, and activates all engine modules

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [X] | `TKingEngine.cs` | 🔴 HIGH | `logger` field in `TKingEngine` is declared `static readonly` but is never used — it is shadowed immediately by a local `ILogger logger` inside `Start()` | The static field `new ConsoleLogger()` allocates a logger instance that is unreachable; the `Start()` method creates its own logger via `EngineLogging.CreateDevelopmentLogger()` | Remove the unused static field. The `Start()` method already creates the correct logger. |
| [X] | `TKingEngine.cs` | 🟡 MEDIUM | The dead comment `// ═══ optional hooks` and `// ═══ engine.DebugMode = true;` references a property `DebugMode` that does not exist on `TKingEngine` | Leftover placeholder comment from an earlier design. If `DebugMode` is planned it is undocumented and unconfigurable at boot time. | Either implement `DebugMode` as a real property before the first `Run()` call, or remove the dead comment to avoid confusion. |
| [ ] | `EngineOrchestrator.cs` | 🔴 HIGH | `window.Manager.Loaded` lambda captures `builder`, `game`, `logger`, and `this` (the entire orchestrator) beyond the `Build()` method's intended lifetime | The lambda is registered as an event handler on `window.Manager.Loaded`. If the event fires more than once, `RunActivatePhase` and `game.Initialize` will execute multiple times, potentially double-activating modules and re-initialising the game. | Guard with a one-shot unsubscription pattern: store the handler in a local variable and unsubscribe inside the lambda immediately after the first invocation. |
| [ ] | `EngineOrchestrator.cs` | 🟡 MEDIUM | `BuildGameContext` is called inside the `Loaded` lambda but `context.Get<InputModule>()` and `context.Get<CursorModule>()` are also called there — if any module failed silently during `RunActivatePhase` these calls may return stale or uninitialised instances | No validation is performed between `RunActivatePhase` and `BuildGameContext` | Add a second validate pass (or extend the existing `RunValidatePhase`) post-activation, or assert module readiness before building the `GameContext`. |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [X] | `TKingEngine.cs` | 🟢 LOW | `new ConsoleLogger()` is allocated on the static field at class-load time and immediately abandoned | Static field initialisation creates a heap-allocated object that is never used (see Bug #1) | Remove the field; zero allocations at class load. |
| [ ] | `EngineOrchestrator.cs` | 🟢 LOW | The four lifecycle phase loops (`RunBuildPhase`, `RunWirePhase`, `RunValidatePhase`, `RunActivatePhase`) each iterate `order` with `foreach` and perform interface-type casts (`is IBuildableModule`) | These loops run only once at boot, so there is no frame-critical impact. However, each cast is a type check / unboxing-free but still involves vtable overhead | Acceptable at bootstrap; no change required. Document that these paths are startup-only if not already clear. |

---

## 3. ARCHITECTURAL ISSUES

- **Static infrastructure reference in `Root` layer (`TKingEngine.cs`):** The static field `private static readonly ILogger logger = new ConsoleLogger()` directly instantiates `ConsoleLogger`, which is an `Infrastructure` type. `Root` must not depend on `Infrastructure` internals. Even though the field is unused, the `using TKingEngine.Infrastructure.Logger` directive creates a compile-time dependency from `Root` → `Infrastructure`. The correct pattern, already used in `Start()`, is to delegate logger creation to `EngineLogging.CreateDevelopmentLogger()` which presumably lives in `Root` itself and acts as the permitted factory.

- **`EngineOrchestrator` has direct knowledge of concrete module types (`CoreModule`, `WindowModule`, `InputModule`, `CursorModule`):** This is intentional per the design (composition root pattern), but it means every new module requires editing this class. This is acceptable as long as `EngineOrchestrator` is treated as the single, explicit composition root and its role is documented as such — which the XML-doc already does. No change required, but worth noting.

- **`TKingEngine.Start()` is both a factory and a runner:** The static `Start(IGame)` method constructs an `EngineOrchestrator`, builds the engine, and immediately calls `Run()`. This collapses the build and run phases into one call with no opportunity for the caller to inspect or configure the engine instance between construction and execution. The existing comment `Prefer this overload for simple host applications` acknowledges this but the `// ═══ engine.DebugMode = true` comment suggests there is a desire for an extension point that is currently impossible with `Start()`. Consider whether `Build(game)` should be exposed publicly to enable the configure-then-run pattern.

---

## 4. MEMORY / LIFECYCLE RISKS

- **`EngineOrchestrator` is not disposed after `Build()` returns:** The orchestrator holds `context` (an `EngineModuleContext`) and `order` (a `List<IEngineModule>`). If modules implement `IDisposable`, the orchestrator has no mechanism to forward disposal. After `Build()` the orchestrator instance has no further purpose and will be kept alive by the `Loaded` lambda closure until the event fires and the lambda completes. Post-activation, the orchestrator (and its module list / context) should ideally be eligible for GC. If any module holds unmanaged resources and the orchestrator is the only strong reference, those resources will not be released until the GC collects the orchestrator. Ensure `EngineModuleContext` does not hold strong references to modules beyond what is needed, or implement `IDisposable` on `EngineOrchestrator` and clear `context` / `order` after activation.

- **Lambda lifetime / closure-induced GC retention:** The `window.Manager.Loaded += () => { ... }` lambda closes over `logger`, `builder`, `game`, and `this` (the `EngineOrchestrator`). If `Loaded` is a standard C# event, the delegate is held by `window.Manager`. This means the orchestrator instance (and everything it references) will not be collected until `window.Manager` is itself collected or the handler is explicitly removed. For a long-lived `WindowModule` this effectively pins the orchestrator for the entire session. As noted in Bug #3, unsubscribing inside the handler after first invocation resolves this.

- **No `IDisposable` on `TKingEngine`:** `TKingEngine` owns the `EngineLoop`. If `EngineLoop` holds any unmanaged resources (window handles, GPU contexts, etc.), there is no public disposal surface on `TKingEngine`. Consider implementing `IDisposable` on `TKingEngine` and forwarding to `EngineLoop.Dispose()` if applicable.

---

## 5. SUMMARY

### Key Issues

1. **Unused static `ConsoleLogger` allocation + `Root → Infrastructure` compile-time dependency** (`TKingEngine.cs`) — the dead field should be removed.
2. **Multi-fire risk on `window.Manager.Loaded`** (`EngineOrchestrator.cs`) — the `Loaded` event has no one-shot guard; double-activation of modules and double-initialisation of the game is possible if the event fires more than once.
3. **Lambda keeps the orchestrator alive for the entire window lifetime** — the closure-captured `this` prevents GC of the orchestrator and its module registry until the event delegate is removed.
4. **`DebugMode` comment references a non-existent property** — either implement it or remove the comment.

### Risk Level

**Medium–High.** The subsystem is bootstrap-only (not frame-critical), so performance risks are minimal. However, the multi-fire risk on `Loaded` (Issue 2) is a correctness hazard that could cause hard-to-reproduce initialisation bugs in environments where the window signals `Loaded` more than once. The `Root → Infrastructure` dependency (Issue 1) is an architectural violation that should be resolved to maintain layer integrity.

### Recommended Priority Order of Fixes

1. 🔴 Remove the unused static `ConsoleLogger` field and the `using TKingEngine.Infrastructure.Logger` directive from `TKingEngine.cs`.
2. 🔴 Add a one-shot unsubscription guard to the `window.Manager.Loaded` lambda in `EngineOrchestrator.cs`.
3. 🟡 Implement `IDisposable` on `TKingEngine` (forwarding to `EngineLoop`) and consider implementing it on `EngineOrchestrator` to release the module context after activation.
4. 🟢 Remove or implement the `DebugMode` comment/property.