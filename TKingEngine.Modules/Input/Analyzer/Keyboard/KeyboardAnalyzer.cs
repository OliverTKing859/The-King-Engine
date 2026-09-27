using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Keyboard;

using TKingEngine.Modules.Device.Type;
using TKingEngine.Modules.Input.Composition.Token;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Keyboard
{
    /// <summary>
    ///     ⌨️ <b>Keyboard input analysis system</b> responsible for evaluating
    ///     keyboard state and deriving temporal input states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ The <see cref="KeyboardAnalyzer"/> evaluates current and previous
    ///         keyboard states provided by <see cref="IInputState"/> to determine
    ///         frame-based and temporal keyboard input conditions.
    ///     </para>
    ///
    ///     <para>
    ///         Its analysis includes:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🔼 Current key hold state.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🚩 Key press transitions.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🔽 Key release transitions.</description>
    ///             </item>
    ///             <item>
    ///                 <description>⏱️ Continuous key hold duration.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🚩 Long-press detection.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🚩 Double-press detection.</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         The analyzer accepts both <see cref="KeyCode"/> values and
    ///         <see cref="InputToken"/> instances for keyboard-specific queries.
    ///         Tokens belonging to other input devices are not evaluated as
    ///         keyboard input.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Timing behavior:</b> Frame delta time is clamped to
    ///         <see cref="InputConstants.MaxDeltaTime"/> before temporal analysis
    ///         is performed.
    ///     </para>
    /// </remarks>
    internal sealed class KeyboardAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to keyboard input analysis.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for the keyboard analyzer.</i></summary>
        private static readonly string      LogContext  = nameof(KeyboardAnalyzer);

        /// <summary>📦 <i>Shared input state used to evaluate current and previous keyboard states.</i></summary>
        private readonly IInputState state;

        /// <summary>⌛ <i>Clamped frame delta time used for temporal input calculations.</i></summary>
        private double deltaTime;
        /// <summary>⏱️ <i>Current accumulated engine runtime used for press timing.</i></summary>
        private double currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Accumulated hold duration for each keyboard key in seconds.</i></summary>
        private readonly double[] holdTimes;
        /// <summary>⏱️ <i>Timestamp of the most recently recorded press for each keyboard key.</i></summary>
        private readonly double[] lastPressTime;
        /// <summary>🚩 <i>Tracks whether each keyboard key has an active previous press for double-press detection.</i></summary>
        private readonly bool[] everPressed;
        /// <summary>🚩 <i>Stores double-press results generated during the current frame.</i></summary>
        private readonly bool[] doublePressed;

        /// <summary>⌨️ <i>Cached set of all available keyboard key codes.</i></summary>
        private static readonly KeyCode[] Keys = Enum.GetValues<KeyCode>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyboardAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state providing current and previous keyboard states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used to report analyzer initialization.</i></param>
        public KeyboardAnalyzer(
        IInputState state,
        ILogger    logger
            )
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(logger);

            this.state = state;

            holdTimes     = new double[Keys.Length];
            lastPressTime = new double[Keys.Length];

            everPressed   = new bool[Keys.Length];
            doublePressed = new bool[Keys.Length];

            logger.Debug(
                LogCategory,
                LogContext,
                "KeyboardAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates temporal keyboard analysis for the current engine frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        internal void Update(
            double delta,
            double time
            )
        {
            // ═══ Clamp delta to protect timing logic against lag spikes
            deltaTime   = Math.Min(delta, InputConstants.MaxDeltaTime);
            currentTime = time;

            // ═══ Keyboard
            for (int i = 0; i < Keys.Length; i++)
                UpdateKey(Keys[i]);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates the temporal analysis state of a specific keyboard key.
        /// </summary>
        /// <param name="key">⌨️ <i>Keyboard key whose temporal state is evaluated.</i></param>
        private void UpdateKey(KeyCode key)
        {
            int index = (int)key;

            doublePressed[index] = false;

            if (IsDown(key))
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0d;

            if (!IsPressed(key))
                return;

            if (everPressed[index])
            {
                double timeSinceLast = currentTime - lastPressTime[index];

                if (timeSinceLast <= InputConstants.DoublePressTime)
                {
                    doublePressed[index] = true;
                    lastPressTime[index] = 0d;
                    everPressed[index] = false;

                    return;
                }
            }

            everPressed[index] = true;
            lastPressTime[index] = currentTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Determines whether a keyboard key is currently held down.</summary>
        /// <param name="key">⌨️ <i>Keyboard key to evaluate.</i></param>
        internal bool IsDown(KeyCode key)
            => state.Keyboard.GetCurrentKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Determines whether a keyboard key transitioned to the pressed state during the current frame.</summary>
        /// <param name="key">⌨️ <i>Keyboard key to evaluate.</i></param>
        internal bool IsPressed(KeyCode key)
            => state.Keyboard.GetCurrentKey((int)key)
            && !state.Keyboard.GetPreviousKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Determines whether a keyboard key transitioned to the released state during the current frame.</summary>
        /// <param name="key">⌨️ <i>Keyboard key to evaluate.</i></param>
        internal bool IsReleased(KeyCode key)
            => !state.Keyboard.GetCurrentKey((int)key)
            && state.Keyboard.GetPreviousKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Determines whether a keyboard input token is currently held.</summary>
        /// <param name="token">⌨️ <i>Input token identifying the keyboard input to evaluate.</i></param>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsDown((KeyCode)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Determines whether a keyboard input token was pressed during the current frame.</summary>
        /// <param name="token">⌨️ <i>Input token identifying the keyboard input to evaluate.</i></param>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsPressed((KeyCode)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Determines whether a keyboard input token was released during the current frame.</summary>
        /// <param name="token">⌨️ <i>Input token identifying the keyboard input to evaluate.</i></param>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsReleased((KeyCode)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a keyboard input token has remained held
        ///     for at least the configured long-press threshold.
        /// </summary>
        /// <param name="token">⌨️ <i>Input token identifying the keyboard input to evaluate.</i></param>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a keyboard input token was detected as
        ///     double-pressed during the current frame.
        /// </summary>
        /// <param name="token">⌨️ <i>Input token identifying the keyboard input to evaluate.</i></param>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            && doublePressed[token.Code];

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the accumulated hold duration of a keyboard input token in seconds.</summary>
        /// <param name="token">⌨️ <i>Input token whose hold duration is requested.</i></param>
        private double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            ? holdTimes[token.Code] : 0d;
    }
}
