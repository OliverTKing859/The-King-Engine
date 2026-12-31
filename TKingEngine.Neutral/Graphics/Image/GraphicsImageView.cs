namespace TKingEngine.Neutral.Graphics.Image
{
    /// <summary>
    ///     Represents a backend-neutral view onto a GPU image resource.
    /// </summary>
    public abstract class GraphicsImageView : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsImage               Image      { get; }

        public abstract GraphicsImageViewDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
