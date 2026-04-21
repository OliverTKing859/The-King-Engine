using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Abstractions.Input.Core
{
    public interface IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD
        // ════════════════════════════════════════════════════════════
        void OnKeyDown(KeyCode key);
        void OnKeyUp(KeyCode key);

        // ════════════════════════════════════════════════════════════
        // MOUSE
        // ════════════════════════════════════════════════════════════
        void OnMouseMove(Vec2D<float> position, Vec2D<float> delta);
        void OnMouseButtonDown(MouseButton button);
        void OnMouseButtonUp(MouseButton button);
        void OnScroll(float delta);

        // ════════════════════════════════════════════════════════════
        // GAMEPAD
        // ════════════════════════════════════════════════════════════
        void OnGamepadAxis(GamepadAxis axis, float value);
        void OnGamepadButtonDown(GamepadButton button);
        void OnGamepadButtonUp(GamepadButton button);
    }
}