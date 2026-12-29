using TKingEngine.API.Module.Input.Mapping.Gamepad;

namespace TKingEngine.Internal.Input.Sink.Gamepad
{
    /// <summary>
    ///     🤝 <b>Gamepad input sink contract</b> for receiving gamepad button events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🎮 Defines the gamepad-specific callbacks used to forward normalized
    ///         button press and release events into an input state or other gamepad
    ///         input consumer.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    public interface IGamepadSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Handles a gamepad button press event.</summary>
        /// <param name="button">🎮 <i>Gamepad button that was pressed.</i></param>
        void OnGamepadButtonDown(GamepadButton button);

        /// <summary>🎮 Handles a gamepad button release event.</summary>
        /// <param name="button">🎮 <i>Gamepad button that was released.</i></param>
        void OnGamepadButtonUp(GamepadButton button);
    }
}
