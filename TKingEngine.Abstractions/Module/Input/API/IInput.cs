namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 Unified high-level input gateway combining all public input subsystem contracts.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInput"/> acts as the central API gateway for gameplay systems, abstracting raw hardware device
    ///         inputs into high-level named actions to decouple application logic from physical peripheral sources.
    ///     </para>
    ///
    ///     <para>
    ///         In addition to query and context control, <see cref="IInput"/> exposes continuous, real-time mouse and scroll
    ///         states directly to bypass the semantic action processing pipeline for high-frequency updates.
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ <i>Supported Access Modes:</i>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>
    ///                     <b>Handle-based (preferred)</b> — Compile-time safe, allocation-free, and optimized for core gameplay loops.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <description>
    ///                     <b>String-based</b> — Runtime-flexible access used primarily for dynamic tooling, UI bindings, and external scripts.
    ///                 </description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputQuery"/>
    ///         <seealso cref="IInputRegistry"/>
    ///         <seealso cref="IInputContextService"/>
    ///         <seealso cref="IInputMouseState"/>
    ///         <seealso cref="IInputScrollState"/>
    ///         <seealso cref="IInputMouseDeltaResetControl"/>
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
