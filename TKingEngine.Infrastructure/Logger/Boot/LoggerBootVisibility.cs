using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger.Boot;

/// <summary>
///     Applies logger category visibility from the TOML boot configuration.
/// </summary>
/// <remarks>
///     Reads every boolean key in every boot configuration section and enables
///     (<c>true</c>) or suppresses (<c>false</c>) the matching log category. Non-boolean
///     entries (e.g. provider selections) are ignored. The concrete logger stays owned
///     by Infrastructure; visibility is configuration-driven, not hardcoded.
/// </remarks>
public static class LoggerBootVisibility
{
    /// <summary>Applies category visibility from the merged boot configuration to the logger.</summary>
    public static void Apply(ILogger logger, IGameConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (KeyValuePair<string, object?> section in configuration.Values)
        {
            if (section.Value is not IReadOnlyDictionary<string, object?> keys)
                continue;

            foreach (KeyValuePair<string, object?> entry in keys)
            {
                if (entry.Value is not bool visible)
                    continue;

                if (visible)
                    logger.EnableCategory(entry.Key);
                else
                    logger.DisableCategory(entry.Key);
            }
        }
    }
}