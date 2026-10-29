using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.UI.Config;
using TKingEngine.UI.Service;

namespace TKingEngine.UI.Manager;

/// <summary>
///     Coordinates UI frame execution, overlay publication, and diagnostics reception
///     for the engine UI subsystem.
/// </summary>
internal sealed class UIManager : IUIManager
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly UIConfig               config           = new();
    private readonly EngineDiagnosticsStore diagnosticsStore = new();
    private          ImGuiService?          imguiService;
    private          OverlayFrameSnapshot?  currentFrame;
    private          IEngineThreadingContext? threading;
    private          bool                   disposed;

    // ════════════════════════════════════════════════════════════════════════════════
    // IOverlayFrameSource
    // ════════════════════════════════════════════════════════════════════════════════
    public OverlayFrameSnapshot? CurrentFrame => Volatile.Read(ref currentFrame);

    // ════════════════════════════════════════════════════════════════════════════════
    // IUIManager — configuration
    // ════════════════════════════════════════════════════════════════════════════════
    public bool IsEnabled => config.Enabled;

    public void SetEnabled(bool enabled) => config.Enabled = enabled;

    public float Scale
    {
        get => config.Scale;
        set => config.Scale = Math.Max(0.5f, value);
    }

    public void BindThreadingContext(IEngineThreadingContext threading)
    {
        ArgumentNullException.ThrowIfNull(threading);
        if (this.threading is not null)
            throw new InvalidOperationException("A threading context is already bound.");
        this.threading = threading;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IEngineDiagnosticsSink
    // ════════════════════════════════════════════════════════════════════════════════
    public void PublishRender(
        long frameId, double frameAgeMs, double executeTotalMs,
        int queueDepth, int inFlightFrames, uint width, uint height)
        => diagnosticsStore.PublishRender(new RenderDiagnostics(
            frameId, frameAgeMs,
            double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
            executeTotalMs, queueDepth, inFlightFrames, width, height,
            double.NaN, double.NaN, double.NaN));

    public void PublishRenderSchedule(
        long opportunitySequence, double tickIntervalMs,
        double waitDurationMs, double executeDurationMs)
    {
        RenderDiagnostics previous = diagnosticsStore.Snapshot.Render;
        diagnosticsStore.PublishRender(previous with
        {
            TickIntervalMs      = tickIntervalMs,
            WaitDurationMs      = waitDurationMs,
            ExecutionDurationMs = executeDurationMs
        });
    }

    public void PublishGame(
        long updateSequence, double deltaTime, double updateDurationMs,
        long inputSequence, double inputAgeMs, long resizeSequence,
        double tickIntervalMs, double waitDurationMs)
        => diagnosticsStore.PublishGame(new GameDiagnostics(
            updateSequence, deltaTime, updateDurationMs,
            inputSequence, inputAgeMs, resizeSequence,
            tickIntervalMs, waitDurationMs));

    public void PublishPlatform(
        long updateCallbackSequence, double updateIntervalMs, double updateDurationMs,
        long renderCallbackSequence, double renderIntervalMs, double renderDurationMs,
        long resizeSequence, uint width, uint height)
        => diagnosticsStore.PublishPlatform(new PlatformDiagnostics(
            updateCallbackSequence, updateIntervalMs, updateDurationMs,
            renderCallbackSequence, renderIntervalMs, renderDurationMs,
            resizeSequence, width, height));

    // ════════════════════════════════════════════════════════════════════════════════
    // IRenderable
    // ════════════════════════════════════════════════════════════════════════════════
    public void Render()
    {
        threading?.RequireRole(ThreadRole.Render);
        ObjectDisposedException.ThrowIf(disposed, this);
        if (threading?.CancellationToken.IsCancellationRequested == true)
            return;

        EngineDiagnosticsSnapshot snapshot = diagnosticsStore.Snapshot;

        imguiService ??= new ImGuiService();
        imguiService.BeginFrame(snapshot.Render.Width, snapshot.Render.Height,
            (float)snapshot.Game.DeltaTime, config);

        // EndFrame is called in the finally block so an open frame is always
        // closed, even when DrawPanels throws. EndFrame is idempotent when no
        // frame is open, so it is safe to call in both the normal and error path.
        try
        {
            if (config.Enabled)
                imguiService.DrawPanels(snapshot, config);
        }
        finally
        {
            imguiService.EndFrame();
        }

        // Snapshot is only published after full frame completion. A failed frame
        // never reaches this point, so partially produced data is never exposed.
        OverlayFrameSnapshot frame = imguiService.ExtractFrameSnapshot(
            snapshot.Render.Width, snapshot.Render.Height);
        Volatile.Write(ref currentFrame, frame);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IUIManager — disposal
    // ════════════════════════════════════════════════════════════════════════════════
    public void DisposeRenderResources()
    {
        threading?.RequireRole(ThreadRole.Render);

        if (disposed)
            return;

        // Mark disposed before releasing resources so that any concurrent
        // Render() call (unexpected but defensive) is rejected immediately.
        disposed = true;

        try
        {
            imguiService?.Dispose();
        }
        finally
        {
            imguiService = null;
        }
    }
}
