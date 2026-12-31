using Xunit;

using TKingEngine.Internal.Composition;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Context;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Module.Registry;
using TKingEngine.Core.Services;

namespace TKingEngine.Tests.Core.Module;

public sealed class ModuleContextTests
{
    [Fact]
    public void ContextResolvesRegisteredModulesAndEnforcesDeclaredDependencies()
    {
        var registry = new ModuleRegistry();
        var window = new WindowModule();
        var input = new InputModule();
        registry.Register(window);
        registry.Register(input);

        var context = new ModuleContext(registry, input);

        Assert.Same(window, context.Get<WindowModule>());
        Assert.True(context.Has<WindowModule>());
        Assert.False(context.TryGet<MissingModule>(out _));
        Assert.Throws<InvalidOperationException>(() => context.Get<MissingModule>());
    }

    [Fact]
    public void ContextResolvesOnlyProviderContractsAllowedForTheCurrentModule()
    {
        var registry = new ModuleRegistry();
        registry.Register(new WindowModule());

        var inputContext = new ModuleContext(registry, new InputModule());
        Assert.IsType<WindowModule>(inputContext.GetContract<IWindowModuleContract>());

        var rendererContext = new ModuleContext(registry, new RendererModule());
        Assert.Throws<InvalidOperationException>(() =>
            rendererContext.GetContract<IWindowModuleContract>()
        );
    }

    [Fact]
    public void RegistryRejectsDuplicateModuleTypesAndNames()
    {
        var registry = new ModuleRegistry();
        registry.Register(new WindowModule());

        Assert.Throws<InvalidOperationException>(() => registry.Register(new WindowModule()));
        Assert.Throws<InvalidOperationException>(() => registry.Register(new DuplicateNamedModule()));
    }

    [ModuleContractPolicy("Window", "Input")]
    private interface IWindowModuleContract;

    private sealed class WindowModule : IModule, IWindowModuleContract
    {
        public string Name => "Window";
        public IReadOnlyCollection<string> Dependencies => [];
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }

    private sealed class InputModule : IModule
    {
        public string Name => "Input";
        public IReadOnlyCollection<string> Dependencies => ["Window"];
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }

    private sealed class RendererModule : IModule
    {
        public string Name => "Renderer";
        public IReadOnlyCollection<string> Dependencies => [];
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }

    private sealed class MissingModule : IModule
    {
        public string Name => "Missing";
        public IReadOnlyCollection<string> Dependencies => [];
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }

    private sealed class DuplicateNamedModule : IModule
    {
        public string Name => "Window";
        public IReadOnlyCollection<string> Dependencies => [];
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }
}
