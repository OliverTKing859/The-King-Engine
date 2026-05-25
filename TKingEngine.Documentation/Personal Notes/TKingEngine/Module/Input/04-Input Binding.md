# Input Bindings Subsystem — Maintenance & Analysis Report

## SUBSYSTEM CONTEXT

| Property | Value |
|:---------|:------|
| Layer | Module |
| Criticality | High |
| Update Frequency | Frame |

---

## Subsystem Class Overview

- `BindingKind` *(Enum, Abstractions Layer)*
- `InputBinding` *(Abstract Base Class, Module Layer)*
- `KeyCodeBinding` *(Concrete Class, Module Layer)*
- `MouseButtonBinding` *(Concrete Class, Module Layer)*
- `GamepadButtonBinding` *(Concrete Class, Module Layer)*
- `GamepadAxisBinding` *(Concrete Class, Module Layer)*

---

## 1. BUG ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `KeyCodeBinding.cs` | 🟡 MEDIUM | Duplicate `/// <inheritdoc />` comment directly above the `Kind` property — one is a freestanding orphaned tag above the `KIND` section separator comment, the other is the actual correct one on the property. | Copy-paste artifact during authoring. | Remove the orphaned `/// <inheritdoc />` placed above the `// KIND` region separator. |
| [ ] | `GamepadAxisBinding.cs` | 🟡 MEDIUM | `IsHeld`, `IsPressed`, `IsReleased` always return `false` with no threshold-based digital fallback. A trigger pressed to 100% reports no "held" state, making hybrid analog+digital use impossible without wrapping. | Design decision that may be too restrictive; no threshold comparison against axis value. | Document this as intentional, OR add an optional `digitalThreshold` parameter and implement threshold-based digital state delegation (e.g., `GetAxis(analyzer) >= digitalThreshold`). |

---

## 2. PERFORMANCE ANALYSIS

| Check | Class / File | Priority | Problem | Cause | Suggested Fix |
|:-----:|:------------:|:--------:|:--------|:------|:--------------|
| [ ] | `KeyCodeBinding.cs` | 🟡 MEDIUM | `ModifiersDown` allocates a new `InputToken` per modifier key per call per frame. | `new InputToken(...)` is called inside the loop on every `IsHeld`/`IsPressed`/`IsReleased` evaluation. | Pre-cache modifier tokens as a `readonly InputToken[]` field in the constructor alongside `mainToken`. |
| [ ] | `MouseButtonBinding.cs` | 🟡 MEDIUM | Same issue as `KeyCodeBinding`: `ModifiersDown` allocates `InputToken` per modifier per frame. | Identical structural cause. | Same fix: cache modifier tokens as `readonly InputToken[]` in the constructor. |
| [ ] | `GamepadButtonBinding.cs` | 🟡 MEDIUM | Same issue as above. | Identical structural cause. | Same fix: cache modifier tokens as `readonly InputToken[]` in the constructor. |
| [ ] | `KeyCodeBinding.cs` / `MouseButtonBinding.cs` / `GamepadButtonBinding.cs` | 🟢 LOW | `Serialize()` uses `StringBuilder` conditionally — only when modifiers exist. For the zero-modifier case it uses string interpolation which allocates. | Serialization is likely not called per-frame (save/rebind events), so priority is low, but inconsistency in approach is a style concern. | Acceptable as-is since serialization is not a hot path. Optionally unify to always use `StringBuilder` for consistency. |

---

## 3. ARCHITECTURAL ISSUES

### 3.1 — Structural Duplication (Design Weakness / Future Scalability Risk)

`KeyCodeBinding`, `MouseButtonBinding`, and `GamepadButtonBinding` are structurally near-identical. They differ only in:

- The device-specific enum type (`KeyCode`, `MouseButton`, `GamepadButton`)
- The `InputDeviceType` passed to `InputToken`
- The serialization prefix string (`Key:`, `Mouse:`, `Gamepad:`)

All three implement the same:
- `ModifiersDown` helper (copy-pasted, token-allocating variant)
- Full `IsHeld` / `IsPressed` / `IsReleased` / `GetHoldTime` / `IsLongPressed` / `IsDoublePressed` delegation pattern
- Identical `Serialize` structure

**This is the largest current architectural weakness of this subsystem.**

