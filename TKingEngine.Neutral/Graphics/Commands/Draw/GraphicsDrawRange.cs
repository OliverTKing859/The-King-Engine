using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Resources;

namespace TKingEngine.Neutral.Graphics.Commands.Draw
{
    /// <summary>
    ///     Describes a sub-range indexed draw operation with a per-command scissor rectangle.
    ///     Suitable for any rendering that shares a combined vertex/index buffer across multiple
    ///     draw calls and requires per-command clip regions.
    /// </summary>
    public readonly record struct GraphicsDrawRange(
        uint                ElementCount,
        uint                IndexOffset,
        int                 VertexOffset,
        GraphicsScissor     Scissor,
        GraphicsIndexFormat IndexFormat
        );
}
