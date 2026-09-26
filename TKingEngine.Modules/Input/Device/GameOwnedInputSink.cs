using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.Device;

/// <summary>Executes synchronous native input callbacks inside the Game ownership role.</summary>
internal sealed class GameOwnedInputSink(
    IEngineThreadingContext threading,
    IInputSink target) : IInputSink
{
    public void OnKeyDown(KeyCode key) => InGame(() => target.OnKeyDown(key));

    public void OnKeyUp(KeyCode key) => InGame(() => target.OnKeyUp(key));

    public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta)
        => InGame(() => target.OnMouseMove(position, delta));

    public void OnMouseButtonDown(MouseButton button)
        => InGame(() => target.OnMouseButtonDown(button));

    public void OnMouseButtonUp(MouseButton button)
        => InGame(() => target.OnMouseButtonUp(button));

    public void OnScroll(Vec2F<double> delta)
        => InGame(() => target.OnScroll(delta));

    public void OnGamepadButtonDown(GamepadButton button)
        => InGame(() => target.OnGamepadButtonDown(button));

    public void OnGamepadButtonUp(GamepadButton button)
        => InGame(() => target.OnGamepadButtonUp(button));

    public void OnGamepadAxis(GamepadAxis axis, double value)
        => InGame(() => target.OnGamepadAxis(axis, value));

    private void InGame(System.Action callback)
    {
        using (threading.EnterRole(ThreadRole.Game))
            callback();
    }
}
