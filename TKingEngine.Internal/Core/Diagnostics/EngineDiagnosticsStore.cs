namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>
/// Lock-free publication point shared by runtime producers and the render-thread UI.
/// Producers replace complete immutable snapshots; the UI never observes mutable state.
/// </summary>
internal sealed class EngineDiagnosticsStore
{
    private EngineDiagnosticsSnapshot snapshot = EngineDiagnosticsSnapshot.Empty;

    public EngineDiagnosticsSnapshot Snapshot => Volatile.Read(ref snapshot);

    public void PublishRender(RenderDiagnostics diagnostics)
        => Update(current => current with { Render = diagnostics });

    public void PublishGame(GameDiagnostics diagnostics)
        => Update(current => current with { Game = diagnostics });

    public void PublishPlatform(PlatformDiagnostics diagnostics)
        => Update(current => current with { Platform = diagnostics });

    public void Publish(EngineDiagnosticsSnapshot diagnostics)
        => Volatile.Write(ref snapshot, diagnostics ?? throw new ArgumentNullException(nameof(diagnostics)));

    private void Update(Func<EngineDiagnosticsSnapshot, EngineDiagnosticsSnapshot> update)
    {
        while (true)
        {
            EngineDiagnosticsSnapshot current = Snapshot;
            EngineDiagnosticsSnapshot next = update(current);
            if (ReferenceEquals(Interlocked.CompareExchange(ref snapshot, next, current), current))
                return;
        }
    }
}
