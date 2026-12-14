using TKingEngine.Composition.Services.Context;

namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that supports <b>configuration loading</b>
    ///     during Phase 2 of the engine startup lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Configuration values are typically loaded from runtime settings,
    ///         engine parameters, or external configuration sources to establish module operation.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IBuildableModule"/>
    ///         <seealso cref="IWireableModule"/>
    ///     </para>
    /// </remarks>
    public interface IConfigurableModule
    {
        /// <summary>Applies configuration data and prepares module runtime parameters.</summary>
        void Configure(IServiceContext services);
    }
}
