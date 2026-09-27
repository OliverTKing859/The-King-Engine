namespace TKingEngine.Infrastructure.ImGui.Diagnostics;

/// <summary>Immutable state captured at the Game frame boundary.</summary>
public readonly record struct GameDiagnostics(
    long UpdateSequence,
    double DeltaTime,
    double UpdateDurationMs,
    long InputSequence,
    double InputAgeMs,
    long ResizeSequence)
{
    public static GameDiagnostics Empty => new(0, double.NaN, double.NaN, 0, double.NaN, 0);
}
