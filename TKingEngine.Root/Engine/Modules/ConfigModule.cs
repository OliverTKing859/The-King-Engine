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
using TKingEngine.Root.Engine.Configuration;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule
{
    private ConfigState? state;
    private ConfigManager? manager;
    private ConfigFacade? facade;
    private readonly ConfigurationService configurationService;

    internal event Func<IGameConfiguration, bool>? ConfigurationApplying
    {
        add => configurationService.Applying += value;
        remove => configurationService.Applying -= value;
    }

    public ConfigModule(string? projectRootPath = null)
    {
        configurationService = new ConfigurationService(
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

    internal ConfigurationService ConfigurationService => configurationService;

    internal void ApplyPendingGameChanges()
        => configurationService.ApplyPendingGameChanges(Manager);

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
        ConfigState currentState = state ?? throw new InvalidOperationException(
            "The configuration module has not been built.");

        configurationService.LoadStartupConfiguration(manager!);
        currentState.TransitionTo(ConfigModuleStatus.Configured);
    }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
        (state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Wired);
    }

    public void Validate()
        => (state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Validated);

    public void Activate()
    {
        (state ?? throw new InvalidOperationException(
            "The configuration module has not been built.")).TransitionTo(
                ConfigModuleStatus.Active);

        configurationService.Activate(manager!);
    }

    public void Runtime(IRuntimeRegistry registry)
        => ArgumentNullException.ThrowIfNull(registry);

    public void Shutdown()
    {
        // Configuration runtime work is quiesced by the engine runtime shutdown.
    }

    public void Dispose()
    {
        if (state is null)
            return;

        if (state.Status is ConfigModuleStatus.Validated or ConfigModuleStatus.Active)
            state.TransitionTo(ConfigModuleStatus.Disposed);
        else if (state.Status != ConfigModuleStatus.Disposed)
            throw new InvalidOperationException(
                $"Cannot dispose configuration module from '{state.Status}'.");

        configurationService.Dispose();
    }

}
