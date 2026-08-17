using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Internal.Input.Sink.Gamepad;

namespace TKingEngine.Modules.Input.State.Gamepad
{
    internal sealed class GamepadState : IGamepadState, IGamepadSink
    {      
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Currently pressed gamepad button bitfield mask.</summary>
        public ulong CurrentGamepadButtons { get; private set; }
        /// <summary>📦 Previously pressed gamepad button bitfield mask from former frame.</summary>
        public ulong PreviousGamepadButtons { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public GamepadState()
        {}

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
        public void CommitFrame()
        {
            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing cleanup and finalization logic at the termination of the current frame update.
        /// </summary>
        public void EndFrame()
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
    }
}
