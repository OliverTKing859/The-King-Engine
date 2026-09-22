using System;
using TKingEngine.API.Module.Config;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Configuration;
using Xunit;

namespace TKingEngine.Test.Modules.Configuration;

public sealed class ConfigModuleTests
{
    [Fact]
    public void RegistryUsesConfigurationTypeAsIdentity()
    {
        var registry = new ConfigRegistry();
        var configuration = new TestConfig(1);

        registry.Register(configuration);

        Assert.True(registry.Contains<TestConfig>());
        Assert.True(registry.TryGet<TestConfig>(out TestConfig? actual));
        Assert.Same(configuration, actual);
        Assert.Single(registry.RegisteredTypes);
    }

    [Fact]
    public void RegistryRejectsDuplicateConfigurationTypes()
    {
        var registry = new ConfigRegistry();
        registry.Register(new TestConfig(1));

        Assert.Throws<InvalidOperationException>(
            () => registry.Register(new TestConfig(2)));
    }

    [Fact]
    public void ManagerSupportsGetUpdateAndRemove()
    {
        var registry = new ConfigRegistry();
        var state = new ConfigState();
        var manager = new ConfigManager(registry, state);

        manager.Register(new TestConfig(1));
        Assert.Equal(1, state.RegisteredConfigurationCount);
        Assert.Equal(1, manager.Get<TestConfig>().Value);

        Assert.True(manager.Update(new TestConfig(2)));
        Assert.Equal(2, manager.Get<TestConfig>().Value);

        Assert.True(manager.Remove<TestConfig>());
        Assert.Equal(0, state.RegisteredConfigurationCount);
        Assert.False(manager.TryGet<TestConfig>(out _));
        Assert.False(manager.Remove<TestConfig>());
    }

    [Fact]
    public void ManagerReportsMissingConfigurationWithoutCreatingIt()
    {
        var manager = new ConfigManager(new ConfigRegistry(), new ConfigState());

        Assert.False(manager.TryGet<TestConfig>(out _));
        Assert.Throws<KeyNotFoundException>(() => manager.Get<TestConfig>());
    }

    [Fact]
    public void StateAcceptsOnlyTheConfigurationLifecycle()
    {
        var state = new ConfigState();

        Assert.Equal(ConfigModuleStatus.Created, state.Status);

        state.TransitionTo(ConfigModuleStatus.Built);
        state.TransitionTo(ConfigModuleStatus.Configured);
        state.TransitionTo(ConfigModuleStatus.Wired);
        state.TransitionTo(ConfigModuleStatus.Validated);
        state.TransitionTo(ConfigModuleStatus.Active);

        Assert.Throws<InvalidOperationException>(
            () => state.TransitionTo(ConfigModuleStatus.Configured));
    }

    [Fact]
    public void FacadeExposesRetrievalWithoutExposingManagerOrRegistry()
    {
        var registry = new ConfigRegistry();
        var manager = new ConfigManager(registry, new ConfigState());
        var facade = new ConfigFacade(manager);
        IConfig publicConfiguration = facade;
        var configuration = new TestConfig(7);
        manager.Register(configuration);

        Assert.True(publicConfiguration.TryGet<TestConfig>(out TestConfig? actual));
        Assert.Same(configuration, actual);
    }

    [Fact]
    public void ModuleBuildsItsComponentsAndFollowsTheEngineLifecycle()
    {
        var module = new ConfigModule();

        module.Build();
        module.SetStartupConfiguration(new TestConfig(3));
        Assert.Equal(ConfigModuleStatus.Built, module.State.Status);
        module.Config();
        Assert.True(module.Manager.TryGet<TestConfig>(out TestConfig? configured));
        Assert.Equal(3, configured!.Value);
        module.Wire(new EmptyModuleContext(), new EmptyServiceContext());
        module.Validate();
        module.Activate();

        Assert.Equal(ConfigModuleStatus.Active, module.State.Status);
        Assert.True(module.Configuration.TryGet<TestConfig>(out TestConfig? actual));
        Assert.Equal(3, actual!.Value);

        module.Dispose();
        Assert.Equal(ConfigModuleStatus.Disposed, module.State.Status);
    }

    [Fact]
    public void StartupConfigurationFailureStopsAtConfig()
    {
        var module = new ConfigModule();
        module.Build();
        module.Manager.Register(new TestConfig(1));
        module.SetStartupConfiguration(new TestConfig(2));

        Assert.Throws<InvalidOperationException>(module.Config);
        Assert.Equal(ConfigModuleStatus.Built, module.State.Status);
        Assert.Throws<InvalidOperationException>(
            () => module.Wire(new EmptyModuleContext(), new EmptyServiceContext()));
    }

    private sealed record TestConfig(int Value);

    private sealed class EmptyModuleContext : IModuleContext
    {
        public TModule Get<TModule>() where TModule : class, IModule
            => throw new InvalidOperationException();

        public bool TryGet<TModule>(out TModule? module)
            where TModule : class, IModule
        {
            module = null;
            return false;
        }

        public bool Has<TModule>() where TModule : class, IModule
            => false;
    }

    private sealed class EmptyServiceContext : IServiceContext
    {
        public TService Get<TService>() where TService : class
            => throw new InvalidOperationException();

        public bool TryGet<TService>(out TService? service) where TService : class
        {
            service = null;
            return false;
        }

        public bool Has<TService>() where TService : class
            => false;
    }
}
