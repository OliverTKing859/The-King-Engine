using TKingEngine.Internal.Input.Sink.Gamepad;

namespace TKingEngine.Modules.Input.State.Gamepad
{
    /// <summary>
    ///     🤝 <b>Gamepad input state contract</b> defining access to current and
    ///     previous gamepad button states and frame management operations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Exposes the current and previous gamepad button bitmasks without
    ///         exposing setters for the tracked state.
    ///     </para>
    ///
    ///     <para>
    ///         🎮 Inherits gamepad input callbacks from <see cref="IGamepadSink"/>,
    ///         allowing gamepad button events to update the associated state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IGamepadSink"/>
    ///     </para>
    /// </remarks>
    internal interface IGamepadState : IGamepadSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Bitmask representing the gamepad buttons currently pressed.</summary>
        ulong CurrentGamepadButtons  { get; }

        /// <summary>📦 Bitmask representing the gamepad buttons pressed during the previous frame.</summary>
        ulong PreviousGamepadButtons { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Commits the current gamepad button state as the previous frame state.</summary>
        void CommitFrame();

        /// <summary>🔄 Finalizes processing for the current gamepad input frame.</summary>
        void EndFrame();
    }
}
