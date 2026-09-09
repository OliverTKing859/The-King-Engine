using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU buffer resource.
    /// </summary>
    internal abstract class GraphicsBuffer : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsBufferDescriptor Descriptor { get; }

        public abstract void Dispose();
    }
}
