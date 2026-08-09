using TKingEngine.Abstractions.Module.Input.State.Gamepad;
using TKingEngine.Abstractions.Module.Input.State.Keyboard;
using TKingEngine.Abstractions.Module.Input.State.Mouse;

namespace TKingEngine.Abstractions.Module.Input.State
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
    public interface IInputSink :
        IKeyboardSink,
        IMouseSink,
        IGamepadSink
    {
    }
}
