using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Composition;

using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Constants;

using TKingEngine.Abstractions.Input.Enums.Control.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Control.Mouse;
using TKingEngine.Abstractions.Input.Enums.Control.Keyboard;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    /// Central high-level input analysis system of the engine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The <see cref="InputAnalyzer"/> transforms raw device state data from
    /// <see cref="InputState"/> into unified gameplay-oriented input queries.
    /// </para>
    ///
    /// <para>
    /// The analyzer operates on tokenized input abstractions via
    /// <see cref="InputToken"/> and <see cref="InputChord"/>,
    /// allowing all devices to be evaluated through a unified API.
    /// </para>
    ///
    /// <para>
    /// Responsibilities include:
    /// </para>
    ///
    /// <list type="bullet">
    /// <item><description>Pressed / Held / Released state evaluation</description></item>
    /// <item><description>Long press timing analysis</description></item>
    /// <item><description>Double press detection</description></item>
    /// <item><description>Combo / chord validation</description></item>
    /// <item><description>Gamepad axis processing</description></item>
    /// <item><description>Deadzone filtering and response curves</description></item>
    /// </list>
    ///
    /// <para>
    /// This system belongs to the high-level gameplay input layer inside
    /// <see cref="TKingEngine.Modules"/>.
    /// </para>
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Engine logger
        private readonly ILogger logger;
        // ═══ Shared input state snapshot
        private readonly InputState state;
        // ═══ Current frame delta time
        private float deltaTime;
        // ═══ Current engine frame index
        private int currentFrame;


        // ════════════════════════════════════════════════════════════
        // UNIFIED STORAGE (Token-based)
        // ════════════════════════════════════════════════════════════
        // ═══ Maximum token storage capacity
        private const int MaxTokens = 4096;
        // ═══ Hold duration cache per token
        private readonly float[] holdTimes;
        // ═══ Last press frame cache per token
        private readonly int[] lastPressFrame;
        // ═══ 
        private readonly bool[] doublePressed;
        // ═══ 
        private float currentTime;
        // ════════════════════════════════════════════════════════════
        // ENUM CACHES
        // ════════════════════════════════════════════════════════════
        // ═══ Cached keyboard enum values
        private static readonly KeyCode[] KeyboardKeys = Enum.GetValues<KeyCode>();
        // ═══ Cached mouse enum values
        private static readonly MouseButton[] MouseButtons = Enum.GetValues<MouseButton>();
        // ═══ Cached gamepad button enum values
        private static readonly GamepadButton[] GamepadButtons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputAnalyzer"/> class.
        /// </summary>
        /// <param name="state">
        /// Shared input state snapshot containing raw device data.
        /// </param>
        /// <param name="logger">
        /// Engine logger instance used for lifecycle diagnostics.
        /// </param>
        public InputAnalyzer(InputState state, ILogger logger)
        {
            this.state = state;
            this.logger = logger;

            holdTimes = new float[MaxTokens];
            lastPressFrame = new int[MaxTokens];
            doublePressed = new bool[MaxTokens];

            logger.Info("[INPUT] InputAnalyzer initialized");
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates all timing-based input analysis data for the current frame.
        /// </summary>
        /// <param name="delta">
        /// Delta time of the current frame in seconds.
        /// </param>
        /// <param name="currentFrame">
        /// Current engine frame index.
        /// </param>
        public void Update(float delta, int currentFrame, float time)
        {
            this.deltaTime = delta;
            this.currentFrame = currentFrame;
            this.currentTime = time;

            UpdateAll();
        }

        /// <summary>
        /// Updates all cached token timing information.
        /// </summary>
        /// <remarks>
        /// Iterates through all supported device enums and updates
        /// hold duration tracking for each token.
        /// </remarks>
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

        /// <summary>
        /// Updates cached timing data for a specific token.
        /// </summary>
        /// <param name="token">
        /// Token to update.
        /// </param>
        /// <param name="isDown">
        /// Current pressed state of the token.
        /// </param>
        private void UpdateToken(InputToken token, bool isDown)
        {
            int index = GetIndex(token);

            doublePressed[index] = false;

            if (isDown)
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0f;
            
            if (IsPressed(token))
            {
                int window = GetDoublePressFrameWindow();

                if (lastPressFrame[index] != 0 &&
                    currentFrame - lastPressFrame[index] <= window)
                {
                    doublePressed[index] = true;
                }

                lastPressFrame[index] = currentFrame;
            }
        }

        // ════════════════════════════════════════════════════════════
        // CORE INPUT API (Token only)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether a token is currently active.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token is currently pressed;
        /// otherwise <c>false</c>.
        /// </returns>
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

        /// <summary>
        /// Checks whether a token was pressed during the current frame.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token transitioned from released to pressed.
        /// </returns>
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

        /// <summary>
        /// Checks whether a token was released during the current frame.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token transitioned from pressed to released.
        /// </returns>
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
        /// <summary>
        /// Gets the accumulated hold duration of a token.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// Hold duration in seconds.
        /// </returns>
        public float GetHoldTime(InputToken token)
        {
            return holdTimes[GetIndex(token)];
        }

        /// <summary>
        /// Checks whether a token exceeded the configured long-press threshold.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token is considered long-pressed.
        /// </returns>
        public bool IsLongPressed(InputToken token)
        {
            return GetHoldTime(token) >= InputConstants.LongPressThreshold;
        }

        /// <summary>
        /// Checks whether a token was double-pressed within the configured timing window.
        /// </summary>
        /// <param name="token">
        /// Token to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token was pressed twice rapidly.
        /// </returns>
        public bool IsDoublePressed(InputToken token)
        {
            if (!IsValid(token))
                return false;

            return doublePressed[GetIndex(token)];
        }

        // ════════════════════════════════════════════════════════════
        // MULTI KEY API (Token based)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether a combo chord was pressed during the current frame.
        /// </summary>
        /// <param name="chord">
        /// Chord definition to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the main token was pressed while all modifiers are held.
        /// </returns>
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            foreach (var mod in chord.Modifiers)
                if (!IsDown(mod))
                    return false;

            return true;
        }

        /// <summary>
        /// Checks whether a combo chord is currently held.
        /// </summary>
        /// <param name="chord">
        /// Chord definition to evaluate.
        /// </param>
        /// <returns>
        /// <c>true</c> if all chord tokens are currently active.
        /// </returns>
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
        // AXIS API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the processed value of a gamepad axis.
        /// </summary>
        /// <param name="axis">
        /// Target gamepad axis.
        /// </param>
        /// <param name="deadzone">
        /// Deadzone threshold used to suppress small analog noise.
        /// </param>
        /// <returns>
        /// Filtered axis value in the range [-1, 1].
        /// </returns>
        public float GetAxis(GamepadAxis axis, float deadzone = InputConstants.DefaultDeadzone)
        {
            int index = (int)axis;

            if ((uint)index >= (uint)state.Axes.Length)
                return 0f;

            var value = state.Axes[index];

            return MathF.Abs(value) < deadzone ? 0f : value;
        }

        // ════════════════════════════════════════════════════════════
        // STICK API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the processed left analog stick input.
        /// </summary>
        /// <param name="deadzone">
        /// Radial deadzone threshold.
        /// </param>
        /// <param name="curve">
        /// Response curve exponent.
        /// </param>
        /// <returns>
        /// Filtered and curved left stick vector.
        /// </returns>
        /// <remarks>
        /// Applies radial deadzone filtering and response curve shaping.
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
        /// Gets the processed right analog stick input.
        /// </summary>
        /// <param name="deadzone">
        /// Radial deadzone threshold.
        /// </param>
        /// <param name="curve">
        /// Response curve exponent.
        /// </param>
        /// <returns>
        /// Filtered and curved right stick vector.
        /// </returns>
        /// <remarks>
        /// Applies radial deadzone filtering and response curve shaping.
        /// </remarks>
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
        /// <summary>
        /// Converts a token into a unified storage index.
        /// </summary>
        /// <param name="token">
        /// Token to convert.
        /// </param>
        /// <returns>
        /// Internal token storage index.
        /// </returns>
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
        /// <summary>
        /// Validates whether a token references a valid enum value.
        /// </summary>
        /// <param name="token">
        /// Token to validate.
        /// </param>
        /// <returns>
        /// <c>true</c> if the token contains a valid device/code combination.
        /// </returns>
        /// <remarks>
        /// Prevents undefined behavior caused by invalid enum casts,
        /// corrupted save files, or malformed external data.
        /// </remarks>
        private static bool IsValid(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                Enum.IsDefined(typeof(KeyCode), token.Code),

                InputDeviceType.Mouse =>
                Enum.IsDefined(typeof(MouseButton), token.Code),

                InputDeviceType.Gamepad =>
                Enum.IsDefined(typeof(GamepadButton), token.Code),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Converts an enum value into a bitmask representation.
        /// </summary>
        /// <typeparam name="T">
        /// Enum type.
        /// </typeparam>
        /// <param name="value">
        /// Enum value to convert.
        /// </param>
        /// <returns>
        /// Bitmask representation of the enum value.
        /// </returns>
        private static ulong Bit<T>(T value) where T : Enum
            => 1UL << Convert.ToInt32(value);

        /// <summary>
        /// Calculates the double press detection window in frames.
        /// </summary>
        /// <returns>
        /// Frame window used for double press detection.
        /// </returns>
        private int GetDoublePressFrameWindow()
            => (int)MathF.Ceiling(InputConstants.DoublePressTime / deltaTime);

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Applies a non-linear response curve to an analog value.
        /// </summary>
        /// <param name="value">
        /// Raw analog value.
        /// </param>
        /// <param name="curve">
        /// Response curve exponent.
        /// </param>
        /// <returns>
        /// Curved analog value.
        /// </returns>
        private static float ApplyCurve(float value, float curve)
            => MathF.Pow(MathF.Abs(value), curve) * MathF.Sign(value);

        /// <summary>
        /// Applies radial deadzone filtering to analog stick input.
        /// </summary>
        /// <param name="x">
        /// Horizontal axis value.
        /// </param>
        /// <param name="y">
        /// Vertical axis value.
        /// </param>
        /// <param name="deadzone">
        /// Deadzone threshold.
        /// </param>
        /// <returns>
        /// Normalized stick vector after deadzone filtering.
        /// </returns>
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