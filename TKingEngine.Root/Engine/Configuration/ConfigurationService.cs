using System.Threading.Channels;

using TKingEngine.API.Core.Game;
using TKingEngine.Core.HotReload;
using TKingEngine.Core.Threading;
using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;
using TKingEngine.Internal.Configuration;
using TKingEngine.Modules.Configuration.Manager;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Root.Engine.Configuration;

/// <summary>Owns technical configuration loading, reload and persistence coordination.</summary>
internal sealed class ConfigurationService : IDisposable
{
    private readonly string projectRootPath;
    private readonly List<Action<ConfigManager>> pendingConfigurations = new();
    private readonly Channel<ConfigurationReloadCandidate> pendingGameApplications =
        Channel.CreateBounded<ConfigurationReloadCandidate>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private readonly Channel<string> pendingReloadRequests =
        Channel.CreateBounded<string>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private ConfigurationDocument? effectiveDocument;
    private ResourceWatcher? watcher;
    private ResourceChangeStabilizer? stabilizer;
    private Action? wakeGameThread;
    private IEngineThreadingContext? threading;
    private WorkerPool? workerPool;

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

    public void BindGameThreadWake(Action wakeGameThread)
        => this.wakeGameThread = wakeGameThread
            ?? throw new ArgumentNullException(nameof(wakeGameThread));

    public void BindThreadingContext(IEngineThreadingContext threading)
        => this.threading = threading ?? throw new ArgumentNullException(nameof(threading));

    public void BindWorkerPool(WorkerPool workerPool)
        => this.workerPool = workerPool ?? throw new ArgumentNullException(nameof(workerPool));

    public void LoadStartupConfiguration(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        string configurationRoot = GetConfigurationRoot();
        if (!Directory.Exists(configurationRoot))
        {
            ApplyPendingConfigurations(manager);
            return;
        }

        ConfigurationDocument? effective = LoadEffectiveDocument(configurationRoot);
        if (effective is not null)
        {
            PublishConfiguration(manager, effective, new ConfigurationData(ToDictionary(effective.Root)));
        }

        ApplyPendingConfigurations(manager);
    }

    public void ApplyPendingGameChanges(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        threading?.RequireRole(ThreadRole.Game);

        while (pendingReloadRequests.Reader.TryRead(out string? configurationRoot))
            workerPool?.Submit(_ => CreateReloadCandidate(configurationRoot));

        while (workerPool?.TryReadResult(out WorkerResult result) == true)
        {
            if (result.Status == WorkerWorkStatus.Completed &&
                result.Value is ConfigurationReloadCandidate candidate &&
                !pendingGameApplications.Writer.TryWrite(candidate))
            {
                // Keep the newest owner-side application bounded.
            }
        }

        while (pendingGameApplications.Reader.TryRead(out ConfigurationReloadCandidate? candidate))
        {
            if (candidate is null)
                continue;

            try
            {
                PublishConfiguration(manager, candidate.Document, candidate.Configuration);
            }
            catch
            {
                // Keep runtime config application failures local to this candidate.
            }
        }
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
            _ => ReloadStartupConfiguration(),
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
        pendingGameApplications.Writer.TryComplete();
        while (pendingGameApplications.Reader.TryRead(out _)) { }
        pendingReloadRequests.Writer.TryComplete();
        while (pendingReloadRequests.Reader.TryRead(out _)) { }
        watcher = null;
        stabilizer = null;
    }

    private void ReloadStartupConfiguration()
    {
        try
        {
            if (threading?.CancellationToken.IsCancellationRequested == true)
                return;

            string configurationRoot = GetConfigurationRoot();
            if (!Directory.Exists(configurationRoot))
                return;

            if (pendingReloadRequests.Writer.TryWrite(configurationRoot))
                wakeGameThread?.Invoke();
        }
        catch
        {
            // Keep the last valid configuration when a reload cannot be loaded.
        }
    }

    private static ConfigurationReloadCandidate? CreateReloadCandidate(string configurationRoot)
    {
        ConfigurationDocument? effective = LoadEffectiveDocument(configurationRoot);
        return effective is null
            ? null
            : new ConfigurationReloadCandidate(
                effective,
                new ConfigurationData(ToDictionary(effective.Root)));
    }

    private bool PublishConfiguration(
        ConfigManager manager,
        ConfigurationDocument document,
        IGameConfiguration configuration)
    {
        if (Applying is not null
            && Applying.GetInvocationList()
                .Cast<Func<IGameConfiguration, bool>>()
                .Any(handler => !handler(configuration)))
            return false;

        if (manager.TryGet<IGameConfiguration>(out _))
            manager.Update<IGameConfiguration>(configuration);
        else
            manager.Register<IGameConfiguration>(configuration);

        effectiveDocument = document;
        return true;
    }

    private static ConfigurationDocument? LoadEffectiveDocument(string configurationRoot)
    {
        ConfigurationDocument? effective = null;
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

        return effective;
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

    private sealed record ConfigurationReloadCandidate(
        ConfigurationDocument Document,
        IGameConfiguration Configuration);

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
