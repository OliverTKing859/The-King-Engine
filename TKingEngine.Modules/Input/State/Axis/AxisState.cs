using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.Internal.Input.Sink.Axis;

namespace TKingEngine.Modules.Input.State.Axis
{
    internal sealed class AxisState : IAxisState, IAxisSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext = "AxisState";

        /// <summary>
        ///     📦 Fixed-size array storing current analog gamepad axis positions.
        ///     The array is allocated once during initialization and reused afterwards.
        /// </summary>
        private readonly double[] axes = new double[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Read-only access to current axis positions.
        /// </summary>
        public ReadOnlySpan<double> Axes => axes;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public AxisState(ILogger logger)
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Snapshots current frame input state into previous frame history buffers and clears relative frame deltas.
        /// </summary>
        public void CommitFrame() { }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing cleanup and finalization logic at the termination of the current frame update.
        /// </summary>
        public void EndFrame() { }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(
            GamepadAxis axis,
            double      value
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)axes.Length)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Invalid gamepad axis index: {index}"
                );

                return; // ═══ safety guard against invalid enum values
            }

            axes[index] = value;
        }
    }
}
