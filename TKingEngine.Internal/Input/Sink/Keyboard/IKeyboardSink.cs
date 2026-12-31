using TKingEngine.API.Module.Input.Mapping.Keyboard;

namespace TKingEngine.Internal.Input.Sink.Keyboard
{
    /// <summary>
    ///     🤝 <b>Keyboard input sink contract</b> for receiving keyboard key events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⌨️ Defines the keyboard-specific callbacks used to forward key press
    ///         and release events into an input state or other keyboard input consumer.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    public interface IKeyboardSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // KEYBOARD INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Handles a keyboard key press event.</summary>
        /// <param name="key">⌨️ <i>Keyboard key that was pressed.</i></param>
        void OnKeyDown(KeyCode key);

        /// <summary>⌨️ Handles a keyboard key release event.</summary>
        /// <param name="key">⌨️ <i>Keyboard key that was released.</i></param>
        void OnKeyUp(KeyCode key);
    }
}
