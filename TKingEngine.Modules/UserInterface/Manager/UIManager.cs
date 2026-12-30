using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.UserInterface.Config;

namespace TKingEngine.Modules.UserInterface.Manager;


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
    private readonly UIConfig                 _config                = new();
    private          IEngineDiagnosticsSink?  _diagnostics;
    private          IOverlayBackendFactory?  _overlayBackendFactory;
    private          IOverlayBackend?         _overlayBackend;
    private          OverlayFrameSnapshot?    _currentFrame;
    private          IEngineThreadingContext? _threading;
    private          bool                     _disposed;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public bool RequiresRenderDisposal => _overlayBackend is not null;

    public OverlayFrameSnapshot? CurrentFrame => Volatile.Read(ref _currentFrame);

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION AND BINDINGS
    // ════════════════════════════════════════════════════════════════════════════════
    public bool IsEnabled => _config.Enabled;

    public float Scale
    {
        get => _config.Scale;
        set => _config.Scale = Math.Max(0.5f, value);
    }

    public void SetEnabled(bool enabled) => _config.Enabled = enabled;

    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _config.GamePanelRows = rows;
    }

    public void BindThreadingContext(IEngineThreadingContext threading)
    {
        ArgumentNullException.ThrowIfNull(threading);
        if (this._threading is not null)
            throw new InvalidOperationException(
                "A threading context is already bound."
                );

        this._threading = threading;
    }

    public void BindDiagnosticsSink(IEngineDiagnosticsSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_diagnostics is not null)
            throw new InvalidOperationException(
                "A diagnostics sink is already bound."
                );

        _diagnostics = sink;
    }

    public void BindOverlayBackendFactory(IOverlayBackendFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (_overlayBackendFactory is not null)
            throw new InvalidOperationException(
                "An overlay backend factory is already bound."
                );

        _overlayBackendFactory = factory;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // OVERLAY RENDERING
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

        IOverlayBackend backend = _overlayBackend ??= (_overlayBackendFactory
            ?? throw new InvalidOperationException(
                "The overlay infrastructure factory is not bound."
                )).Create();
        OverlayFrameSnapshot frame = backend.Render(snapshot, new OverlayOptions(
            _config.Enabled,
            _config.ShowLeftWing,
            _config.ShowRightWing,
            _config.Scale,
            _config.GamePanelRows
            )
        );

        // ═══ A failed infrastructure frame never publishes partial draw data.
        Volatile.Write(ref _currentFrame, frame);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DISPOSAL
    // ════════════════════════════════════════════════════════════════════════════════
    public void DisposeRenderResources()
    {
        if (_disposed)
            return;

        if (RequiresRenderDisposal)
            _threading?.RequireRole(ThreadRole.Render);

        // ═══ Mark disposed before releasing resources so that any concurrent
        // ═══ Render() call (unexpected but defensive) is rejected immediately.
        _disposed = true;

        try
        {
            _overlayBackend?.Dispose();
        }

        finally
        {
            _overlayBackend = null;
        }
    }
}
