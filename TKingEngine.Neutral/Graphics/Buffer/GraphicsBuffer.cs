namespace TKingEngine.Neutral.Graphics.Buffer
{
    /// <summary>
    ///     Represents a backend-neutral GPU buffer resource.
    /// </summary>
    public abstract class GraphicsBuffer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsBufferDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
