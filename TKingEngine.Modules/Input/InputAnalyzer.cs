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
    /// Converts raw device state (keyboard, mouse, gamepad) into semantic gameplay actions
    /// such as presses, holds, combos, double-press detection and analog stick evaluation.
    /// </summary>
    /// <remarks>
    /// This system acts as the bridge between low-level input polling
    /// (<see cref="InputState"/>) and gameplay systems in TKingEngine.Modules.Input.
    /// 
    /// Responsibilities:
    /// - Digital input interpretation (press / hold / release)
    /// - Combo and chord evaluation (<see cref="InputChord"/>)
    /// - Timing-based interactions (long press, double press)
    /// - Analog stick processing with radial deadzone and response curve
    /// 
    /// Performance-critical: executed every frame.
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly InputState state;
        // ═══ 
        private float deltaTime;
        // ═══ 
        private int currentFrame;

        // ════════════════════════════════════════════════════════════
        // FIELDS KEYBOARD
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private static readonly KeyCode[] KeyboardKeys = Enum.GetValues <KeyCode>();
        // ═══ 
        private readonly float[] keyHoldTimes;
        // ═══ 
        private readonly int[] keyLastPressFrame;


        // ════════════════════════════════════════════════════════════
        // FIELDS MOUSE
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private static readonly MouseButton[] MouseButtons = Enum.GetValues<MouseButton>();
        // ═══ 
        private readonly float[] mouseButtonHoldTimes;
        // ═══ 
        private readonly int[] mouseButtonLastPressFrame;


        // ════════════════════════════════════════════════════════════
        // FIELDS GAMEPAD
        // ════════════════════════════════════════════════════════════
        private static readonly GamepadButton[] GamepadButtons = Enum.GetValues<GamepadButton>();
        // ═══ 
        private readonly float[] gamepadButtonHoldTimes;
        // ═══ 
        private readonly int[] gamepadButtonLastPressFrame;
        // ═══ 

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
            int keyCount = Enum.GetValues<KeyCode>().Length;
            int mouseCount = Enum.GetValues<MouseButton>().Length;
            int gamepadCount = Enum.GetValues<GamepadButton>().Length;

            keyHoldTimes = new float[keyCount];
            keyLastPressFrame = new int[keyCount];

            mouseButtonHoldTimes = new float[mouseCount];
            mouseButtonLastPressFrame = new int[mouseCount];

            gamepadButtonHoldTimes = new float[gamepadCount];
            gamepadButtonLastPressFrame = new int[gamepadCount];

            this.state = state;
            this.logger = logger;

            logger.Info("[INPUT] InputAnalyzer initialized");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates internal input timing systems.
        /// Must be called exactly once per frame before querying input states.
        /// </summary>
        /// <param name="delta">Frame delta time in seconds.</param>
        /// <param name="currentFrame">Current engine frame index.</param>
        /// <remarks>
        /// This updates:
        /// - Hold durations for all input devices
        /// - Timing state for double-press detection
        /// </remarks>
        public void Update(float delta, int currentFrame)
        {
            this.deltaTime = delta;
            this.currentFrame = currentFrame;

            UpdateKeyboardHold(delta);
            UpdateMouseHold(delta);
            UpdateGamepadHold(delta);
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateKeyboardHold(float delta)
        {
            for (int i = 0; i < KeyboardKeys.Length; i++)
            {
                KeyCode key = KeyboardKeys[i];
                int index = (int)key;

                ulong mask = Bit(key);
                bool isDown = (state.CurrentKeys & mask) != 0;

                if (isDown)
                {
                    keyHoldTimes[index] += delta;
                }
                else
                {
                    keyHoldTimes[index] = 0f;
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateMouseHold(float delta)
        {
            for (int i = 0; i < MouseButtons.Length; i++)
            {
                MouseButton button = MouseButtons[i];
                int index = (int)button;

                ulong mask = Bit(button);
                bool isDown = (state.CurrentMouseButtons & mask) != 0;

                if (isDown)
                {
                    mouseButtonHoldTimes[index] += delta;
                }
                else
                {
                    mouseButtonHoldTimes[index] = 0f;
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        private void UpdateGamepadHold(float delta)
        {
            for (int i = 0; i < GamepadButtons.Length; i++)
            {
                GamepadButton button = GamepadButtons[i];
                int index = (int)button;

                ulong mask = Bit(button);
                bool isDown = (state.CurrentGamepadButtons & mask) != 0;

                if (isDown)
                {
                    gamepadButtonHoldTimes[index] += delta;
                }
                else
                {
                    gamepadButtonHoldTimes[index] = 0f;
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // FRAME WINDOW
        // ════════════════════════════════════════════════════════════
        private int GetDoublePressFrameWindow()
        {
            return (int)MathF.Ceiling(InputConstants.DoublePressTime / deltaTime);
        }

        // ════════════════════════════════════════════════════════════
        // COMBO SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates whether a full input chord is currently pressed.
        /// </summary>
        /// <param name="chord">Composite input definition containing main and modifier inputs.</param>
        /// <returns>
        /// True if main input is active and all modifiers are currently held.
        /// </returns>
        /// <remarks>
        /// Uses <see cref="InputChord"/> abstraction to support cross-device combinations
        /// (keyboard + mouse + gamepad).
        /// </remarks>
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            for (int i = 0; i < chord.Modifiers.Length; i++)
            {
                if (!IsDown(chord.Modifiers[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Evaluates whether a full input chord is currently held.
        /// </summary>
        /// <param name="chord">Composite input definition containing main and modifier inputs.</param>
        /// <returns>
        /// True if all inputs in the chord are currently held down.
        /// </returns>
        /// <remarks>
        /// Unlike IsComboPressed, this does not require a fresh input transition.
        /// </remarks>
        public bool IsComboHeld(InputChord chord)
        {
            if (!IsDown(chord.Main))
                return false;

            for (int i = 0; i < chord.Modifiers.Length; i++)
            {
                if (!IsDown(chord.Modifiers[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks whether a generic input token is currently held down.
        /// </summary>
        /// <param name="token">Abstract input representation across devices.</param>
        /// <returns>
        /// True if the mapped device input is currently active.
        /// </returns>
        /// <remarks>
        /// Supports keyboard, mouse and gamepad via unified abstraction layer.
        /// </remarks>
        public bool IsDown(InputToken token)
        {
            if (TryGetKeyCode(token, out var key))
                return (state.CurrentKeys & Bit(key)) != 0;

            if (TryGetMouseButton(token, out var mouseButton))
                return (state.CurrentMouseButtons & Bit(mouseButton)) != 0;

            if (TryGetGamepadButton(token, out var gamepadButton))
                return (state.CurrentGamepadButtons & Bit(gamepadButton)) != 0;

            return false;
        }

        /// <summary>
        /// Checks whether a generic input token was pressed in the current frame.
        /// </summary>
        /// <param name="token">Abstract input representation across devices.</param>
        /// <returns>
        /// True if input transitioned from released → pressed this frame.
        /// </returns>
        public bool IsPressed(InputToken token)
        {
            if (TryGetKeyCode(token, out var key))
            {
                ulong mask = Bit(key);

                return (state.CurrentKeys & mask) != 0 &&
                (state.PreviousKeys & mask) == 0;
            }

            if (TryGetMouseButton(token, out var mouseButton))
            {
                ulong mask = Bit(mouseButton);

                return (state.CurrentMouseButtons & mask) != 0 &&
                (state.PreviousMouseButtons & mask) == 0;
            }

            if (TryGetGamepadButton(token, out var gamepadButton))
            {
                ulong mask = Bit(gamepadButton);

                return (state.CurrentGamepadButtons & mask) != 0 &&
                (state.PreviousGamepadButtons & mask) == 0;
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════
        // KEYBOARD LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether a keyboard key is currently held down.
        /// </summary>
        /// <param name="key">Keyboard key to evaluate.</param>
        /// <returns>
        /// True if the key is currently pressed.
        /// </returns>
        public bool IsKeyDown(KeyCode key)
            => (state.CurrentKeys & Bit(key)) != 0;

        /// <summary>
        /// Checks whether a keyboard key was pressed in the current frame.
        /// </summary>
        /// <param name="key">Keyboard key to evaluate.</param>
        /// <returns>
        /// True if key transitioned from up to down.
        /// </returns>
        public bool IsKeyPressed(KeyCode key)
        {
            ulong mask = Bit(key);

            return (state.CurrentKeys & mask) != 0 &&
                (state.PreviousKeys & mask) == 0;
        }

        /// <summary>
        /// Checks whether a keyboard key was released in the current frame.
        /// </summary>
        /// <param name="key">Keyboard key to evaluate.</param>
        /// <returns>
        /// True if key transitioned from down to up.
        /// </returns>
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
        {
            int index = (int)key;
            return keyHoldTimes[index] >= InputConstants.LongPressThreshold;
        }

        /// <summary>
        /// Gets the time a specific keyboard key has been held down.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns>The time the key has been held down in seconds.</returns>
        public float GetKeyHoldTime(KeyCode key)
        {
            int index = (int)key;
            return keyHoldTimes[index];
        }

        /// <summary>
        /// Checks if a specific keyboard key was double-pressed.
        /// </summary>
        /// <param name="key">The keyboard key to check.</param>
        /// <returns><c>true</c> if the key was double-pressed.</returns>
        public bool IsKeyDoublePressed(KeyCode key)
        {
            if (!IsKeyPressed(key))
                return false;

            int index = (int)key;
            int window = GetDoublePressFrameWindow();

            var isDouble =
                keyLastPressFrame[index] != 0 &&
                (currentFrame - keyLastPressFrame[index] <= window);

            keyLastPressFrame[index] = currentFrame;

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
            if (!IsKeyPressed(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsKeyDown(modifiers[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if a keyboard combo is currently being held down.
        /// </summary>
        /// <param name="main">The main key of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
        public bool IsKeyComboHeld(KeyCode main, params KeyCode[] modifiers)
        {
            if (!IsKeyDown(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsKeyDown(modifiers[i]))
                    return false;
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // MOUSE LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether a Mouse button is currently held down.
        /// </summary>
        /// <param name="button">Mouse button to evaluate.</param>
        /// <returns>
        /// True if the button is currently pressed.
        /// </returns>
        public bool IsMouseDown(MouseButton button)
            => (state.CurrentMouseButtons & Bit(button)) != 0;

        /// <summary>
        /// Checks whether a Mouse button was pressed in the current frame.
        /// </summary>
        /// <param name="button">Mouse button to evaluate.</param>
        /// <returns>
        /// True if button transitioned from up to down.
        /// </returns>
        public bool IsMousePressed(MouseButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentMouseButtons & mask) != 0 &&
                (state.PreviousMouseButtons & mask) == 0;
        }

        /// <summary>
        /// Checks whether a Mouse button was released in the current frame.
        /// </summary>
        /// <param name="button">Mouse button to evaluate.</param>
        /// <returns>
        /// True if button transitioned from down to up.
        /// </returns>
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
        {
            int index = (int)button;
            return mouseButtonHoldTimes[index] >= InputConstants.LongPressThreshold;
        }

        /// <summary>
        /// Gets the time a specific mouse button has been held down.
        /// </summary>
        /// <param name="button">The mouse button to check.</param>
        /// <returns>The time the button has been held down in seconds.</returns>
        public float GetMouseHoldTime(MouseButton button)
        {
            int index = (int)button;
            return mouseButtonHoldTimes[index];
        }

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
        /// <returns><c>true</c> if the button was double-pressed.</returns>
        public bool IsMouseDoublePressed(MouseButton button)
        {
            if (!IsMousePressed(button))
                return false;

            int index = (int)button;
            int window = GetDoublePressFrameWindow();

            var isDouble =
                mouseButtonLastPressFrame[index] != 0 &&
                (currentFrame - mouseButtonLastPressFrame[index] <= window);

            mouseButtonLastPressFrame[index] = currentFrame;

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
            if (!IsMousePressed(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsKeyDown(modifiers[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if a mouse combo is currently being held down.
        /// </summary>
        /// <param name="main">The main mouse button of the combo.</param>
        /// <param name="modifiers">The modifier keys of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
        public bool IsMouseComboHeld(MouseButton main, params KeyCode[] modifiers)
        {
            if (!IsMousePressed(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsKeyDown(modifiers[i]))
                    return false;
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // GAMEPAD LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether a Gamepad button is currently held down.
        /// </summary>
        /// <param name="button">Gamepad button to evaluate.</param>
        /// <returns>
        /// True if the button is currently pressed.
        /// </returns>
        public bool IsGamepadDown(GamepadButton button)
            => (state.CurrentGamepadButtons & Bit(button)) != 0;

        /// <summary>
        /// Checks whether a Gamepad key was pressed in the current frame.
        /// </summary>
        /// <param name="key">Gamepad key to evaluate.</param>
        /// <returns>
        /// True if key transitioned from up to down.
        /// </returns>
        public bool IsGamepadPressed(GamepadButton button)
        {
            ulong mask = Bit(button);

            return (state.CurrentGamepadButtons & mask) != 0 &&
                (state.PreviousGamepadButtons & mask) == 0;
        }

        /// <summary>
        /// Checks whether a Gamepad button was released in the current frame.
        /// </summary>
        /// <param name="button">Gamepad button to evaluate.</param>
        /// <returns>
        /// True if button transitioned from down to up.
        /// </returns>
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
        {
            int index = (int)button;
            return gamepadButtonHoldTimes[index] >= InputConstants.LongPressThreshold;
        }

        /// <summary>
        /// Gets the time a specific gamepad button has been held down.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns>The time the button has been held down in seconds.</returns>
        public float GetGamepadHoldTime(GamepadButton button)
        {
            int index = (int)button;
            return gamepadButtonHoldTimes[index];
        }

        /// <summary>
        /// Checks if a specific gamepad button was double-pressed.
        /// </summary>
        /// <param name="button">The gamepad button to check.</param>
        /// <returns><c>true</c> if the button was double-pressed.</returns>
        public bool IsGamepadDoublePressed(GamepadButton button)
        {
            if (!IsGamepadPressed(button))
                return false;

            int index = (int)button;
            int window = GetDoublePressFrameWindow();

            var isDouble =
                gamepadButtonLastPressFrame[index] != 0 &&
                (currentFrame - gamepadButtonLastPressFrame[index] <= window);

            gamepadButtonLastPressFrame[index] = currentFrame;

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
            if (!IsGamepadPressed(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsGamepadDown(modifiers[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if a gamepad combo is currently being held down.
        /// </summary>
        /// <param name="main">The main gamepad button of the combo.</param>
        /// <param name="modifiers">The modifier gamepad buttons of the combo.</param>
        /// <returns><c>true</c> if the combo is currently being held down.</returns>
        public bool IsGamepadComboHeld(GamepadButton main, params GamepadButton[] modifiers)
        {
            if (!IsGamepadPressed(main))
                return false;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsGamepadDown(modifiers[i]))
                    return false;
            }

            return true;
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

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the left analog stick input with radial deadzone and response curve.
        /// </summary>
        /// <param name="deadzone">Input cutoff threshold.</param>
        /// <param name="curve">Response curve exponent (higher = more precision near center).</param>
        /// <returns>
        /// Processed stick input in range [-1, 1].
        /// </returns>
        /// <remarks>
        /// Combines:
        /// - Radial deadzone filtering
        /// - Non-linear response curve for input tuning
        /// </remarks>
        public Vec2D<float> GetLeftStick(
            float deadzone = InputConstants.DefaultDeadzone,
            float curve = 1.8f
            )
        {
            float x = GetAxis(GamepadAxis.LeftStickX);
            float y = GetAxis(GamepadAxis.LeftStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2D<float>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the right analog stick input with radial deadzone and response curve.
        /// </summary>
        /// <param name="deadzone">Input cutoff threshold.</param>
        /// <param name="curve">Response curve exponent.</param>
        /// <returns>
        /// Processed stick input in range [-1, 1].
        /// </returns>
        public Vec2D<float> GetRightStick(
            float deadzone = InputConstants.DefaultDeadzone,
            float curve = 1.8f
            )
        {
            float x = GetAxis(GamepadAxis.LeftStickX);
            float y = GetAxis(GamepadAxis.LeftStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2D<float>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════
        private Vec2D<float> ApplyRadialDeadzone(float x, float y, float deadzone)
        {
            float magnitude = MathF.Sqrt(x * x + y * y);

            if (magnitude < deadzone)
                return new Vec2D<float>(0, 0);

            float normalizedX = x / magnitude;
            float normalizedY = y / magnitude;

            float scaled = (magnitude - deadzone) / (1f - deadzone);

            return new Vec2D<float>(
                normalizedX * scaled,
                normalizedY * scaled
            );
        }

        // ════════════════════════════════════════════════════════════
        private static float ApplyCurve(float value, float curve)
        {
            return MathF.Pow(MathF.Abs(value), curve) * MathF.Sign(value);
        }

        // ════════════════════════════════════════════════════════════
        // HELPER BIT METHODE
        // ════════════════════════════════════════════════════════════
        private static ulong Bit<T>(T value)
            where T : Enum
        {
            return 1UL << Convert.ToInt32(value);
        }

        // ════════════════════════════════════════════════════════════
        // HELPER TOKEN VALIDATION
        // ════════════════════════════════════════════════════════════
        private static bool TryGetKeyCode(
            InputToken token,
            out KeyCode key
            )
        {
            key = default;

            if (token.Device != InputDeviceType.Keyboard)
                return false;

            if ((uint)token.Code >= (uint)KeyboardKeys.Length)
                return false;

            key = (KeyCode)token.Code;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        private static bool TryGetMouseButton(
            InputToken token,
            out MouseButton button
            )
        {
            button = default;

            if (token.Device != InputDeviceType.Mouse)
                return false;

            if ((uint)token.Code >= (uint)MouseButtons.Length)
                return false;

            button = (MouseButton)token.Code;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        private static bool TryGetGamepadButton(
            InputToken token,
            out GamepadButton button
            )
        {
            button = default;

            if (token.Device != InputDeviceType.Gamepad)
                return false;

            if ((uint)token.Code >= (uint)GamepadButtons.Length)
                return false;

            button = (GamepadButton)token.Code;

            return true;
        }
    }
}
