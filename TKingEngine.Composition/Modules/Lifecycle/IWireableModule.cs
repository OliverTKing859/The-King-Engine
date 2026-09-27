using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Services.Context;

namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that participates in <b>dependency wiring</b>
    ///     during Phase 3 of the engine initialization sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Wiring connects the module to the shared engine context and shared service registry,
    ///         enabling cross-module dependency resolution and inter-module communication.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IModuleContext"/>
    ///         <seealso cref="IServiceContext"/>
    ///         <seealso cref="IValidatableModule"/>
    ///     </para>
    /// </remarks>
    public interface IWireableModule
    {
        /// <summary>
        ///     🔌 Wires module dependencies into the shared engine context and service registry.
        /// </summary>
        /// <param name="context">🧩 <i>Shared module context used for dependency resolution.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing type-based service lookup.</i></param>
        void Wire(
            IModuleContext  context,
            IServiceContext services
        );
    }
}
