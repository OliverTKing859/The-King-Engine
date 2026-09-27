namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that supports <b>runtime activation</b> during Phase 5
    ///     of the engine startup lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Activation occurs after critical subsystems (such as window creation and GPU context initialization)
    ///         are operational. At this stage, full infrastructure functionality is accessible.
    ///     </para>
    ///     <para>
    ///         Intended for binding native devices, initializing runtime-bound resources, and preparing operational state.
    ///     </para>
    ///     <para>
    ///         ⚠️ Engine loop system registration is explicitly <b>forbidden</b> during this phase.
    ///         Use <see cref="IRuntimeableModule"/> for registering update systems into the engine loop.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IValidatableModule"/>
    ///         <seealso cref="IRuntimeableModule"/>
    ///     </para>
    /// </remarks>
    public interface IActivatableModule
    {
        /// <summary>
        ///     🚀 Activates operational components and initializes runtime-bound resources.
        /// </summary>
        /// <remarks>
        ///     Activation is intended for resources that require initialized
        ///     engine infrastructure.
        /// </remarks>
        void Activate();
    }
}
