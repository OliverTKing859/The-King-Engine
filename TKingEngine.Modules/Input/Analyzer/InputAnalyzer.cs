using TKingEngine.Modules.Input.State;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;
using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

using TKingEngine.Modules.Input.Analyzer.Constants;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    ///     ⚙️ <b>High-level input analysis system</b> converting stored device states
    ///     from <see cref="InputState"/> into gameplay-oriented input queries.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="InputAnalyzer"/> transforms normalized device states
    ///         stored in <see cref="InputState"/> into gameplay-oriented queries.
    ///     </para>
    ///     <para>
    ///         The analyzer operates on tokenized input abstractions via
    ///         <see cref="InputToken"/> and <see cref="InputChord"/>,
    ///         allowing all devices to be evaluated through a unified API.
    ///     </para>
    ///     <para>
    ///         Responsibilities include:
    ///         <list type="bullet">
    ///             <item><description>Pressed / Held / Released state evaluation</description></item>
    ///             <item><description>Long press timing analysis</description></item>
    ///             <item><description>Double press detection</description></item>
    ///             <item><description>Combo / chord validation</description></item>
    ///             <item><description>Analog axis evaluation including deadzone filtering and stick response curves.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         This system belongs to the high-level gameplay input layer inside TKingEngine.Modules.Input.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputState"/>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="InputConstants"/>
    ///     </para>
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance used for input diagnostics.</i></summary>
        private readonly ILogger            logger;
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context context identifier for the analyzer.</i></summary>
        private static readonly string      LogContext  = "Analyzer";

        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly InputState state;

        /// <summary>⌛ <i>Clamped frame delta time in seconds.</i></summary>
        private double  deltaTime;
        /// <summary>⏱️ <i>Accumulated total engine execution time in seconds.</i></summary>
        private double  currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN INDEX OFFSETS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Offset base index for mouse token indexing.</i></summary>
        private static readonly int MouseOffset   = Enum.GetValues<KeyCode>().Length;
        /// <summary>📦 <i>Offset base index for gamepad token indexing.</i></summary>
        private static readonly int GamepadOffset = MouseOffset   + Enum.GetValues<MouseButton>().Length;
        /// <summary>📦 <i>Total token storage capacity across all input devices.</i></summary>
        private static readonly int TotalTokens   = GamepadOffset + Enum.GetValues<GamepadButton>().Length;

        // ════════════════════════════════════════════════════════════════════════════════
        // UNIFIED STORAGE (Token-based)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Hold duration cache array per token in seconds.</i></summary>
        private readonly double[]  holdTimes;
        /// <summary>⏱️ <i>Timestamp cache of the last recorded press per token.</i></summary>
        private readonly double[] lastPressTime;
        /// <summary>🚩 <i>Flags tracking whether a token was ever pressed.</i></summary>
        private readonly bool[]   everPressed;
        /// <summary>🚩 <i>Double-press flags valid for the current frame.</i></summary>
        private readonly bool[]   doublePressed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CACHES – ENUM VALUES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ <i>Cached array of keyboard key enum values.</i></summary>
        private static readonly KeyCode[]       KeyboardKeys   = Enum.GetValues<KeyCode>();
        /// <summary>🖱️ <i>Cached array of mouse button enum values.</i></summary>
        private static readonly MouseButton[]   MouseButtons   = Enum.GetValues<MouseButton>();
        /// <summary>🎮 <i>Cached array of gamepad button enum values.</i></summary>
        private static readonly GamepadButton[] GamepadButtons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CACHES - TOKENS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ <i>Cached keyboard token lookup table initialized once.</i></summary>
        private static readonly InputToken[] KeyboardTokens =
            KeyboardKeys.Select(k => new InputToken(InputDeviceType.Keyboard, (int)k)).ToArray();
        /// <summary>🖱️ <i>Cached mouse token lookup table initialized once.</i></summary>
        private static readonly InputToken[] MouseTokens =
            MouseButtons.Select(k =>new InputToken(InputDeviceType.Mouse, (int)k)).ToArray();
        /// <summary>🎮 <i>Cached gamepad token lookup table initialized once.</i></summary>
        private static readonly InputToken[] GamepadTokens =
            GamepadButtons.Select(k =>new InputToken(InputDeviceType.Gamepad, (int)k)).ToArray();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputAnalyzer"/> class
        ///     with required state snapshots and logging services.
        /// </summary>
        /// <param name="state">📦 <i>Input state storage containing current and previous device states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for lifecycle diagnostics.</i></param>
        public InputAnalyzer(
            InputState state,
            ILogger    logger
            )
        {
            this.state  = state;
            this.logger = logger;

            holdTimes     = new double[TotalTokens];
            lastPressTime = new double[TotalTokens];

            everPressed   = new bool[TotalTokens];
            doublePressed = new bool[TotalTokens];

            logger.Debug(
                LogCategory,
                LogContext,
                "InputAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates temporal input analysis data for the current frame.
        /// </summary>
        /// <remarks>
        ///     Delta time is clamped internally to <see cref="InputConstants.MaxDeltaTime"/> to prevent
        ///     frame-rate spikes from corrupting hold durations and double-press detection windows.
        /// </remarks>
        /// <param name="delta">⌛ <i>Delta time of the current frame in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        public void Update(
            double delta,
            double time
            )
        {
            // ═══ Clamp delta to protect timing logic against lag spikes
            deltaTime   = Math.Min(delta, InputConstants.MaxDeltaTime);

            currentTime = time;

            UpdateAll();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Evaluates token states across keyboard, mouse, and gamepad inputs.
        /// </summary>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates timing and double-press state tracking for a specific token.
        /// </summary>
        /// <param name="token">⚙️ <i>Target input token to evaluate.</i></param>
        /// <param name="isDown">🚩 <i>Current physical pressed state of the token.</i></param>
        private void UpdateToken(
            InputToken token,
            bool       isDown
            )
        {
            int index = GetIndex(token);

            // ═══ Double-press state is valid for one frame only
            doublePressed[index] = false;

            // ═══ Accumulate hold time while pressed, reset on release
            if (isDown)
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0d;

            // ═══ Double-press detection – fully time-based, framerate-independent
            if (IsPressed(token))
            {
                if (everPressed[index])
                {
                    double timeSinceLast = currentTime - lastPressTime[index];

                    if (timeSinceLast <= InputConstants.DoublePressTime)
                    {
                        doublePressed[index] = true;
                        lastPressTime[index] = 0d;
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CORE INPUT API (Token only)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Checks whether an input token is currently held down.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to check.</i></param>
        /// <returns><see langword="true"/> if the token is currently held down; otherwise, <see langword="false"/>.</returns>
        public bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    state.Keyboard.GetCurrentKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.Mouse.CurrentMouseButtons & (1UL << token.Code)) != 0,

                InputDeviceType.Gamepad =>
                    (state.Gamepad.CurrentGamepadButtons & (1UL << token.Code)) != 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether an input token was pressed during the current frame (rising edge).
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns><see langword="true"/> if pressed this frame; otherwise, <see langword="false"/>.</returns>
        public bool IsPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    state.Keyboard.GetCurrentKey(token.Code) &&
                    !state.Keyboard.GetPreviousKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.Mouse.CurrentMouseButtons  & (1UL << token.Code)) != 0 &&
                    (state.Mouse.PreviousMouseButtons & (1UL << token.Code)) == 0,

                InputDeviceType.Gamepad =>
                    (state.Gamepad.CurrentGamepadButtons  & (1UL << token.Code)) != 0 &&
                    (state.Gamepad.PreviousGamepadButtons & (1UL << token.Code)) == 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Checks whether an input token was released during the current frame (falling edge).
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns><see langword="true"/> if released this frame; otherwise, <see langword="false"/>.</returns>
        public bool IsReleased(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard =>
                    !state.Keyboard.GetCurrentKey(token.Code) &&
                    state.Keyboard.GetPreviousKey(token.Code),

                InputDeviceType.Mouse =>
                    (state.Mouse.CurrentMouseButtons  & (1UL << token.Code)) == 0 &&
                    (state.Mouse.PreviousMouseButtons & (1UL << token.Code)) != 0,

                InputDeviceType.Gamepad =>
                    (state.Gamepad.CurrentGamepadButtons  & (1UL << token.Code)) == 0 &&
                    (state.Gamepad.PreviousGamepadButtons & (1UL << token.Code)) != 0,

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the continuous hold duration of a token in seconds.</summary>
        /// <param name="token">⚙️ <i>The input token to measure.</i></param>
        /// <returns>Hold time in seconds.</returns>
        public double GetHoldTime(InputToken token)
            => holdTimes[GetIndex(token)];

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a token has been held beyond the long press threshold.</summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns><see langword="true"/> if long pressed; otherwise, <see langword="false"/>.</returns>
        public bool IsLongPressed(InputToken token)
            => GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a token was double pressed during the current frame.</summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns><see langword="true"/> if double pressed; otherwise, <see langword="false"/>.</returns>
        public bool IsDoublePressed(InputToken token)
            => doublePressed[GetIndex(token)];

        // ════════════════════════════════════════════════════════════════════════════════
        // MULTI KEY API (Chord based)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Checks whether an input chord was triggered during the current frame.
        /// </summary>
        /// <remarks>
        ///     A chord is triggered when all contained tokens are currently held
        ///     and at least one token was pressed during the current frame.
        /// </remarks>
        /// <param name="chord">⚙️ <i>The input chord to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if all chord tokens are active and at least one
        ///     token was pressed during the current frame; otherwise, <see langword="false"/>.
        /// </returns>
        public bool IsComboPressed(InputChord chord)
        {
            var tokens = chord.Tokens;

            if (tokens.Length == 0)
                return false;

            bool pressed = false;

            // ═══ Every token must be held.
            // ═══ At least one token must have been pressed this frame.
            foreach (var token in tokens)
            {
                if (!IsDown(token))
                    return false;

                if (IsPressed(token))
                    pressed = true;
            }

            return pressed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Checks whether an input chord is currently held.
        /// </summary>
        /// <remarks>
        ///     Every token contained in the chord must currently be held down.
        /// </remarks>
        /// <param name="chord">⚙️ <i>The input chord to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if all chord tokens are currently held;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        public bool IsComboHeld(InputChord chord)
        {
            var tokens = chord.Tokens;

            if (tokens.Length == 0)
                return false;

            foreach (var token in tokens)
            {
                if (!IsDown(token))
                    return false;
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // AXIS API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Gets the processed value of a gamepad axis with deadzone filtering applied.
        /// </summary>
        /// <param name="axis">Target gamepad axis to read.</param>
        /// <param name="deadzone">Threshold used to filter out subtle analog stick drift.</param>
        /// <returns>Filtered double axis value within range [-1.0, 1.0].</returns>
        public float GetAxis(
            GamepadAxis axis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)state.Gamepad.Axes.Length)
                return 0;

            var value = state.Gamepad.Axes[index];

            return MathF.Abs(value) < deadzone ? 0 : value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STICK API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed left analog stick vector using radial deadzone and exponential curves.
        /// </summary>
        /// <param name="deadzone">Radial deadzone cutoff threshold.</param>
        /// <param name="curve">Exponential response curve factor for stick sensitivity.</param>
        /// <returns>Processed 2D double vector representing stick deflection.</returns>
        public Vec2F<double> GetLeftStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            curve = Math.Max(0.01, curve);

            double x = GetAxis(GamepadAxis.LeftStickX);
            double y = GetAxis(GamepadAxis.LeftStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2F<double>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed right analog stick vector using radial deadzone and exponential curves.
        /// </summary>
        /// <param name="deadzone">Radial deadzone cutoff threshold.</param>
        /// <param name="curve">Exponential response curve factor for stick sensitivity.</param>
        /// <returns>Processed 2D double vector representing stick deflection.</returns>
        public Vec2F<double> GetRightStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            curve = Math.Max(0.01, curve);

            double x = GetAxis(GamepadAxis.RightStickX);
            double y = GetAxis(GamepadAxis.RightStickY);

            var stick = ApplyRadialDeadzone(x, y, deadzone);

            return new Vec2F<double>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Maps an input token to its internal array storage index.</i></summary>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Applies an exponential response curve to an axis value.</i></summary>
        private static double ApplyCurve(double value, double curve)
            => Math.Pow(Math.Abs(value), curve) * Math.Sign(value);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Applies radial deadzone clamping and normalization to a 2D axis input.</i></summary>
        private static Vec2F<double> ApplyRadialDeadzone(
            double x,
            double y,
            double deadzone
            )
        {
            double magnitude = Math.Sqrt(x * x + y * y);

            if (magnitude < deadzone)
                return new Vec2F<double>(0, 0);

            double normalizedX = x / magnitude;
            double normalizedY = y / magnitude;

            double scaled = (magnitude - deadzone) / (1 - deadzone);

            return new Vec2F<double>(
                normalizedX * scaled,
                normalizedY * scaled
            );
        }
    }
}
