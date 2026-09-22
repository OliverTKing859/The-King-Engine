using System;
using TKingEngine.API.Module.Config;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

namespace TKingEngine.Modules.Configuration;

/// <summary>Lifecycle adapter that owns the configuration module components.</summary>
internal sealed class ConfigModule : IModule
{
    private ConfigState? state;
    private ConfigManager? manager;
    private ConfigFacade? facade;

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
        => RequireState().TransitionTo(ConfigModuleStatus.Configured);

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
