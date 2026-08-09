using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;

using TKingEngine.Modules.Input.Analyzer.Constants;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Keyboard
{   
    /// <summary>
    ///     ⌨️ <b>Keyboard input analysis system</b> converting stored keyboard state
    ///     into high-level keyboard input queries.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="KeyboardAnalyzer"/> evaluates keyboard state transitions
    ///         stored in <see cref="InputState"/> and provides temporal input analysis.
    ///     </para>
    ///     <para>
    ///         Responsibilities include:
    ///         <list type="bullet">
    ///             <item><description>Pressed / Held / Released state evaluation</description></item>
    ///             <item><description>Hold duration tracking</description></item>
    ///             <item><description>Long press detection</description></item>
    ///             <item><description>Double press detection</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         Keyboard-specific analysis is intentionally isolated from mouse,
    ///         gamepad, and chord evaluation.
    ///     </para>
    /// </remarks>
    internal sealed class KeyboardAnalyzer
    {        
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context context identifier for the analyzer.</i></summary>
        private static readonly string      LogContext  = "KeyboardAnalyzer";

        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly InputState state;

        /// <summary>⌛ <i>Clamped frame delta time in seconds.</i></summary>
        private double deltaTime;
        /// <summary>⏱️ <i>Accumulated total engine execution time in seconds.</i></summary>
        private double currentTime;
        
        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Hold duration cache array per token in seconds.</i></summary>
        private readonly double[] holdTimes;
        /// <summary>⏱️ <i>Timestamp cache of the last recorded press per token.</i></summary>
        private readonly double[] lastPressTime;
        /// <summary>🚩 <i>Flags tracking whether a token was ever pressed.</i></summary>
        private readonly bool[] everPressed;
        /// <summary>🚩 <i>Double-press flags valid for the current frame.</i></summary>
        private readonly bool[] doublePressed;
        
        /// <summary>⌨️ <i>Cached array of keyboard key enum values.</i></summary>
        private static readonly KeyCode[] Keys = Enum.GetValues<KeyCode>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyboardAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state containing current and previous keyboard states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance.</i></param>
        public KeyboardAnalyzer(
        InputState state,
        ILogger    logger
            )
        {
            this.state  = state;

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
        ///     🔄 Updates temporal keyboard input analysis for the current frame.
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
        /// <summary>🔄 Updates temporal state for a specific keyboard key.</summary>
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
        /// <summary>🔼 Checks whether a keyboard key is currently held down.</summary>
        internal bool IsDown(KeyCode key)
            => state.Keyboard.GetCurrentKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a keyboard key was pressed during the current frame.</summary>
        internal bool IsPressed(KeyCode key)
            => state.Keyboard.GetCurrentKey((int)key)
            && !state.Keyboard.GetPreviousKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a keyboard key was released during the current frame.</summary>
        internal bool IsReleased(KeyCode key)
            => !state.Keyboard.GetCurrentKey((int)key)
            && state.Keyboard.GetPreviousKey((int)key);

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Checks whether a keyboard input token is currently held.</summary>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsDown((KeyCode)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a keyboard input token was pressed this frame.</summary>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsPressed((KeyCode)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a keyboard input token was released this frame.</summary>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Keyboard
                && IsReleased((KeyCode)token.Code);
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the continuous hold duration of a keyboard key.</summary>
        internal double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            ?  holdTimes[token.Code] : 0d;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a keyboard key has been held beyond the long press threshold.</summary>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a keyboard key was double pressed during the current frame.</summary>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Keyboard
            && doublePressed[token.Code];

    }
}
