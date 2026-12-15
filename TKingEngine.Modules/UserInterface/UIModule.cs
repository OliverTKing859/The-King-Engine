using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.UI;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Diagnostics;

using TKingEngine.UI.Facade;
using TKingEngine.UI.Manager;

namespace TKingEngine.UI;

/// <summary>Composition module that owns and wires the engine UI subsystem.</summary>
internal sealed class UIModule : IModule, IUIModuleServices, IOverlayFrameSource
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly        ILogger     _logger;
    private static readonly LogCategory LogCategory = LogCategory.Root;
    private static readonly string      LogContext  = nameof(UIModule);

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public string Name => "UI";
    public TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity DisposalAffinity
        => Manager is not null && Manager.RequiresRenderDisposal
            ? TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Render
            : TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Platform;

    public IUIManager Manager { get; private set; } = null!;
    public UIFacade   Facade  { get; private set; } = null!;
    public IUI        UI      => Facade;
    public OverlayFrameSnapshot? CurrentFrame => Manager.CurrentFrame;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public UIModule(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Build()
    {
        _logger.Info(LogCategory, LogContext, "Build started");
        var manager = new UIManager();
        Manager = manager;
        Facade  = new UIFacade(manager);
        _logger.Info(LogCategory, LogContext, "Build completed");
    }

    public void Configure(IServiceContext services) { }

    public void Wire(IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(services);
        Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
        Manager.BindDiagnosticsSink(services.Get<IEngineDiagnosticsSink>());
        Manager.BindOverlayBackendFactory(services.Get<IOverlayBackendFactory>());
    }

    public void Validate()
    {
        if (Manager is null)
            throw new InvalidOperationException("UI manager is not initialized.");
        if (Facade is null)
            throw new InvalidOperationException("UI facade is not initialized.");
    }

    public void Activate() { }

    public void Runtime(IRuntimeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterRender(Manager);
    }

    public void Shutdown()
    {
        // The ImGui context is render-thread owned and disposed at the render boundary.
    }

    public void Disposed()
    {
        _logger.Info(LogCategory, LogContext, "Dispose started");
        Manager?.DisposeRenderResources();
        Manager = null!;
        Facade  = null!;
        _logger.Info(LogCategory, LogContext, "Dispose completed");
    }

    IUI IUIModuleServices.UI => UI;
}
