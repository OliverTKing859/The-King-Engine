# Input System

**Namespace:** `CyA.Source.Module.Input`
**Engine:** TKingEngine
**Status:** Functional · Draft v0.1

The CyA input system is a three-layer abstraction built on top of TKingEngine.
Game code never touches raw hardware — it only queries named actions.
Maps define which keys or gamepad buttons fire which actions.
Contexts group maps and switch them on or off as a logical unit.

---

## Runtime pipeline

```
Hardware → Input devices → Input maps → Contexts → IInput query
```

Only maps that belong to an **active context** are evaluated each frame. All other maps are skipped entirely.

---

## Interfaces

### IInput

The primary query interface. Injected at `Initialize` via `IGameContext.Input`.
Pass this to any gameplay system that needs to read input state.

> **Preferred:** always use handle-based overloads. They are allocation-free, compile-time safe, and resolve faster than string lookups.

#### Handle-based methods _(preferred)_

| Method | Returns | Description |
|---|---|---|
| `IsActionPressed(InputActionHandle)` | `bool` | `true` for one frame when the action activates |
| `IsActionHeld(InputActionHandle)` | `bool` | `true` every frame the action is continuously active |
| `IsActionReleased(InputActionHandle)` | `bool` | `true` for one frame when the action deactivates |
| `IsActionDoublePressed(InputActionHandle)` | `bool` | `true` when fired twice within the engine's double-press window |
| `IsActionLongPressed(InputActionHandle)` | `bool` | `true` once the action has been held past the long-press threshold |

#### String-based methods _(fallback / tooling only)_

> Do not use in hot gameplay paths.

Each handle-based method has a string overload that accepts `(string mapName, string actionName)`:
`IsActionPressed`, `IsActionHeld`, `IsActionReleased`, `IsActionDoublePressed`, `IsActionLongPressed`.

---

### IInputRegistry

The registration-time API. Injected via `IGameContext.InputRegistry`.

> Use only inside `IGame.Initialize`. Never store or forward `IInputRegistry` to gameplay systems.

#### Methods

| Method | Returns | Description |
|---|---|---|
| `CreateMap(string name, int priority = 0)` | `IInputActionMap` | Creates a new map or returns an existing one with the same name. Higher priority maps are evaluated first. The engine reserves priority `100`. |
| `GetMap(string name)` | `IInputActionMap?` | Returns an existing map by name, or `null` if not found. |

#### IInputActionMap — fluent registration

`CreateMap` returns a fluent builder for registering actions and binding devices.

```csharp
var map = registry.CreateMap("Gameplay", priority: 50);

map.Register("Jump", InputActionType.Pressed)
   .AddKey(KeyCode.Space)
   .AddGamepad(GamepadButton.A);

map.Register("Attack", InputActionType.Pressed)
   .AddMouse(MouseButton.Left);

// Chord binding: both keys must be held
map.Register("Debug", InputActionType.Held)
   .AddKey(KeyCode.F3, KeyCode.G);
```

Device binding methods (all return the same builder — chain freely):

- `AddKey(params KeyCode[])` — keyboard key or chord
- `AddGamepad(GamepadButton)` — gamepad button
- `AddAxis(GamepadAxis)` — analog stick axis
- `AddMouse(MouseButton)` — mouse button

---

### IInputContextService

Controls which input maps are active at runtime. Injected via `IGameContext.InputContextService`.

The context system is **additive** — enabling one context does not disable others.

#### Methods

| Method | Description |
|---|---|
| `RegisterContext(InputContextHandle, params string[] mapNames)` | Associates a context handle with one or more map names. All listed maps activate/deactivate together. |
| `EnableContext(InputContextHandle)` | Activates the context and all its associated maps. |
| `DisableContext(InputContextHandle)` | Deactivates the context and all its associated maps. |

```csharp
// Registration (in Initialize)
inputContext.RegisterContext(InputContexts.Gameplay,  "Gameplay", "Camera");
inputContext.RegisterContext(InputContexts.Inventory, "Gameplay", "Inventory");
inputContext.RegisterContext(InputContexts.Menu,      "Menu");

inputContext.EnableContext(InputContexts.Gameplay);

// Switching at runtime (e.g. on menu open)
inputContext.DisableContext(InputContexts.Gameplay);
inputContext.EnableContext(InputContexts.Menu);
```

