namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>A single immutable view of all engine runtime diagnostics values.</summary>
public sealed record EngineDiagnosticsSnapshot(
    RenderDiagnostics   Render,
    GameDiagnostics     Game,
    PlatformDiagnostics Platform
    )
{
    public static EngineDiagnosticsSnapshot Empty { get; } = new(
        RenderDiagnostics.Empty,
        GameDiagnostics.Empty,
        PlatformDiagnostics.Empty
        );
}
