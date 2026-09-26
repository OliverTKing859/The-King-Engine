using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Core.Loop;

/// <summary>Immutable platform-to-render presentation state.</summary>
internal readonly record struct RenderPresentationChange(
    Vec2I<int> Extent,
    bool IsMinimized,
    ulong Generation);
