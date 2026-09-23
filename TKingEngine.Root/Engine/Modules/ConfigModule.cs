using System.Collections;
using System.Globalization;
using System.IO;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Core.Game;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Configuration.Facade;
using TKingEngine.Modules.Configuration.Manager;
using TKingEngine.Modules.Configuration.Registry;
using TKingEngine.Modules.Configuration.State;
using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Internal.Configuration;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule
{
    private ConfigState? state;
    private ConfigManager? manager;
    private ConfigFacade? facade;
    private readonly string projectRootPath;
    private readonly List<Action<ConfigManager>> pendingConfigurations = new();

    public ConfigModule(string? projectRootPath = null)
    {
        this.projectRootPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(projectRootPath)
                ? AppContext.BaseDirectory
                : projectRootPath);
    }

    public string Name => "Configuration";

    internal IConfig Configuration
        => facade ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal ConfigManager Manager
        => manager ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal ConfigState State
        => state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal void SetStartupConfiguration<TConfiguration>(TConfiguration configuration)
        where TConfiguration : class
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (state?.Status != ConfigModuleStatus.Built)
            throw new InvalidOperationException(
                "Startup configuration can only be supplied after Build and before Config.");

        pendingConfigurations.Add(
            currentManager => currentManager.Register(configuration));
    }

    public void Build()
    {
        if (state is not null)
            throw new InvalidOperationException("The configuration module is already built.");

        state = new ConfigState();
        var registry = new ConfigRegistry();
        manager = new ConfigManager(registry, state);
        facade = new ConfigFacade(manager);
        state.TransitionTo(ConfigModuleStatus.Built);
    }

    public void Config()
    {
        ConfigState currentState = RequireState();

        LoadStartupConfiguration();

        foreach (Action<ConfigManager> pendingConfiguration in pendingConfigurations)
            pendingConfiguration(manager!);
        pendingConfigurations.Clear();
        currentState.TransitionTo(ConfigModuleStatus.Configured);
    }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
        RequireState().TransitionTo(ConfigModuleStatus.Wired);
    }

    public void Validate()
        => RequireState().TransitionTo(ConfigModuleStatus.Validated);

    public void Activate()
        => RequireState().TransitionTo(ConfigModuleStatus.Active);

    public void Runtime(IRuntimeRegistry registry)
        => ArgumentNullException.ThrowIfNull(registry);

    public void Dispose()
    {
        if (state is null)
            return;

        if (state.Status is ConfigModuleStatus.Validated or ConfigModuleStatus.Active)
            state.TransitionTo(ConfigModuleStatus.Disposed);
        else if (state.Status != ConfigModuleStatus.Disposed)
            throw new InvalidOperationException(
                $"Cannot dispose configuration module from '{state.Status}'.");
    }

    private ConfigState RequireState()
        => state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    private void LoadStartupConfiguration()
    {
        ConfigurationDocument? effective = null;
        string settingsPath = Path.Combine(projectRootPath, "Config", "Settings");
        var loader = new ConfigLoader();

        foreach (string fileName in new[] { "Engine.toml", "Game.toml" })
        {
            string path = Path.Combine(settingsPath, fileName);
            if (!File.Exists(path))
                continue;

            ConfigurationDocument document = loader.Load(new ConfigurationSource(path));
            effective = ConfigurationDocumentMerger.Merge(effective, document);
        }

        if (effective is null)
            return;

        manager!.Register<IGameConfiguration>(
            new ConfigurationData(ToDictionary(effective.Root)));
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
