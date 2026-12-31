using System.Threading.Channels;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Configuration;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.HotReload;

using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;

using TKingEngine.Modules.Configuration.Manager;

namespace TKingEngine.Modules.Configuration;


/// <summary>Owns technical configuration loading, reload and persistence coordination.</summary>
internal sealed class ConfigurationService : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Files below the game folder that start with this prefix are engine-side overrides.</summary>
    private const string EngineOwnershipPrefix           = "Engine";

    /// <summary>Game-side file the engine writes runtime engine settings into.</summary>
    private const string PersistedEngineSettingsFileName = "EngineSettingsOverride.toml";
    private const string PersistedGameSettingsFileName   = "GameSettings.toml";
    private const string OptionsFolderName               = "options";
    private const string ConfigFolderName                = "Config";

    /// <summary>Subdirectory that holds bootstrap-only configuration; excluded from runtime loads.</summary>
    private const string BootFolderName                  = "boot";

    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Engine defaults folder resolved by <see cref="ConfigurationRootResolver"/>.</summary>
    private readonly string?  _engineConfigRoot;

    /// <summary>Game-owned folder. Null when the game ships no configuration files.</summary>
    private readonly string?  _gameConfigRoot;

    /// <summary>True when engine and game configuration resolved to the same folder.</summary>
    private readonly bool                                  _isSharedRoot;
    private readonly ILogger?                              _logger;
    private readonly List<Action<ConfigManager>>           _pendingConfigurations = new();
    private readonly Channel<ConfigurationReloadCandidate> _pendingGameApplications =
        Channel.CreateBounded<ConfigurationReloadCandidate>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        }
        );
    private readonly Channel<string>                       _pendingReloadRequests =
        Channel.CreateBounded<string>(new BoundedChannelOptions(16)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        }
        );
    private          ConfigurationDocument?                _effectiveDocument;
    private          ResourceWatcher?                      _watcher;
    private          ResourceChangeStabilizer?             _stabilizer;
    private          Action?                               _wakeGameThread;
    private          IEngineThreadingContext?              _threading;
    private          IEngineWorkerPool?                    _workerPool;
    private          int                                   _stopping;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Folder the runtime watcher observes; game-owned configuration only.</summary>
    internal string? WatchedConfigurationRoot => _gameConfigRoot;

    /// <summary>Resolved game-owned configuration folder used for persistence.</summary>
    internal string? GameConfigurationRoot => _gameConfigRoot;

    /// <summary>Resolved engine defaults folder used for boot-time configuration.</summary>
    internal string? EngineConfigurationRoot => _engineConfigRoot;

    // ════════════════════════════════════════════════════════════════════════════════
    // EVENTS
    // ════════════════════════════════════════════════════════════════════════════════
    public event Func<IGameConfiguration, bool>? Applying;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Creates a service over the resolved configuration roots.
    /// </summary>
    /// <param name="roots">Resolved engine and game configuration folders.</param>
    /// <param name="logger">Optional logger for load and persistence diagnostics.</param>
    public ConfigurationService(ConfigurationRoots roots, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(roots);

        this._engineConfigRoot = NormalizeConfigurationRoot(roots.EngineConfigurationRoot);
        this._gameConfigRoot   = NormalizeConfigurationRoot(roots.GameConfigurationRoot);
        this._isSharedRoot     = this._engineConfigRoot is not null
            && this._gameConfigRoot is not null
            && string.Equals(
                this._engineConfigRoot,
                this._gameConfigRoot,
                StringComparison.OrdinalIgnoreCase
                );
        this._logger           = logger;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // SERVICE BINDINGS
    // ════════════════════════════════════════════════════════════════════════════════
    public void BindGameThreadWake(Action wakeGameThread)
        => this._wakeGameThread = wakeGameThread
            ?? throw new ArgumentNullException(nameof(wakeGameThread));

    public void BindThreadingContext(IEngineThreadingContext threading)
        => this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

    public void BindWorkerPool(IEngineWorkerPool workerPool)
        => this._workerPool = workerPool ?? throw new ArgumentNullException(nameof(workerPool));

    // ════════════════════════════════════════════════════════════════════════════════
    // STARTUP CONFIGURATION
    // ════════════════════════════════════════════════════════════════════════════════
    internal void SetStartupConfiguration<TConfiguration>(TConfiguration configuration)
        where TConfiguration : class
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _pendingConfigurations.Add(manager => manager.Register(configuration));
    }

    public void LoadStartupConfiguration(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        ConfigurationDocument? effective = BuildEffectiveDocument();

        if (effective is not null)
        {
            PublishConfiguration(
                manager,
                effective,
                new ConfigurationData(ToDictionary(effective.Root))
                );
        }

        ApplyPendingConfigurations(manager);
    }

    public void ApplyPendingGameChanges(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        _threading?.RequireRole(ThreadRole.Game);

        while (_pendingReloadRequests.Reader.TryRead(out string? configurationRoot))
            _workerPool?.Submit(_ => CreateReloadCandidate());

        while (_workerPool?.TryReadResult(out IEngineWorkerResult result) == true)
        {
            if (result.IsCompleted &&
                result.Value is ConfigurationReloadCandidate candidate &&
                !_pendingGameApplications.Writer.TryWrite(candidate))
            {
                // ═══ Keep the newest owner-side application bounded.
            }
        }

        while (_pendingGameApplications.Reader.TryRead(out ConfigurationReloadCandidate? candidate))
        {
            if (candidate is null)
                continue;

            try
            {
                PublishConfiguration(
                    manager,
                    candidate.Document,
                    candidate.Configuration
                    );
            }

            catch
            {
                // ═══ Keep runtime config application failures local to this candidate.
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ACTIVATION
    // ════════════════════════════════════════════════════════════════════════════════
    public void Activate(ConfigManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);

        // ═══ Watch the game configuration folder for runtime hot-reload.
        // ═══ Engine defaults are not watched at runtime (they are boot-time configuration).
        if (_gameConfigRoot is null || !Directory.Exists(_gameConfigRoot))
            return;

        _stabilizer = new ResourceChangeStabilizer(
            _gameConfigRoot,
            change => HandleConfigurationFileChange(change.Path),
            failed: _ => { }
            );
        _watcher = new ResourceWatcher(
            _gameConfigRoot,
            "*.toml",
            _stabilizer.Observe,
            _ => { }
            );
        _watcher.Start();
    }

    /// <summary>Stops accepting new file-change work while leaving final disposal to the module's Disposed phase.</summary>
    public void StopAcceptingChanges()
    {
        if (Interlocked.Exchange(ref _stopping, 1) != 0)
            return;

        _watcher?.Stop();
        _pendingReloadRequests.Writer.TryComplete();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PERSISTENCE
    // ════════════════════════════════════════════════════════════════════════════════
    public void PersistSection(
        string                               section,
        IReadOnlyDictionary<string, object?> values
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(values);
        if (_effectiveDocument is null)
            return;

        if (_gameConfigRoot is null)
        {
            _logger?.Warn(
                LogCategory.Core,
                nameof(ConfigurationService),
                "No game configuration folder was resolved, so settings were not persisted."
                );

            return;
        }

        string destinationPath = GetGameLocalEngineSettingsPath();
        var destination = new ConfigurationSource(destinationPath);
        ConfigurationDocument document = File.Exists(destinationPath)
            ? new ConfigLoader().Load(destination)
            : new ConfigurationDocument(
                destination,
                new ConfigurationTable(
                    new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal)
                    )
                );

        var root = new Dictionary<string, ConfigurationValue>(document.Root.Values);
        string actualSection = root.Keys.FirstOrDefault(
            candidate => string.Equals(
                candidate,
                section,
                StringComparison.OrdinalIgnoreCase
                )
            )
            ?? section;
        var table = root.TryGetValue(actualSection, out ConfigurationValue? existing)
            && existing is ConfigurationTable existingTable
            ? new Dictionary<string, ConfigurationValue>(existingTable.Values)
            : new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal);

        foreach ((string key, object? value) in values)
        {
            string actualKey = table.Keys.FirstOrDefault(
                candidate => string.Equals(
                    candidate,
                    key,
                    StringComparison.OrdinalIgnoreCase
                    )
                )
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
            new TomlConfigurationWriter()
            );

        _logger?.Info(
            LogCategory.Core,
            nameof(ConfigurationService),
            $"Persisted section '{section}' to game-local engine settings '{destinationPath}'."
            );
    }

    /// <summary>Persists the game-owned settings snapshot without writing engine override files.</summary>
    public void PersistGameSettings(IGameConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (_gameConfigRoot is null)
            throw new InvalidOperationException(
                "No game configuration root is available for game settings persistence."
                );

        string destinationPath = GetGameSettingsPath();
        var destination = new ConfigurationSource(destinationPath);
        ConfigurationDocument document = File.Exists(destinationPath)
            ? new ConfigLoader().Load(destination)
            : new ConfigurationDocument(
                destination,
                new ConfigurationTable(new Dictionary<string, ConfigurationValue>(StringComparer.Ordinal))
                );

        Dictionary<string, ConfigurationValue> root = new(document.Root.Values, StringComparer.Ordinal);
        foreach ((string sectionName, object? sectionValue) in configuration.Values)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
                throw new InvalidOperationException(
                    "Game settings section names cannot be empty."
                    );

            ConfigurationValue incoming = ToConfigurationValue(sectionValue);
            string actualName = root.Keys.FirstOrDefault(
                candidate => string.Equals(
                    candidate,
                    sectionName,
                    StringComparison.OrdinalIgnoreCase
                    )
                )
                ?? sectionName;
            root.TryGetValue(actualName, out ConfigurationValue? existing);
            root[actualName] = MergeConfigurationValue(existing, incoming);
        }

        document = document with { Root = new ConfigurationTable(root) };
        new ConfigurationDocumentFileWriter().WriteToFile(
            document,
            destination,
            new TomlConfigurationWriter()
            );
        _logger?.Info(LogCategory.Core, nameof(ConfigurationService),
            $"Persisted game-owned settings to '{destinationPath}'."
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DISPOSAL
    // ════════════════════════════════════════════════════════════════════════════════
    public void Dispose()
    {
        StopAcceptingChanges();
        _watcher?.Dispose();
        _stabilizer?.Dispose();
        _pendingGameApplications.Writer.TryComplete();
        while (_pendingGameApplications.Reader.TryRead(out _))
        {
        }
        _pendingReloadRequests.Writer.TryComplete();
        while (_pendingReloadRequests.Reader.TryRead(out _))
        {
        }
        _watcher = null;
        _stabilizer = null;
    }

    private void ApplyPendingConfigurations(ConfigManager manager)
    {
        foreach (Action<ConfigManager> pendingConfiguration in _pendingConfigurations)
            pendingConfiguration(manager);
        _pendingConfigurations.Clear();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RUNTIME RELOAD
    // ════════════════════════════════════════════════════════════════════════════════
    private void HandleConfigurationFileChange(string relativeFilePath)
    {
        if (IsBootFilePath(relativeFilePath))
        {
            _logger?.Warn(
                LogCategory.Core,
                nameof(ConfigurationService),
                $"Bootstrap configuration file '{relativeFilePath}' changed. "
                + "Bootstrap changes take effect only after an application restart."
                );

            return;
        }

        ReloadStartupConfiguration();
    }

    private void ReloadStartupConfiguration()
    {
        try
        {
            if (Volatile.Read(ref _stopping) != 0)
                return;

            if (_threading?.CancellationToken.IsCancellationRequested == true)
                return;

            if (_gameConfigRoot is null || !Directory.Exists(_gameConfigRoot))
                return;

            if (_pendingReloadRequests.Writer.TryWrite(_gameConfigRoot))
                _wakeGameThread?.Invoke();
        }

        catch
        {
            // ═══ Keep the last valid configuration when a reload cannot be loaded.
        }
    }

    private ConfigurationReloadCandidate? CreateReloadCandidate()
    {
        // ═══ A reload rebuilds the whole effective document so engine defaults stay in effect.
        ConfigurationDocument? effective = BuildEffectiveDocument();

        return effective is null
            ? null
            : new ConfigurationReloadCandidate(
                effective,
                new ConfigurationData(ToDictionary(effective.Root))
                );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Builds the effective document from the resolved roots.
    ///     Engine defaults are loaded first, then the game folder completes the configuration.
    ///     Later documents override earlier ones per key; nested tables merge recursively.
    /// </summary>
    private ConfigurationDocument? BuildEffectiveDocument()
    {
        ConfigurationDocument? effective = null;

        if (_engineConfigRoot is not null && Directory.Exists(_engineConfigRoot))
            effective = LoadConfiguration(
                _engineConfigRoot,
                effective,
                TakesAll,
                static path => "engine default"
                );

        if (_gameConfigRoot is not null && Directory.Exists(_gameConfigRoot))
        {
            if (_isSharedRoot)
            {
                // ═══ A merged folder keeps engine-side override files ahead of game files.
                effective = LoadConfiguration(
                    _gameConfigRoot,
                    effective,
                    IsEngineOwnedFile,
                    static path => "engine override"
                    );
                effective = LoadConfiguration(
                    _gameConfigRoot,
                    effective,
                    IsNotEngineOwnedFile,
                    static path => "game"
                    );
            }

            else
            {
                effective = LoadConfiguration(
                    _gameConfigRoot,
                    effective,
                    TakesAll,
                    static path => IsEngineOwnedFile(path)
                        ? "game-side engine override"
                        : "game"
                    );
            }
        }

        return effective;
    }

    /// <summary>
    ///     Accepts either a configuration folder or a project folder that contains one.
    ///     A project folder is descended into its <c>options</c>, <c>Config</c> or <c>Options</c>
    ///     child so callers may pass the project root.
    /// </summary>
    private static string? NormalizeConfigurationRoot(string? root)
    {
        if (string.IsNullOrWhiteSpace(root))
            return null;

        string full = Path.GetFullPath(root);

        if (IsConfigurationFolderName(Path.GetFileName(full)))
            return full;

        foreach (string child in EnumerateChildConfigurationFolders(full))
            if (HasConfigurationContent(child))
                return child;

        return full;
    }

    private static bool IsConfigurationFolderName(string name)
        => name.Equals(OptionsFolderName, StringComparison.OrdinalIgnoreCase)
        || name.Equals(ConfigFolderName, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> EnumerateChildConfigurationFolders(string directory)
    {
        string[] subdirectories;
        try
        {
            subdirectories = Directory.GetDirectories(directory);
        }

        catch (Exception)
        {
            yield break;
        }

        foreach (string subdirectory in subdirectories)
            if (IsConfigurationFolderName(Path.GetFileName(subdirectory)))
                yield return subdirectory;
    }

    private static bool HasConfigurationContent(string directory)
    {
        try
        {
            return Directory.EnumerateFiles(
                directory,
                "*.toml",
                SearchOption.AllDirectories
                ).Any();
        }

        catch (Exception)
        {
            return false;
        }
    }

    private static bool IsBootFilePath(string relativeFilePath)
    {
        ReadOnlySpan<char> path = relativeFilePath.AsSpan();
        int separator = path.IndexOfAny(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (separator < 0)
            return false;

        ReadOnlySpan<char> firstSegment = path[..separator];

        return firstSegment.Equals(BootFolderName, StringComparison.OrdinalIgnoreCase);
    }

    private bool PublishConfiguration(
        ConfigManager         manager,
        ConfigurationDocument document,
        IGameConfiguration    configuration
        )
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

    private ConfigurationDocument? LoadConfiguration(
        string                     configurationRoot,
        ConfigurationDocument?     seed,
        Func<string, bool>         include,
        Func<string, string>       describe
        )
    {
        ConfigurationDocument? effective = seed;
        var loader = new ConfigLoader();

        foreach (string path in Directory.EnumerateFiles(
                     configurationRoot,
                     "*.toml",
                     SearchOption.AllDirectories
                     )
                 .Where(include)
                 .Where(IsNotInBootDirectory)
                 .OrderBy(static path => path, StringComparer.OrdinalIgnoreCase))
        {
            ConfigurationDocument document = loader.Load(new ConfigurationSource(path));
            effective = ConfigurationDocumentMerger.Merge(effective, document);

            _logger?.Info(
                LogCategory.Core,
                nameof(ConfigurationService),
                $"Loaded {describe(path)} configuration '{path}'."
                );
        }

        return effective;
    }

    private static bool TakesAll(string path) => true;

    private static bool IsNotInBootDirectory(string path)
    {
        string? directoryPath = Path.GetDirectoryName(path);
        if (directoryPath is null)
            return true;

        return !directoryPath
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(static segment => segment.Equals(BootFolderName, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsEngineOwnedFile(string path)
        => Path.GetFileName(path).StartsWith(EngineOwnershipPrefix, StringComparison.OrdinalIgnoreCase);

    private static bool IsNotEngineOwnedFile(string path)
        => !IsEngineOwnedFile(path);

    /// <summary>
    ///     Returns the game-side engine settings file inside the game configuration folder.
    ///     Both <c>settings</c> and the legacy <c>Settings</c> spelling are accepted.
    /// </summary>
    private string GetGameLocalEngineSettingsPath()
    {
        // ═══ Runtime persistence targets the game configuration folder. Engine defaults stay in
        // ═══ the engine asset root and are never written at runtime.
        string root = _gameConfigRoot ?? AppContext.BaseDirectory;

        string lower = Path.Combine(root, "settings");
        if (Directory.Exists(lower))
            return Path.Combine(lower, PersistedEngineSettingsFileName);

        string title = Path.Combine(root, "Settings");
        if (Directory.Exists(title))
            return Path.Combine(title, PersistedEngineSettingsFileName);

        return Path.Combine(lower, PersistedEngineSettingsFileName);
    }

    private string GetGameSettingsPath()
    {
        string root = _gameConfigRoot!;
        string lower = Path.Combine(root, "settings");
        string title = Path.Combine(root, "Settings");
        string directory = Directory.Exists(lower) ? lower : Directory.Exists(title) ? title : lower;
        Directory.CreateDirectory(directory);

        return Path.Combine(directory, PersistedGameSettingsFileName);
    }

    private static ConfigurationValue ToConfigurationValue(object? value)
    {
        if (value is IReadOnlyDictionary<string, object?> readOnlyTable)
        {
            Dictionary<string, ConfigurationValue> values = new(StringComparer.Ordinal);
            foreach ((string key, object? child) in readOnlyTable)
                values.Add(key, ToConfigurationValue(child));

            return new ConfigurationTable(values);
        }

        if (value is IDictionary<string, object?> table)
        {
            Dictionary<string, ConfigurationValue> values = new(StringComparer.Ordinal);
            foreach ((string key, object? child) in table)
                values.Add(key, ToConfigurationValue(child));

            return new ConfigurationTable(values);
        }

        if (value is IEnumerable<object?> sequence && value is not string)
            return new ConfigurationArray(sequence.Select(ToConfigurationValue).ToArray());

        return new ConfigurationScalar(value);
    }

    private static ConfigurationValue MergeConfigurationValue(ConfigurationValue? existing, ConfigurationValue incoming)
    {
        if (existing is not ConfigurationTable oldTable || incoming is not ConfigurationTable newTable)
            return incoming;

        Dictionary<string, ConfigurationValue> merged = new(oldTable.Values, StringComparer.Ordinal);
        foreach ((string key, ConfigurationValue value) in newTable.Values)
        {
            string actualKey = merged.Keys.FirstOrDefault(
                candidate => string.Equals(
                    candidate,
                    key,
                    StringComparison.OrdinalIgnoreCase
                    )
                )
                ?? key;
            merged.TryGetValue(actualKey, out ConfigurationValue? oldValue);
            merged[actualKey] = MergeConfigurationValue(oldValue, value);
        }

        return new ConfigurationTable(merged);
    }

    private sealed record ConfigurationReloadCandidate(
        ConfigurationDocument Document,
        IGameConfiguration    Configuration
        );

    private static IReadOnlyDictionary<string, object?> ToDictionary(
        ConfigurationTable table
        )
        => table.Values.ToDictionary(
            entry => entry.Key,
            entry => ToObject(entry.Value),
            StringComparer.Ordinal
            );

    private static object? ToObject(ConfigurationValue value)
        => value switch
        {
            ConfigurationScalar scalar => scalar.Value,
            ConfigurationTable table => ToDictionary(table),
            ConfigurationArray array => array.Values.Select(ToObject).ToArray(),
            _ => throw new InvalidOperationException(
                $"Unsupported configuration value '{value.GetType().FullName}'."
                )
        };
}
