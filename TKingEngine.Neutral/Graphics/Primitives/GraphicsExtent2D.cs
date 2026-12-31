namespace TKingEngine.Neutral.Graphics.Primitives
{
    /// <summary>
    ///     Backend-neutral two-dimensional extent primitive used across GPU infrastructure concepts.
    /// </summary>
    public readonly record struct GraphicsExtent2D(uint Width, uint Height)
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsEmpty => Width == 0 || Height == 0;
    }
}
