using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Platform
{
    /// <summary>Platform-neutral window geometry returned by Infrastructure.</summary>
    public sealed record WindowBounds(Vec2I<int> Position, Vec2I<int> Size);
}
