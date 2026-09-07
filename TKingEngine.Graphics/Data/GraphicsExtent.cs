namespace TKingEngine.Graphics.Data
{
    /// <summary>
    ///     Pixel dimensions of a graphics surface or frame.
    /// </summary>
    internal readonly record struct GraphicsExtent(uint Width, uint Height)
    {
        public bool IsEmpty => Width == 0 || Height == 0;
    }
}
