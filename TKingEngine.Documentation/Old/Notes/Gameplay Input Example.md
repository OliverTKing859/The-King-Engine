# Gameplay Input Usage Examples

## Goal

The engine only provides the input framework.

The game itself defines:

* gameplay actions
* UI actions
* vehicle controls
* menu controls
* modded controls

The engine never hardcodes gameplay semantics.

---

# 1. Creating Gameplay Input Map

```csharp
InputActionMap gameplay = input.Registry.CreateMap(
    "Gameplay",
    priority: 10
);

gameplay.Register("MoveForward", InputActionType.Held)
    .AddKey(KeyCode.W);

gameplay.Register("MoveBackward", InputActionType.Held)
    .AddKey(KeyCode.S);

gameplay.Register("MoveLeft", InputActionType.Held)
    .AddKey(KeyCode.A);

gameplay.Register("MoveRight", InputActionType.Held)
    .AddKey(KeyCode.D);

gameplay.Register("Jump", InputActionType.Pressed)
    .AddKey(KeyCode.Space);

gameplay.Register("Sprint", InputActionType.Held)
    .AddKey(KeyCode.LeftShift);

gameplay.Register("Inventory", InputActionType.Pressed)
    .AddKey(KeyCode.Tab);
```

---

# 2. Using Actions Inside Gameplay Systems

```csharp
public void Update(float deltaTime)
{
    if (input.IsActionHeld("Gameplay", "MoveForward"))
    {
        player.MoveForward(deltaTime);
    }

    if (input.IsActionHeld("Gameplay", "Sprint"))
    {
        player.EnableSprint();
    }

    if (input.IsActionPressed("Gameplay", "Jump"))
    {
        player.Jump();
    }

    if (input.IsActionPressed("Gameplay", "Inventory"))
    {
        inventory.Open();
    }
}
```

---

# 3. UI Context Example

When the inventory opens:

```csharp
gameplay.Disable();
ui.Enable();
```

---

# 4. Creating UI Input Map

```csharp
InputActionMap ui = input.Registry.CreateMap(
    "UI",
    priority: 100
);

ui.Register("NavigateUp", InputActionType.Pressed)
    .AddKey(KeyCode.Up);

ui.Register("NavigateDown", InputActionType.Pressed)
    .AddKey(KeyCode.Down);

ui.Register("Confirm", InputActionType.Pressed)
    .AddKey(KeyCode.Enter);

ui.Register("CloseMenu", InputActionType.Pressed)
    .AddKey(KeyCode.Escape);
```

---

# 5. UI Update Example

```csharp
public void UpdateUI()
{
    if (input.IsActionPressed("UI", "NavigateUp"))
    {
        menu.SelectPrevious();
    }

    if (input.IsActionPressed("UI", "Confirm"))
    {
        menu.Confirm();
    }

    if (input.IsActionPressed("UI", "CloseMenu"))
    {
        ui.Disable();
        gameplay.Enable();
    }
}
```

---

# 6. Vehicle Context Example

Entering a vehicle:

```csharp
gameplay.Disable();
vehicle.Enable();
```

---

# 7. Vehicle Input Map

```csharp
InputActionMap vehicle = input.Registry.CreateMap(
    "Vehicle",
    priority: 20
);

vehicle.Register("Throttle", InputActionType.Held)
    .AddKey(KeyCode.W);

vehicle.Register("Brake", InputActionType.Held)
    .AddKey(KeyCode.S);

vehicle.Register("ExitVehicle", InputActionType.Pressed)
    .AddKey(KeyCode.F);
```

---

# 8. Combo / Chord Example

```csharp
gameplay.Register("QuickSave", InputActionType.Pressed)
    .AddKey(KeyCode.S, KeyCode.LeftControl);
```

Usage:

```csharp
if (input.IsActionPressed("Gameplay", "QuickSave"))
{
    saveSystem.QuickSave();
}
```

---

# 9. Modding Example

A mod can safely add its own map:

```csharp
InputActionMap magic = input.Registry.CreateMap(
    "MagicSystem",
    priority: 15
);

magic.Register("CastSpell", InputActionType.Pressed)
    .AddKey(KeyCode.Q);
```

The mod never touches:

* InputAnalyzer
* InputState
* InputRegistry internals
* Engine core systems

---

# 10. Why This Architecture Matters

This architecture allows:

* modular gameplay systems
* independent input contexts
* safe modding support
* dynamic context switching
* clean multiplayer separation
* rebinding systems
* deterministic evaluation order

Without:

* giant input switch statements
* hardcoded gameplay logic
* global action conflicts
* engine/game coupling
