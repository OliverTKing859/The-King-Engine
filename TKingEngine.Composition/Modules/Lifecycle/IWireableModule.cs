using TKingEngine.Composition.Services.Context;

namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that participates in <b>dependency wiring</b>
    ///     during Phase 3 of the engine initialization sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Wiring resolves shared API and Composition services. Concrete sibling modules are
    ///         intentionally unavailable to module implementations.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IServiceContext"/>
    ///         <seealso cref="IValidatableModule"/>
    ///     </para>
    /// </remarks>
    public interface IWireableModule
    {
        /// <summary>
        ///     🔌 Wires module dependencies from the shared service context.
        /// </summary>
        /// <param name="services">🧷 <i>Shared service container providing type-based service lookup.</i></param>
        void Wire(IServiceContext services);
    }
}
