using TKingEngine.API.Module.Config;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Configuration.Facade;
using TKingEngine.Modules.Configuration.Manager;
using TKingEngine.Modules.Configuration.Registry;
using TKingEngine.Modules.Configuration.State;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule
{
    private ConfigState? state;
    private ConfigManager? manager;
    private ConfigFacade? facade;
    private readonly List<Action<ConfigManager>> pendingConfigurations = new();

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
}
