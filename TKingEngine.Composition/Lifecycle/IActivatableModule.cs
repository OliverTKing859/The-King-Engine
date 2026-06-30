using TKingEngine.Composition.Services;

namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that supports runtime activation during the
    ///     engine startup sequence after all core systems are initialized.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Activation occurs after window creation and GPU context initialization.
    ///         At this point, all required engine infrastructure is available.
    ///     </para>
    ///     
    ///     <para>
    ///         This phase is intended for binding external devices, initializing
    ///         runtime resources, and preparing execution-ready state.
    ///     </para>
    ///     
    ///     <para>
    ///         ⚠️ Loop system registration is explicitly forbidden in this phase.
    ///         Use <see cref="IRuntimeableModule"/> for runtime system registration.
    ///     </para>
    /// </remarks>
    public interface IActivatableModule
    {
        /// <summary>
        ///     ⚙️ Activates the module and initializes runtime-bound resources.
        /// </summary>
        /// <param name="services">
        ///     Shared module service container used for resolving runtime dependencies.
        /// </param>
        void Activate(
            IModuleServices services
            );
    }
}
