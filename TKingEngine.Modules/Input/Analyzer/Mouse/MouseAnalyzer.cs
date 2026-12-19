using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Device.Type;
using TKingEngine.Modules.Input.Composition.Token;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Mouse
{
    /// <summary>
    ///     🖱️ <b>Mouse input analysis system</b> responsible for evaluating
    ///     mouse button states and deriving temporal input conditions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ The <see cref="MouseAnalyzer"/> evaluates current and previous
    ///         mouse button states provided by <see cref="IInputState"/> to determine
    ///         frame-based and temporal mouse input conditions.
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
    ///         The analyzer accepts both <see cref="MouseButton"/> values and
    ///         <see cref="InputToken"/> instances for mouse-specific queries.
    ///         Tokens belonging to other input devices are not evaluated as
    ///         mouse input.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Timing behavior:</b> Frame delta time is clamped to
    ///         <see cref="InputConstants.MaxDeltaTime"/> before temporal analysis
    ///         is performed.
    ///     </para>
    /// </remarks>
    internal sealed class MouseAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to mouse input analysis.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for the mouse analyzer.</i></summary>
        private static readonly string LogContext = nameof(MouseAnalyzer);

        /// <summary>📦 <i>Shared input state used to evaluate current and previous mouse button states.</i></summary>
        private readonly IInputState _state;

        /// <summary>⌛ <i>Clamped frame delta time used for temporal input calculations.</i></summary>
        private double _deltaTime;
        /// <summary>⏱️ <i>Current accumulated engine runtime used for press timing.</i></summary>
        private double _currentTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Accumulated hold duration for each mouse button in seconds.</i></summary>
        private readonly double[] _holdTimes;
        /// <summary>⏱️ <i>Timestamp of the most recently recorded press for each mouse button.</i></summary>
        private readonly double[] _lastPressTime;
        /// <summary>🚩 <i>Tracks whether each mouse button has an active previous press for double-press detection.</i></summary>
        private readonly bool[] _everPressed;
        /// <summary>🚩 <i>Stores double-press results generated during the current frame.</i></summary>
        private readonly bool[] _doublePressed;

        /// <summary>🖱️ <i>Cached set of all available mouse button values.</i></summary>
        private static readonly MouseButton[] Buttons = Enum.GetValues<MouseButton>();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state providing current and previous mouse button states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger used to report analyzer initialization.</i></param>
        public MouseAnalyzer(
            IInputState state,
            ILogger     logger
            )
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(logger);

            this._state = state;

            _holdTimes     = new double[Buttons.Length];
            _lastPressTime = new double[Buttons.Length];

            _everPressed   = new bool[Buttons.Length];
            _doublePressed = new bool[Buttons.Length];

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
        ///     🔄 Updates temporal mouse input analysis for the current engine frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Elapsed frame time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        internal void Update(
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
        ///     🔄 Updates the temporal analysis state of a specific mouse button.
        /// </summary>
        /// <param name="button">🖱️ <i>Mouse button whose temporal state is evaluated.</i></param>
        private void UpdateButton(MouseButton button)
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
        /// <summary>🔼 Determines whether a mouse button is currently held down.</summary>
        /// <param name="button">🖱️ <i>Mouse button to evaluate.</i></param>
        internal bool IsDown(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Mouse.CurrentMouseButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a mouse button transitioned to the pressed state
        ///     during the current frame.
        /// </summary>
        /// <param name="button">🖱️ <i>Mouse button to evaluate.</i></param>
        internal bool IsPressed(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Mouse.CurrentMouseButtons & mask) != 0
                && (_state.Mouse.PreviousMouseButtons & mask) == 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Determines whether a mouse button transitioned to the released state
        ///     during the current frame.
        /// </summary>
        /// <param name="button">🖱️ <i>Mouse button to evaluate.</i></param>
        internal bool IsReleased(MouseButton button)
        {
            ulong mask = 1UL << (int)button;

            return (_state.Mouse.CurrentMouseButtons & mask) == 0
                && (_state.Mouse.PreviousMouseButtons & mask) != 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Determines whether a mouse input token is currently held.</summary>
        /// <param name="token">🖱️ <i>Input token identifying the mouse input to evaluate.</i></param>
        internal bool IsDown(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsDown((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a mouse input token was pressed during
        ///     the current frame.
        /// </summary>
        /// <param name="token">🖱️ <i>Input token identifying the mouse input to evaluate.</i></param>
        internal bool IsPressed(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsPressed((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Determines whether a mouse input token was released during
        ///     the current frame.
        /// </summary>
        /// <param name="token">🖱️ <i>Input token identifying the mouse input to evaluate.</i></param>
        internal bool IsReleased(InputToken token)
        {
            return token.Device == InputDeviceType.Mouse
                && IsReleased((MouseButton)token.Code);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a mouse input token has remained held
        ///     for at least the configured long-press threshold.
        /// </summary>
        /// <param name="token">🖱️ <i>Input token identifying the mouse input to evaluate.</i></param>
        internal bool IsLongPressed(InputToken token)
            => token.Device == InputDeviceType.Mouse
            && GetHoldTime(token) >= InputConstants.LongPressThreshold;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Determines whether a mouse input token was detected as
        ///     double-pressed during the current frame.
        /// </summary>
        /// <param name="token">🖱️ <i>Input token identifying the mouse input to evaluate.</i></param>
        internal bool IsDoublePressed(InputToken token)
            => token.Device == InputDeviceType.Mouse
            && _doublePressed[token.Code];

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER | TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Gets the accumulated hold duration of a mouse input token in seconds.</summary>
        /// <param name="token">🖱️ <i>Input token whose hold duration is requested.</i></param>
        private double GetHoldTime(InputToken token)
            => token.Device == InputDeviceType.Mouse
            ? _holdTimes[token.Code] : 0d;
    }
}
