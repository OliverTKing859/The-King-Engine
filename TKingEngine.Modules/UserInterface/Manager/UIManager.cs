using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.UI.Config;
using TKingEngine.UI.Service;

namespace TKingEngine.UI.Manager;

/// <summary>
///     Coordinates UI frame execution and overlay publication for the engine UI subsystem.
///     Reads diagnostic snapshots from an injected <see cref="IEngineDiagnosticsSink"/>;
///     does not own the diagnostics store.
/// </summary>
internal sealed class UIManager : IUIManager
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly UIConfig               config       = new();
    private          IEngineDiagnosticsSink? diagnostics;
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

    public void BindDiagnosticsSink(IEngineDiagnosticsSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (diagnostics is not null)
            throw new InvalidOperationException("A diagnostics sink is already bound.");
        diagnostics = sink;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IRenderable
    // ════════════════════════════════════════════════════════════════════════════════
    public void Render()
    {
        threading?.RequireRole(ThreadRole.Render);
        ObjectDisposedException.ThrowIf(disposed, this);
        if (threading?.CancellationToken.IsCancellationRequested == true)
            return;

        if (!config.Enabled)
        {
            Volatile.Write(ref currentFrame, null);
            return;
        }

        EngineDiagnosticsSnapshot snapshot = diagnostics?.Snapshot ?? EngineDiagnosticsSnapshot.Empty;

        imguiService ??= new ImGuiService();
        imguiService.BeginFrame(snapshot.Render.Width, snapshot.Render.Height,
            (float)snapshot.Game.DeltaTime, config);

        // EndFrame is called in the finally block so an open frame is always
        // closed, even when DrawPanels throws. EndFrame is idempotent when no
        // frame is open, so it is safe to call in both the normal and error path.
        try
        {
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
