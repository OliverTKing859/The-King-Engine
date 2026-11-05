using TKingEngine.Graphics.Primitives;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Commands.Draw
{
    /// <summary>
    ///     Describes a sub-range indexed draw operation with a per-command scissor rectangle.
    ///     Suitable for any rendering that shares a combined vertex/index buffer across multiple
    ///     draw calls and requires per-command clip regions.
    /// </summary>
    internal readonly record struct GraphicsDrawRange(
        uint                ElementCount,
        uint                IndexOffset,
        int                 VertexOffset,
        GraphicsScissor     Scissor,
        GraphicsIndexFormat IndexFormat
    );
}
