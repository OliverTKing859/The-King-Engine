using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Internal.Input.Sink.Axis;

namespace TKingEngine.Modules.Input.State.Axis
{
    /// <summary>
    ///     🧱 <b>Analog axis input state</b> responsible for storing the current
    ///     values of all supported gamepad axes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Axis values are stored in a fixed-size array indexed by
    ///         <see cref="GamepadAxis"/>. The underlying storage is allocated once
    ///         during initialization and exposed through <see cref="Axes"/> as a
    ///         read-only span.
    ///     </para>
    ///
    ///     <para>
    ///         🕹️ Incoming axis events update the corresponding value through
    ///         <see cref="IAxisSink.OnGamepadAxis(GamepadAxis, double)"/>.
    ///         Invalid axis indices are rejected and reported through the provided
    ///         logging service.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IAxisState"/>
    ///         <seealso cref="IAxisSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class AxisState : IAxisState, IAxisSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for axis state diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to the input state.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the axis state source.</i></summary>
        private static readonly string      LogContext = nameof(AxisState);

        /// <summary>
        ///     📦 <i>Fixed-size storage containing the current value of each supported gamepad axis.</i>
        /// </summary>
        private readonly double[] _axes = new double[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ReadOnlySpan<double> Axes => _axes;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="AxisState"/> class
        ///     using the specified logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for axis state diagnostics.</i></param>
        public AxisState(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "AxisState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void CommitFrame() { }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EndFrame() { }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(
            GamepadAxis axis,
            double      value
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)_axes.Length)
            {
                _logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Invalid gamepad axis index: {index}"
                );

                return; // ═══ safety guard against invalid enum values
            }

            _axes[index] = value;
        }
    }
}