---

## Types

### InputActionType

Passed to `map.Register()`. Specifies when an action fires.

| Value | Behavior |
|---|---|
| `Held` | `true` every frame while the input is active |
| `Pressed` | `true` for one frame on activation |
| `Released` | `true` for one frame on release |
| `LongPress` | `true` once after the hold threshold is exceeded |
| `DoublePress` | `true` when activated twice within the double-press window |

---

### Handle classes

Each input map gets a corresponding static handle class in `CyA.Source.Module.Input.Handle`.
Handles wrap `InputActionHandle(mapName, actionName)` and are the only way game code should reference actions.

```csharp
public static class GameplayHandles
{
    public const string Map = "Gameplay";

    // Movement
    public static readonly InputActionHandle MoveForward  = new(Map, "MoveForward");
    public static readonly InputActionHandle MoveBackward = new(Map, "MoveBackward");
    public static readonly InputActionHandle MoveLeft     = new(Map, "MoveLeft");
    public static readonly InputActionHandle MoveRight    = new(Map, "MoveRight");
    public static readonly InputActionHandle MoveUp       = new(Map, "MoveUp");
    public static readonly InputActionHandle MoveDown     = new(Map, "MoveDown");
    public static readonly InputActionHandle Jump         = new(Map, "Jump");
    public static readonly InputActionHandle Sprint       = new(Map, "Sprint");

    // Interact
    public static readonly InputActionHandle Attack = new(Map, "Attack");

    // Special
    public static readonly InputActionHandle MoveUpDouble = new(Map, "MoveUpDouble");
    public static readonly InputActionHandle MoveUpLong   = new(Map, "MoveUpLong");

    // System
    public static readonly InputActionHandle ToggleCursorLock = new(Map, "ToggleCursorLock");
    public static readonly InputActionHandle Debug            = new(Map, "Debug");
}
```

Existing handle classes: `GameplayHandles` · `UIHandles` · `EngineHandles`.

When adding a new map, create a new static class per map (e.g. `CameraHandles`, `MenuHandles`).

---

### Context handles

Defined in `CyA.Source.Module.Input.Context.InputContexts`.

```csharp
public static class InputContexts
{
    public static readonly InputContextHandle Gameplay  = new("Gameplay");
    public static readonly InputContextHandle Inventory = new("Inventory");
    public static readonly InputContextHandle Menu      = new("Menu");
}
```

Add new entries here when introducing game states that need their own input layer (e.g. `Cutscene`, `Dialogue`).

---

## Quick start

Complete minimal setup from bootstrap to runtime query:

```csharp
public void Initialize(IGameContext context)
{
    input        = context.Input;
    registry     = context.InputRegistry;
    inputContext = context.InputContextService;

    // 1. Create map
    var map = registry.CreateMap("Gameplay", priority: 50);

    // 2. Register actions
    map.Register("Jump", InputActionType.Pressed)
       .AddKey(KeyCode.Space)
       .AddGamepad(GamepadButton.A);

    map.Register("MoveForward", InputActionType.Held)
       .AddKey(KeyCode.W)
       .AddAxis(GamepadAxis.LeftStickY);

    // 3. Register and enable context
    inputContext.RegisterContext(InputContexts.Gameplay, "Gameplay");
    inputContext.EnableContext(InputContexts.Gameplay);
}

public void Update(float deltaTime)
{
    // 4. Query via handles
    if (input.IsActionPressed(GameplayHandles.Jump))
        Jump();

    if (input.IsActionHeld(GameplayHandles.MoveForward))
        MoveForward(deltaTime);
}
```

---

## Design rules

- **Threading:** the input system runs on the main engine thread only. No concurrent access.
- **No per-frame allocations:** no LINQ or string concatenation inside `Update`. Action lookup is cached internally.
- **IInputRegistry is init-only:** call `CreateMap` and `Register` exclusively inside `IGame.Initialize`.
- **Hardware access is forbidden:** game code must never query raw device state. All input goes through `IInput`.
- **Context switching is additive:** disabling one context does not affect others. Always explicitly disable what you no longer need.