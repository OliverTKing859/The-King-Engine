using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Input.Sink;

/// <summary>Neutral normalized input event transferred from Platform to Game ownership.</summary>
public readonly record struct PlatformInputEvent(
    PlatformInputEventKind Kind,
    KeyCode                Key = default,
    MouseButton            MouseButton = default,
    GamepadButton          GamepadButton = default,
    GamepadAxis            GamepadAxis = default,
    double                 AxisValue = 0,
    Vec2F<double>          Position = default,
    Vec2F<double>          Delta = default
    );

public enum PlatformInputEventKind
{
    KeyDown,
    KeyUp,
    MouseMove,
    MouseButtonDown,
    MouseButtonUp,
    Scroll,
    GamepadButtonDown,
    GamepadButtonUp,
    GamepadAxis
}
