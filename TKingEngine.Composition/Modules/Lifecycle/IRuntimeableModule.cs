using TKingEngine.Composition.Runtime.Registry;

namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that registers execution systems into the
    ///     centralized execution pipeline during Phase 6 (Runtime).
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Runtime modules declare execution behavior without hardcoding loop order
    ///         or managing system routing directly.
    ///     </para>
    ///     <para>
    ///         The engine orchestrator manages system execution order and dispatching.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IActivatableModule"/>
    ///         <seealso cref="IRuntimeRegistry"/>
    ///     </para>
    /// </remarks>
    public interface IRuntimeableModule
    {
        /// <summary>
        ///     🔁 Registers runtime systems into the provided central engine registry.
        /// </summary>
        /// <param name="registry">📚 <i>Central runtime registry provided by the orchestrator.</i></param>
        void Runtime(IRuntimeRegistry registry);
    }
}
