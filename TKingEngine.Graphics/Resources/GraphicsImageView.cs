using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral view onto a GPU image resource.
    /// </summary>
    internal abstract class GraphicsImageView : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsImage Image { get; }

        public abstract GraphicsImageViewDescriptor Descriptor { get; }

        public abstract void Dispose();
    }
}
