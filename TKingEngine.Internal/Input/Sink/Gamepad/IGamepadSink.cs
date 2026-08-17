using TKingEngine.API.Module.Input.Mapping.Gamepad;

namespace TKingEngine.Internal.Input.Sink.Gamepad
{
    /// <summary>
    ///     🎮 <b>Gamepad input sink interface</b> defining callbacks for receiving
    ///     normalized gamepad input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the gamepad-specific abstraction boundary between input
    ///         backends and the engine input state system.
    ///     </para>
    ///
    ///     <para>
    ///         Provides callbacks for analog axis changes and button state changes.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations are expected to be <b>allocation-free</b>,
    ///         <b>high-frequency safe</b>, and executed synchronously.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    internal interface IGamepadSink
    {
        // ════════════════════════════════════════════════════════════
        // GAMEPAD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🎮 Handles gamepad button press input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was pressed.</i></param>
        void OnGamepadButtonDown(GamepadButton button);

        /// <summary>🎮 Handles gamepad button release input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was released.</i></param>
        void OnGamepadButtonUp(GamepadButton button);
    }
}
