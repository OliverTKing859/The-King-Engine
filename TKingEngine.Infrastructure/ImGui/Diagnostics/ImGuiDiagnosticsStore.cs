using System;
using System.Threading;

namespace TKingEngine.Infrastructure.ImGui.Diagnostics;

/// <summary>
/// Lock-free publication point shared by runtime producers and the render-thread UI.
/// Producers replace complete immutable snapshots; the UI never observes mutable state.
/// </summary>
public sealed class ImGuiDiagnosticsStore
{
    private ImGuiDiagnosticsSnapshot snapshot = ImGuiDiagnosticsSnapshot.Empty;

    public ImGuiDiagnosticsSnapshot Snapshot => Volatile.Read(ref snapshot);

    public void PublishRender(RenderDiagnostics diagnostics)
        => Update(current => current with { Render = diagnostics });

    public void PublishGame(GameDiagnostics diagnostics)
        => Update(current => current with { Game = diagnostics });

    public void PublishPlatform(PlatformDiagnostics diagnostics)
        => Update(current => current with { Platform = diagnostics });

    public void Publish(ImGuiDiagnosticsSnapshot diagnostics)
        => Volatile.Write(ref snapshot, diagnostics ?? throw new ArgumentNullException(nameof(diagnostics)));

    private void Update(Func<ImGuiDiagnosticsSnapshot, ImGuiDiagnosticsSnapshot> update)
    {
        while (true)
        {
            ImGuiDiagnosticsSnapshot current = Snapshot;
            ImGuiDiagnosticsSnapshot next = update(current);
            if (ReferenceEquals(Interlocked.CompareExchange(ref snapshot, next, current), current))
                return;
        }
    }
}
