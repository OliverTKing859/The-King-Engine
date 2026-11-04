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

    /// <summary>Backend-neutral axis-aligned scissor rectangle for a draw command.</summary>
    internal readonly record struct GraphicsScissor(
        int  X,
        int  Y,
        uint Width,
        uint Height
    );

    /// <summary>Index buffer element format used by a draw command.</summary>
    internal enum GraphicsIndexFormat
    {
        UInt16,
        UInt32
    }
}
