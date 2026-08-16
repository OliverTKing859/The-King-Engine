using TKingEngine.Internal.Input.Sink.Axis;
using TKingEngine.Internal.Input.Sink.Gamepad;
using TKingEngine.Internal.Input.Sink.Keyboard;
using TKingEngine.Internal.Input.Sink.Mouse;

namespace TKingEngine.Internal.Input.Sink
{
    /// <summary>
    ///     🤝 <b>Input event sink interface</b> defining callbacks for receiving
    ///     normalized keyboard, mouse, and gamepad input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the abstraction boundary between platform input backends
    ///         and the engine input state system.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations are expected to be <b>allocation-free</b>, <b>high-frequency safe</b>, and executed synchronously.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IKeyboardSink"/>
    ///         <seealso cref="IMouseSink"/>
    ///         <seealso cref="IGamepadSink"/>
    ///     </para>
    /// </remarks>
    internal interface IInputSink :
        IKeyboardSink,
        IMouseSink,
        IGamepadSink,
        IAxisSink
    {
    }
}
