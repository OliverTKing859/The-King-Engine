using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Configuration;

using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;

namespace TKingEngine.Modules.Configuration;

/// <summary>Loads provider-selection configuration before modules are constructed.</summary>
public static class ConfigurationBootstrapLoader
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    private const string BootFolderName = "boot";

    // ════════════════════════════════════════════════════════════════════════════════
    // LOAD
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    /// Loads boot configuration with engine defaults first and game overrides second.
    /// This runs before the Configuration module is instantiated because module providers
    /// must be selected before their constructors run.
    /// </summary>
    public static IGameConfiguration Load(ConfigurationRoots roots, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(roots);

        return Load(
            DeriveBootRoot(roots.EngineConfigurationRoot),
            DeriveBootRoot(roots.GameConfigurationRoot),
            logger
            );
    }

    internal static IGameConfiguration Load(
        string?  engineBootRoot,
        string?  gameBootRoot,
        ILogger? logger = null
        )
    {
        ConfigurationDocument? effective = null;
        if (engineBootRoot is not null && Directory.Exists(engineBootRoot))
            effective = LoadFrom(
                engineBootRoot,
                effective,
                "engine provider defaults",
                logger
                );
        else if (engineBootRoot is null)
                logger?.Warn(LogCategory.Core, nameof(ConfigurationBootstrapLoader),
                "No engine provider configuration was found. Built-in defaults will be used."
                );

        if (gameBootRoot is not null && Directory.Exists(gameBootRoot))
            effective = LoadFrom(
                gameBootRoot,
                effective,
                "game provider overrides",
                logger
                );

        return effective is null
            ? new ConfigurationData(new Dictionary<string, object?>())
            : new ConfigurationData(ToDictionary(effective.Root));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static ConfigurationDocument? LoadFrom(
        string                 configRoot,
        ConfigurationDocument? seed,
        string                 role,
        ILogger?               logger
        )
    {
        var loader = new ConfigLoader();
        ConfigurationDocument? effective = seed;
        foreach (string path in Directory.EnumerateFiles(
            configRoot,
            "*.toml",
            SearchOption.AllDirectories
            )
                     .OrderBy(static path => path, StringComparer.OrdinalIgnoreCase))
        {
            effective = ConfigurationDocumentMerger.Merge(
                effective,
                loader.Load(new ConfigurationSource(path))
                );
            logger?.Info(LogCategory.Core, nameof(ConfigurationBootstrapLoader),
                $"Loaded {role} configuration '{path}'."
            );
        }

        return effective;
    }

    private static string? DeriveBootRoot(string? configRoot)
    {
        if (configRoot is null)
            return null;

        string bootRoot = Path.Combine(configRoot, BootFolderName);

        return Directory.Exists(bootRoot) ? bootRoot : null;
    }

    private static IReadOnlyDictionary<string, object?> ToDictionary(ConfigurationTable table)
        => table.Values.ToDictionary(static entry => entry.Key,
            static entry => ToObject(entry.Value), StringComparer.Ordinal
        );

    private static object? ToObject(ConfigurationValue value)
        => value switch
        {
            ConfigurationScalar scalar => scalar.Value,
            ConfigurationTable table => ToDictionary(table),
            ConfigurationArray array => array.Values.Select(ToObject).ToArray(),
            _ => throw new InvalidOperationException(
                $"Unsupported provider configuration value '{value.GetType().FullName}'."
                )
        };
}
