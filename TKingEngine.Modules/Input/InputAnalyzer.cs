using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// High-level input evaluation layer built on top of <see cref="InputState"/>.
    /// Responsible for interpreting raw device states into semantic actions
    /// such as holds, presses, combos, and timing-based interactions.
    /// </summary>
    /// <remarks>
    /// This class is part of <see cref="TKingEngine.Modules.Input"/> and acts as a
    /// bridge between raw input capture and gameplay logic consumption.
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Reference to the current input state being analyzed.
        /// </summary>
        private readonly InputState state;

        /// <summary>
        /// Tracks how long each keyboard key has been held down.
        /// </summary>
        private readonly Dictionary<KeyCode, float> keyHoldTimes = [];

        /// <summary>
        /// Tracks the last time each keyboard key was pressed.
        /// </summary>
        private readonly Dictionary<KeyCode, float> keyLastPressTime = [];

        /// <summary>
        /// Tracks how long each mouse button has been held down.
        /// </summary>
        private readonly Dictionary<MouseButton, float> mouseButtonHoldTimes = [];

        /// <summary>
        /// Tracks the last time each mouse button was pressed.
        /// </summary>
        private readonly Dictionary<MouseButton, float> mouseButtonLastPressTime = [];

        /// <summary>
        /// Tracks how long each gamepad button has been held down.
        /// </summary>
        private readonly Dictionary<GamepadButton, float> gamepadButtonHoldTimes = [];

        /// <summary>
        /// Tracks the last time each gamepad button was pressed.
        /// </summary>
        private readonly Dictionary<GamepadButton, float> gamepadButtonLastPressTime = [];

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputAnalyzer"/> class.
        /// </summary>
        /// <param name="state">The input state to analyze.</param>
        /// <param name="logger">The logger to use for input-related messages.</param>
        public InputAnalyzer(InputState state, ILogger logger)
        {
            this.state = state;
            this.logger = logger;

            logger.Info("[INPUT] InputAnalyzer initialized");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates internal timing systems (hold tracking, durations).
        /// Must be called once per frame.
        /// </summary>
        /// <param name="delta">Frame delta time.</param>
        /// <param name="currentTime">Absolute engine time.</param>
        public void Update(float delta, float currentTime)
        {
            UpdateKeyboardHold(delta);
            UpdateMouseHold(delta);
            UpdateGamepadHold(delta);
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateKeyboardHold(float delta)
        {
            foreach (KeyCode key in Enum.GetValues<KeyCode>())
            {
                ulong mask = Bit(key);

                bool isDown = (state.CurrentKeys & mask) != 0;

                if (isDown)
                {
                    keyHoldTimes[key] =
                        keyHoldTimes.GetValueOrDefault(key) + delta;
                }
                else
                {
                    keyHoldTimes.Remove(key);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateMouseHold(float delta)
        {
            foreach (MouseButton button in Enum.GetValues<MouseButton>())
            {
                ulong mask = Bit(button);

                bool isDown = (state.CurrentMouseButtons & mask) != 0;

                if (isDown)
                {
                    mouseButtonHoldTimes[button] =
                        mouseButtonHoldTimes.GetValueOrDefault(button) + delta;
                }
                else
                {
                    mouseButtonHoldTimes.Remove(button);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateGamepadHold(float delta)
        {
            foreach (GamepadButton button in Enum.GetValues<GamepadButton>())
            {
                ulong mask = Bit(button);

                bool isDown = (state.CurrentGamepadButtons & mask) != 0;

                if (isDown)
                {
                    gamepadButtonHoldTimes[button] =
                        gamepadButtonHoldTimes.GetValueOrDefault(button) + delta;
                }
                else
                {
                    gamepadButtonHoldTimes.Remove(button);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // COMBO SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if a combo is currently being pressed.
        /// </summary>
        /// <param name="chord">The input chord to check.</param>
        /// <returns><c>true</c> if the combo is currently pressed.</returns>
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            return chord.Modifiers.All(token => IsDown(token));
        }

        /// <summary>
        /// Checks if a combo is currently being held down.
        /// </summary>
        /// <param name="chord">The input chord to check.</param>
        /// <returns><c>true</c> if the combo is currently held down.</returns>
        public bool IsComboHeld(InputChord chord)
        {
            if (!IsDown(chord.Main))
                return false;

            return chord.Modifiers.All(token => IsDown(token));
        }

        /// <summary>
        /// Checks if a specific input token is currently being held down.
        /// </summary>
        /// <param name="token">The input token to check.</param>
        /// <returns><c>true</c> if the input is currently held down.</returns>
        public bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                (state.CurrentKeys & Bit((KeyCode)token.Code)) != 0,

                InputDeviceType.Mouse =>
                (state.CurrentMouseButtons & Bit((MouseButton)token.Code)) != 0,

                InputDeviceType.Gamepad =>
                (state.CurrentGamepadButtons & Bit((GamepadButton)token.Code)) != 0,

                _ => false
            };
        }

        /// <summary>
        /// Checks if a specific input token was just pressed.
        /// </summary>
        /// <param name="token">The input token to check.</param>
        /// <returns><c>true</c> if the input was just pressed.</returns>
        public bool IsPressed(InputToken token)
        {
            switch (token.Device)
            {
                case InputDeviceType.Keyboard:
                    {
                        ulong mask = Bit((KeyCode)token.Code);

                            return (state.CurrentKeys & mask) != 0 &&
                            (state.PreviousKeys & mask) == 0;
                    }

                case InputDeviceType.Mouse:
                    {
                        ulong mask = Bit((MouseButton)token.Code);

                        return (state.CurrentMouseButtons & mask) != 0 &&
                        (state.PreviousMouseButtons & mask) == 0;
                    }

                case InputDeviceType.Gamepad:
                    {
                        ulong mask = Bit((GamepadButton)token.Code);

                        return (state.CurrentGamepadButtons & mask) != 0 &&
                        (state.PreviousGamepadButtons & mask) == 0;
                    }

                default:
                    return false;
            }
        }

        // ════════════════════════════════════════════════════════════
        // KEYBOARD LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if a specific keyboard key is currently being held down.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns><c>true</c> if the key is currently being held down.</returns>
        public bool IsKeyDown(KeyCode key)
            => (state.CurrentKeys & Bit(key)) != 0;

        /// <summary>
        /// Checks if a specific keyboard key was just pressed.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns><c>true</c> if the key was just pressed.</returns>
        public bool IsKeyPressed(KeyCode key)
        {
            ulong mask = Bit(key);

            return (state.CurrentKeys & mask) != 0 &&
                (state.PreviousKeys & mask) == 0;
        }

        /// <summary>
        /// Checks if a specific keyboard key was just released.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns><c>true</c> if the key was just released.</returns>
        public bool IsKeyReleased(KeyCode key)
        {
            ulong mask = Bit(key);

            return (state.CurrentKeys & mask) == 0 &&
                (state.PreviousKeys & mask) != 0;
        }

        /// <summary>
        /// Checks if a specific keyboard key has been held for a long time.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns><c>true</c> if the key has been held for a long time.</returns>
        public bool IsKeyLongPressed(KeyCode key)
            => keyHoldTimes.TryGetValue(key, out var t) && t >= InputConstants.LongPressThreshold;

        /// <summary>
        /// Gets the time a specific keyboard key has been held down.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns>The time the key has been held down in seconds.</returns>
        public float GetKeyHoldTime(KeyCode key)
            => keyHoldTimes.GetValueOrDefault(key);

        /// <summary>
        /// Checks if a specific keyboard key was double-pressed.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <param name="elapsed">The current time in seconds.</param>
        /// <returns><c>true</c> if the key was double-pressed.</returns>
        public bool IsKeyDoublePressed(KeyCode key, float elapsed)
        {
            if (!IsKeyPressed(key))
                return false;

            var isDouble = keyLastPressTime.TryGetValue(key, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            keyLastPressTime[key] = elapsed;
            return isDouble;
        }

        /// <summary>
        /// Checks if a keyboard combo is currently being pressed.
        /// </summary>
        /// <param name="main">The main key of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being pressed.</returns>
        public bool IsKeyComboPressed(KeyCode main, params KeyCode[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Keyboard, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        /// <summary>
        /// Checks if a keyboard combo is currently being held down.
        /// </summary>
        /// <param name="main">The main key of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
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
        /// <summary>
        /// Checks if a specific mouse button is currently being held down.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns><c>true</c> if the button is currently being held down.</returns>
        public bool IsMouseDown(MouseButton button)
            => (state.CurrentMouseButtons & Bit(button)) != 0;

        /// <summary>
        /// Checks if a specific mouse button was just pressed.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns><c>true</c> if the button was just pressed.</returns>
        public bool IsMousePressed(MouseButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentMouseButtons & mask) != 0 &&
                (state.PreviousMouseButtons & mask) == 0;
        }

        /// <summary>
        /// Checks if a specific mouse button was just released.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns><c>true</c> if the button was just released.</returns>
        public bool IsMouseReleased(MouseButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentMouseButtons & mask) == 0 &&
                (state.PreviousMouseButtons & mask) != 0;
        }

        /// <summary>
        /// Checks if a specific mouse button has been held for a long time.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns><c>true</c> if the button has been held for a long time.</returns>
        public bool IsMouseLongPressed(MouseButton button)
            => mouseButtonHoldTimes.TryGetValue(button, out var t) && t >= InputConstants.LongPressThreshold;

        /// <summary>
        /// Gets the time a specific mouse button has been held down.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns>The time the button has been held down in seconds.</returns>
        public float GetMouseHoldTime(MouseButton button)
            => mouseButtonHoldTimes.GetValueOrDefault(button);

        /// <summary>
        /// Gets the current position of the mouse cursor.
        /// </summary>
        /// <returns>The current mouse position as a 2D vector.</returns>
        public Vec2D<float> GetMousePosition()
            => state.MousePosition;

        /// <summary>
        /// Gets the delta movement of the mouse cursor since the last frame.
        /// </summary>
        /// <returns>The mouse delta movement as a 2D vector.</returns>
        public Vec2D<float> GetMouseDelta()
            => state.MouseDelta;

        /// <summary>
        /// Gets the scroll delta value for the mouse wheel.
        /// </summary>
        /// <returns>The scroll delta value.</returns>
        public float GetScrollDelta()
            => state.ScrollDelta;

        /// <summary>
        /// Checks if a specific mouse button was double-pressed.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <param name="elapsed">The current time in seconds.</param>
        /// <returns><c>true</c> if the button was double-pressed.</returns>
        public bool IsMouseDoublePressed(MouseButton button, float elapsed)
        {
            if (!IsMousePressed(button))
                return false;

            var isDouble = mouseButtonLastPressTime.TryGetValue(button, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            mouseButtonLastPressTime[button] = elapsed;
            return isDouble;
        }

        /// <summary>
        /// Checks if a mouse combo is currently being pressed.
        /// </summary>
        /// <param name="main">The main mouse button of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being pressed.</returns>
        public bool IsMouseComboPressed(MouseButton main, params KeyCode[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Mouse, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Keyboard, (int)m)).ToArray()
            ));
        }

        /// <summary>
        /// Checks if a mouse combo is currently being held down.
        /// </summary>
        /// <param name="main">The main mouse button of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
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
        /// <summary>
        /// Checks if a specific gamepad button is currently being held down.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns><c>true</c> if the button is currently being held down.</returns>
        public bool IsGamepadDown(GamepadButton button)
            => (state.CurrentGamepadButtons & Bit(button)) != 0;

        /// <summary>
        /// Checks if a specific gamepad button was just pressed.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns><c>true</c> if the button was just pressed.</returns>
        public bool IsGamepadPressed(GamepadButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentGamepadButtons & mask) != 0 &&
                (state.PreviousGamepadButtons & mask) == 0;
        }

        /// <summary>
        /// Checks if a specific gamepad button was just released.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns><c>true</c> if the button was just released.</returns>
        public bool IsGamepadReleased(GamepadButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentGamepadButtons & mask) == 0 &&
                (state.PreviousGamepadButtons & mask) != 0;
        }


        /// <summary>
        /// Checks if a specific gamepad button has been held for a long time.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns><c>true</c> if the button has been held for a long time.</returns>
        public bool IsGamepadLongPressed(GamepadButton button)
            => gamepadButtonHoldTimes.TryGetValue(button, out var t) && t >= InputConstants.LongPressThreshold;

        /// <summary>
        /// Gets the time a specific gamepad button has been held down.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns>The time the button has been held down in seconds.</returns>
        public float GetGamepadHoldTime(GamepadButton button)
            => gamepadButtonHoldTimes.TryGetValue(button, out var t) ? t : 0f;

        /// <summary>
        /// Checks if a specific gamepad button was double-pressed.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <param name="elapsed">The current time in seconds.</param>
        /// <returns><c>true</c> if the button was double-pressed.</returns>
        public bool IsGamepadDoublePressed(GamepadButton button, float elapsed)
        {
            if (!IsGamepadPressed(button))
                return false;

            var isDouble = gamepadButtonLastPressTime.TryGetValue(button, out var last)
                && (elapsed - last <= InputConstants.DoublePressTime);

            gamepadButtonLastPressTime[button] = elapsed;
            return isDouble;
        }

        /// <summary>
        /// Checks if a gamepad combo is currently being pressed.
        /// </summary>
        /// <param name="main">The main gamepad button of the combo.</param>
        /// <param name="modifiers">The modifier gamepad buttons of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being pressed.</returns>
        public bool IsGamepadComboPressed(GamepadButton main, params GamepadButton[] modifiers)
        {
            return IsComboPressed(new InputChord(
                new InputToken(InputDeviceType.Gamepad, (int)main),
                modifiers.Select(m => new InputToken(InputDeviceType.Gamepad, (int)m)).ToArray()
            ));
        }

        /// <summary>
        /// Checks if a gamepad combo is currently being held down.
        /// </summary>
        /// <param name="main">The main gamepad button of the combo.</param>
        /// <param name="modifiers">The modifier gamepad buttons of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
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
        /// <summary>
        /// Gets the value of a specific gamepad axis with a deadzone.
        /// </summary>
        /// <param name="axis">The gamepad axis to get the value for.</param>
        /// <param name="deadzone">The deadzone value to apply.</param>
        /// <returns>The axis value with the deadzone applied.</returns>
        public float GetAxis(GamepadAxis axis, float deadzone = InputConstants.DefaultDeadzone)
        {
            int index = (int)axis;

            if ((uint)index >= (uint)state.Axes.Length)
                return 0f;

            var value = state.Axes[index];

            return MathF.Abs(value) < deadzone ? 0f : value;
        }

        /// <summary>
        /// Gets the left stick position of the gamepad with a deadzone.
        /// </summary>
        /// <param name="deadzone">The deadzone value to apply.</param>
        /// <returns>The left stick position as a 2D vector.</returns>
        public Vec2D<float> GetLeftStick(float deadzone = InputConstants.DefaultDeadzone)
            => new(
                GetAxis(GamepadAxis.LeftStickX, deadzone),
                GetAxis(GamepadAxis.LeftStickY, deadzone)
        );

        /// <summary>
        /// Gets the right stick position of the gamepad with a deadzone.
        /// </summary>
        /// <param name="deadzone">The deadzone value to apply.</param>
        /// <returns>The right stick position as a 2D vector.</returns>
        public Vec2D<float> GetRightStick(float deadzone = InputConstants.DefaultDeadzone)
            => new(
                GetAxis(GamepadAxis.RightStickX, deadzone),
                GetAxis(GamepadAxis.RightStickY, deadzone)
        );

        // ════════════════════════════════════════════════════════════
        // HELPER BIT METHODE
        // ════════════════════════════════════════════════════════════
        private static ulong Bit<T>(T value)
            where T : Enum
        {
            return 1UL << Convert.ToInt32(value);
        }
    }
}
