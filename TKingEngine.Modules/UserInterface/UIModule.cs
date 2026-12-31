using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.UI;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Modules.UserInterface.Contracts;
using TKingEngine.Modules.UserInterface.Facade;
using TKingEngine.Modules.UserInterface.Manager;

namespace TKingEngine.Modules.UserInterface;


/// <summary>Composition module that owns and wires the engine UI subsystem.</summary>
internal sealed class UIModule :
    IModule,
    IBackendServiceRegistrar,
    IUIContract,
    IOverlayFrameSource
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

    public IReadOnlyCollection<string> Dependencies { get; } = [];
    public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
        => Manager is not null && Manager.RequiresRenderDisposal
            ? TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Render
            : TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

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
    // SERVICE REGISTRATION
    // ════════════════════════════════════════════════════════════════════════════════
    public void RegisterBackendServices(IServiceRegistry services)
        => services.Register<IOverlayBackendFactory>(new TKingEngine.Infrastructure.ImGui.ImGuiOverlayBackendFactory());

    // ════════════════════════════════════════════════════════════════════════════════
    // LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Build()
    {
        _logger.Info(
            LogCategory,
            LogContext,
            "Build started"
            );
        var manager = new UIManager();
        Manager = manager;
        Facade  = new UIFacade(manager);
        _logger.Info(
            LogCategory,
            LogContext,
            "Build completed"
            );
    }

    public void Configure()
    {
    }

    public void Wire(IModuleContext modules, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(services);
        Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
        Manager.BindDiagnosticsSink(services.Get<IEngineDiagnosticsSink>());
        Manager.BindOverlayBackendFactory(services.Get<IOverlayBackendFactory>());
    }

    public void Validate()
    {
        if (Manager is null)
            throw new InvalidOperationException(
                "UI manager is not initialized."
                );

        if (Facade is null)
            throw new InvalidOperationException(
                "UI facade is not initialized."
                );
    }

    public void Activate()
    {
    }

    public void Runtime(IRuntimeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterRender(Manager);
    }

    public void Shutdown()
    {
        // ═══ The ImGui context is render-thread owned and disposed at the render boundary.
    }

    public void Disposed()
    {
        _logger.Info(
            LogCategory,
            LogContext,
            "Dispose started"
            );
        Manager?.DisposeRenderResources();
        Manager = null!;
        Facade  = null!;
        _logger.Info(
            LogCategory,
            LogContext,
            "Dispose completed"
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONTRACT SURFACE
    // ════════════════════════════════════════════════════════════════════════════════
    IUI IUIContract.UI => UI;
}
