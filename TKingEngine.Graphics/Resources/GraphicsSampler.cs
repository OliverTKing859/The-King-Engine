using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU sampler state.
    /// </summary>
    internal abstract class GraphicsSampler : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsDevice            Device     { get; }

        public abstract GraphicsSamplerDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
