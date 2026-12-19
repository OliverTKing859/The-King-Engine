namespace TKingEngine.Modules.Renderer;

/// <summary>
///     Provider-owned creation entry for the RendererModule module.
/// </summary>
/// <remarks>
///     Composition instantiates the module exclusively through this entry and consumes it
///     via <see cref="TKingEngine.Core.Module.IModule"/> and the module's public contracts. The concrete module
///     implementation remains internal; no <c>InternalsVisibleTo</c> is required.
/// </remarks>
public static class RendererModuleEntry
{
    /// <summary>Creates the module-owned functional unit for one engine composition.</summary>
    public static TKingEngine.Core.Module.IModule Create(TKingEngine.API.Infrastructure.Logger.ILogger logger)
        => new RendererModule(logger);
}