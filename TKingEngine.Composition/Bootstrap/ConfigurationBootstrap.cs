using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Modules.Configuration;

namespace TKingEngine.Composition.Bootstrap;

/// <summary>Resolved configuration roots, boot configuration and backend provider selections.</summary>
internal sealed record ConfigurationBootstrapResult(
    ConfigurationRoots             Roots,
    IGameConfiguration             Configuration,
    ConfigurationProviderSelection Providers
    );

/// <summary>
///     Configuration Bootstrap responsibility: resolves configuration roots, loads the boot
///     configuration and resolves backend provider selections before any module is created.
/// </summary>
internal static class ConfigurationBootstrap
{
    public static ConfigurationBootstrapResult Resolve(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        ConfigurationRoots roots = ConfigurationRootResolver.ResolveDefault(logger);
        IGameConfiguration bootstrapConfig = ConfigurationBootstrapLoader.Load(roots, logger);
        ConfigurationProviderSelection providers = ConfigurationProviderResolver.Resolve(bootstrapConfig, logger);

        return new ConfigurationBootstrapResult(
            roots,
            bootstrapConfig,
            providers
            );
    }
}