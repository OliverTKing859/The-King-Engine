using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.UI;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.UI.Facade;
using TKingEngine.UI.Manager;

namespace TKingEngine.Root.Engine.Modules;

/// <summary>Composition module that owns and wires the engine UI subsystem.</summary>
internal sealed class UIModule : IModule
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

    public IUIManager Manager { get; private set; } = null!;
    public UIFacade   Facade  { get; private set; } = null!;
    public IUI        UI      => Facade;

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

    public void Config() { }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
        Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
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

    public void Dispose()
    {
        _logger.Info(LogCategory, LogContext, "Dispose started");
        Manager = null!;
        Facade  = null!;
        _logger.Info(LogCategory, LogContext, "Dispose completed");
    }

    /// <summary>
    ///     Disposes render-thread–owned UI resources.
    ///     Must be called on the render thread before module disposal.
    /// </summary>
    internal void DisposeRenderResources() => Manager?.DisposeRenderResources();
}
