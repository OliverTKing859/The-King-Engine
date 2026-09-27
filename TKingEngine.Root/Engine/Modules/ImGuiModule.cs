using ImGuiNET;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Infrastructure.ImGui;
using TKingEngine.Infrastructure.ImGui.Diagnostics;
using TKingEngine.Infrastructure.ImGui.Panels;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.Root.Engine.Modules;

/// <summary>Composition module that owns the infrastructure debug overlay.</summary>
internal sealed class ImGuiModule : IModule, IEngineDiagnosticsSink
{
    private readonly ILogger logger;
    private ImGuiContext? context;
    private bool disposed;

    public ImGuiModule(ILogger logger)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        OverlayConfig = new ImGuiConfig();
        Diagnostics = new ImGuiDiagnosticsStore();
    }

    public string Name => "ImGui";
    internal ImGuiConfig OverlayConfig { get; }
    internal ImGuiDiagnosticsStore Diagnostics { get; }

    public void Build() { }
    public void Config() { }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
    }

    public void Validate() { }
    public void Activate() { }

    public void Runtime(IRuntimeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterRender(new RenderAdapter(this));
    }

    public void Shutdown()
    {
        // The ImGui context is render-thread owned and disposed at the render boundary.
    }

    public void Dispose()
    {
        // Module disposal can run on the Platform thread; do not dispose ImGui here.
        disposed = true;
    }

    internal void DisposeRenderResources()
    {
        context?.Dispose();
        context = null;
    }

    void IEngineDiagnosticsSink.PublishRender(long frameId, double frameAgeMs, double executeTotalMs,
        int queueDepth, int inFlightFrames, uint width, uint height)
        => Diagnostics.PublishRender(new RenderDiagnostics(
            frameId, frameAgeMs, double.NaN, double.NaN, double.NaN, double.NaN,
            double.NaN, double.NaN, executeTotalMs, queueDepth, inFlightFrames, width, height));

    void IEngineDiagnosticsSink.PublishGame(long updateSequence, double deltaTime, double updateDurationMs,
        long inputSequence, double inputAgeMs, long resizeSequence)
        => Diagnostics.PublishGame(new GameDiagnostics(
            updateSequence, deltaTime, updateDurationMs, inputSequence, inputAgeMs, resizeSequence));

    void IEngineDiagnosticsSink.PublishPlatform(long updateCallbackSequence, double updateIntervalMs,
        double updateDurationMs, long renderCallbackSequence, double renderIntervalMs,
        double renderDurationMs, long resizeSequence, uint width, uint height)
        => Diagnostics.PublishPlatform(new PlatformDiagnostics(
            updateCallbackSequence, updateIntervalMs, updateDurationMs,
            renderCallbackSequence, renderIntervalMs, renderDurationMs,
            resizeSequence, width, height));

    private void RenderOnRenderThread()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ImGuiDiagnosticsSnapshot snapshot = Diagnostics.Snapshot;
        context ??= new ImGuiContext();
        context.BeginFrame(snapshot.Render.Width, snapshot.Render.Height, (float)snapshot.Game.DeltaTime);

        if (OverlayConfig.Enabled)
        {
            if (OverlayConfig.ShowLeftWing)
                LeftWing.Draw(snapshot, OverlayConfig);
            if (OverlayConfig.ShowRightWing)
                RightWing.Draw(snapshot, OverlayConfig, snapshot.Render.Width);
        }

        context.EndFrame();
        _ = DearImGui.GetDrawData();
    }

    private sealed class RenderAdapter : IRenderable
    {
        private readonly ImGuiModule module;

        public RenderAdapter(ImGuiModule module)
            => this.module = module;

        public void Render()
            => module.RenderOnRenderThread();
    }
}
