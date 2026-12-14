using TKingEngine.API.Module.Config;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Modules.Contracts.Configuration;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Configuration.Facade;
using TKingEngine.Modules.Configuration.Manager;
using TKingEngine.Modules.Configuration.Registry;
using TKingEngine.Modules.Configuration.State;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule,
    IConfigurationModuleServices,
    IConfigurationRuntimeServices
{
    private ConfigState? _state;
    private ConfigManager? _manager;
    private ConfigFacade? _facade;
    private readonly ConfigurationService _configurationService;

    private readonly List<IConfigurationChangeConsumer> _configurationConsumers = new();

    /// <summary>
    ///     Creates the configuration module over resolved configuration roots.
    /// </summary>
    /// <param name="roots">Resolved engine and game configuration folders; resolved automatically when omitted.</param>
    /// <param name="logger">Optional logger for discovery, load and persistence diagnostics.</param>
    public ConfigModule(ConfigurationRoots? roots = null, ILogger? logger = null)
    {
        _configurationService = new ConfigurationService(
            roots ?? ConfigurationRootResolver.ResolveDefault(logger),
            logger);
    }

    public string Name => "Configuration";
    public TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity DisposalAffinity
        => TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Platform;

    internal IConfig Configuration
        => _facade ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal ConfigManager Manager
        => _manager ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal ConfigState State
        => _state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

    internal ConfigurationService ConfigurationService => _configurationService;

    internal void ApplyPendingGameChanges()
        => _configurationService.ApplyPendingGameChanges(Manager);

    public void Build()
    {
        if (_state is not null)
            throw new InvalidOperationException("The configuration module is already built.");

        _state = new ConfigState();
        var registry = new ConfigRegistry();
        _manager = new ConfigManager(registry, _state);
        _facade = new ConfigFacade(_manager);
        _state.TransitionTo(ConfigModuleStatus.Built);
    }

    public void Configure(IServiceContext services)
    {
        ConfigState currentState = _state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

        _configurationService.LoadStartupConfiguration(_manager!);
        currentState.TransitionTo(ConfigModuleStatus.Configured);
    }

    // Test/legacy convenience overload; the orchestrator always supplies the required service context.
    internal void Configure() => Configure(null!);

    public void Wire(IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.TryGet<IReadOnlyList<IConfigurationChangeConsumer>>(out var consumers))
        {
            foreach (IConfigurationChangeConsumer consumer in consumers!)
            {
                _configurationConsumers.Add(consumer);
                _configurationService.Applying += consumer.ApplyExternalConfiguration;
            }
        }
        (_state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Wired);
    }

    public void Validate()
        => (_state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Validated);

    public void Activate()
    {
        (_state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Active);

        _configurationService.Activate(_manager!);
    }

    public void Runtime(IRuntimeRegistry registry)
        => ArgumentNullException.ThrowIfNull(registry);

    public void Shutdown()
    {
        _configurationService.StopAcceptingChanges();
    }

    public void Disposed()
    {
        if (_state is not null && _state.Status != ConfigModuleStatus.Disposed)
            _state.TransitionTo(ConfigModuleStatus.Disposed);

        foreach (IConfigurationChangeConsumer consumer in _configurationConsumers)
            _configurationService.Applying -= consumer.ApplyExternalConfiguration;
        _configurationConsumers.Clear();
        _configurationService.Dispose();
    }

    void IConfigurationModuleServices.PersistSection(
        string section,
        IReadOnlyDictionary<string, object?> values)
        => _configurationService.PersistSection(section, values);

    IConfig IConfigurationModuleServices.Configuration => Configuration;
    void IConfigurationModuleServices.PersistGameSettings(IGameConfiguration configuration)
        => _configurationService.PersistGameSettings(configuration);

    void IConfigurationRuntimeServices.ApplyPendingGameChanges()
        => ApplyPendingGameChanges();

    void IConfigurationRuntimeServices.BindRuntime(
        TKingEngine.Internal.Core.Threading.IEngineThreadingContext threading,
        IEngineWorkerPool workerPool,
        Action wakeGameThread)
    {
        _configurationService.BindThreadingContext(threading);
        _configurationService.BindWorkerPool(workerPool);
        _configurationService.BindGameThreadWake(wakeGameThread);
    }

}
