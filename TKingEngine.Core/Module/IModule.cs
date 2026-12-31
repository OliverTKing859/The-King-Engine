using TKingEngine.Core.Module.Lifecycle;

namespace TKingEngine.Core.Module;

/// <summary>Complete lifecycle contract implemented by each engine module.</summary>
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
    /// <summary>Stable module identity used by dependency planning and diagnostics.</summary>
    string Name { get; }

    /// <summary>Execution context required for final module resource release.</summary>
    ModuleDisposalAffinity DisposalAffinity { get; }

    /// <summary>Names of modules that must precede this module in the lifecycle order.</summary>
    IReadOnlyCollection<string> Dependencies { get; }
}
