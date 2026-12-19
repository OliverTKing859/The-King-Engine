using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Gamepad;

using TKingEngine.Modules.Input.Device.Type;
using TKingEngine.Modules.Input.Composition.Token;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Gamepad
{
    /// <summary>
    ///     🎮 <b>Gamepad input analysis system</b> responsible for evaluating
    ///     gamepad button states and deriving temporal input conditions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ The <see cref="GamepadAnalyzer"/> evaluates current and previous
    ///         gamepad button states provided by <see cref="IInputState"/> to determine
    ///         frame-based and temporal gamepad input conditions.
    ///     </para>
    ///
    ///     <para>
    ///         Its analysis includes:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🔼 Current button hold state.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🚩 Button press transitions.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🔽 Button release transitions.</description>
    ///             </item>
    ///             <item>
    ///                 <description>⏱️ Continuous button hold duration.</description>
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
    ///         The analyzer accepts both <see cref="GamepadButton"/> values and
    ///         <see cref="InputToken"/> instances for gamepad-specific queries.
    ///         Tokens belonging to other input devices are not evaluated as
    ///         gamepad input.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Timing behavior:</b> Frame delta time is clamped to
    ///         <see cref="InputConstants.MaxDeltaTime"/> before temporal analysis
    ///         is performed.
    ///     </para>
    /// </remarks>
    internal sealed class GamepadAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to gamepad input analysis.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for the gamepad analyzer.</i></summary>
        private static readonly string      LogContext  = nameof(GamepadAnalyzer);

        /// <summary>📦 <i>Shared input state used to evaluate current and previous gamepad button states.</i></summary>
        private readonly IInputState _state;

        /// <summary>⌛ <i>Clamped frame delta time used for temporal input calculations.</i></summary>
        private double _deltaTime;
        /// <summary>⏱️ <i>Current accumulated engine runtime used for press timing.</i></summary>
        private double _currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Accumulated hold duration for each gamepad button in seconds.</i></summary>
        private readonly double[] _holdTimes;
        /// <summary>⏱️ <i>Timestamp of the most recently recorded press for each gamepad button.</i></summary>
        private readonly double[] _lastPressTime;
        /// <summary>🚩 <i>Tracks whether each gamepad button has an active previous press for double-press detection.</i></summary>
        private readonly bool[] _everPressed;
        /// <summary>🚩 <i>Stores double-press results generated during the current frame.</i></summary>
        private readonly bool[] _doublePressed;

        /// <summary>🎮 <i>Cached set of all available gamepad button values.</i></summary>
        private static readonly GamepadButton[] Buttons = Enum.GetValues<GamepadButton>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state providing current and previous gamepad button states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used to report analyzer initialization.</i></param>
        public GamepadAnalyzer(
            IInputState state,
            ILogger     logger
            )
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(logger);

            this._state  = state;

            _holdTimes     = new double[Buttons.Length];
            _lastPressTime = new double[Buttons.Length];

            _everPressed   = new bool[Buttons.Length];
            _doublePressed = new bool[Buttons.Length];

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
        ///     🔄 Updates temporal gamepad input analysis for the current engine frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Elapsed frame time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        public void Update(
            double delta,
            double time
            )
        {
            _deltaTime   = Math.Min(delta, InputConstants.MaxDeltaTime);
            _currentTime = time;

            for (int i = 0; i < Buttons.Length; i++)
                UpdateButton(Buttons[i]);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL UPDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates the temporal analysis state of a specific gamepad button.
        /// </summary>
        /// <param name="button">🎮 <i>Gamepad button whose temporal state is evaluated.</i></param>
        private void UpdateButton(GamepadButton button)
        {
            int index = (int)button;

            _doublePressed[index] = false;

            if (IsDown(button))
                _holdTimes[index] += _deltaTime;
            else
                _holdTimes[index] = 0d;

            if (!IsPressed(button))
                return;

            if (_everPressed[index])
            {
                double timeSinceLast = _currentTime - _lastPressTime[index];

                if (timeSinceLast <= InputConstants.DoublePressTime)
                {
                    _doublePressed[index] = true;
                    _lastPressTime[index] = 0d;
                    _everPressed[index] = false;

                    return;
                }
            }

            _everPressed[index] = true;
            _lastPressTime[index] = _currentTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Determines whether a gamepad button is currently held down.</summary>
        /// <param name="button">🎮 <i>Gamepad button to evaluate.</i></param>
        internal bool IsDown(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Gamepad.CurrentGamepadButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a gamepad button transitioned to the pressed state
        ///     during the current frame.
        /// </summary>
        /// <param name="button">🎮 <i>Gamepad button to evaluate.</i></param>
        internal bool IsPressed(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Gamepad.CurrentGamepadButtons & mask) != 0
                && (_state.Gamepad.PreviousGamepadButtons & mask) == 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Determines whether a gamepad button transitioned to the released state
        ///     during the current frame.
        /// </summary>
        /// <param name="button">🎮 <i>Gamepad button to evaluate.</i></param>
        internal bool IsReleased(GamepadButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Gamepad.CurrentGamepadButtons & mask) == 0
                && (_state.Gamepad.PreviousGamepadButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Determines whether a gamepad input token is currently held.</summary>
        /// <param name="token">🎮 <i>Input token identifying the gamepad input to evaluate.</i></param>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsDown((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a gamepad input token was pressed during
        ///     the current frame.
        /// </summary>
        /// <param name="token">🎮 <i>Input token identifying the gamepad input to evaluate.</i></param>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsPressed((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Determines whether a gamepad input token was released during
        ///     the current frame.
        /// </summary>
        /// <param name="token">🎮 <i>Input token identifying the gamepad input to evaluate.</i></param>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Gamepad
                && IsReleased((GamepadButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a gamepad input token has remained held
        ///     for at least the configured long-press threshold.
        /// </summary>
        /// <param name="token">🎮 <i>Input token identifying the gamepad input to evaluate.</i></param>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a gamepad input token was detected as
        ///     double-pressed during the current frame.
        /// </summary>
        /// <param name="token">🎮 <i>Input token identifying the gamepad input to evaluate.</i></param>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            && _doublePressed[token.Code];

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the accumulated hold duration of a gamepad input token in seconds.</summary>
        /// <param name="token">🎮 <i>Input token whose hold duration is requested.</i></param>
        private double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Gamepad
            ? _holdTimes[token.Code] : 0d;
    }
}
