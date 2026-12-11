using TKingEngine.API.Module.Config;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Configuration.Facade;
using TKingEngine.Modules.Configuration.Manager;
using TKingEngine.Modules.Configuration.Registry;
using TKingEngine.Modules.Configuration.State;
using TKingEngine.Root.Engine.Configuration;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule
{
    private ConfigState? _state;
    private ConfigManager? _manager;
    private ConfigFacade? _facade;
    private readonly ConfigurationService _configurationService;

    internal event Func<IGameConfiguration, bool>? ConfigurationApplying
    {
        add => _configurationService.Applying += value;
        remove => _configurationService.Applying -= value;
    }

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

    public void Config()
    {
        ConfigState currentState = _state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

        _configurationService.LoadStartupConfiguration(_manager!);
        currentState.TransitionTo(ConfigModuleStatus.Configured);
    }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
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
        // Configuration runtime work is quiesced by the engine runtime shutdown.
    }

    public void Dispose()
    {
        if (_state is null)
            return;

        if (_state.Status is ConfigModuleStatus.Validated or ConfigModuleStatus.Active)
            _state.TransitionTo(ConfigModuleStatus.Disposed);
        else if (_state.Status != ConfigModuleStatus.Disposed)
            throw new InvalidOperationException(
                $"Cannot dispose configuration module from '{_state.Status}'.");

        _configurationService.Dispose();
    }

}
