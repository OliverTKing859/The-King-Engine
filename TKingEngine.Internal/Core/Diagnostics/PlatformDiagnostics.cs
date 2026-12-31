namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>Immutable state captured by the platform callback boundary.</summary>
public readonly record struct PlatformDiagnostics(
    long   UpdateCallbackSequence,
    double UpdateIntervalMs,
    double UpdateDurationMs,
    long   RenderCallbackSequence,
    double RenderIntervalMs,
    double RenderDurationMs,
    long   ResizeSequence,
    uint   Width,
    uint   Height
    )
{
    public static PlatformDiagnostics Empty => new(
        0, double.NaN, double.NaN, 0, double.NaN, double.NaN, 0, 0, 0
        );
}
