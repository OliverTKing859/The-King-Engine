using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Constants;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    ///     🧠 Central high-level input analysis system of the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="InputAnalyzer"/> transforms raw device state data from
    ///         <see cref="InputState"/> into unified gameplay-oriented input queries.
    ///     </para>
    ///
    ///     <para>
    ///         The analyzer operates on tokenized input abstractions via
    ///         <see cref="InputToken"/> and <see cref="InputChord"/>,
    ///         allowing all devices to be evaluated through a unified API.
    ///     </para>
    ///
    ///     <para>
    ///         Responsibilities include:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><description>Pressed / Held / Released state evaluation</description></item>
    ///         <item><description>Long press timing analysis</description></item>
    ///         <item><description>Double press detection</description></item>
    ///         <item><description>Combo / chord validation</description></item>
    ///         <item><description>Gamepad axis processing</description></item>
    ///         <item><description>Deadzone filtering and response curves</description></item>
    ///     </list>
    ///
    ///     <para>
    ///         This system belongs to the high-level gameplay input layer inside
    ///         <see cref="TKingEngine.Modules"/>.
    ///     </para>
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly ILogger            logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "Analyzer";

        // ═══ 📦 Shared input state snapshot
        private readonly InputState state;
        // ═══ ⌛ Current frame delta time (clamped)
        private float               deltaTime;
        // ═══ ⏱️ Accumulated engine time in seconds
        private double              currentTime;

        // ════════════════════════════════════════════════════════════
        // TOKEN INDEX OFFSETS
        // ════════════════════════════════════════════════════════════
        // ═══ Offsets derived from actual enum sizes → no magic numbers
        // ═══ 📦 Keyboard offset base index
        private static readonly int MouseOffset   = Enum.GetValues<KeyCode>().Length;
        // ═══ 📦 Gamepad offset base index
        private static readonly int GamepadOffset = MouseOffset   + Enum.GetValues<MouseButton>().Length;
        // ═══ 📦 Total token capacity
        private static readonly int TotalTokens   = GamepadOffset + Enum.GetValues<GamepadButton>().Length;

        // ════════════════════════════════════════════════════════════
        // UNIFIED STORAGE (Token-based)
        // ════════════════════════════════════════════════════════════
        // ═══ ⌛ Hold duration cache per token (seconds)
        private readonly float[]  holdTimes;
        // ═══ ⏱️ Timestamp (engine time) of the last press per token
        private readonly double[] lastPressTime;
        // ═══ 🚩 Tracks whether a token has ever been pressed (safe guard for time = 0 edge case)
        private readonly bool[]   everPressed;
        // ═══ 🚩 Double-press flag, valid for the current frame only
        private readonly bool[]   doublePressed;

        // ════════════════════════════════════════════════════════════
        // CACHES – ENUM VALUES
        // ════════════════════════════════════════════════════════════
        // ═══ ⌨️ Cached keyboard enum values
        private static readonly KeyCode[]       KeyboardKeys   = Enum.GetValues<KeyCode>();
        // ═══ 🖱️ Cached mouse enum values
        private static readonly MouseButton[]   MouseButtons   = Enum.GetValues<MouseButton>();
        // ═══ 🎮 Cached gamepad button enum values
        private static readonly GamepadButton[] GamepadButtons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════
        // CACHES - TOKENS
        // ════════════════════════════════════════════════════════════
        // ═══ ⌨️ Cached keyboard Tokens
        private static readonly InputToken[] KeyboardTokens =
            KeyboardKeys.Select(k =>
            new InputToken(InputDeviceType.Keyboard, (int)k)
            ).ToArray();

        // ═══ 🖱️ Cached Mouse Tokens
        private static readonly InputToken[] MouseTokens =
            MouseButtons.Select(k =>
            new InputToken(InputDeviceType.Mouse, (int)k)
            ).ToArray();

        // ═══ 🎮 Cached Gamepad Tokens
        private static readonly InputToken[] GamepadTokens =
            GamepadButtons.Select(k =>
            new InputToken(InputDeviceType.Gamepad, (int)k)
            ).ToArray();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Initializes a new instance of the <see cref="InputAnalyzer"/> class.
        /// </summary>
        /// <param name="state">Shared input state snapshot containing raw device data.</param>
        /// <param name="logger">Engine logger instance used for lifecycle diagnostics.</param>
        public InputAnalyzer(
            InputState state,
            ILogger    logger
            )
        {
            this.state  = state;
            this.logger = logger;

            holdTimes     = new float[TotalTokens];
            lastPressTime = new double[TotalTokens];
            everPressed   = new bool[TotalTokens];
            doublePressed = new bool[TotalTokens];

            logger.Debug(
                LogCategory,
                LogContext,
                "InputAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates all input timing and state evaluation for the current frame.
        /// </summary>
        /// <param name="delta">
        ///     Delta time of the current frame in seconds.
        ///     Clamped internally to <see cref="InputConstants.MaxDeltaTime"/> to guard
        ///     against lag spikes corrupting hold times and double-press windows.
        /// </param>
        /// <param name="time">Accumulated engine time in seconds.</param>
        public void Update(float delta, double time)
        {
            // ═══ Clamp delta to protect timing logic against lag spikes
            deltaTime   = MathF.Min(delta, InputConstants.MaxDeltaTime);
            currentTime = time;

            UpdateAll();
        }

        private void UpdateAll()
        {
            // ═══ Keyboard
            for (int i = 0; i < KeyboardKeys.Length; i++)
                UpdateToken(KeyboardTokens[i], IsDown(KeyboardTokens[i]));

            // ═══ Mouse
            for (int i = 0; i  < MouseButtons.Length; i++)
                UpdateToken(MouseTokens[i], IsDown(MouseTokens[i]));

            // ═══ Gamepad
            for (int i = 0; i < GamepadButtons.Length; i++)
                UpdateToken(GamepadTokens[i], IsDown(GamepadTokens[i]));
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates timing state for a single input token.
        /// </summary>
        /// <param name="token">Token to update.</param>
        /// <param name="isDown">Current pressed state of the token.</param>
        private void UpdateToken(InputToken token, bool isDown)
        {
            int index = GetIndex(token);

            // ═══ Double-press state is valid for one frame only
            doublePressed[index] = false;

            // ═══ Accumulate hold time while pressed, reset on release
            if (isDown)
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0f;

            // ═══ Double-press detection – fully time-based, framerate-independent
            if (IsPressed(token))
            {
                if (everPressed[index])
                {
                    double timeSinceLast = currentTime - lastPressTime[index];

                    if (timeSinceLast <= InputConstants.DoublePressTime)
                    {
                        doublePressed[index] = true;
                        lastPressTime[index] = 0f;
                        everPressed[index]   = false;

                        logger.Trace(
                            LogCategory,
                            LogContext,
                            $"Double press detected: {token}"
                        );

                        return;
                    }
                }

                everPressed[index]   = true;
                lastPressTime[index] = currentTime;
            }
        }

        // ════════════════════════════════════════════════════════════
        // CORE INPUT API (Token only)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Checks whether a token is currently active (held down).
        /// </summary>
        public bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    state.GetCurrentKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.CurrentMouseButtons & (1UL << token.Code)) != 0,

                InputDeviceType.Gamepad =>
                    (state.CurrentGamepadButtons & (1UL << token.Code)) != 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether a token was pressed during the current frame (rising edge).
        /// </summary>
        public bool IsPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    state.GetCurrentKey(token.Code) &&
                    !state.GetPreviousKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.CurrentMouseButtons & (1UL << token.Code)) != 0 &&
                    (state.PreviousMouseButtons & (1UL << token.Code)) == 0,

                InputDeviceType.Gamepad =>
                    (state.CurrentGamepadButtons & (1UL << token.Code)) != 0 &&
                    (state.PreviousGamepadButtons & (1UL << token.Code)) == 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Checks whether a token was released during the current frame (falling edge).
        /// </summary>
        public bool IsReleased(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    !state.GetCurrentKey(token.Code) &&
                    state.GetPreviousKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.CurrentMouseButtons & (1UL << token.Code)) == 0 &&
                    (state.PreviousMouseButtons & (1UL << token.Code)) != 0,

                InputDeviceType.Gamepad =>
                    (state.CurrentGamepadButtons & (1UL << token.Code)) == 0 &&
                    (state.PreviousGamepadButtons & (1UL << token.Code)) != 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the hold duration of a token.</summary>
        public float GetHoldTime(InputToken token)
            => holdTimes[GetIndex(token)];

        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a token is long pressed.</summary>
        public bool IsLongPressed(InputToken token)
            => GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a token was double pressed.</summary>
        public bool IsDoublePressed(InputToken token)
            => doublePressed[GetIndex(token)];

        // ════════════════════════════════════════════════════════════
        // MULTI KEY API (Chord based)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Checks whether a combo chord was pressed during the current frame.
        ///     Main token must have a rising edge; all modifiers must be held.
        /// </summary>
        public bool IsComboPressed(InputChord chord)
        {
            if (!IsPressed(chord.Main))
                return false;

            // ═══ ReadOnlySpan<InputToken> – no allocation, no enumerator boxing
            foreach (var mod in chord.Modifiers)
                if (!IsDown(mod))
                    return false;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Checks whether a combo chord is currently held (all tokens active).
        /// </summary>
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
        ///     🎮 Gets the processed value of a gamepad axis with deadzone filtering.
        /// </summary>
        /// <param name="axis">Target gamepad axis.</param>
        /// <param name="deadzone">Deadzone threshold used to suppress small analog noise.</param>
        /// <returns>Filtered axis value in the range [-1, 1].</returns>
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
        ///     🕹️ Gets the processed left analog stick input with radial deadzone and response curve.
        /// </summary>
        public Vec2D<float> GetLeftStick(
            float deadzone = InputConstants.DefaultDeadzone,
            float curve = 1.8f
            )
        {
            curve = MathF.Max(0.01f, curve);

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
        ///     🕹️ Gets the processed right analog stick input with radial deadzone and response curve.
        /// </summary>
        public Vec2D<float> GetRightStick(
            float deadzone = InputConstants.DefaultDeadzone,
            float curve = 1.8f
            )
        {
            curve = MathF.Max(0.01f, curve);

            float x = GetAxis(GamepadAxis.RightStickX);
            float y = GetAxis(GamepadAxis.RightStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2D<float>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Converts token to internal index.</summary>
        private int GetIndex(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => token.Code,
                InputDeviceType.Mouse    => MouseOffset   + token.Code,
                InputDeviceType.Gamepad  => GamepadOffset + token.Code,
                _ => 0
            };
        }

        /// <summary>⚙️ Applies exponential response curve.</summary>
        private static float ApplyCurve(float value, float curve)
            => MathF.Pow(MathF.Abs(value), curve) * MathF.Sign(value);

        /// <summary>⚙️ Applies radial deadzone filtering.</summary>
        private static Vec2D<float> ApplyRadialDeadzone(float x, float y, float deadzone)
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
