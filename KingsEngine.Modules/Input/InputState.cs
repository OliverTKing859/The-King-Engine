using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input
{
    public sealed class InputState
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        internal readonly HashSet<KeyCode> CurrentKeys = [];
        internal readonly HashSet<KeyCode> PreviousKeys = [];

        // ════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════
        internal readonly HashSet<MouseButton> CurrentMouseButtons = [];
        internal readonly HashSet<MouseButton> PreviousMouseButtons = [];
        internal Vec2D<float> MousePosition;
        internal Vec2D<float> MouseDelta;
        internal float ScrollDelta;

        // ════════════════════════════════════════════════════════════
        // GAMEPAD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        internal readonly HashSet<GamepadButton> CurrentGamepadButtons = [];
        internal readonly HashSet<GamepadButton> PreviousGamepadButtons = [];
        internal readonly Dictionary<GamepadAxis, float> Axes = [];
        internal readonly Dictionary<GamepadButton, float> TriggerValues = [];

        // ════════════════════════════════════════════════════════════
        // FRAME MAGAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════
        internal void BeginFrame()
        {
            PreviousKeys.Clear();
            PreviousKeys.UnionWith(CurrentKeys);

            PreviousMouseButtons.Clear();
            PreviousMouseButtons.UnionWith(CurrentMouseButtons);

            PreviousGamepadButtons.Clear();
            PreviousGamepadButtons.UnionWith(CurrentGamepadButtons);


            // ═══ Reset delta values (accumulated during frame)
            MouseDelta = Vec2D<float>.Zero;
            ScrollDelta = 0f;
        }

        public void EndFrame() { }
    }
}