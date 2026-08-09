using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

using TKingEngine.Modules.Input.Analyzer.Constants;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Mouse
{
    /// <summary>
    ///     🖱️ <b>Mouse input analysis system</b> converting stored mouse state
    ///     into high-level mouse input queries.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="MouseAnalyzer"/> evaluates mouse button transitions
    ///         stored in <see cref="InputState"/> and provides temporal button analysis.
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
    /// </remarks>
    internal sealed class MouseAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for mouse analysis.</i></summary>
        private static readonly string LogContext = "MouseAnalyzer";

        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly InputState state;

        /// <summary>⌛ <i>Clamped frame delta time in seconds.</i></summary>
        private double deltaTime;
        /// <summary>⏱️ <i>Accumulated total engine execution time in seconds.</i></summary>
        private double currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Hold duration cache per mouse button in seconds.</i></summary>
        private readonly double[] holdTimes;
        /// <summary>⏱️ <i>Timestamp cache of the last recorded mouse button press.</i></summary>
        private readonly double[] lastPressTime;
        /// <summary>🚩 <i>Flags tracking whether a mouse button was previously pressed.</i></summary>
        private readonly bool[] everPressed;
        /// <summary>🚩 <i>Double-press flags valid for the current frame.</i></summary>
        private readonly bool[] doublePressed;

        /// <summary>🖱️ <i>Cached mouse button enum values.</i></summary>
        private static readonly MouseButton[] Buttons = Enum.GetValues<MouseButton>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state containing current and previous mouse states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance.</i></param>
        public MouseAnalyzer(
            InputState state,
            ILogger    logger
            )
        {
            this.state = state;

            holdTimes     = new double[Buttons.Length];
            lastPressTime = new double[Buttons.Length];

            everPressed   = new bool[Buttons.Length];
            doublePressed = new bool[Buttons.Length];

            logger.Debug(
                LogCategory,
                LogContext,
                "MouseAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates temporal mouse input analysis for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        internal void Update(
            double delta,
            double time
            )
        {
            deltaTime   = Math.Min(delta, InputConstants.MaxDeltaTime);
            currentTime = time;

            for (int i = 0; i < Buttons.Length; i++)
                UpdateButton(Buttons[i]);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Updates temporal state for a specific mouse button.</summary>
        private void UpdateButton(MouseButton button)
        {
            int index = (int)button;

            doublePressed[index] = false;

            if (IsDown(button))
                holdTimes[index] += deltaTime;
            else
                holdTimes[index] = 0d;

            if (!IsPressed(button))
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
        /// <summary>🔼 Checks whether a mouse button is currently held down.</summary>
        internal bool IsDown(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Mouse.CurrentMouseButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a mouse button was pressed during the current frame.</summary>
        internal bool IsPressed(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Mouse.CurrentMouseButtons & mask) != 0
                && (state.Mouse.PreviousMouseButtons & mask) == 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a mouse button was released during the current frame.</summary>
        internal bool IsReleased(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Mouse.CurrentMouseButtons & mask) == 0
                && (state.Mouse.PreviousMouseButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Checks whether a mouse input token is currently held.</summary>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsDown((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a mouse input token was pressed this frame.</summary>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsPressed((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a mouse input token was released this frame.</summary>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsReleased((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the continuous hold duration of a mouse button.</summary>
        internal double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Mouse
            ?  holdTimes[token.Code] : 0d;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a mouse button has been held beyond the long press threshold.</summary>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Mouse
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a mouse button was double pressed during the current frame.</summary>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Mouse
            && doublePressed[token.Code];

    }
}
