using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Analyzer.Gamepad;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer.Axis
{
    internal sealed class AxisAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for gamepad analysis.</i></summary>
        private static readonly string LogContext = "GamepadAnalyzer";

        /// <summary>📦 <i>Shared processed input state reference.</i></summary>
        private readonly IInputState state;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadAnalyzer"/> class.
        /// </summary>
        /// <param name="state">📦 <i>Input state containing current and previous gamepad states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance.</i></param>
        public AxisAnalyzer(
            IInputState state,
            ILogger     logger
            )
        {
            this.state = state;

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
        /// <param name="axis">Target gamepad axis.</param>
        /// <param name="deadzone">Threshold used to filter subtle analog drift.</param>
        /// <returns>Filtered axis value in the range [-1.0, 1.0].</returns>
        internal double GetAxis(
            GamepadAxis axis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)state.Axis.Axes.Length)
                return 0d;

            var value = state.Axis.Axes[index];

            return Math.Abs(value) < deadzone
                ? 0d : value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STICK API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed left analog stick vector.
        /// </summary>
        /// <param name="deadzone">Radial deadzone cutoff threshold.</param>
        /// <param name="curve">Exponential response curve factor.</param>
        /// <returns>Processed two-dimensional stick vector.</returns>
        internal Vec2F<double> GetLeftStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve = 1.8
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
        /// <param name="deadzone">Radial deadzone cutoff threshold.</param>
        /// <param name="curve">Exponential response curve factor.</param>
        /// <returns>Processed two-dimensional stick vector.</returns>
        internal Vec2F<double> GetRightStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve = 1.8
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
        /// <summary>👋 Applies an exponential response curve to an axis value.</summary>
        private static double ApplyCurve(
            double value,
            double curve
            )
            => Math.Pow(Math.Abs(value), curve)
            * Math.Sign(value);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Applies radial deadzone clamping and normalization to a two-dimensional axis.
        /// </summary>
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
