using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;
using Abstractions.Input.Token;

namespace TKingEngine.Modules.Input
{
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly ILogger logger;
        // ═══ 
        private readonly InputState state;
        // ═══ 
        private float deltaTime;
        // ═══ 
        private int currentFrame;

        // ════════════════════════════════════════════════════════════
        // UNIFIED STORAGE (Token-based)
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private const int MaxTokens = 4096;

        // ═══ 
        private readonly float[] holdTimes;
        // ═══ 
        private readonly int[] lastPressFrame;

        // ════════════════════════════════════════════════════════════
        // ENUM CACHES
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private static readonly KeyCode[] KeyboardKeys = Enum.GetValues<KeyCode>();
        // ═══ 
        private static readonly MouseButton[] MouseButtons = Enum.GetValues<MouseButton>();
        // ═══ 
        private static readonly GamepadButton[] GamepadButtons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        public InputAnalyzer(InputState state, ILogger logger)
        {
            this.state = state;
            this.logger = logger;

            holdTimes = new float[MaxTokens];
            lastPressFrame = new int[MaxTokens];

            logger.Info("[INPUT] InputAnalyzer initialized");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════
        public void Update(float delta, int currentFrame)
        {
            this.deltaTime = delta;
            this.currentFrame = currentFrame;

            UpdateAll();
        }

        private void UpdateAll()
        {
            // ═══ Keyboard
            for (int i = 0; i < KeyboardKeys.Length; i++)
            {
                var token = new InputToken(InputDeviceType.Keyboard, (int)KeyboardKeys[i]);
                UpdateToken(token, IsDown(token));
            }

            // ═══ Mouse
            for (int i = 0; i  < MouseButtons.Length; i++)
            {
                var token = new InputToken(InputDeviceType.Mouse, (int)MouseButtons[i]);
                UpdateToken(token, IsDown(token));
            }

            // ═══ Gamepad
            for (int i = 0; i < GamepadButtons.Length; i++)
            {
                var token = new InputToken(InputDeviceType.Gamepad, (int)GamepadButtons[i]);
                UpdateToken(token, IsDown(token));
            }
        }

        private void UpdateToken(InputToken token, bool isDown)
        {
            int index = GetIndex(token);

            if (isDown)
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0f;
        }

        // ════════════════════════════════════════════════════════════
        // CORE INPUT API (Token only)
        // ════════════════════════════════════════════════════════════
        public bool IsDown(InputToken token)
        {
            if (!IsValid(token))
                return false;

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

        public bool IsPressed(InputToken token)
        {
            if (!IsValid(token))
                return false;

            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                (state.CurrentKeys & Bit((KeyCode)token.Code)) != 0 &&
                (state.PreviousKeys & Bit((KeyCode)token.Code)) == 0,

                InputDeviceType.Mouse =>
                (state.CurrentMouseButtons & Bit((MouseButton)token.Code)) != 0 &&
                (state.PreviousMouseButtons & Bit((MouseButton)token.Code)) == 0,

                InputDeviceType.Gamepad =>
                (state.CurrentGamepadButtons & Bit((GamepadButton)token.Code)) != 0 &&
                (state.PreviousGamepadButtons & Bit((GamepadButton)token.Code)) == 0,

                _ => false
            };
        }

        public bool IsReleased(InputToken token)
        {
            if (!IsValid(token))
                return false;

            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                (state.CurrentKeys & Bit((KeyCode)token.Code)) == 0 &&
                (state.PreviousKeys & Bit((KeyCode)token.Code)) != 0,

                InputDeviceType.Mouse =>
                (state.CurrentMouseButtons & Bit((MouseButton)token.Code)) == 0 &&
                (state.PreviousMouseButtons & Bit((MouseButton)token.Code)) != 0,

                InputDeviceType.Gamepad =>
                (state.CurrentGamepadButtons & Bit((GamepadButton)token.Code)) == 0 &&
                (state.PreviousGamepadButtons & Bit((GamepadButton)token.Code)) != 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════
        public float GetHoldTime(InputToken token)
        {
            return holdTimes[GetIndex(token)];
        }

        public bool IsLongPressed(InputToken token)
        {
            return GetHoldTime(token) >= InputConstants.LongPressThreshold;
        }

        public bool IsDoublePressed(InputToken token)
        {
            if (!IsPressed(token))
                return false;

            int index = GetIndex(token);
            int window = GetDoublePressFrameWindow();

            bool isDouble =
                lastPressFrame[index] != 0 &&
                (currentFrame - lastPressFrame[index] <= window);

            lastPressFrame[index] = currentFrame;

            return isDouble;
        }

        // ════════════════════════════════════════════════════════════
        // COMBO API (Token based)
        // ════════════════════════════════════════════════════════════
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            foreach (var mod in chord.Modifiers)
                if (!IsDown(mod))
                    return false;

            return true;
        }

        public bool IsComboHeld(InputChord chord)
        {
            if (!IsDown(chord.Main))
                return false;

            foreach (var mod in chord.Modifiers)
                if (!IsDown(mod))
                    return false;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // AXIS API ()
        // ════════════════════════════════════════════════════════════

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
            float x = GetAxis(GamepadAxis.RightStickX);
            float y = GetAxis(GamepadAxis.RightStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2D<float>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════
        private int GetIndex(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => token.Code,
                InputDeviceType.Mouse => 1000 + token.Code,
                InputDeviceType.Gamepad => 2000 + token.Code,
                _ => 0
            };
        }

        // ════════════════════════════════════════════════════════════
        private static bool IsValid(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                Enum.IsDefined(typeof(KeyCode), token.Code),

                InputDeviceType.Mouse =>
                Enum.IsDefined(typeof(MouseButton), token.Code),

                InputDeviceType.Gamepad =>
                Enum.IsDefined(typeof(GamepadButton), token.Code)

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        private static ulong Bit<T>(T value) where T : Enum
            => 1UL << Convert.ToInt32(value);

        private int GetDoublePressFrameWindow()
            => (int)MathF.Ceiling(InputConstants.DoublePressTime / deltaTime);

        // ════════════════════════════════════════════════════════════
        private static float ApplyCurve(float value, float curve)
            => MathF.Pow(MathF.Abs(value), curve) * MathF.Sign(value);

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
    }
}

/*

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

*/