using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

namespace TKingEngine.Abstractions.Module.Input.State.Gamepad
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
    public interface IGamepadSink
    {
        // ════════════════════════════════════════════════════════════
        // GAMEPAD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🕹️ Handles analog gamepad axis value changes.</summary>
        /// <param name="axis">🕹️ <i>The gamepad axis that registered movement.</i></param>
        /// <param name="value">🚀 <i>The normalized axis value ranging from -1.0 to 1.0.</i></param>
        void OnGamepadAxis(
            GamepadAxis axis,
            double       value
        );

        /// <summary>🎮 Handles gamepad button press input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was pressed.</i></param>
        void OnGamepadButtonDown(GamepadButton button);

        /// <summary>🎮 Handles gamepad button release input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was released.</i></param>
        void OnGamepadButtonUp(GamepadButton button);
    }
}
