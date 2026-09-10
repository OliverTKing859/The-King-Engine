using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU image resource.
    /// </summary>
    internal abstract class GraphicsImage : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsImageDescriptor Descriptor { get; }

        public abstract void Dispose();
    }
}
