using TKingEngine.Composition.Modules.Lifecycle;

namespace TKingEngine.Composition.Modules
{
    /// <summary>
    ///     🤝 Base contract for all lifecycle-managed engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the minimal identity contract required by modules participating
    ///         in the engine lifecycle system.
    ///     </para>
    ///     <para>
    ///         Provides a human-readable module name used by the orchestrator
    ///         for identification, logging, and registration tracking.
    ///     </para>
    /// </remarks>
    public interface IModule :
        IBuildableModule,
        IConfigurableModule,
        IWireableModule,
        IValidatableModule,
        IActivatableModule,
        IRuntimeableModule,
        IShutdownableModule,
        IDisposableModule
    {
        /// <summary>📄 Unique human-readable name of the module.</summary>
        string Name { get; }
    }
}
