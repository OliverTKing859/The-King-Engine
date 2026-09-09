namespace TKingEngine.Graphics.Primitives
{
    /// <summary>
    ///     Backend-neutral two-dimensional extent primitive used across GPU infrastructure concepts.
    /// </summary>
    internal readonly record struct GraphicsExtent2D(uint Width, uint Height)
    {
        public bool IsEmpty => Width == 0 || Height == 0;
    }
}
