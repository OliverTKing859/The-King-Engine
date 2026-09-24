using TKingEngine.API.Core.Game;
using TKingEngine.Core.HotReload;
using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;
using TKingEngine.Internal.Configuration;
using TKingEngine.Modules.Configuration.Manager;

namespace TKingEngine.Root.Engine.Configuration;

/// <summary>Owns technical configuration loading, reload and persistence coordination.</summary>
internal sealed class ConfigurationService : IDisposable
{
    private readonly string projectRootPath;
    private readonly List<Action<ConfigManager>> pendingConfigurations = new();
    private ConfigurationDocument? effectiveDocument;
    private ResourceWatcher? watcher;
    private ResourceChangeStabilizer? stabilizer;

    public event Func<IGameConfiguration, bool>? Applying;

    internal void SetStartupConfiguration<TConfiguration>(TConfiguration configuration)
        where TConfiguration : class
    {
        ArgumentNullException.ThrowIfNull(configuration);
        pendingConfigurations.Add(manager => manager.Register(configuration));
    }

    public ConfigurationService(string projectRootPath)
    {
        this.projectRootPath = Path.GetFullPath(projectRootPath);
    }

    public void LoadStartupConfiguration(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        ConfigurationDocument? effective = null;
        string configurationRoot = GetConfigurationRoot();
        if (!Directory.Exists(configurationRoot))
        {
            ApplyPendingConfigurations(manager);
            return;
        }

        var loader = new ConfigLoader();
        foreach (string path in Directory.EnumerateFiles(
                     configurationRoot,
                     "*.toml",
                     SearchOption.AllDirectories)
                 .OrderBy(static path => path, StringComparer.OrdinalIgnoreCase))
        {
            ConfigurationDocument document = loader.Load(new ConfigurationSource(path));
            effective = ConfigurationDocumentMerger.Merge(effective, document);
        }

        ConfigurationDocument? previous = effectiveDocument;
        effectiveDocument = effective;
        if (!PublishEffectiveConfiguration(manager))
            effectiveDocument = previous;

        ApplyPendingConfigurations(manager);
    }

    private void ApplyPendingConfigurations(ConfigManager manager)
    {
        foreach (Action<ConfigManager> pendingConfiguration in pendingConfigurations)
            pendingConfiguration(manager);
        pendingConfigurations.Clear();
    }

    public void Activate(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        string configurationRoot = GetConfigurationRoot();
        if (!Directory.Exists(configurationRoot))
            return;

        stabilizer = new ResourceChangeStabilizer(
            configurationRoot,
            _ => ReloadStartupConfiguration(manager),
            failed: _ => { });
        watcher = new ResourceWatcher(
            configurationRoot,
            "*.toml",
            stabilizer.Observe,
            _ => { });
        watcher.Start();
    }

    public void PersistSection(
        string section,
        IReadOnlyDictionary<string, object?> values)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(values);
        if (effectiveDocument is null)
            return;

        string destinationPath = GetEngineSettingsPath();
        var destination = new ConfigurationSource(destinationPath);
        ConfigurationDocument document = File.Exists(destinationPath)
            ? new ConfigLoader().Load(destination)
            : new ConfigurationDocument(
                destination,
                new ConfigurationTable(
                    new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal)));

        var root = new Dictionary<string, ConfigurationValue>(document.Root.Values);
        string actualSection = root.Keys.FirstOrDefault(
            candidate => string.Equals(candidate, section, StringComparison.OrdinalIgnoreCase))
            ?? section;
        var table = root.TryGetValue(actualSection, out ConfigurationValue? existing)
            && existing is ConfigurationTable existingTable
            ? new Dictionary<string, ConfigurationValue>(existingTable.Values)
            : new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal);

        foreach ((string key, object? value) in values)
        {
            string actualKey = table.Keys.FirstOrDefault(
                candidate => string.Equals(candidate, key, StringComparison.OrdinalIgnoreCase))
                ?? key;
            table[actualKey] = new ConfigurationScalar(value);
        }

        root[actualSection] = new ConfigurationTable(table);
        document = document with
        {
            Root = new ConfigurationTable(root)
        };

        new ConfigurationDocumentFileWriter().WriteToFile(
            document,
            destination,
            new TomlConfigurationWriter());
    }

    public void Dispose()
    {
        watcher?.Dispose();
        stabilizer?.Dispose();
        watcher = null;
        stabilizer = null;
    }

    private void ReloadStartupConfiguration(ConfigManager manager)
    {
        try
        {
            LoadStartupConfiguration(manager);
        }
        catch
        {
            // Keep the last valid configuration when a reload cannot be loaded.
        }
    }

    private bool PublishEffectiveConfiguration(ConfigManager manager)
    {
        if (effectiveDocument is null)
            return false;

        var configuration = new ConfigurationData(ToDictionary(effectiveDocument.Root));
        if (Applying is not null
            && Applying.GetInvocationList()
                .Cast<Func<IGameConfiguration, bool>>()
                .Any(handler => !handler(configuration)))
            return false;

        if (manager.TryGet<IGameConfiguration>(out _))
            manager.Update<IGameConfiguration>(configuration);
        else
            manager.Register<IGameConfiguration>(configuration);
        return true;
    }

    private string GetConfigurationRoot()
    {
        string configRoot = Path.Combine(projectRootPath, "Config");
        if (Directory.Exists(configRoot))
            return configRoot;

        return Path.Combine(projectRootPath, "options");
    }

    private string GetEngineSettingsPath()
    {
        string root = GetConfigurationRoot();
        string fileName = Path.Combine(root, "settings", "Engine.toml");
        if (Directory.Exists(Path.Combine(root, "settings")))
            return fileName;

        return Path.Combine(root, "Settings", "Engine.toml");
    }

    private static IReadOnlyDictionary<string, object?> ToDictionary(
        ConfigurationTable table)
        => table.Values.ToDictionary(
            entry => entry.Key,
            entry => ToObject(entry.Value),
            StringComparer.Ordinal);

    private static object? ToObject(ConfigurationValue value)
        => value switch
        {
            ConfigurationScalar scalar => scalar.Value,
            ConfigurationTable table => ToDictionary(table),
            ConfigurationArray array => array.Values.Select(ToObject).ToArray(),
            _ => throw new InvalidOperationException(
                $"Unsupported configuration value '{value.GetType().FullName}'.")
        };
}
