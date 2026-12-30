using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Modules.Input.Device;

/// <summary>Turns native input callbacks into immutable Platform-to-Game events.</summary>
internal sealed class PlatformInputEventSink(
    IEngineThreadingContext        threading,
    Func<PlatformInputEvent, bool> postEvent
    ) : IInputSink
{
    public void OnKeyDown(KeyCode key) => Post(new(PlatformInputEventKind.KeyDown, Key: key));

    public void OnKeyUp(KeyCode key) => Post(new(PlatformInputEventKind.KeyUp, Key: key));

    public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta)
        => Post(new(PlatformInputEventKind.MouseMove, Position: position, Delta: delta));

    public void OnMouseButtonDown(MouseButton button)
        => Post(new(PlatformInputEventKind.MouseButtonDown, MouseButton: button));

    public void OnMouseButtonUp(MouseButton button)
        => Post(new(PlatformInputEventKind.MouseButtonUp, MouseButton: button));

    public void OnScroll(Vec2F<double> delta)
        => Post(new(PlatformInputEventKind.Scroll, Delta: delta));

    public void OnGamepadButtonDown(GamepadButton button)
        => Post(new(PlatformInputEventKind.GamepadButtonDown, GamepadButton: button));

    public void OnGamepadButtonUp(GamepadButton button)
        => Post(new(PlatformInputEventKind.GamepadButtonUp, GamepadButton: button));

    public void OnGamepadAxis(GamepadAxis axis, double value)
        => Post(new(PlatformInputEventKind.GamepadAxis, GamepadAxis: axis, AxisValue: value));

    private void Post(PlatformInputEvent inputEvent)
    {
        threading.RequireRole(ThreadRole.Platform);

        // ═══ Input is an edge-triggered platform stream. A saturated Game boundary
        // ═══ must not abort the native platform callback; the next poll supplies
        // ═══ current device state again. Shutdown is handled by the owning runtime.
        postEvent(inputEvent);
    }
}
