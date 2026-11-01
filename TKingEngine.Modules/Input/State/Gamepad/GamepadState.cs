using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Internal.Input.Sink.Gamepad;

namespace TKingEngine.Modules.Input.State.Gamepad
{
    /// <summary>
    ///     🎮 <b>Gamepad input state</b> responsible for tracking the current and previous
    ///     frame state of gamepad buttons.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Gamepad button states are represented as a bitmask, allowing individual
    ///         buttons to be tracked through their corresponding <see cref="GamepadButton"/>
    ///         indices.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 <see cref="CommitFrame"/> transfers the current button state into the
    ///         previous frame state, establishing the temporal boundary between frames.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IGamepadState"/>
    ///         <seealso cref="IGamepadSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class GamepadState : IGamepadState, IGamepadSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for axis state diagnostics.</i></summary>
        private readonly        ILogger     _logger;
        /// <summary>📦 <i>Logging category assigned to the input state.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the axis state source.</i></summary>
        private static readonly string      LogContext  = nameof(GamepadState);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ulong CurrentGamepadButtons { get; private set; }
        /// <inheritdoc />
        public ulong PreviousGamepadButtons { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadState"/> class.
        /// </summary>
        public GamepadState(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "GamepadState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     This operation establishes the temporal boundary between consecutive
        ///     gamepad input frames.
        /// </remarks>
        public void CommitFrame()
        {
            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EndFrame()
        {
            // Reserved for future input post-processing pipeline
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
    }
}
