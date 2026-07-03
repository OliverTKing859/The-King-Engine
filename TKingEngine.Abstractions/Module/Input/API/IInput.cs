namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     ⚙️ High-level input abstraction layer for gameplay systems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInput"/> abstracts raw device input into named actions,
    ///         allowing gameplay systems to remain fully decoupled from physical input sources.
    ///     </para>
    ///
    ///     <para>
    ///         Example:
    ///         "Jump" → Spacebar / Gamepad A
    ///     </para>
    ///
    ///     <para>
    ///         In addition to action-based queries, <see cref="IInput"/> exposes
    ///         continuous real-time state for mouse movement and scroll via
    ///         <see cref="IInputMouseState"/> and <see cref="IInputScrollState"/>.
    ///         These bypass the action pipeline entirely.
    ///     </para>
    ///
    ///     <para>
    ///         This interface is implemented in the Core Layer and consumes data
    ///         from <see cref="Sink.IInputSink"/>.
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <b>Handle-based (preferred)</b> — compile-time safe, allocation-free,
    ///                 optimized for gameplay systems.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <b>String-based</b> — runtime flexible, used for tooling and dynamic binding.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Part of the Abstraction Layer (<see cref="Abstractions"/>).
    ///     </para>
    /// </remarks>
    public interface IInput :
        IInputQuery,
        IInputRegistry,
        IInputContextService,
        IInputMouseState,
        IInputScrollState,
        IInputMouseDeltaResetControl
    {
    }
}
