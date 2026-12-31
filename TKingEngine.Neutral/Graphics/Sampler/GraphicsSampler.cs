namespace TKingEngine.Neutral.Graphics.Sampler
{
    /// <summary>
    ///     Represents a backend-neutral GPU sampler state.
    /// </summary>
    public abstract class GraphicsSampler : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsSamplerDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
