using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU sampler state.
    /// </summary>
    internal abstract class GraphicsSampler : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsSamplerDescriptor Descriptor { get; }

        public abstract void Dispose();
    }
}
