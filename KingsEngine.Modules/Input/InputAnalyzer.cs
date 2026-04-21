using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input
{
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly InputState state;

        private readonly Dictionary<KeyCode, float> keyHoldTimes = [];
        private readonly Dictionary<KeyCode, float> keyLastPressTime = [];

        private readonly Dictionary<MouseButton, float> mouseButtonHoldTimes = [];
        private readonly Dictionary<MouseButton, float> mouseButtonLastPressTime = [];

        private readonly Dictionary<GamepadButton, float> gamepadButtonHoldTimes = [];
        private readonly Dictionary<GamepadButton, float> gamepadButtonLastPressTime = [];

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        public InputAnalyzer(InputState state)
        {
            this.state = state;
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE
        // ════════════════════════════════════════════════════════════
        public void Update(float delta, float currentTime)
        {
            UpdateHold(state.CurrentKeys, keyHoldTimes, delta);
            UpdateHold(state.CurrentMouseButtons, mouseButtonHoldTimes, delta);
            UpdateHold(state.CurrentGamepadButtons, gamepadButtonHoldTimes, delta);
        }

        private static void UpdateHold<T>(
            HashSet<T> current,
            Dictionary<T, float> hold,
            float delta) where T : notnull
        {
            foreach (var key in current)
                hold[key] = hold.GetValueOrDefault(key) + delta;

            foreach (var key in hold.Keys.Where(key => !current.Contains(key)).ToList())
                hold.Remove(key);
        }

        // ════════════════════════════════════════════════════════════
        // UNIQUE COMBO'S
        // ════════════════════════════════════════════════════════════
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            return chord.Modifiers.All(token => IsDown(token));
        }

        public bool IsComboHeld(InputChord chord)
        {
            if (!IsDown(chord.Main))
                return false;

            return chord.Modifiers.All(token => IsDown(token));
        }

        public bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                state.CurrentKeys.Contains((KeyCode)token.Code),

                InputDeviceType.Mouse =>
                state.CurrentMouseButtons.Contains((MouseButton)token.Code),

                InputDeviceType.Gamepad =>
                state.CurrentGamepadButtons.Contains((GamepadButton)token.Code),

                _ => false
            };
        }

        public bool IsPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                state.CurrentKeys.Contains((KeyCode)token.Code) &&
                !state.PreviousKeys.Contains((KeyCode)token.Code),

                InputDeviceType.Mouse =>
                state.CurrentMouseButtons.Contains((MouseButton)token.Code) &&
                !state.PreviousMouseButtons.Contains((MouseButton)token.Code),

                InputDeviceType.Gamepad =>
                state.CurrentGamepadButtons.Contains((GamepadButton)token.Code) &&
                !state.PreviousGamepadButtons.Contains((GamepadButton)token.Code),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        // KEYBOARD
        // ════════════════════════════════════════════════════════════
        public bool IsKeyDown(KeyCode key)
            => state.CurrentKeys.Contains(key);

        public bool IsKeyPressed(KeyCode key)
            => state.CurrentKeys.Contains(key) && !state.PreviousKeys.Contains(key);

        public bool IsKeyReleased(KeyCode key)
            => !state.CurrentKeys.Contains(key) && state.PreviousKeys.Contains(key);

        public bool IsKeyLongPressed(KeyCode key)
            => keyHoldTimes.TryGetValue(key, out var t) && t >= InputConstants.LongPressThreshold;

        public float GetKeyHoldTime(KeyCode key)
            => keyHoldTimes.GetValueOrDefault(key);

        public bool IsKeyDoublePressed(KeyCode key, float elapsed)
        {
            if (!IsKeyPressed(key))
                return false;

            var isDouble = keyLastPressTime.TryGetValue(key, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            keyLastPressTime[key] = elapsed;
            return isDouble;
        }

        public bool IsKeyComboPressed(KeyCode main, params KeyCode[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Keyboard, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        public bool IsKeyComboHeld(KeyCode main, params KeyCode[] modifiers)
        {
            return IsComboHeld(new InputChord(
                new InputToken(InputDeviceType.Keyboard, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        // ════════════════════════════════════════════════════════════
        // MOUSE LOGIC
        // ════════════════════════════════════════════════════════════
        public bool IsMouseDown(MouseButton button)
            => state.CurrentMouseButtons.Contains(button);

        public bool IsMousePressed(MouseButton button)
            => state.CurrentMouseButtons.Contains(button) && !state.PreviousMouseButtons.Contains(button);

        public bool IsMouseReleased(MouseButton button)
            => !state.CurrentMouseButtons.Contains(button) && state.PreviousMouseButtons.Contains(button);

        public bool IsMouseLongPressed(MouseButton button)
            => mouseButtonHoldTimes.TryGetValue(button, out var t) && t >= InputConstants.LongPressThreshold;

        public float GetMouseHoldTime(MouseButton button)
            => mouseButtonHoldTimes.GetValueOrDefault(button);

        public Vec2D<float> GetMousePosition()
            => state.MousePosition;

        public Vec2D<float> GetMouseDelta()
            => state.MouseDelta;

        public float GetScrollDelta()
            => state.ScrollDelta;

        public bool IsMouseDoublePressed(MouseButton button, float elapsed)
        {
            if (!IsMousePressed(button))
                return false;

            var isDouble = mouseButtonLastPressTime.TryGetValue(button, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            mouseButtonLastPressTime[button] = elapsed;
            return isDouble;
        }

        public bool IsMouseComboPressed(MouseButton main, params KeyCode[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Mouse, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        public bool IsMouseComboHeld(MouseButton main, params KeyCode[] modifiers)
        {
            return IsComboHeld(new InputChord(
                new InputToken(InputDeviceType.Mouse, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        // ════════════════════════════════════════════════════════════
        // GAMEPAD LOGIC
        // ════════════════════════════════════════════════════════════
        public bool IsGamepadDown(GamepadButton button)
            => state.CurrentGamepadButtons.Contains(button);

        public bool IsGamepadPressed(GamepadButton button)
            => state.CurrentGamepadButtons.Contains(button) && !state.PreviousGamepadButtons.Contains(button);

        public bool IsGamepadReleased(GamepadButton button)
            => !state.CurrentGamepadButtons.Contains(button) && state.PreviousGamepadButtons.Contains(button);

        public bool IsGamepadLongPressed(GamepadButton button)
            => gamepadButtonHoldTimes.TryGetValue(button, out var t) && t >= InputConstants.LongPressThreshold;

        public float GetGamepadHoldTime(GamepadButton button)
            => gamepadButtonHoldTimes.TryGetValue(button, out var t) ? t : 0f;

        public bool IsGamepadDoublePressed(GamepadButton button, float elapsed)
        {
            if (!IsGamepadPressed(button))
                return false;

            var isDouble = gamepadButtonLastPressTime.TryGetValue(button, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            gamepadButtonLastPressTime[button] = elapsed;
            return isDouble;
        }

        public bool IsGamepadComboPressed(GamepadButton main, params GamepadButton[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Gamepad, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Gamepad, (int)m)).ToArray()
            ));
        }

        public bool IsGamepadComboHeld(GamepadButton main, params GamepadButton[] modifiers)
        {
            return IsComboHeld(new InputChord(
                new InputToken(InputDeviceType.Gamepad, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Gamepad, (int)m)).ToArray()
            ));
        }

        // ════════════════════════════════════════════════════════════
        // AXIS LOGIC
        // ════════════════════════════════════════════════════════════
        public float GetAxis(GamepadAxis axis, float deadzone = InputConstants.DefaultDeadzone)
        {
            if (!state.Axes.TryGetValue(axis, out var value))
                return 0f;

            return MathF.Abs(value) < deadzone ? 0f : value;
        }

        public Vec2D<float> GetLeftStick(float deadzone = InputConstants.DefaultDeadzone)
            => new(
                GetAxis(GamepadAxis.LeftStickX, deadzone),
                GetAxis(GamepadAxis.LeftStickY, deadzone)
            );

        public Vec2D<float> GetRightStick(float deadzone = InputConstants.DefaultDeadzone)
            => new(
                GetAxis(GamepadAxis.RightStickX, deadzone),
                GetAxis(GamepadAxis.RightStickY, deadzone)
            );
    }
}