using TKingEngine.Internal.Input.Sink.Axis;
using TKingEngine.Internal.Input.Sink.Gamepad;
using TKingEngine.Internal.Input.Sink.Keyboard;
using TKingEngine.Internal.Input.Sink.Mouse;

namespace TKingEngine.Internal.Input.Sink
{
    /// <summary>
    ///     🤝 <b>Input event sink contract</b> combining the keyboard, mouse,
    ///     gamepad button, and gamepad axis input sink interfaces.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Defines the complete normalized input event surface used by the
    ///         engine input state system to receive device-specific input events.
    ///     </para>
    ///
    ///     <para>
    ///         The contract is composed of the following device-specific sinks:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="IKeyboardSink"/></term>
    ///                 <description>⌨️ <i>Receives keyboard key press and release events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IMouseSink"/></term>
    ///                 <description>🖱️ <i>Receives mouse movement, button, and scroll events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IGamepadSink"/></term>
    ///                 <description>🎮 <i>Receives gamepad button press and release events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IAxisSink"/></term>
    ///                 <description>🕹️ <i>Receives gamepad analog axis value changes.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IKeyboardSink"/>
    ///         <seealso cref="IMouseSink"/>
    ///         <seealso cref="IGamepadSink"/>
    ///         <seealso cref="IAxisSink"/>
    ///     </para>
    /// </remarks>
    internal interface IInputSink :
        IKeyboardSink,
        IMouseSink,
        IGamepadSink,
        IAxisSink
    { }
}
