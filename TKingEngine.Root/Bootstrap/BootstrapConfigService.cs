using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Internal.Configuration;
using TKingEngine.Composition.Modules.Contracts.Configuration;

namespace TKingEngine.Root.Bootstrap;

/// <summary>
///     Loads and merges bootstrap configuration from the engine boot root and the optional
///     game boot override root.
/// </summary>
/// <remarks>
///     <para>
///         Bootstrap configuration lives exclusively in <c>boot/</c> subdirectories of the
///         resolved configuration roots. Engine defaults are loaded first; game overrides are
///         merged on top. The merged result is returned as an <see cref="IGameConfiguration"/>
///         and consumed by <see cref="BootstrapConfigResolver"/> before any module is instantiated.
///     </para>
///     <para>
///         When no boot directory is found the service returns an empty configuration, and
///         <see cref="BootstrapConfigResolver"/> falls back to built-in defaults.
///     </para>
/// </remarks>
internal sealed class BootstrapConfigService
{
    private const string BootFolderName = "boot";

    private readonly string?  _engineBootRoot;
    private readonly string?  _gameBootRoot;
    private readonly ILogger? _logger;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTORS
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Creates a service from the resolved configuration roots.
    ///     Boot roots are derived as the <c>boot/</c> subdirectory of each root, if present.
    /// </summary>
    public BootstrapConfigService(ConfigurationRoots roots, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(roots);
        _engineBootRoot = DeriveBootRoot(roots.EngineConfigurationRoot);
        _gameBootRoot   = DeriveBootRoot(roots.GameConfigurationRoot);
        _logger         = logger;
    }

    /// <summary>
    ///     Creates a service with explicit boot root paths. Used in tests that build
    ///     a temporary directory structure directly.
    /// </summary>
    internal BootstrapConfigService(string? engineBootRoot, string? gameBootRoot, ILogger? logger = null)
    {
        _engineBootRoot = engineBootRoot;
        _gameBootRoot   = gameBootRoot;
        _logger         = logger;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // LOAD
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Loads and merges bootstrap TOML files. Engine defaults are overridden by
    ///     game-side values. Returns an empty configuration when no boot roots are present.
    /// </summary>
    public IGameConfiguration Load()
    {
        ConfigurationDocument? effective = null;

        if (_engineBootRoot is not null && Directory.Exists(_engineBootRoot))
        {
            effective = LoadFrom(_engineBootRoot, effective, "engine bootstrap default");
        }
        else if (_engineBootRoot is null)
        {
            _logger?.Warn(
                LogCategory.Core,
                nameof(BootstrapConfigService),
                "No engine bootstrap root found. Built-in defaults will be used for all providers.");
        }

        if (_gameBootRoot is not null && Directory.Exists(_gameBootRoot))
            effective = LoadFrom(_gameBootRoot, effective, "game bootstrap override");

        return effective is null
            ? new ConfigurationData(new Dictionary<string, object?>())
            : new ConfigurationData(ToDictionary(effective.Root));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private ConfigurationDocument? LoadFrom(
        string                 configRoot,
        ConfigurationDocument? seed,
        string                 role)
    {
        var loader = new ConfigLoader();
        ConfigurationDocument? effective = seed;

        foreach (string path in Directory.EnumerateFiles(
                     configRoot,
                     "*.toml",
                     SearchOption.AllDirectories)
                 .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            ConfigurationDocument document = loader.Load(new ConfigurationSource(path));
            effective = ConfigurationDocumentMerger.Merge(effective, document);

            _logger?.Info(
                LogCategory.Core,
                nameof(BootstrapConfigService),
                $"Loaded {role} configuration '{path}'.");
        }

        return effective;
    }

    private static string? DeriveBootRoot(string? configRoot)
    {
        if (configRoot is null)
            return null;
        string boot = Path.Combine(configRoot, BootFolderName);
        return Directory.Exists(boot) ? boot : null;
    }

    private static IReadOnlyDictionary<string, object?> ToDictionary(ConfigurationTable table)
        => table.Values.ToDictionary(
            static e => e.Key,
            static e => ToObject(e.Value),
            StringComparer.Ordinal);

    private static object? ToObject(ConfigurationValue value)
        => value switch
        {
            ConfigurationScalar scalar => scalar.Value,
            ConfigurationTable  table  => ToDictionary(table),
            ConfigurationArray  array  => array.Values.Select(ToObject).ToArray(),
            _ => throw new InvalidOperationException(
                $"Unsupported bootstrap configuration value '{value.GetType().FullName}'.")
        };
}
