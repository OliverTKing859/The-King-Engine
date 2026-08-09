using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.State.Gamepad;

namespace TKingEngine.Modules.Input.State.Gamepad
{
    internal sealed class GamepadState : IGamepadSink
    {        
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string LogContext = "GamepadState";

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed gamepad button bitfield mask.</summary>
        internal ulong CurrentGamepadButtons;
        /// <summary>📦 Previously pressed gamepad button bitfield mask from former frame.</summary>
        internal ulong PreviousGamepadButtons;

        /// <summary>
        ///     📦 Fixed-size array storing current analog gamepad axis positions.
        ///     The array is allocated once during initialization and reused afterwards.
        /// </summary>
        internal readonly double[] Axes = new double[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public GamepadState(ILogger logger)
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
        /// <remarks>
        ///     Must be called once per frame by the owning input lifecycle manager
        ///     to synchronize previous and current input states.
        /// </remarks>
        internal void CommitFrame()
        {
            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing cleanup and finalization logic at the termination of the current frame update.
        /// </summary>
        internal void EndFrame()
        {
            // Reserved for future input post-processing pipeline

            // Future:
            // - Mouse smoothing!!!
            // - Input filtering
            // - Raw input post-processing
            // - Gesture cleanup
            // - Temporal buffering
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => CurrentGamepadButtons
            |= 1UL << (int)button;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => CurrentGamepadButtons
            &= ~(1UL << (int)button
        );

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(
            GamepadAxis axis,
            double      value
            )
        {
            int index = (int)axis;

            if ((uint)index >= (uint)Axes.Length)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"Invalid gamepad axis index: {index}"
                );

                return; // ═══ safety guard against invalid enum values
            }

            Axes[index] = value;
        }
    }
}
