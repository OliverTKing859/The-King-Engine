namespace TKingEngine.Neutral.Graphics.Primitives
{
    /// <summary>Backend-neutral axis-aligned scissor rectangle for a draw command.</summary>
    public readonly record struct GraphicsScissor(
        int  X,
        int  Y,
        uint Width,
        uint Height
        );
}
