using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Input.Backend.Settings;

using TKingEngine.Core.Module;

namespace TKingEngine.Modules.Input;

/// <summary>
///     Provider-owned creation entry for the InputModule module.
/// </summary>
/// <remarks>
///     Composition instantiates the module exclusively through this entry and consumes it
///     via <see cref="TKingEngine.Core.Module.IModule"/> and the module's public contracts. The concrete module
///     implementation remains internal; no <c>InternalsVisibleTo</c> is required.
/// </remarks>
public static class InputModuleEntry
{
    /// <summary>Creates the module-owned functional unit for one engine composition.</summary>
    public static IModule Create(
        ILogger       logger,
        InputSettings inputSettings,
        InputConfig   inputConfig
        )
        => new InputModule(
            logger,
            inputSettings,
            inputConfig
            );
}
