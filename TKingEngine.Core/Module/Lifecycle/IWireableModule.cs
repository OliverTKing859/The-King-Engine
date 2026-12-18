using TKingEngine.Core.Services;
using TKingEngine.Core.Module;

namespace TKingEngine.Core.Module.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that participates in <b>dependency wiring</b>
    ///     during Phase 3 of the engine initialization sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Module peers are resolved through <see cref="IModuleContext"/>. Engine and backend
    ///         services are resolved separately through <see cref="IServiceContext"/>.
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
        ///     🔌 Wires module dependencies from the two explicitly separated contexts.
        /// </summary>
        /// <param name="modules">Read-only module lookup restricted to declared providers.</param>
        /// <param name="services">Read-only lookup for engine and backend services.</param>
        void Wire(IModuleContext modules, IServiceContext services);
    }
}
