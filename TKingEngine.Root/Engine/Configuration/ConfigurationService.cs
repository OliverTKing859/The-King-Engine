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
    private readonly string _projectRootPath;
    /// <summary>
    ///     Engine-owned configuration root discovered near the application binary.
    ///     Null when no engine options directory is present (e.g. in unit tests).
    /// </summary>
    private readonly string? _engineConfigRoot;
    private readonly List<Action<ConfigManager>> _pendingConfigurations = new();
    private readonly Channel<ConfigurationReloadCandidate> _pendingGameApplications =
        Channel.CreateBounded<ConfigurationReloadCandidate>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private readonly Channel<string> _pendingReloadRequests =
        Channel.CreateBounded<string>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private ConfigurationDocument? _effectiveDocument;
    private ResourceWatcher? _watcher;
    private ResourceChangeStabilizer? _stabilizer;
    private Action? _wakeGameThread;
    private IEngineThreadingContext? _threading;
    private WorkerPool? _workerPool;

    public event Func<IGameConfiguration, bool>? Applying;

    internal void SetStartupConfiguration<TConfiguration>(TConfiguration configuration)
        where TConfiguration : class
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _pendingConfigurations.Add(manager => manager.Register(configuration));
    }

    public ConfigurationService(string projectRootPath)
    {
        this._projectRootPath = Path.GetFullPath(projectRootPath);
        _engineConfigRoot     = DiscoverEngineConfigRoot();
    }

    /// <summary>
    ///     Walks up from <see cref="AppContext.BaseDirectory"/> looking for the
    ///     engine-owned <c>options/</c> directory that is packaged alongside the
    ///     application binary by <c>TKingEngine.Assets.csproj</c>.
    ///     Returns <c>null</c> when the directory cannot be found.
    /// </summary>
    private static string? DiscoverEngineConfigRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);

        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "options");
            if (Directory.Exists(candidate))
                return candidate;

            current = current.Parent;
        }

        return null;
    }

    public void BindGameThreadWake(Action wakeGameThread)
        => this._wakeGameThread = wakeGameThread
            ?? throw new ArgumentNullException(nameof(wakeGameThread));

    public void BindThreadingContext(IEngineThreadingContext threading)
        => this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

    public void BindWorkerPool(WorkerPool workerPool)
        => this._workerPool = workerPool ?? throw new ArgumentNullException(nameof(workerPool));

    public void LoadStartupConfiguration(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        // Engine config is loaded first so game config can override engine defaults.
        ConfigurationDocument? effective = null;

        if (_engineConfigRoot is not null && Directory.Exists(_engineConfigRoot))
            effective = LoadEffectiveDocument(_engineConfigRoot, effective);

        string gameConfigRoot = GetGameConfigurationRoot();
        if (Directory.Exists(gameConfigRoot))
            effective = LoadEffectiveDocument(gameConfigRoot, effective);

        if (effective is not null)
        {
            PublishConfiguration(manager, effective, new ConfigurationData(ToDictionary(effective.Root)));
        }

        ApplyPendingConfigurations(manager);
    }

    public void ApplyPendingGameChanges(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        _threading?.RequireRole(ThreadRole.Game);

        while (_pendingReloadRequests.Reader.TryRead(out string? configurationRoot))
            _workerPool?.Submit(_ => CreateReloadCandidate(configurationRoot));

        while (_workerPool?.TryReadResult(out WorkerResult result) == true)
        {
            if (result.Status == WorkerWorkStatus.Completed &&
                result.Value is ConfigurationReloadCandidate candidate &&
                !_pendingGameApplications.Writer.TryWrite(candidate))
            {
                // Keep the newest owner-side application bounded.
            }
        }

        while (_pendingGameApplications.Reader.TryRead(out ConfigurationReloadCandidate? candidate))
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
        foreach (Action<ConfigManager> pendingConfiguration in _pendingConfigurations)
            pendingConfiguration(manager);
        _pendingConfigurations.Clear();
    }

    public void Activate(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        // Watch the game configuration root for runtime hot-reload.
        // Engine configuration is not watched at runtime (it is considered boot-time config).
        string gameConfigRoot = GetGameConfigurationRoot();
        if (!Directory.Exists(gameConfigRoot))
            return;

        _stabilizer = new ResourceChangeStabilizer(
            gameConfigRoot,
            _ => ReloadStartupConfiguration(),
            failed: _ => { });
        _watcher = new ResourceWatcher(
            gameConfigRoot,
            "*.toml",
            _stabilizer.Observe,
            _ => { });
        _watcher.Start();
    }

    public void PersistSection(
        string section,
        IReadOnlyDictionary<string, object?> values)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(values);
        if (_effectiveDocument is null)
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
        _watcher?.Dispose();
        _stabilizer?.Dispose();
        _pendingGameApplications.Writer.TryComplete();
        while (_pendingGameApplications.Reader.TryRead(out _)) { }
        _pendingReloadRequests.Writer.TryComplete();
        while (_pendingReloadRequests.Reader.TryRead(out _)) { }
        _watcher = null;
        _stabilizer = null;
    }

    private void ReloadStartupConfiguration()
    {
        try
        {
            if (_threading?.CancellationToken.IsCancellationRequested == true)
                return;

            string gameConfigRoot = GetGameConfigurationRoot();
            if (!Directory.Exists(gameConfigRoot))
                return;

            if (_pendingReloadRequests.Writer.TryWrite(gameConfigRoot))
                _wakeGameThread?.Invoke();
        }
        catch
        {
            // Keep the last valid configuration when a reload cannot be loaded.
        }
    }

    private static ConfigurationReloadCandidate? CreateReloadCandidate(string gameConfigRoot)
    {
        // Engine config is static (boot-time only); reload merges game config on top of it.
        ConfigurationDocument? effective = LoadEffectiveDocument(gameConfigRoot, null);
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

        _effectiveDocument = document;
        return true;
    }

    private static ConfigurationDocument? LoadEffectiveDocument(
        string configurationRoot,
        ConfigurationDocument? seed)
    {
        ConfigurationDocument? effective = seed;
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

    /// <summary>
    ///     Returns the game-owned configuration root directory.
    ///     Checks for <c>Config</c> then <c>options</c> / <c>Options</c> under the project root.
    /// </summary>
    private string GetGameConfigurationRoot()
    {
        string configRoot = Path.Combine(_projectRootPath, "Config");
        if (Directory.Exists(configRoot))
            return configRoot;

        // Check lowercase first (matches TKingEngine.Assets output convention),
        // then title-case (CyA source tree uses Options/).
        string optionsLower = Path.Combine(_projectRootPath, "options");
        if (Directory.Exists(optionsLower))
            return optionsLower;

        return Path.Combine(_projectRootPath, "Options");
    }

    private string GetEngineSettingsPath()
    {
        // Runtime persistence targets the game configuration root.
        // The engine configuration in the output directory is managed by the build
        // and is not written at runtime.
        string root = GetGameConfigurationRoot();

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
