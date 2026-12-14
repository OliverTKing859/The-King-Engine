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
    private readonly UIConfig               _config       = new();
    private          IEngineDiagnosticsSink? _diagnostics;
    private          ImGuiService?          _imguiService;
    private          OverlayFrameSnapshot?  _currentFrame;
    private          IEngineThreadingContext? _threading;
    private          bool                   _disposed;

    public bool RequiresRenderDisposal => _imguiService is not null;

    // ════════════════════════════════════════════════════════════════════════════════
    // IOverlayFrameSource
    // ════════════════════════════════════════════════════════════════════════════════
    public OverlayFrameSnapshot? CurrentFrame => Volatile.Read(ref _currentFrame);

    // ════════════════════════════════════════════════════════════════════════════════
    // IUIManager — configuration
    // ════════════════════════════════════════════════════════════════════════════════
    public bool IsEnabled => _config.Enabled;

    public void SetEnabled(bool enabled) => _config.Enabled = enabled;

    public float Scale
    {
        get => _config.Scale;
        set => _config.Scale = Math.Max(0.5f, value);
    }

    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _config.GamePanelRows = rows;
    }

    public void BindThreadingContext(IEngineThreadingContext threading)
    {
        ArgumentNullException.ThrowIfNull(threading);
        if (this._threading is not null)
            throw new InvalidOperationException("A threading context is already bound.");
        this._threading = threading;
    }

    public void BindDiagnosticsSink(IEngineDiagnosticsSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_diagnostics is not null)
            throw new InvalidOperationException("A diagnostics sink is already bound.");
        _diagnostics = sink;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IRenderable
    // ════════════════════════════════════════════════════════════════════════════════
    public void Render()
    {
        _threading?.RequireRole(ThreadRole.Render);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_threading?.CancellationToken.IsCancellationRequested == true)
            return;

        if (!_config.Enabled)
        {
            Volatile.Write(ref _currentFrame, null);
            return;
        }

        EngineDiagnosticsSnapshot snapshot = _diagnostics?.Snapshot ?? EngineDiagnosticsSnapshot.Empty;

        _imguiService ??= new ImGuiService();
        _imguiService.BeginFrame(snapshot.Render.Width, snapshot.Render.Height,
            (float)snapshot.Game.DeltaTime, _config);

        // EndFrame is called in the finally block so an open frame is always
        // closed, even when DrawPanels throws. EndFrame is idempotent when no
        // frame is open, so it is safe to call in both the normal and error path.
        try
        {
            _imguiService.DrawPanels(snapshot, _config);
        }
        finally
        {
            _imguiService.EndFrame();
        }

        // Snapshot is only published after full frame completion. A failed frame
        // never reaches this point, so partially produced data is never exposed.
        OverlayFrameSnapshot frame = _imguiService.ExtractFrameSnapshot(
            snapshot.Render.Width, snapshot.Render.Height);
        Volatile.Write(ref _currentFrame, frame);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IUIManager — disposal
    // ════════════════════════════════════════════════════════════════════════════════
    public void DisposeRenderResources()
    {
        if (_disposed)
            return;

        if (RequiresRenderDisposal)
            _threading?.RequireRole(ThreadRole.Render);

        // Mark disposed before releasing resources so that any concurrent
        // Render() call (unexpected but defensive) is rejected immediately.
        _disposed = true;

        try
        {
            _imguiService?.Dispose();
        }
        finally
        {
            _imguiService = null;
        }
    }
}
