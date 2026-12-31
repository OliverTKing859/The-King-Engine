using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Window.Backend.Settings;
using TKingEngine.Internal.Window.Config;

using TKingEngine.Core.Module;

namespace TKingEngine.Modules.Window;

/// <summary>
///     Provider-owned creation entry for the WindowModule module.
/// </summary>
/// <remarks>
///     Composition instantiates the module exclusively through this entry and consumes it
///     via <see cref="TKingEngine.Core.Module.IModule"/> and the module's public contracts. The concrete module
///     implementation remains internal; no <c>InternalsVisibleTo</c> is required.
/// </remarks>
public static class WindowModuleEntry
{
    /// <summary>Creates the module-owned functional unit for one engine composition.</summary>
    public static IModule Create(
        ILogger                 logger,
        WindowBackendSettings   backendSettings,
        EngineWindowConfig      windowConfig
        )
        => new WindowModule(
            logger,
            backendSettings,
            windowConfig
            );
}
