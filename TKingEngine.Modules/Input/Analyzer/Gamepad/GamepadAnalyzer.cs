using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Modules.Device.Type;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Token;

namespace TKingEngine.Modules.Input.Analyzer.Gamepad
{
    /// <summary>
    ///     🎮 <b>Gamepad input analysis system</b> converting stored gamepad state
    ///     into high-level digital and analog input queries.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="GamepadAnalyzer"/> evaluates gamepad button transitions
    ///         and analog axis data stored in <see cref="InputState"/>.
    ///     </para>
    ///     <para>
    ///         Responsibilities include:
    ///         <list type="bullet">
    ///             <item><description>Pressed / Held / Released button evaluation</description></item>
    ///             <item><description>Hold duration tracking</description></item>
    ///             <item><description>Long press detection</description></item>
    ///             <item><description>Double press detection</description></item>
    ///             <item><description>Analog axis deadzone filtering</description></item>
    ///             <item><description>Radial stick deadzone processing</description></item>
    ///             <item><description>Analog response curves</description></item>
    ///         </list>
    ///     </para>
    /// </remarks>
    internal sealed class GamepadAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for gamepad analysis.</i></summary>
        private static readonly string      LogContext  = "GamepadAnalyzer";
        
        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly IInputState state;

        /// <summary>⌛ <i>Clamped frame delta time in seconds.</i></summary>
        private double deltaTime;
        /// <summary>⏱️ <i>Accumulated total engine execution time in seconds.</i></summary>
        private double currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Hold duration cache per gamepad button in seconds.</i></summary>
        private readonly double[] holdTimes;
        /// <summary>⏱️ <i>Timestamp cache of the last recorded gamepad button press.</i></summary>
        private readonly double[] lastPressTime;
        /// <summary>🚩 <i>Flags tracking whether a gamepad button was previously pressed.</i></summary>
        private readonly bool[] everPressed;
        /// <summary>🚩 <i>Double-press flags valid for the current frame.</i></summary>
        private readonly bool[] doublePressed;
        
        /// <summary>🎮 <i>Cached gamepad button enum values.</i></summary>
        private static readonly GamepadButton[] Buttons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state containing current and previous gamepad states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance.</i></param>
        public GamepadAnalyzer(
            IInputState state,
            ILogger     logger
            )
        {
            this.state  = state;

            holdTimes     = new double[Buttons.Length];
            lastPressTime = new double[Buttons.Length];

            everPressed   = new bool[Buttons.Length];
            doublePressed = new bool[Buttons.Length];

            logger.Debug(
                LogCategory,
                LogContext,
                "GamepadAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates temporal gamepad input analysis for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        public void Update(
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
        /// <summary>🔄 Updates temporal state for a specific gamepad button.</summary>
        private void UpdateButton(GamepadButton button)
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
        /// <summary>🔼 Checks whether a gamepad button is currently held down.</summary>
        internal bool IsDown(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Gamepad.CurrentGamepadButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a gamepad button was pressed during the current frame.</summary>
        internal bool IsPressed(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Gamepad.CurrentGamepadButtons & mask) != 0
                && (state.Gamepad.PreviousGamepadButtons & mask) == 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a gamepad button was released during the current frame.</summary>
        internal bool IsReleased(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (state.Gamepad.CurrentGamepadButtons & mask) == 0
                && (state.Gamepad.PreviousGamepadButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Checks whether a gamepad input token is currently held.</summary>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsDown((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a gamepad input token was pressed this frame.</summary>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsPressed((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔽 Checks whether a gamepad input token was released this frame.</summary>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsReleased((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a gamepad button has been held beyond the long press threshold.</summary>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Checks whether a gamepad button was double pressed during the current frame.</summary>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            && doublePressed[token.Code];

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the continuous hold duration of a gamepad button.</summary>
        private double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            ? holdTimes[token.Code] : 0d;
    }
}
