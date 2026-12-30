namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>
/// Lock-free publication point shared by runtime producers and the render-thread UI.
/// Producers replace complete immutable snapshots; the UI never observes mutable state.
/// </summary>
internal sealed class EngineDiagnosticsStore
{
    private EngineDiagnosticsSnapshot _snapshot = EngineDiagnosticsSnapshot.Empty;

    public EngineDiagnosticsSnapshot Snapshot => Volatile.Read(ref _snapshot);

    public void PublishRender(RenderDiagnostics diagnostics)
    {
        while (true)
        {
            EngineDiagnosticsSnapshot current = Snapshot;
            EngineDiagnosticsSnapshot next    = current with { Render = diagnostics };
            if (ReferenceEquals(Interlocked.CompareExchange(
                ref _snapshot,
                next,
                current
                ), current
            ))
                return;
        }
    }

    public void PublishGame(GameDiagnostics diagnostics)
    {
        while (true)
        {
            EngineDiagnosticsSnapshot current = Snapshot;
            EngineDiagnosticsSnapshot next    = current with { Game = diagnostics };
            if (ReferenceEquals(Interlocked.CompareExchange(
                ref _snapshot,
                next,
                current
                ), current
            ))
                return;
        }
    }

    public void PublishPlatform(PlatformDiagnostics diagnostics)
    {
        while (true)
        {
            EngineDiagnosticsSnapshot current = Snapshot;
            EngineDiagnosticsSnapshot next    = current with { Platform = diagnostics };
            if (ReferenceEquals(Interlocked.CompareExchange(
                ref _snapshot,
                next,
                current
                ), current
            ))
                return;
        }
    }

    public void Publish(EngineDiagnosticsSnapshot diagnostics)
        => Volatile.Write(ref _snapshot, diagnostics ?? throw new ArgumentNullException(nameof(diagnostics)));
}

