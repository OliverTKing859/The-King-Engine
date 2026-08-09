using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;

namespace TKingEngine.Abstractions.Module.Input.State.Keyboard
{
    /// <summary>
    ///     ⌨️ <b>Keyboard input sink interface</b> defining callbacks for receiving
    ///     normalized keyboard input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the keyboard-specific abstraction boundary between input
    ///         backends and the engine input state system.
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
    public interface IKeyboardSink
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>⌨️ Handles keyboard key press input events.</summary>
        /// <param name="key">⌨️ <i>The key that was pressed.</i></param>
        void OnKeyDown(KeyCode key);

        /// <summary>⌨️ Handles keyboard key release input events.</summary>
        /// <param name="key">⌨️ <i>The key that was released.</i></param>
        void OnKeyUp(KeyCode key);
    }
}
