using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Analyzer.Gamepad;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Axis
{
    /// <summary>
    ///     🎮 <b>Gamepad axis analysis system</b> converting stored analog axis state
    ///     into processed axis and analog stick values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="AxisAnalyzer"/> evaluates analog axis data stored in
    ///         <see cref="IInputState"/> and applies processing required for stable
    ///         gamepad axis input.
    ///     </para>
    ///     <para>
    ///         Responsibilities include:
    ///         <list type="bullet">
    ///             <item><description>Analog axis value retrieval</description></item>
    ///             <item><description>Axis deadzone filtering</description></item>
    ///             <item><description>Radial stick deadzone processing</description></item>
    ///             <item><description>Analog response curve processing</description></item>
    ///             <item><description>Left and right analog stick evaluation</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         The analyzer operates on already captured input state and does not
    ///         directly access the underlying gamepad device.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="GamepadAnalyzer"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="GamepadAxis"/>
    ///         <seealso cref="Vec2F{T}"/>
    ///     </para>
    /// </remarks>
    internal sealed class AxisAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for axis analysis.</i></summary>
        private static readonly string LogContext = nameof(AxisAnalyzer);

        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly IInputState _state;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="AxisAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state containing the currently captured analog axis values.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for analyzer initialization logging.</i></param>
        public AxisAnalyzer(
            IInputState state,
            ILogger     logger
            )
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(logger);

            this._state = state;

            logger.Debug(
                LogCategory,
                LogContext,
                "GamepadAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Gets a processed gamepad axis value with deadzone filtering applied.
        /// </summary>
        /// <param name="axis">
        ///     🎚️ <i>Target gamepad axis to evaluate.</i>
        /// </param>
        /// <param name="deadzone">
        ///     🎯 <i>Threshold below which the analog value is treated as zero.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Filtered axis value in the range <c>[-1.0, 1.0]</c>.</i>
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         Values whose absolute magnitude is below the specified deadzone
        ///         are suppressed to prevent minor analog drift.
        ///     </para>
        ///     <para>
        ///         Invalid axis indices return <c>0.0</c>.
        ///     </para>
        /// </remarks>
        internal double GetAxis(
            GamepadAxis axis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)_state.Axis.Axes.Length)
                return 0d;

            var value = _state.Axis.Axes[index];

            return Math.Abs(value) < deadzone
                ? 0d : value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STICK API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed left analog stick vector.
        /// </summary>
        /// <param name="deadzone">
        ///     🎯 <i>Radial deadzone threshold applied to the complete stick vector.</i>
        /// </param>
        /// <param name="curve">
        ///     📈 <i>Exponential response curve factor applied to both axes.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Processed two-dimensional left stick vector.</i>
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The left stick is processed using radial deadzone normalization
        ///         followed by an exponential response curve.
        ///     </para>
        ///     <para>
        ///         The response curve factor is clamped to a minimum value of
        ///         <c>0.01</c>.
        ///     </para>
        /// </remarks>
        internal Vec2F<double> GetLeftStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            curve = Math.Max(0.01, curve);

            double x = GetAxis(GamepadAxis.LeftStickX);
            double y = GetAxis(GamepadAxis.LeftStickY);

            var stick = ApplyRadialDeadzone(
                x,
                y,
                deadzone
            );

            return new Vec2F<double>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed right analog stick vector.
        /// </summary>
        /// <param name="deadzone">
        ///     🎯 <i>Radial deadzone threshold applied to the complete stick vector.</i>
        /// </param>
        /// <param name="curve">
        ///     📈 <i>Exponential response curve factor applied to both axes.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Processed two-dimensional right stick vector.</i>
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         The right stick is processed using radial deadzone normalization
        ///         followed by an exponential response curve.
        ///     </para>
        ///     <para>
        ///         The response curve factor is clamped to a minimum value of
        ///         <c>0.01</c>.
        ///     </para>
        /// </remarks>
        internal Vec2F<double> GetRightStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            curve = Math.Max(0.01, curve);

            double x = GetAxis(GamepadAxis.RightStickX);
            double y = GetAxis(GamepadAxis.RightStickY);

            var stick = ApplyRadialDeadzone(
                x,
                y,
                deadzone
            );

            return new Vec2F<double>(
                ApplyCurve(stick.X, curve),
                ApplyCurve(stick.Y, curve)
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📈 Applies an exponential response curve to an analog axis value.
        /// </summary>
        /// <param name="value">
        ///     📊 <i>Input axis value.</i>
        /// </param>
        /// <param name="curve">
        ///     📈 <i>Exponential response curve factor.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Curve-adjusted axis value while preserving its original sign.</i>
        /// </returns>
        private static double ApplyCurve(double value, double curve)
            => Math.Pow(Math.Abs(value), curve)
            * Math.Sign(value);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Applies radial deadzone clamping and normalization to a two-dimensional axis.
        /// </summary>
        /// <param name="x">
        ///     ↔️ <i>Horizontal axis value.</i>
        /// </param>
        /// <param name="y">
        ///     ↕️ <i>Vertical axis value.</i>
        /// </param>
        /// <param name="deadzone">
        ///     🎯 <i>Radial threshold below which the complete stick input is suppressed.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Deadzone-adjusted and normalized two-dimensional axis vector.</i>
        /// </returns>
        /// <remarks>
        ///     <para>
        ///         Values inside the radial deadzone return a zero vector.
        ///         Values outside the deadzone are rescaled so the remaining input
        ///         range occupies the full usable magnitude range.
        ///     </para>
        /// </remarks>
        private static Vec2F<double> ApplyRadialDeadzone(
            double x,
            double y,
            double deadzone
            )
        {
            double magnitude = Math.Sqrt(
                x * x +
                y * y
            );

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
