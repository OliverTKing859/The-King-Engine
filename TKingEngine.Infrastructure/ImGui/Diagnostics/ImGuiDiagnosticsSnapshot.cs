namespace TKingEngine.Infrastructure.ImGui.Diagnostics;

/// <summary>A single immutable view of all values consumed by the overlay.</summary>
public sealed record ImGuiDiagnosticsSnapshot(
    RenderDiagnostics Render,
    GameDiagnostics Game,
    PlatformDiagnostics Platform)
{
    public static ImGuiDiagnosticsSnapshot Empty { get; } = new(
        RenderDiagnostics.Empty,
        GameDiagnostics.Empty,
        PlatformDiagnostics.Empty);
}