The system already possesses the universally correct abstraction for this: `InputToken`. Bindings are essentially thin wrappers that convert device-specific enums into `InputToken` values and delegate to `InputAnalyzer`. The intermediate device-specific binding classes are therefore a structural redundancy that will compound into a copy-paste explosion as additional binding types are added.

**Projected future binding types that will repeat this pattern:**
- `TriggerBinding`
- `StickDirectionBinding`
- `ChordBinding`
- `SequenceBinding`
- `GestureBinding`
- `TouchBinding`
- `VRBinding`
- `MultiTapBinding`

**Recommended long-term direction:**

Replace the three device-specific button bindings with a single `TokenBinding` that operates directly on pre-constructed `InputToken` values:

```csharp
// Instead of:
new KeyCodeBinding(KeyCode.W)
new MouseButtonBinding(MouseButton.Left)
new GamepadButtonBinding(GamepadButton.A)

// A unified TokenBinding:
new TokenBinding(new InputToken(InputDeviceType.Keyboard, (int)KeyCode.W))
new TokenBinding(new InputToken(InputDeviceType.Mouse, (int)MouseButton.Left))
new TokenBinding(new InputToken(InputDeviceType.Gamepad, (int)GamepadButton.A))
```

This would reduce all three classes to a single implementation with zero structural duplication, while still allowing convenience factory methods or static helpers to preserve API ergonomics.

The `GamepadAxisBinding` is already the correct model for this direction — it operates on engine-level identifiers (`GamepadAxis`) directly.

> **This refactor is not urgent now, but should be planned before additional binding types are introduced.**

---

### 3.2 — Layer Placement Verification

All concrete binding classes (`KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding`) reside in `TKingEngine.Modules.Input.Bindings` and depend on:
- `TKingEngine.Abstractions.*` ✅
- `TKingEngine.Modules.Input.Analyzer` ✅
- `TKingEngine.Modules.Input.Constants` ✅

`InputBinding` (abstract base) resides in `TKingEngine.Modules.Input.Bindings` — this is correct as a module-layer base class.

`BindingKind` resides in `TKingEngine.Abstractions.Input.Binding.Kind` — correct, as it is a pure classification type with no dependencies.

No layer violations detected in the provided code.

---

## 4. MEMORY / LIFECYCLE RISKS

| Risk | Class / File | Details |
|:-----|:------------:|:--------|
| Per-frame `InputToken` allocation in modifier loops | `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding` | `ModifiersDown` allocates one `InputToken` struct per modifier per call. If `InputToken` is a struct, this is stack-allocated and not a GC concern — however, if `InputToken` is or becomes a class, this becomes a real GC pressure point in high-frequency input paths. Caching is recommended regardless. |
| No `IDisposable` concern | All classes | Bindings hold no unmanaged resources, no subscriptions, no callbacks. No disposal lifecycle needed. ✅ |
| No orphaned state | All classes | Bindings are stateless evaluators delegating entirely to `InputAnalyzer`. No internal mutable state that could become stale. ✅ |

---

## 5. SUMMARY

### Key Issues

1. **🟡 Orphaned `<inheritdoc />` tag in `KeyCodeBinding.cs`** — minor authoring artifact, should be cleaned up.
2. **🟡 `ModifiersDown` allocates `InputToken` per frame in all three button bindings** — should be pre-cached in constructors to guarantee allocation-free hot-path evaluation.
3. **🟡 `GamepadAxisBinding` provides no threshold-based digital fallback** — acceptable if intentional, but should be explicitly documented or made configurable.
4. **🟡 Structural duplication across `KeyCodeBinding` / `MouseButtonBinding` / `GamepadButtonBinding`** — currently manageable, but represents the largest long-term scalability and maintainability risk in the subsystem.

### Risk Level

**Medium** — The subsystem is functionally correct and architecturally clean within the current scope. No critical bugs or crashes were identified. The primary risk is forward-looking: the copy-paste binding structure will become a maintenance liability as the input system expands.

### Recommended Priority Order

| Order | Task | Priority |
|:-----:|:-----|:--------:|
| 1 | Cache modifier `InputToken` arrays in all three button binding constructors | 🟡 MEDIUM |
| 2 | Remove orphaned `<inheritdoc />` tag in `KeyCodeBinding` | 🟢 LOW |
| 3 | Document or implement optional digital threshold in `GamepadAxisBinding` | 🟢 LOW |
| 4 | Plan and implement `TokenBinding` refactor before adding new binding types | 🟡 MEDIUM (future) |