using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Core.Loop;

/// <summary>Immutable platform-to-render presentation state.</summary>
public readonly record struct RenderPresentationChange(
    Vec2I<int> Extent,
    bool       IsMinimized,
    ulong      Generation
    )
{
    public long DiagnosticResizeCallbackSequence { get; init; }
    public long DiagnosticMessageSequence { get; init; }
    public bool DiagnosticDimensionsChanged { get; init; }
    public long DiagnosticTimestamp { get; init; }
}
