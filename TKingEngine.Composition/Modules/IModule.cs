using TKingEngine.Composition.Modules.Lifecycle;

namespace TKingEngine.Composition.Modules
{
    /// <summary>
    ///     Required, complete lifecycle contract for every engine module.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Every registered module participates in every ordered lifecycle phase.
    ///     </para>
    ///     <para>
    ///         The orchestrator invokes these methods directly; phases are not optional.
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
        /// <summary>Unique human-readable name of the module.</summary>
        string Name { get; }

        ModuleDisposalAffinity DisposalAffinity { get; }
    }
}
